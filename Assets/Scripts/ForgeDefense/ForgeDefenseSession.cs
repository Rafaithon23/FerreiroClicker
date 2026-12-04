using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ForgeDefense
{
    public enum ConnectionStage { Offline, Authenticating, Allocating, Connecting, Connected, Error }
    public sealed partial class ForgeDefenseSession : MonoBehaviour
    {
        const string InputMessage = "forge.input.v3", StateMessage = "forge.state.v3", ReadyMessage = "forge.ready.v3";
        public const float Step = 1f / 30f;
        static readonly string InstanceProfile = "forge-" + Guid.NewGuid().ToString("N").Substring(0, 12);
        static Task initializationTask, authenticationTask;
        public ForgeState State { get; private set; } = new ForgeState();
        public ForgeState PreviousState { get; private set; }
        public float SnapshotAt { get; private set; }
        public ConnectionStage Stage { get; private set; }
        public string Status { get; private set; } = "Dois ferreiros. Uma forja. Cinco ondas.";
        public string JoinCode { get; private set; } = "";
        public bool Busy { get; private set; }
        public bool CompatibilityMode;
        public bool LocalReady { get; private set; }
        public bool Connected => IsLocal || Net != null && Net.IsConnectedClient && Stage == ConnectionStage.Connected;
        public bool CanStart => !IsLocal && Connected && Net.IsServer && State.phase == MatchPhase.Waiting && State.players.Count == 2 && State.players.TrueForAll(p => p.ready);
        public NetworkManager Net { get; private set; }
        public Func<(Vector2 move, bool attack)> TestInput;
        public Func<(bool dash,bool revive)> TestActions;
        public Vector2 LocalMove { get; private set; }
        public Vector2 LocalAim { get; private set; }
        public bool LocalAttack { get; private set; }
        public bool LocalRevive { get; private set; }
        public bool LocalDashing => prediction!=null && prediction.dashTime>0;
        public Vector2 PredictedPosition { get; private set; }
        public Func<Vector2, Vector2> ScreenToWorld;
        public float PingMs => !IsLocal && Connected && !Net.IsServer ? Net.GetComponent<UnityTransport>().GetCurrentRtt(NetworkManager.ServerClientId) : 0;
        public bool NetworkStale => !IsLocal && Connected && !Net.IsServer && Time.unscaledTime - SnapshotAt > 1;
        public int SnapshotBytes { get; private set; }
        struct Command { public uint sequence; public Vector2 move, aim; public bool attack,dash,revive; }
        Fighter prediction;
        bool dashLatch;
        readonly List<Command> pending = new List<Command>();
        readonly Dictionary<ulong, SortedDictionary<uint, Command>> inbox = new Dictionary<ulong, SortedDictionary<uint, Command>>();
        readonly Dictionary<ulong, int> approved = new Dictionary<ulong, int>();
        readonly HashSet<string> retiredMatches = new HashSet<string>();
        readonly List<(float at, Action action)> delayed = new List<(float, Action)>();
        ForgeSimulation simulation;
        float accumulator, snapshotTimer, deadline;
        uint nextInput;
        bool leaving, registered, hasPrediction;
        int operation;
        float testLag, testLoss;
        public static int EquippedTier => GameManager.Instance != null ? GameManager.Instance.HammerTier : ProgressPrefs.GetInt("up_hammer_tier3_level", 0) > 0 ? 3 : ProgressPrefs.GetInt("up_hammer_tier2_level", 0) > 0 ? 2 : 1;
        void Awake()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            BeginLocal();
            gameObject.AddComponent<ForgeDefenseView>().session = this;
#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
            testLag = ReadArg("-forgeLag") / 1000f; testLoss = ReadArg("-forgeLoss");
#endif
        }
        static float ReadArg(string name)
        { var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], out var n) ? n : 0; }
        void CreateNetwork()
        {
            var go = new GameObject("Forge NetworkManager");
            var transport = go.AddComponent<UnityTransport>();
            Net = go.AddComponent<NetworkManager>();
            Net.NetworkConfig = new NetworkConfig { NetworkTransport = transport, EnableSceneManagement = false, ConnectionApproval = true,
                ConnectionData = new byte[] { 3, (byte)EquippedTier }, TickRate = 30 };
            Net.ConnectionApprovalCallback = Approve;
            Net.OnClientConnectedCallback += OnConnected;
            Net.OnClientDisconnectCallback += OnDisconnected;
            Net.OnTransportFailure += OnTransportFailed;
        }
        void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
        {
            bool version = req.Payload != null && req.Payload.Length == 2 && req.Payload[0] == 3;
            bool room = simulation != null && simulation.State.phase == MatchPhase.Waiting && simulation.State.players.Count + approved.Count < 2;
            res.Approved = version && room; res.CreatePlayerObject = false; res.Pending = false;
            res.Reason = !version ? "Versões diferentes. Abra o executável atualizado nos dois computadores." : !room ? "A sala está cheia ou a defesa já começou." : "";
            if (res.Approved) approved[req.ClientNetworkId] = Mathf.Clamp(req.Payload[1], 1, 3);
        }
        void Register()
        {
            if (registered) return;
            Net.CustomMessagingManager.RegisterNamedMessageHandler(InputMessage, ReceiveInput);
            Net.CustomMessagingManager.RegisterNamedMessageHandler(StateMessage, ReceiveSnapshot);
            Net.CustomMessagingManager.RegisterNamedMessageHandler(ReadyMessage, ReceiveReady);
            registered = true;
        }
        void OnConnected(ulong id)
        {
            Register();
            if (Net.IsServer)
            {
                int tier = approved.TryGetValue(id, out var value) ? value : EquippedTier;
                approved.Remove(id); simulation.AddPlayer(id, tier); inbox[id] = new SortedDictionary<uint, Command>();
                State = simulation.State; Broadcast(true);
                Stage = ConnectionStage.Connected; Busy = false; deadline = 0;
                Status = "Sala aberta. Compartilhe o código com seu parceiro.";
            }
            else { Status = "Sincronizando a sala…"; deadline = Time.unscaledTime + 15; }
        }
        void OnDisconnected(ulong id)
        {
            if (leaving || Net == null || Net.ShutdownInProgress) return;
            approved.Remove(id); inbox.Remove(id);
            if (Net.IsServer) { simulation.Disconnect(id); State = simulation.State; Broadcast(true); Status = "Seu parceiro saiu da sala."; }
            else Fail(string.IsNullOrEmpty(Net.DisconnectReason) ? "A conexão com o host foi encerrada." : Net.DisconnectReason);
        }
        void OnTransportFailed() => Fail("A rede interrompeu a conexão. Tente novamente; se persistir, ative o modo de compatibilidade nos dois lados.");
        void Fail(string message)
        {
            Status = message; Stage = ConnectionStage.Error; Busy = false; deadline = 0;
            if (State.phase == MatchPhase.Fighting || State.phase == MatchPhase.Intermission) State.phase = MatchPhase.Aborted;
        }
        public async void Connect(bool host, bool local = false, string code = "")
        {
            if (Busy || Connected || Net == null) return;
            code = (code ?? "").Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();
            if (!host && !local && !System.Text.RegularExpressions.Regex.IsMatch(code, "^[6789BCDFGHJKLMNPQRTW]{6,12}$"))
            { Fail("Confira o código copiado pelo host. O código informado não é válido."); return; }
            if (Net.IsListening || Net.ShutdownInProgress || Stage == ConnectionStage.Error)
            {
                Cancel(); int resetOperation=operation; Busy=true;
                while(Net==null && resetOperation==operation && !leaving) await Task.Yield();
                if(resetOperation!=operation || leaving || this==null) return;
            }
            int op = ++operation; Busy = true; LocalReady = false; JoinCode = ""; State = new ForgeState();
            PreviousState = null; hasPrediction = false; pending.Clear(); inbox.Clear(); approved.Clear(); delayed.Clear(); nextInput = 0;
            try
            {
                var transport = Net.GetComponent<UnityTransport>();
                transport.UseWebSockets = !local && CompatibilityMode;
                if (host) simulation = new ForgeSimulation();
                if (local) transport.SetConnectionData("127.0.0.1", 7777);
                else
                {
                    Stage = ConnectionStage.Authenticating; Status = "Preparando sua conexão segura…"; deadline = Time.unscaledTime + 35;
                    string profile = InstanceProfile;
                    var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-forgeProfile");
                    if (i >= 0 && i + 1 < args.Length) profile = args[i + 1];
                    if (UnityServices.State != ServicesInitializationState.Initialized)
                    {
                        if(initializationTask==null||initializationTask.IsFaulted) initializationTask=UnityServices.InitializeAsync(new InitializationOptions().SetProfile(profile));
                        await initializationTask;
                    }
                    if (op != operation || leaving || this == null) return;
                    if (!AuthenticationService.Instance.IsSignedIn)
                    {
                        if(authenticationTask==null||authenticationTask.IsFaulted||authenticationTask.IsCompleted) authenticationTask=AuthenticationService.Instance.SignInAnonymouslyAsync();
                        await authenticationTask;
                    }
                    if (op != operation || leaving || this == null) return;
                    Stage = ConnectionStage.Allocating; Status = host ? "Abrindo a sala…" : "Localizando seu parceiro…";
                    string protocol = CompatibilityMode ? "wss" : "dtls";
                    if (host)
                    {
                        var allocation = await RelayService.Instance.CreateAllocationAsync(1);
                        if (op != operation || leaving || this == null) return;
                        transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, protocol));
                        var joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                        if (op != operation || leaving || this == null) return;
                        JoinCode = joinCode;
                    }
                    else
                    {
                        var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                        if (op != operation || leaving || this == null) return;
                        transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, protocol));
                        JoinCode = code;
                    }
                }
                Stage = ConnectionStage.Connecting; Status = "Conectando os ferreiros…"; deadline = Time.unscaledTime + 20;
                if (!(host ? Net.StartHost() : Net.StartClient())) throw new InvalidOperationException("Não foi possível abrir a conexão.");
                Register();
            }
            catch (Exception e)
            {
                if (op != operation || leaving || this == null) return;
                Debug.LogWarning("Forge connection: " + e);
                if(Net!=null) StopNetwork(); registered = false;
                string message = e.Message.ToLowerInvariant();
                Fail(message.Contains("404") || message.Contains("not found") || message.Contains("join code") || message.Contains("joincode") || message.Contains("invalid request") ? "Sala não encontrada ou código expirado. Peça ao host para criar outra sala." :
                    "Não foi possível conectar. Confira sua internet e tente novamente. " + (message.Contains("auth") ? "O serviço de autenticação não respondeu." : ""));
            }
        }
        public void Cancel()
        {
            operation++; Busy = false; deadline = 0; JoinCode = ""; LocalReady = false; Stage = ConnectionStage.Offline;
            Detach(); if (Net != null) { StopNetwork(); Destroy(Net.gameObject); } registered = false;
            State = new ForgeState(); PreviousState = null; hasPrediction = false; pending.Clear(); inbox.Clear(); approved.Clear(); delayed.Clear();
            Net = null; StartCoroutine(Recreate()); Status = "Pronto para criar ou entrar em outra sala.";
        }
        IEnumerator Recreate() { yield return null; if (!leaving) CreateNetwork(); }
        public void SetReady(bool ready)
        {
            if (!Connected || State.phase != MatchPhase.Waiting) return;
            LocalReady = ready;
            if (Net.IsServer) { var p = simulation.Find(Net.LocalClientId); if (p != null) p.ready = ready; Broadcast(true); }
            else using (var w = new FastBufferWriter(1, Allocator.Temp)) { w.WriteValueSafe(ready); Net.CustomMessagingManager.SendNamedMessage(ReadyMessage, 0, w, NetworkDelivery.ReliableSequenced); }
        }
        void ReceiveReady(ulong sender, FastBufferReader r)
        {
            if (!Net.IsServer || State.phase != MatchPhase.Waiting) return;
            r.ReadValueSafe(out bool ready); var p = simulation.Find(sender); if (p != null) p.ready = ready; Broadcast(true);
        }
        public void StartMatch() { if (CanStart && simulation.Start()) Broadcast(true); }
        public void Rematch()
        {
            if (!Connected || !Net.IsServer || State.players.Count != 2) return;
            var old = State; simulation = new ForgeSimulation();
            foreach (var p in old.players) simulation.AddPlayer(p.id, p.tier);
            State = simulation.State; LocalReady = false; Broadcast(true);
        }
        void ReceiveInput(ulong sender, FastBufferReader r)
        {
            if (!Net.IsServer || !inbox.ContainsKey(sender)) return;
            r.ReadValueSafe(out byte count); if (count > 4) return;
            for (int i = 0; i < count; i++)
            {
                var c = new Command(); r.ReadValueSafe(out c.sequence); r.ReadValueSafe(out c.move); r.ReadValueSafe(out c.aim); r.ReadValueSafe(out byte flags);
                c.attack=(flags&1)!=0;c.dash=(flags&2)!=0;c.revive=(flags&4)!=0;
                var captured = c;
                Schedule(() => Enqueue(sender, captured), true);
            }
        }
        void Enqueue(ulong sender, Command c)
        {
            var p = simulation.Find(sender);
            if (p == null || c.sequence <= p.inputSequence || !inbox.TryGetValue(sender, out var queue) || queue.Count >= 16) return;
            if (!Finite(c.move) || !Finite(c.aim)) return;
            c.move = Vector2.ClampMagnitude(c.move, 1); c.aim = Vector2.ClampMagnitude(c.aim, 1); queue[c.sequence] = c;
        }
        static bool Finite(Vector2 v) => !float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.y);
        void ReceiveSnapshot(ulong sender, FastBufferReader r)
        {
            if (Net.IsServer || sender != NetworkManager.ServerClientId) return;
            try { var state = ForgeWire.Read(r); Schedule(() => ApplySnapshot(state), false); }
            catch (Exception e) { Debug.LogWarning("Invalid Forge snapshot: " + e.Message); }
        }
        void ApplySnapshot(ForgeState state)
        {
            if (retiredMatches.Contains(state.matchId) || state.matchId == State.matchId && state.sequence <= State.sequence) return;
            bool newMatch = state.matchId != State.matchId;
            if (newMatch && !string.IsNullOrEmpty(State.matchId)) retiredMatches.Add(State.matchId);
            PreviousState = newMatch ? null : State; State = state; SnapshotAt = Time.unscaledTime;
            Stage = ConnectionStage.Connected; Busy = false; deadline = 0;
            if (newMatch) { LocalReady = false; pending.Clear(); hasPrediction = false; }
            var me = State.players.Find(p => p.id == Net.LocalClientId);
            if (me != null)
            {
                pending.RemoveAll(c => c.sequence <= me.inputSequence);
                prediction = ForgeSimulation.CopyMovement(me);
                if (State.phase == MatchPhase.Fighting && me.health > 0)
                    foreach (var c in pending) ForgeSimulation.MovePlayer(prediction,c.move,c.aim,c.dash,Step);
                PredictedPosition = prediction.position; hasPrediction = true;
            }
            ForgeProgress.RecordReward(State); Status = "Conectado. Prepare seu martelo.";
        }
        void Broadcast(bool important = false)
        {
            if (Net == null || !Net.IsServer || Net.ShutdownInProgress || Net.CustomMessagingManager == null || !registered) return;
            State = simulation.State; State.sequence++;
            using (var w = new FastBufferWriter(1400, Allocator.Temp))
            {
                ForgeWire.Write(w, State); SnapshotBytes = w.Length;
                Net.CustomMessagingManager.SendNamedMessageToAll(StateMessage, w, important ? NetworkDelivery.ReliableSequenced : NetworkDelivery.UnreliableSequenced);
            }
            ForgeProgress.RecordReward(State);
        }
        void Schedule(Action action, bool input)
        {
            if (testLag <= 0 && testLoss <= 0) { action(); return; }
            if (UnityEngine.Random.value * 100 < testLoss) return;
            delayed.Add((Time.unscaledTime + testLag + UnityEngine.Random.Range(0, .025f), action));
        }
        void Update()
        {
            for (int i = delayed.Count - 1; i >= 0; i--) if (delayed[i].at <= Time.unscaledTime) { var action = delayed[i].action; delayed.RemoveAt(i); action(); }
            if (deadline > 0 && Time.unscaledTime > deadline) { operation++; StopNetwork(); registered = false; Fail("A conexão demorou demais. Tente novamente ou use o modo de compatibilidade nos dois lados."); }
            if(IsLocal){UpdateLocal();return;}
            SampleInput();
            if (!Connected) return;
            if (!Net.IsServer && Time.unscaledTime - SnapshotAt > 12) { StopNetwork(); Fail("O host parou de responder. Você pode criar outra sala."); return; }
            accumulator = Mathf.Min(accumulator + Time.unscaledDeltaTime, .2f);
            while (accumulator >= Step)
            {
                accumulator -= Step;
                var command = new Command { sequence = ++nextInput, move = LocalMove, aim = LocalAim, attack = LocalAttack, dash=dashLatch,revive=LocalRevive };
                dashLatch=false;
                if (Net.IsServer)
                {
                    simulation.Input(Net.LocalClientId, command.move, command.attack, command.aim,command.dash,command.revive);
                    simulation.Find(Net.LocalClientId).inputSequence = command.sequence;
                    foreach (var pair in inbox)
                    {
                        if (pair.Key == Net.LocalClientId || pair.Value.Count == 0) continue;
                        var enumerator = pair.Value.GetEnumerator(); enumerator.MoveNext(); var c = enumerator.Current.Value;
                        pair.Value.Remove(c.sequence); var p = simulation.Find(pair.Key);
                        if (p != null) { p.inputSequence = c.sequence; simulation.Input(pair.Key, c.move, c.attack, c.aim,c.dash,c.revive); }
                    }
                    var before = State.phase; simulation.Tick(Step); if (before != State.phase) Broadcast(true);
                }
                else
                {
                    pending.Add(command); if (pending.Count > 90) pending.RemoveAt(0);
                    var me = State.players.Find(p => p.id == Net.LocalClientId);
                    if (hasPrediction && me != null && me.health > 0 && State.phase == MatchPhase.Fighting)
                    {ForgeSimulation.MovePlayer(prediction,command.move,command.aim,command.dash,Step);PredictedPosition=prediction.position;}
                    using (var w = new FastBufferWriter(128, Allocator.Temp))
                    {
                        int count = Mathf.Min(4, pending.Count); w.WriteValueSafe((byte)count);
                        for (int i = pending.Count - count; i < pending.Count; i++)
                        { var c = pending[i]; w.WriteValueSafe(c.sequence); w.WriteValueSafe(c.move); w.WriteValueSafe(c.aim); w.WriteValueSafe((byte)((c.attack?1:0)|(c.dash?2:0)|(c.revive?4:0))); }
                        Net.CustomMessagingManager.SendNamedMessage(InputMessage, 0, w, NetworkDelivery.UnreliableSequenced);
                    }
                }
            }
            if (Net.IsServer) { snapshotTimer += Time.unscaledDeltaTime; if (snapshotTimer >= .05f) { snapshotTimer = 0; Broadcast(); } }
        }
        void SampleInput()
        {
            LocalMove = Vector2.zero; LocalAim = Vector2.zero; LocalAttack = false;LocalRevive=false;
            if (!Application.isFocused && TestInput == null) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                LocalMove = Vector2.ClampMagnitude(new Vector2((kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0),
                    (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0)), 1);
                LocalAttack = kb.spaceKey.isPressed;
                if(kb.leftShiftKey.wasPressedThisFrame||kb.rightShiftKey.wasPressedThisFrame)dashLatch=true;
                LocalRevive=kb.eKey.isPressed;
            }
            var mouse = Mouse.current;
            if (mouse != null && State.phase == MatchPhase.Fighting && (ScreenToWorld != null || Camera.main != null))
            {
                var me = State.players.Find(p => Net != null && p.id == Net.LocalClientId);
                if (me != null) LocalAim = ((ScreenToWorld != null ? ScreenToWorld(mouse.position.ReadValue()) : (Vector2)Camera.main.ScreenToWorldPoint(mouse.position.ReadValue())) - me.position).normalized;
                LocalAttack |= mouse.leftButton.isPressed && !(UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
                if(mouse.rightButton.wasPressedThisFrame)dashLatch=true;
            }
            if (Gamepad.current != null)
            {
                LocalMove = Vector2.ClampMagnitude(LocalMove + Gamepad.current.leftStick.ReadValue(), 1);
                if (Gamepad.current.rightStick.ReadValue().sqrMagnitude > .1f) LocalAim = Gamepad.current.rightStick.ReadValue().normalized;
                LocalAttack |= Gamepad.current.buttonSouth.isPressed || Gamepad.current.rightTrigger.isPressed;
                if(Gamepad.current.buttonEast.wasPressedThisFrame)dashLatch=true;
                LocalRevive|=Gamepad.current.buttonWest.isPressed;
            }
            if (TestInput != null) { var input = TestInput(); LocalMove = input.move; LocalAttack = input.attack; LocalAim = input.move.normalized; }
            if(TestActions!=null){var actions=TestActions();dashLatch|=actions.dash;LocalRevive=actions.revive;}
            if(State.phase!=MatchPhase.Fighting){dashLatch=false;LocalAttack=false;LocalRevive=false;}
        }
        public void Return()
        {
            if(IsLocal){ReturnLocal();return;}
            if(leaving)return;
            ForgeProgress.RecordReward(State);
            leaving = true; operation++; Detach(); StopNetwork(); if(Net!=null)Destroy(Net.gameObject);
            SceneManager.LoadScene("MainMenu");
        }
        void StopNetwork() { if(Net!=null && Net.IsListening && !Net.ShutdownInProgress)Net.Shutdown(); }
        void Detach()
        {
            if (Net == null) return;
            Net.OnClientConnectedCallback -= OnConnected; Net.OnClientDisconnectCallback -= OnDisconnected; Net.OnTransportFailure -= OnTransportFailed;
        }
        void OnDestroy() { leaving = true; operation++; Detach(); if (Net != null) { StopNetwork(); Destroy(Net.gameObject); } }
    }
}


