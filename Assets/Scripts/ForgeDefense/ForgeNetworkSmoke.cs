#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace ForgeDefense
{
    // Development-only two-process integration test, no synthetic network or combat state.
    public sealed class ForgeNetworkSmoke : MonoBehaviour
    {
        ForgeDefenseSession session;
        string role;
        float started, connectedAt;
        bool connected, moved, sawEnemy, done, connectionStarted, captured;
        string relayFile, captureFile;
        string lobbyCapture;
        bool lobbyCaptured, badCodeStarted, badCodeHandled;
        bool dashRequested,sawDash;
        string visualFolder;int combatFrames,transitionFrames,dashFrames;float nextVisual;bool occlusionCaptured;
        Vector2 initial;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-forgeSmoke");
            if (index < 0 || index + 1 >= args.Length) return;
            var go = new GameObject("Forge integration smoke");
            DontDestroyOnLoad(go);
            go.AddComponent<ForgeNetworkSmoke>().role = args[index + 1];
            SceneManager.LoadScene("ForgeDefense");
        }
        void Update()
        {
            if (done) return;
            if (session == null)
            {
                session = FindAnyObjectByType<ForgeDefenseSession>();
                if (session == null) return;
                started = Time.unscaledTime;
                session.TestInput = Bot;
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-forgeAbilitiesSmoke")>=0)
                    session.TestActions=()=>{bool dash=!dashRequested&&session.State.phase==MatchPhase.Fighting;if(dash)dashRequested=true;return(dash,false);};
                session.CompatibilityMode = Array.IndexOf(Environment.GetCommandLineArgs(), "-forgeWss") >= 0;
                var args = Environment.GetCommandLineArgs();
                int visualIndex=Array.IndexOf(args,"-forgeVisualCapture");
                if(visualIndex>=0&&visualIndex+1<args.Length){visualFolder=args[visualIndex+1];System.IO.Directory.CreateDirectory(visualFolder);}
                int relayIndex = Array.IndexOf(args, "-forgeRelayFile");
                if (relayIndex >= 0 && relayIndex + 1 < args.Length) relayFile = args[relayIndex + 1];
                int captureIndex = Array.IndexOf(args, "-forgeCapture");
                if (captureIndex >= 0 && captureIndex + 1 < args.Length) captureFile = args[captureIndex + 1];
                int lobbyIndex = Array.IndexOf(args, "-forgeLobbyCapture");
                if (lobbyIndex >= 0 && lobbyIndex + 1 < args.Length) lobbyCapture = args[lobbyIndex + 1];
            }
            if (!connectionStarted && (relayFile == null || role == "host" || System.IO.File.Exists(relayFile)))
            {
                string code = "";
                if (role != "host" && relayFile != null)
                {
                    try { code = System.IO.File.ReadAllText(relayFile); }
                    catch (System.IO.IOException) { return; }
                    if (string.IsNullOrWhiteSpace(code)) return;
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-forgeRetrySmoke") >= 0 && !badCodeHandled)
                    {
                        if (!badCodeStarted) { badCodeStarted = true; session.Connect(false, false, "B6B6B6"); }
                        else if (session.Stage == ConnectionStage.Error) { badCodeHandled = true; Debug.Log("FORGE_BAD_CODE_HANDLED"); }
                        return;
                    }
                }
                connectionStarted = true;
                session.Connect(role == "host", relayFile == null, code);
            }
            if (relayFile != null && role == "host" && !string.IsNullOrEmpty(session.JoinCode) && !System.IO.File.Exists(relayFile))
                System.IO.File.WriteAllText(relayFile, session.JoinCode);
            var state = session.State;
            if (session.Connected && state.phase == MatchPhase.Waiting && !session.LocalReady) session.SetReady(true);
            if (state.players.Count == 2 && !connected)
            {
                connected = true; initial = state.players.Find(p => p.id == session.Net.LocalClientId).position;
                Debug.Log("FORGE_TWO_PLAYERS_CONNECTED " + role);
                connectedAt = Time.unscaledTime;
            }
            if (session.CanStart && Time.unscaledTime - connectedAt > 2) session.StartMatch();
            if (connected && Array.IndexOf(Environment.GetCommandLineArgs(), "-forgeHandshakeOnly") >= 0 && Time.unscaledTime - connectedAt > .7f)
            { done = true; Debug.Log("FORGE_HANDSHAKE_PASSED"); Invoke(nameof(Exit), 1); return; }
            if (!lobbyCaptured && lobbyCapture != null && connected && state.phase == MatchPhase.Waiting && Time.unscaledTime - connectedAt > .7f)
            { lobbyCaptured = true; CaptureArena(lobbyCapture); }
            var me = state.players.Find(p => p.id == session.Net.LocalClientId);
            if(visualFolder!=null&&Time.unscaledTime>=nextVisual&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                if(!occlusionCaptured&&me!=null&&Mathf.Abs(me.position.x)<1.05f&&me.position.y>.3f&&me.position.y<2)
                {CaptureArena(System.IO.Path.Combine(visualFolder,"occlusion.png"));occlusionCaptured=true;}
                if(me!=null&&me.dashCooldown>1.25f&&dashFrames<6)
                {CaptureArena(System.IO.Path.Combine(visualFolder,"dash-"+(dashFrames++)+".png"));nextVisual=Time.unscaledTime+.025f;}
                if(state.wave==1&&me!=null&&me.swing>0&&combatFrames<8)
                {CaptureArena(System.IO.Path.Combine(visualFolder,"combat-"+(combatFrames++)+".png"));nextVisual=Time.unscaledTime+.055f;}
                if(state.wave==1&&state.phase==MatchPhase.Intermission&&state.countdown<.85f&&transitionFrames<7)
                {CaptureArena(System.IO.Path.Combine(visualFolder,"transition-"+(transitionFrames++)+".png"));nextVisual=Time.unscaledTime+.11f;}
            }
            sawDash|=me!=null&&me.dashCooldown>0;
            if (connected && me != null && Vector2.Distance(initial, me.position) > .3f) moved = true;
            sawEnemy |= state.enemies.Count > 0;
            if (!captured && captureFile != null && state.wave == 1 && state.enemies.Count >= 2)
            { captured = true; CaptureArena(captureFile); }
            if (state.phase >= MatchPhase.Victory || Time.unscaledTime - started > 240)
            {
                done = true;
                bool passed = connected && moved && sawEnemy && state.phase == MatchPhase.Victory && (Array.IndexOf(Environment.GetCommandLineArgs(),"-forgeAbilitiesSmoke")<0||sawDash);
                Debug.Log((passed ? "FORGE_NETWORK_TEST_PASSED " : "FORGE_NETWORK_TEST_FAILED ") + role + " phase=" + state.phase + " reward=" + state.reward);
                // Delay host exit so its final snapshot can reach the client.
                Invoke(nameof(Exit), role == "host" ? 3 : 1);
            }
        }
        (Vector2, bool) Bot()
        {
            var state = session.State;
            var me = state.players.Find(p => p.id == session.Net.LocalClientId);
            if(me!=null&&state.wave==1&&state.phase==MatchPhase.Fighting&&state.enemies.Count==0&&me.position.y<1.2f&&Array.IndexOf(Environment.GetCommandLineArgs(),"-forgeOcclusionSmoke")>=0)return(Vector2.up,false);
            if (me == null || state.enemies.Count == 0) return (Vector2.zero, false);
            Invader closest = null; float distance = float.MaxValue;
            foreach (var e in state.enemies)
            {
                float d = Vector2.Distance(me.position, e.position);
                if (d < distance) { distance = d; closest = e; }
            }
            // Approach until in hammer range; tiny motion keeps facing aimed at the target.
            return ((closest.position - me.position).normalized * (distance > 1.2f ? 1 : .01f), true);
        }
        void Exit() => Application.Quit();
        static void CaptureArena(string path)
        {
            var camera = GameObject.Find("Forge UI Camera").GetComponent<Camera>();
            int width = Screen.width, height = Screen.height;
            var target = new RenderTexture(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
            var worldCamera = GameObject.Find("Forge Camera").GetComponent<Camera>();
                RenderPipeline.SubmitRenderRequest(worldCamera, new RenderPipeline.StandardRequest { destination = worldCamera.targetTexture });
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; Destroy(image); target.Release(); Destroy(target); }
        }
    }
}
#endif

