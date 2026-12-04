using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;

namespace ForgeDefense
{
    public sealed partial class ForgeDefenseView : MonoBehaviour
    {
        public ForgeDefenseSession session;
        readonly string[][] hex = {
            new[] {"21152F","663978","BB88BD","FFF0CF"}, new[] {"092B24","176344","57B982","CFFFF0"},
            new[] {"0A173C","214F9D","29BFE1","D1FFFF"}, new[] {"350B13","9D2430","F86A27","FFE3A0"}, new[] {"270B29","8C1D74","EF4AB6","FFD2EE"}
        };
        readonly string[] waveNames = {"A PRIMEIRA BRASA", "MARÉ DE FERRO", "A NOITE AZUL", "CORAÇÃO EM CHAMAS", "O CAVALEIRO DA CINZA"};
        readonly Dictionary<string, Actor> actors = new Dictionary<string, Actor>();
        readonly List<(Graphic graphic, int color)> themed = new List<(Graphic, int)>();
        readonly List<(GameObject go, float until, Vector3 velocity)> sparks = new List<(GameObject,float,Vector3)>();
        readonly List<(Text text, Transform target, float y)> labels = new List<(Text,Transform,float)>();
        readonly Color[] colors = new Color[4];
        readonly List<Sprite> generated = new List<Sprite>();
        sealed class Actor
        {
            public GameObject root,body;public SpriteRenderer renderer;public LineRenderer warning;
            public int hp;public float swing,walkPhase,deathUntil;public Vector2 previous,facing=Vector2.down;
            public ForgeDirectionalFrames frames,attackFrames;public bool dying,dashing;public uint attackId;
            public Text hpText; public Vector2 filteredVelocity; public float movingUntil,nextFacing;
            public float dashStarted=-10,nextGhost;public Vector2 dashFacing;
            public LineRenderer warningEdge;
            public MaterialPropertyBlock properties=new MaterialPropertyBlock();
            public uint impactId; public float nextDust;
        }
        ForgeDirectionalFrames[] heroFrames,heroAttackFrames,enemyFrames;
        Text comboText;
        float comboUntil,nextHitSound;
        Camera worldCamera, uiCamera;
        Canvas canvas;
        RawImage worldImage;
        RenderTexture worldTexture;
        Material palette, lineMaterial,backgroundPalette,inkMaterial;
        readonly List<(SpriteRenderer sprite,float until)> ghosts=new List<(SpriteRenderer,float)>();
        readonly List<Shadow> textOutlines=new List<Shadow>();
        MaterialPropertyBlock forgeProperties;
        Sprite white, shadow;
        Sprite[] heroes, invaders;
        Sprite forgeSprite, backgroundSprite;
        Font titleFont, textFont, pixelFont;
        RectTransform lobby, offline, room, result, banner, hud, debug;
        Text status, roomCode, roomHint, readyLabel, startLabel, waveText, forgeText, networkText, bannerTitle, bannerSubtitle, resultTitle, resultDetail;
        Text[] playerTitles = new Text[2], playerDetails = new Text[2], readyStates = new Text[2];
        Image forgeFill;
        Image[] playerFills = new Image[2];
        Button createButton, joinButton, readyButton, startButton, retryButton, rematchButton;
        InputField codeField;
        Toggle compatibility;
        float localSwing, nextLocalSwing;
        int paletteIndex = -1, lastWave = -1;
        bool previousAttack;
        Vector2 shake;
        float shakeTime;
        int oldForgeHealth = 250;
        RectTransform[] curtains; RectTransform curtainRoot; float transition=-1; int pendingPalette;
        void Start()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) {enabled=false;return;}
            Cursor.visible = true;
            var slots = Resources.Load<ForgeArtSlots>("ForgeDefense/ArtSlots");
            titleFont = Resources.Load<Font>("ForgeDefense/TitleFont"); textFont = Resources.Load<Font>("ForgeDefense/TextFont"); pixelFont = Resources.Load<Font>("ForgeDefense/PixelFont");
            if (titleFont == null) titleFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (textFont == null) textFont = titleFont; if (pixelFont == null) pixelFont = textFont;
            palette = new Material(slots.paletteShader); lineMaterial = new Material(slots.paletteShader);
            for(int i=0;i<4;i++) {ColorUtility.TryParseHtmlString("#"+hex[0][i],out var source);palette.SetVector("_Source"+i,Linear(source));lineMaterial.SetVector("_Source"+i,Linear(source));}
            white = MakeSprite(Texture2D.whiteTexture, new Rect(0,0,1,1), Vector2.one*.5f, 1);
            shadow = MakeShadow();
            var heroAtlas = Resources.Load<Texture2D>("ForgeDefense/Heroes"); var enemyAtlas = Resources.Load<Texture2D>("ForgeDefense/Invaders");
            heroes = Slice(heroAtlas, new[] {0f,1f/3,2f/3,1f});
            invaders = Slice(enemyAtlas, new[] {0f,.224f,.443f,.705f,1f});
            heroFrames=new[]{new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Armed/BlacksmithMove"),true),new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Armed/ApprenticeMove"),true)};
            heroAttackFrames=new[]{new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Armed/BlacksmithAttack"),true),new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Armed/ApprenticeAttack"),true)};
            heroes[0]=heroFrames[0].Frame(Vector2.down,0);heroes[1]=heroFrames[1].Frame(Vector2.down,0);
            enemyFrames=new[]{new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Animations/Goblin")),new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Animations/Skeleton")),new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Animations/Orc")),new ForgeDirectionalFrames(Resources.Load<Texture2D>("ForgeDefense/Animations/Knight"))};
            LoadDrawnHeroes();
            forgeSprite = heroes[2];
            var texture = Resources.Load<Texture2D>("ForgeDefense/Polished/Arena")??Resources.Load<Texture2D>("ForgeDefense/Arena"); backgroundSprite = MakeSprite(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,texture.width/20f);

            backgroundPalette=new Material(palette);backgroundPalette.SetFloat("_Backdrop",1);
            inkMaterial=new Material(palette);forgeProperties=new MaterialPropertyBlock();
            CreateCameras();
            // World labels stay below every HUD, banner and modal regardless of spawn order.
            worldLabels=Rect(canvas.transform,"World labels",0,0,1200,720);
            var background = Renderer("Oficina de Cinzas", backgroundSprite, Vector2.zero, 1, -1000); background.transform.SetParent(transform);
            background.sharedMaterial=backgroundPalette;
            var forge = CreateActor("forge", forgeSprite, Vector2.zero, 2.6f, false); forge.hp = 250;
            CreateInterface();
            CreateCurtains();
            session.ScreenToWorld = ScreenToWorld;
            CreatePolish();
            CreateOnboarding();
            UpdatePalette(0);
        }
        Sprite MakeSprite(Texture2D texture, Rect rect, Vector2 pivot, float ppu)
        { var sprite = Sprite.Create(texture,rect,pivot,ppu,0,SpriteMeshType.FullRect); generated.Add(sprite); return sprite; }
        Sprite[] Slice(Texture2D texture, float[] cuts)
        {
            var result = new Sprite[cuts.Length-1];
            for (int i=0;i<result.Length;i++)
            {
                int x = Mathf.RoundToInt(texture.width*cuts[i]), end = Mathf.RoundToInt(texture.width*cuts[i+1]);
                result[i] = MakeSprite(texture,new Rect(x,0,end-x,texture.height),new Vector2(.5f,.06f),texture.height);
            }
            return result;
        }
        Sprite MakeShadow()
        {
            var texture = new Texture2D(32,16,TextureFormat.RGBA32,false,true) {filterMode=FilterMode.Point};
            for(int y=0;y<16;y++) for(int x=0;x<32;x++) texture.SetPixel(x,y,Mathf.Pow((x-15.5f)/16f,2)+Mathf.Pow((y-7.5f)/8f,2)<1 ? Color.black : Color.clear);
            texture.Apply(); return MakeSprite(texture,new Rect(0,0,32,16),Vector2.one*.5f,32);
        }
        RectTransform worldLabels;
        void CreateCameras()
        {
            var go = new GameObject("Forge Camera"); go.transform.SetParent(transform); go.tag="MainCamera";
            worldCamera=go.AddComponent<Camera>(); worldCamera.orthographic=true; worldCamera.orthographicSize=5.625f;
            worldCamera.transform.position=new Vector3(0,0,-10); worldCamera.cullingMask=~(1<<5); worldCamera.clearFlags=CameraClearFlags.SolidColor;
            worldTexture=new RenderTexture(640,360,24) {filterMode=FilterMode.Point}; worldTexture.Create(); worldCamera.targetTexture=worldTexture;
            // Explicit offscreen rendering keeps the pixel canvas independent of URP camera ordering.
            worldCamera.enabled=false;
            var ui=new GameObject("Forge UI Camera"); ui.transform.SetParent(transform); uiCamera=ui.AddComponent<Camera>();
            uiCamera.transform.position=new Vector3(0,0,-100); uiCamera.orthographic=true; uiCamera.orthographicSize=5;
            uiCamera.cullingMask=1<<5; uiCamera.clearFlags=CameraClearFlags.SolidColor; uiCamera.depth=10; uiCamera.backgroundColor=Color.black;
            ui.AddComponent<AudioListener>();
            var canvasGo=new GameObject("Defesa da Forja • Interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasGo.layer=5; canvasGo.transform.SetParent(transform); canvas=canvasGo.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=uiCamera; canvas.planeDistance=10;
            var scaler=canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1280,720); scaler.matchWidthOrHeight=0;
            var imageGo=new GameObject("Arena pixel perfect",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter)); imageGo.layer=5; imageGo.transform.SetParent(canvas.transform,false);
            worldImage=imageGo.GetComponent<RawImage>(); worldImage.texture=worldTexture; worldImage.raycastTarget=false;
            var fit=imageGo.GetComponent<AspectRatioFitter>(); fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio=16f/9;
            if (EventSystem.current==null) { var events=new GameObject("Forge EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)); events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions(); events.transform.SetParent(transform); }
        }
        void LateUpdate()
        {
            if(curtainRoot!=null)curtainRoot.SetAsLastSibling();
            if(worldCamera!=null&&worldTexture!=null)
                RenderPipeline.SubmitRenderRequest(worldCamera,new RenderPipeline.StandardRequest {destination=worldTexture});
        }
        Vector2 ScreenToWorld(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(worldImage.rectTransform,screen,uiCamera,out var point);
            var rect=worldImage.rectTransform.rect;
            return worldCamera.ViewportToWorldPoint(new Vector3((point.x-rect.x)/rect.width,(point.y-rect.y)/rect.height,10));
        }
        SpriteRenderer Renderer(string name,Sprite sprite,Vector2 position,float scale,int order)
        {
            var go=new GameObject(name); go.transform.SetParent(transform); go.transform.position=position; go.transform.localScale=Vector3.one*scale;
            var r=go.AddComponent<SpriteRenderer>(); r.sprite=sprite; r.sharedMaterial=palette; r.sortingOrder=order; return r;
        }
        Actor CreateActor(string key,Sprite sprite,Vector2 position,float height,bool fighter)
        {
            var root=new GameObject(key); root.transform.SetParent(transform); root.transform.position=position;
            var body=new GameObject("Arte"); body.transform.SetParent(root.transform,false); body.transform.localScale=Vector3.one*height;
            var renderer=body.AddComponent<SpriteRenderer>(); renderer.sprite=sprite; renderer.sharedMaterial=palette;
            var shade=Renderer("Sombra",shadow,position, height*.65f,-500); shade.transform.SetParent(root.transform); shade.transform.localPosition=Vector3.zero;
            var a=new Actor {root=root,body=body,renderer=renderer,hp=100,previous=position};
            if(key.StartsWith("enemy_"))
            {
                var ring=new GameObject("Aviso do golpe");ring.transform.SetParent(root.transform,false);
                a.warning=ring.AddComponent<LineRenderer>();a.warning.sharedMaterial=lineMaterial;a.warning.useWorldSpace=true;
                a.warning.positionCount=33;a.warning.startWidth=a.warning.endWidth=.035f;a.warning.sortingOrder=-400;a.warning.enabled=false;
                var edge=new GameObject("Contorno do aviso");edge.transform.SetParent(root.transform,false);
                a.warningEdge=edge.AddComponent<LineRenderer>();a.warningEdge.sharedMaterial=inkMaterial;a.warningEdge.useWorldSpace=true;
                a.warningEdge.positionCount=33;a.warningEdge.sortingOrder=-401;a.warningEdge.enabled=false;
                a.hpText=Label(worldLabels,"",0,0,100,20,10,3,TextAnchor.MiddleCenter,pixelFont);
                labels.Add((a.hpText,root.transform,height+.1f));
            }
            actors.Add(key,a); return a;
        }
        void UpdatePalette(int index)
        {
            paletteIndex=index;
            for(int i=0;i<4;i++)
            {
                ColorUtility.TryParseHtmlString("#"+hex[index][i],out colors[i]);
                palette.SetVector("_Color"+i,Linear(colors[i])); lineMaterial.SetVector("_Color"+i,Linear(colors[3]));
                backgroundPalette.SetVector("_Color"+i,Linear(colors[i]));inkMaterial.SetVector("_Color"+i,Linear(colors[0]));
            }
            // All UI uses the same four swatches as the arena.
            foreach(var item in themed) if(item.graphic!=null) item.graphic.color=colors[item.color];
            textOutlines.RemoveAll(x=>x==null);
            foreach(var outline in textOutlines)if(outline!=null)outline.effectColor=colors[0];
            foreach(var button in canvas.GetComponentsInChildren<Button>(true))
            {
                var c=button.colors; c.normalColor=Color.white; c.highlightedColor=Color.white; c.pressedColor=colors[2]; c.selectedColor=Color.white; c.disabledColor=new Color(.5f,.5f,.5f,1); button.colors=c;
            }
            worldCamera.backgroundColor=colors[0]; uiCamera.backgroundColor=colors[0];
        }
        static Color Linear(Color value) => QualitySettings.activeColorSpace==ColorSpace.Linear?value.linear:value;
        void CreateCurtains()
        {
            var holder=new GameObject("Transição de paleta",typeof(RectTransform));holder.layer=5;holder.transform.SetParent(canvas.transform,false);
            curtainRoot=holder.GetComponent<RectTransform>();curtainRoot.anchorMin=Vector2.zero;curtainRoot.anchorMax=Vector2.one;curtainRoot.offsetMin=curtainRoot.offsetMax=Vector2.zero;
            curtains=new RectTransform[16];
            for(int i=0;i<curtains.Length;i++)
            {
                var go=new GameObject("Transição em blocos "+i,typeof(RectTransform),typeof(Image));go.layer=5;go.transform.SetParent(curtainRoot,false);
                var rt=go.GetComponent<RectTransform>();rt.anchorMin=new Vector2(i/16f,1);rt.anchorMax=new Vector2((i+1)/16f,1);rt.pivot=new Vector2(.5f,1);rt.sizeDelta=Vector2.zero;
                var image=go.GetComponent<Image>();image.raycastTarget=false;themed.Add((image,0));curtains[i]=rt;
            }
        }
        void PaletteTransition(int target)
        {
            if(transition<0&&target!=paletteIndex){pendingPalette=target;transition=0;}
            if(transition<0)return;
            transition+=Time.unscaledDeltaTime;
            // Close completely, change all four swatches, then reveal. No mixed intermediate palette.
            if(transition>=.40f&&paletteIndex!=pendingPalette)UpdatePalette(pendingPalette);
            float height=((RectTransform)canvas.transform).rect.height;
            for(int i=0;i<curtains.Length;i++)
            {
                float delay=(i%4)*.022f;
                float coverage=transition<.40f?Mathf.Clamp01((transition-delay)/.28f):1-Mathf.Clamp01((transition-.46f-delay)/.28f);
                curtains[i].sizeDelta=new Vector2(0,Mathf.Ceil(coverage*height/8)*8);
            }
            if(transition>=.82f){transition=-1;foreach(var rt in curtains)rt.sizeDelta=Vector2.zero;}
        }
        static Vector3 PixelPosition(Vector3 p)=>new Vector3(Mathf.Round(p.x*32)/32,Mathf.Round(p.y*32)/32,p.z);
        static int Depth(float y,int tie)=>(100-Mathf.RoundToInt(y*12))*96+(tie%40)*2;
        void DashEcho(Actor actor)
        {
            var r=Renderer("Rastro da esquiva",actor.renderer.sprite,actor.body.transform.position,1,actor.renderer.sortingOrder-2);
            r.transform.localScale=actor.body.transform.localScale;r.transform.rotation=actor.body.transform.rotation;
            var block=new MaterialPropertyBlock();block.SetFloat("_Occlusion",1);r.SetPropertyBlock(block);
            ghosts.Add((r,Time.unscaledTime+.075f));
        }
        static void AnimateTravel(Actor a,Vector2 desired,bool canTurn,float rate)
        {
            var delta=desired-a.previous;a.previous=desired;
            float dt=Mathf.Max(.001f,Time.unscaledDeltaTime);
            a.filteredVelocity=Vector2.Lerp(a.filteredVelocity,delta/dt,1-Mathf.Exp(-12*dt));
            if(delta.magnitude>.002f)a.movingUntil=Time.unscaledTime+.10f;
            if(canTurn&&a.filteredVelocity.sqrMagnitude>.06f&&Time.unscaledTime>=a.nextFacing)
            {
                // Hold the current octant near a boundary instead of flipping on every snapshot.
                float difference=Vector2.Angle(a.facing,a.filteredVelocity);
                if(difference>32){a.facing=a.filteredVelocity.normalized;a.nextFacing=Time.unscaledTime+.10f;}
            }
            if(canTurn)a.walkPhase+=Mathf.Min(a.filteredVelocity.magnitude,6f)*dt*rate;
        }
        void Update()
        {
            if(worldCamera==null) return;
            PolishInput();
            var state=session.State; int wave=Mathf.Clamp(state.wave-1,0,4);
            if(state.phase==MatchPhase.Intermission&&state.countdown<.85f)wave=Mathf.Clamp(state.wave,0,4);
            PaletteTransition(wave);
            bool battle=state.phase==MatchPhase.Fighting || state.phase==MatchPhase.Intermission;
            lobby.gameObject.SetActive(state.phase==MatchPhase.Waiting);
            bool showResult=state.phase>=MatchPhase.Victory;bool focusResult=showResult&&!result.gameObject.activeSelf;
            result.gameObject.SetActive(showResult);
            if(focusResult&&result.GetComponent<ModalNavigationScope>()==null)result.gameObject.AddComponent<ModalNavigationScope>();
            if(focusResult&&EventSystem.current!=null){var buttons=result.GetComponentsInChildren<UnityEngine.UI.Button>();if(buttons.Length>0)EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);}
            hud.gameObject.SetActive(battle || state.phase>=MatchPhase.Victory);
            UpdateInterface();
            var alive=new HashSet<string>{"forge"};
            for(int i=0;i<state.players.Count;i++)
            {
                var p=state.players[i]; string key="player_"+p.id; alive.Add(key);
                bool local=session.Net!=null&&p.id==session.Net.LocalClientId;
                Vector2 desired=p.position;
                if(local&&!session.Net.IsServer&&state.phase==MatchPhase.Fighting) desired=session.PredictedPosition;
                else if(session.PreviousState!=null)
                {
                    var before=session.PreviousState.players.Find(x=>x.id==p.id);
                    if(before!=null) desired=Vector2.Lerp(before.position,p.position,Mathf.Clamp01((Time.unscaledTime-session.SnapshotAt)/.05f));
                }
                if(!actors.TryGetValue(key,out var a))
                {
                    a=CreateActor(key,heroes[Mathf.Min(i,1)],desired,ForgeCombatMotion.HeroHeight,true);
                    a.frames=heroFrames[Mathf.Min(i,1)];a.attackFrames=heroAttackFrames[Mathf.Min(i,1)];
                    AddWorldLabel(a.root.transform,"P"+(i+1)+(local?" • VOCÊ":""),1.28f);
                }
                bool dashing=local?session.LocalDashing||p.dashTime>0:p.dashTime>0;
                if(dashing&&!a.dashing){a.dashStarted=Time.unscaledTime;a.dashFacing=p.dashDirection.sqrMagnitude>.1f?p.dashDirection:local&&session.LocalMove.sqrMagnitude>.1f?session.LocalMove.normalized:p.facing;PlayTone(420,.07f);}
                float dashAge=Time.unscaledTime-a.dashStarted;
                if(local&&session.LocalAttack&&!session.LocalRevive&&!dashing&&state.phase==MatchPhase.Fighting&&p.health>0&&Time.unscaledTime>=nextLocalSwing)
                {localSwing=ForgeSimulation.AttackDuration;nextLocalSwing=Time.unscaledTime+ForgeSimulation.AttackInterval;}
                if(local&&(dashing||p.health<=0||session.LocalRevive))localSwing=0;
                float bodySwing=local&&!session.Net.IsServer?localSwing:p.swing;
                a.root.transform.position=dashing?desired:Vector2.Lerp(a.root.transform.position,desired,1-Mathf.Exp(-35*Time.unscaledDeltaTime));
                a.renderer.sortingOrder=Depth(desired.y,i);
                a.renderer.flipX=false;
                AnimateTravel(a,desired,bodySwing<=0&&!dashing,2.4f);
                bool moving=Time.unscaledTime<a.movingUntil&&a.filteredVelocity.sqrMagnitude>.02f;
                if(!moving&&bodySwing<=0)a.facing=p.facing;
                if(bodySwing>0)a.facing=local&&p.swing<=0&&session.LocalAim.sqrMagnitude>.01f?session.LocalAim:p.facing;
                int pose=moving?1+(int)a.walkPhase%4:((int)(Time.unscaledTime*2)%2==0?0:7);
                if(bodySwing>0)pose=ForgeCombatMotion.HammerFrame(ForgeSimulation.AttackDuration-bodySwing);
                if(p.hurt>0||p.health<=0)pose=6;
                if(dashing){a.facing=a.dashFacing;pose=5;}
                bool attacking=bodySwing>0&&p.hurt<=0&&p.health>0&&!dashing;
                a.renderer.sprite=(attacking?a.attackFrames:a.frames).Frame(a.facing,pose);
                float attackElapsed=ForgeSimulation.AttackDuration-bodySwing;
                Vector2 lean=Vector2.zero;
                a.body.transform.position=PixelPosition(a.root.transform.position+(Vector3)lean+Vector3.up*(p.health<=0?.15f:0));
                a.body.transform.localRotation=Quaternion.Euler(0,0,p.health<=0?-90:0);
                DrawHero(a,p,Mathf.Min(i,1),attacking,moving,attackElapsed,dashAge);
                if(dashing&&Time.unscaledTime>=a.nextGhost){DashEcho(a);a.nextGhost=Time.unscaledTime+.055f;}
                a.dashing=dashing;
                PolishFighter(a,p,attackElapsed,attacking,moving,i);
                if(p.health<a.hp) { Impact(desired+Vector2.up*.7f,7); shakeTime=.12f; }
                if(p.attackId!=a.attackId)
                {
                    a.attackId=p.attackId;
                    if(local||session.IsLocal){comboText.text="P"+(i+1)+"  •  "+(p.combo==3?"ESMAGAR!":"COMBO "+p.combo+" / 3");comboUntil=Time.unscaledTime+1;}
                    PlayTone(p.combo==3?120:210,.05f);
                }
                a.hp=p.health; a.swing=p.swing;
            }
            localSwing=Mathf.Max(0,localSwing-Time.unscaledDeltaTime);
            foreach(var e in state.enemies)
            {
                string key="enemy_"+e.id; alive.Add(key);
                int type=Mathf.Clamp(e.kind,0,3);
                Vector2 desired=e.position;
                if(session.PreviousState!=null)
                {
                    var old=session.PreviousState.enemies.Find(x=>x.id==e.id);
                    if(old!=null) desired=Vector2.Lerp(old.position,e.position,Mathf.Clamp01((Time.unscaledTime-session.SnapshotAt)/.05f));
                }
                if(!actors.TryGetValue(key,out var a)) {a=CreateActor(key,invaders[type],desired,e.boss?2.2f:1.2f,false); a.hp=e.health;a.frames=enemyFrames[type];}
                a.root.transform.position=Vector2.Lerp(a.root.transform.position,desired,1-Mathf.Exp(-25*Time.unscaledDeltaTime));
                a.renderer.sortingOrder=Depth(desired.y,e.id+2);
                AnimateTravel(a,desired,e.attackTimer<=0&&e.hurt<=0,3);
                a.body.transform.position=PixelPosition(a.root.transform.position);
                bool moving=Time.unscaledTime<a.movingUntil;
                if(e.attackTimer>0&&(e.attackPoint-e.position).sqrMagnitude>.04f)a.facing=(e.attackPoint-e.position).normalized;
                int pose=moving?1+(int)a.walkPhase%4:0;
                if(e.attackTimer>0)pose=e.attackTimer>.20f?5:6;
                if(e.hurt>0&&e.attackTimer<=0)pose=7;
                a.renderer.flipX=false;a.renderer.sprite=a.frames.Frame(a.facing,pose);
                a.properties.SetFloat("_Flash",e.hurt>.10f?1:0);a.renderer.SetPropertyBlock(a.properties);
                a.warning.enabled=e.attackTimer>.20f;
                a.warningEdge.enabled=a.warning.enabled;
                if(a.warning.enabled)
                {
                    float t=1-(e.attackTimer-.20f)/ForgeSimulation.EnemyWindup(e.kind);
                    float radius=ForgeSimulation.EnemyRadius(e.kind);
                    a.warning.startWidth=a.warning.endWidth=(e.boss?.10f:.065f)+Mathf.Clamp01(t)*.025f;
                    a.warningEdge.startWidth=a.warningEdge.endWidth=a.warning.startWidth+.065f;
                    for(int j=0;j<33;j++){float angle=j*Mathf.PI*2/32;Vector3 point=(Vector3)e.attackPoint+new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,0);a.warning.SetPosition(j,point);a.warningEdge.SetPosition(j,point);}
                }
                if(e.health<a.hp) {Impact(desired+Vector2.up*.5f,6); DamageLabel(a.root.transform.position+Vector3.up, a.hp-e.health);PlayHit();shakeTime=.045f;}
                a.hpText.text=e.boss&&e.health<e.maxHealth?e.health+" / "+e.maxHealth:"";
                a.hp=e.health;
            }
            var remove=new List<string>();
            foreach(var pair in actors) if(!alive.Contains(pair.Key))
            {
                var a=pair.Value;
                if(!a.dying){a.dying=true;a.deathUntil=Time.unscaledTime+.24f;Impact(a.root.transform.position+Vector3.up*.5f,10);if(a.warning!=null)a.warning.enabled=false;if(a.warningEdge!=null)a.warningEdge.enabled=false;if(a.hpText!=null)a.hpText.text="";}
                if(a.frames!=null)a.renderer.sprite=a.frames.Frame(a.facing,a.attackFrames!=null?6:7);
                a.body.transform.localRotation=Quaternion.Euler(0,0,-70);a.body.transform.localScale*=Mathf.Exp(-Time.unscaledDeltaTime*5);
                if(Time.unscaledTime>=a.deathUntil){Destroy(a.root);if(a.hpText!=null)Destroy(a.hpText.gameObject);remove.Add(pair.Key);}
            }
            foreach(string key in remove)actors.Remove(key);
            if(state.forgeHealth<oldForgeHealth) {Impact(new Vector2(0,1),12);shakeTime=.18f;}
            oldForgeHealth=state.forgeHealth;
            var forge=actors["forge"]; forge.renderer.sortingOrder=Depth(0,39);
            bool obscuresPlayer=state.players.Exists(p=>p.health>0&&Mathf.Abs(p.position.x)<1.05f&&p.position.y>0&&p.position.y<2.2f);
            forgeProperties.SetFloat("_Occlusion",obscuresPlayer?1:0);forge.renderer.SetPropertyBlock(forgeProperties);
            AnimateForge(forge);
            if(UnityEngine.Random.value<Time.unscaledDeltaTime*3) Impact(new Vector2(-.3f,2.1f),1);
            for(int i=sparks.Count-1;i>=0;i--)
            {
                var item=sparks[i]; if(Time.unscaledTime>=item.until) {Destroy(item.go);sparks.RemoveAt(i);} else item.go.transform.position+=item.velocity*Time.unscaledDeltaTime;
            }
            for(int i=ghosts.Count-1;i>=0;i--)if(Time.unscaledTime>=ghosts[i].until){if(ghosts[i].sprite!=null)Destroy(ghosts[i].sprite.gameObject);ghosts.RemoveAt(i);}
            foreach(var label in labels) if(label.text!=null&&label.target!=null)
            {
                label.text.gameObject.SetActive(battle&&!OnboardingOpen&&(help==null||!help.gameObject.activeSelf));
                var view=worldCamera.WorldToViewportPoint(label.target.position+Vector3.up*label.y);
                var rect=worldImage.rectTransform.rect;
                label.text.rectTransform.position=worldImage.rectTransform.TransformPoint(new Vector3(rect.x+view.x*rect.width,rect.y+view.y*rect.height,0));
            }
            shakeTime=Mathf.Max(0,shakeTime-Time.unscaledDeltaTime);
            shake=shakeTime>0?UnityEngine.Random.insideUnitCircle*.035f:Vector2.zero; worldCamera.transform.position=PixelPosition(new Vector3(shake.x,shake.y,-10));
            TickPolish();
        }
        void Impact(Vector2 position,int count)
        {
            if(sparks.Count>120)return;
            for(int i=0;i<count;i++)
            {
                var r=Renderer("Faísca",white,position,UnityEngine.Random.Range(.025f,.065f),30000);
                sparks.Add((r.gameObject,Time.unscaledTime+UnityEngine.Random.Range(.12f,.35f),(Vector3)(UnityEngine.Random.insideUnitCircle*2.5f+Vector2.up)));
            }
        }
        void AddWorldLabel(Transform target,string value,float y)
        {
            var text=Label(worldLabels,value,0,0,180,28,14,3,TextAnchor.MiddleCenter,pixelFont);
            var outline=text.gameObject.AddComponent<Outline>();outline.effectDistance=new Vector2(2,-2);outline.effectColor=colors[0];textOutlines.Add(outline);
            labels.Add((text,target,y));
        }
        void DamageLabel(Vector3 position,int damage)
        {
            var text=Label(worldLabels,"−"+damage,0,0,90,28,18,3,TextAnchor.MiddleCenter,pixelFont);
            var outline=text.gameObject.AddComponent<Outline>();outline.effectDistance=new Vector2(2,-2);outline.effectColor=colors[0];textOutlines.Add(outline);
            var view=worldCamera.WorldToViewportPoint(position); var rect=worldImage.rectTransform.rect;
            text.rectTransform.position=worldImage.rectTransform.TransformPoint(new Vector3(rect.x+view.x*rect.width,rect.y+view.y*rect.height));
            StartCoroutine(FloatText(text));
        }
        System.Collections.IEnumerator FloatText(Text text)
        {
            float time=0; while(time<.5f) {time+=Time.unscaledDeltaTime; if(text!=null)text.rectTransform.anchoredPosition+=Vector2.up*(35*Time.unscaledDeltaTime);yield return null;} if(text!=null)Destroy(text.gameObject);
        }
        RectTransform Rect(Transform parent,string name,float x,float y,float width,float height)
        {
            var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,height);return r;
        }
        Image Box(Transform parent,string name,float x,float y,float w,float h,int color,bool raycast=false)
        {var r=Rect(parent,name,x,y,w,h);var image=r.gameObject.AddComponent<Image>();image.raycastTarget=raycast;themed.Add((image,color));return image;}
        RectTransform Frame(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=Rect(parent,name,x,y,w,h);Box(r,"Contorno",0,0,w,h,0);Box(r,"Borda",0,0,w-4,h-4,2);Box(r,"Interior",0,0,w-8,h-8,0);
            Box(r,"Rebite",-w/2+10,h/2-10,4,4,3);Box(r,"Rebite",w/2-10,h/2-10,4,4,3);Box(r,"Rebite",-w/2+10,-h/2+10,4,4,3);Box(r,"Rebite",w/2-10,-h/2+10,4,4,3);return r;
        }
        Text Label(Transform parent,string value,float x,float y,float w,float h,int size,int color,TextAnchor align=TextAnchor.MiddleLeft,Font font=null)
        {
            var r=Rect(parent,value,x,y,w,h);var text=r.gameObject.AddComponent<Text>();text.text=value;text.font=font??textFont;text.fontSize=size;text.alignment=align;text.raycastTarget=false;text.supportRichText=false;
            themed.Add((text,color));return text;
        }
        Button Button(Transform parent,string value,float x,float y,float w,float h,Action action,bool primary=false)
        {
            var outer=Rect(parent,value,x,y,w,h);Box(outer,"Sombra",0,-3,w,h,0);var image=Box(outer,"Botão",0,0,w-2,h-2,primary?3:1,true);
            Box(outer,"Aresta",0,h/2-3,w-6,2,primary?2:2);
            var text=Label(outer,value,0,0,w-18,h-6,15,primary?0:3,TextAnchor.MiddleCenter,pixelFont);
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>{PlayTone(220,.035f);action();});
            button.navigation=new Navigation{mode=Navigation.Mode.Automatic};return button;
        }
        void Portrait(Transform parent,Sprite sprite,float x,float y,float w,float h)
        {
            var image=Box(parent,"Retrato",x,y,w,h,3);image.sprite=sprite;image.material=palette;image.preserveAspect=true;
        }
        void CreateInterface()
        {
            // The world stays visible around a deliberately compact lobby card.
            lobby=Frame(canvas.transform,"Sala da Forja",0,0,980,550);
            Label(lobby,"COOPERATIVO ONLINE  /  2 JOGADORES",0,239,880,22,12,2,TextAnchor.MiddleCenter,pixelFont);
            Label(lobby,"DEFESA DA FORJA",0,190,880,64,46,3,TextAnchor.MiddleCenter,titleFont);
            Label(lobby,"Um segura a linha. O outro mantém a chama acesa.",0,143,880,32,17,2,TextAnchor.MiddleCenter);
            Box(lobby,"Divisor",0,116,888,2,1);
            Portrait(lobby,heroes[0],-347,-15,160,190);Portrait(lobby,heroes[1],-205,-15,140,190);
            Label(lobby,"A CHAMA PRECISA DE VOCÊS",-275,-132,352,26,12,3,TextAnchor.MiddleCenter,pixelFont);
            Label(lobby,"Protejam a forja por cinco ondas.\nCada vitória fortalece seu clicker.",-275,-174,332,56,16,2,TextAnchor.MiddleCenter);
            Box(lobby,"Divisor vertical",-65,-42,2,275,1);
            offline=Rect(lobby,"Conexão",200,-5,454,230);
            createButton=Button(offline,"CRIAR SALA",0,72,422,48,()=>session.Connect(true),true);
            Label(offline,"ou entre com o código do seu parceiro",0,25,420,28,14,2,TextAnchor.MiddleCenter);
            var field=Box(offline,"Código",-75,-23,270,46,1,true);codeField=field.gameObject.AddComponent<InputField>();
            var fieldText=Label(field.transform,"",0,0,240,42,24,3,TextAnchor.MiddleCenter,pixelFont);codeField.textComponent=fieldText;codeField.characterLimit=12;codeField.contentType=InputField.ContentType.Alphanumeric;
            codeField.placeholder=Label(field.transform,"CÓDIGO",0,0,240,42,18,2,TextAnchor.MiddleCenter,pixelFont);
            joinButton=Button(offline,"ENTRAR",142,-23,136,46,()=>session.Connect(false,false,codeField.text));
            var toggleGo=Rect(offline,"Compatibilidade",0,-76,420,30);compatibility=toggleGo.gameObject.AddComponent<Toggle>();
            var square=Box(toggleGo,"Caixa",-198,0,20,20,1,true);var tick=Box(square.transform,"Marca",0,0,10,10,3);compatibility.targetGraphic=square;compatibility.graphic=tick;compatibility.isOn=false;
            Label(toggleGo,"Modo de compatibilidade de rede",15,0,380,30,13,2);
            compatibility.onValueChanged.AddListener(value=>session.CompatibilityMode=value);
            room=Rect(lobby,"Sala conectada",200,-8,454,250);
            Label(room,"CÓDIGO DA SALA",0,93,420,22,12,2,TextAnchor.MiddleCenter,pixelFont);
            roomCode=Label(room,"------",-30,53,290,49,38,3,TextAnchor.MiddleCenter,pixelFont);
            Button(room,"COPIAR",160,54,85,34,()=>{GUIUtility.systemCopyBuffer=session.JoinCode;roomHint.text="Código copiado. Envie para seu parceiro.";});
            roomHint=Label(room,"Esperando seu parceiro…",0,14,420,30,14,2,TextAnchor.MiddleCenter);
            for(int i=0;i<2;i++) {int slot=i;readyStates[i]=Label(room,"P"+(i+1)+"  AGUARDANDO",i==0?-108:108,-29,210,30,12,2,TextAnchor.MiddleCenter,pixelFont);}
            readyButton=Button(room,"ESTOU PRONTO",-110,-83,202,43,()=>session.SetReady(!session.LocalReady),true);
            readyLabel=readyButton.transform.parent.GetComponentInChildren<Text>();
            startButton=Button(room,"INICIAR DEFESA",110,-83,202,43,()=>session.StartMatch());startLabel=startButton.transform.parent.GetComponentInChildren<Text>();
            status=Label(lobby,"",200,-162,422,56,14,2,TextAnchor.MiddleCenter);
            retryButton=Button(lobby,"CANCELAR / NOVA SALA",200,-222,290,32,()=>session.Cancel());
            var advanced=Button(lobby,"TESTE LOCAL",-350,-235,165,26,()=>debug.gameObject.SetActive(!debug.gameObject.activeSelf));
            debug=Frame(canvas.transform,"Teste neste computador",0,-235,470,126);
            Label(debug,"DUAS INSTÂNCIAS NESTE PC",0,35,430,24,12,2,TextAnchor.MiddleCenter,pixelFont);
            Button(debug,"HOST LOCAL",-110,-12,200,40,()=>{debug.gameObject.SetActive(false);session.Connect(true,true);});
            Button(debug,"CLIENT LOCAL",110,-12,200,40,()=>{debug.gameObject.SetActive(false);session.Connect(false,true);});debug.gameObject.SetActive(false);
            Button(lobby,"VOLTAR",-425,239,86,26,()=>session.Return());
            hud=Rect(canvas.transform,"HUD",0,0,1200,720);
            var top=Frame(hud,"Estado da Forja",0,303,1170,82);
            Label(top,"DEFESA\nDA FORJA",-480,0,170,56,20,3,TextAnchor.MiddleLeft,titleFont);
            forgeText=Label(top,"FORJA  250 / 250",-50,15,410,24,14,3,TextAnchor.MiddleCenter,pixelFont);
            var bar=Box(top,"Vida da Forja",-50,-15,420,15,1);forgeFill=Box(bar.transform,"Vida",0,0,416,11,3);forgeFill.type=Image.Type.Filled;forgeFill.fillMethod=Image.FillMethod.Horizontal;
            waveText=Label(top,"",360,5,300,38,17,3,TextAnchor.MiddleCenter,pixelFont);
            networkText=Label(top,"",360,-20,300,22,11,2,TextAnchor.MiddleCenter,pixelFont);
            for(int i=0;i<2;i++)
            {
                var card=Frame(hud,"Ferreiro "+(i+1),i==0?-444:444,-302,285,76);
                Portrait(card,heroes[i],-106,-1,52,62);
                playerTitles[i]=Label(card,"P"+(i+1),22,19,198,22,13,3,TextAnchor.MiddleLeft,pixelFont);
                playerDetails[i]=Label(card,"",22,-3,198,22,12,2);
                var hp=Box(card,"Vida",20,-22,194,9,1);playerFills[i]=Box(hp.transform,"Vida restante",0,0,190,5,3);playerFills[i].type=Image.Type.Filled;playerFills[i].fillMethod=Image.FillMethod.Horizontal;
            }
            Label(hud,"P1: WASD | ESPACO | SHIFT\nP2: START/F2 | ESC/SELECT: AJUDA",0,-316,560,44,12,3,TextAnchor.MiddleCenter,pixelFont);
            comboText=Label(hud,"",0,-258,600,28,13,3,TextAnchor.MiddleCenter,pixelFont);
            Button(hud,"SAIR",535,222,96,32,()=>session.Return());
            banner=Frame(canvas.transform,"Próxima onda",0,156,600,98);
            bannerTitle=Label(banner,"",0,17,560,36,24,3,TextAnchor.MiddleCenter,titleFont);
            bannerSubtitle=Label(banner,"",0,-23,560,28,14,2,TextAnchor.MiddleCenter,pixelFont);
            result=Frame(canvas.transform,"Resultado",0,0,650,390);
            Label(result,"DEFESA DA FORJA",0,150,560,28,14,2,TextAnchor.MiddleCenter,pixelFont);
            resultTitle=Label(result,"",0,89,590,66,40,3,TextAnchor.MiddleCenter,titleFont);
            resultDetail=Label(result,"",0,3,570,90,20,2,TextAnchor.MiddleCenter);
            Button(result,"VOLTAR AO CLICKER",0,-93,480,48,()=>session.Return(),true);
            rematchButton=Button(result,"JOGAR NOVAMENTE",0,-151,320,36,()=>session.Rematch());
            Label(canvas.transform,"DEFESA DA FORJA  /  COOP LOCAL",0,-353,600,18,9,2,TextAnchor.MiddleCenter,pixelFont);
            lobby.SetAsLastSibling();debug.SetAsLastSibling();result.SetAsLastSibling();
            CreateAudio();
        }
        void UpdateInterface()
        {
            var state=session.State;bool connected=session.Connected;
            offline.gameObject.SetActive(!connected);room.gameObject.SetActive(connected);
            createButton.interactable=!session.Busy&&session.Net!=null;joinButton.interactable=!session.Busy&&session.Net!=null;
            codeField.interactable=!session.Busy;compatibility.interactable=!session.Busy;
            status.text=session.Status+(session.Busy?new string('.',(int)(Time.unscaledTime*2)%4):"");
            retryButton.transform.parent.gameObject.SetActive(session.Busy||connected||session.Stage==ConnectionStage.Error);
            roomCode.text=string.IsNullOrEmpty(session.JoinCode)?"CONECTADO":session.JoinCode;
            roomCode.fontSize=string.IsNullOrEmpty(session.JoinCode)?22:38;
            roomHint.text=state.players.Count<2?"Envie o código. Seu parceiro entra por ENTRAR.":"Marquem PRONTO. O host inicia a defesa.";
            for(int i=0;i<2;i++)
            {
                var player=i<state.players.Count?state.players[i]:null;
                readyStates[i].text=player==null?"P"+(i+1)+"  AGUARDANDO":"P"+(i+1)+(player.ready?"  PRONTO":"  NA SALA");
                if(playerTitles[i]!=null)
                {
                    playerTitles[i].text="P"+(i+1)+((player!=null&&session.Net!=null&&player.id==session.Net.LocalClientId)?"  •  VOCÊ":"  •  PARCEIRO");
                    playerDetails[i].text=player==null?"Aguardando…":player.health<=0?(player.reviveProgress>0?"REANIMANDO "+Mathf.RoundToInt(player.reviveProgress/ForgeSimulation.ReviveDuration*100)+"%":"CAÍDO • parceiro pode reanimar"):
                        "HP "+player.health+"  •  DASH "+(player.dashCooldown<=0?"PRONTA":player.dashCooldown.ToString("0.0")+"s");
                    playerFills[i].fillAmount=player==null?0:player.health/100f;
                }
            }
            readyButton.interactable=connected;readyLabel.text=session.LocalReady?"PRONTO ✓":"ESTOU PRONTO";
            startButton.interactable=session.CanStart;startLabel.text=session.Net!=null&&session.Net.IsServer?"INICIAR DEFESA":"AGUARDE O HOST";
            forgeText.text="FORJA  "+state.forgeHealth+" / 250";forgeFill.fillAmount=state.forgeHealth/250f;
            waveText.text=state.wave==5?"BOSS FINAL":"ONDA "+Mathf.Max(1,state.wave)+" / 5";
            networkText.text=session.NetworkStale?"RECONEXÃO EM ANDAMENTO…":session.Net!=null&&session.Net.IsServer?"HOST  •  ONLINE":"ONLINE  •  "+Mathf.RoundToInt(session.PingMs)+" ms";
            if(session.IsLocal)
            {
                networkText.text=state.players.Count<2?"SOLO  •  P2: START / F2":"COOP LOCAL  •  2 JOGADORES";
                for(int i=0;i<2;i++)
                {
                    playerTitles[i].text="P"+(i+1)+(i==0?"  •  FERREIRO":"  •  APRENDIZ");
                    if(i>=state.players.Count)playerDetails[i].text="START no controle / F2";
                }
            }
            bool intermission=state.phase==MatchPhase.Intermission;
            banner.gameObject.SetActive(intermission || session.NetworkStale);
            if(intermission)
            {int next=Mathf.Clamp(state.wave,0,4);bannerTitle.text=waveNames[next];bannerSubtitle.text="ONDA "+(next+1)+"  EM  "+Mathf.CeilToInt(state.countdown)+"   •   +30 HP POR JOGADOR";}
            else if(session.NetworkStale) {bannerTitle.text="SINAL INSTÁVEL";bannerSubtitle.text="Aguardando o host. Seus comandos serão retomados.";}
            resultTitle.text=state.phase==MatchPhase.Victory?"A FORJA RESISTIU":state.phase==MatchPhase.Defeat?"A CHAMA SE APAGOU":"CONEXÃO ENCERRADA";
            resultDetail.text=state.phase==MatchPhase.Aborted?session.Status:state.completedWaves+" / 5 ondas defendidas\n\n+ "+state.reward+" OURO PARA SEU CLICKER";
            if(session.IsLocal)resultDetail.text=state.completedWaves+" / 5 ondas defendidas\n\n"+(state.phase==MatchPhase.Victory?"Volte ao clicker e escolha sua melhoria permanente.":"A derrota ser\u00e1 aplicada ao retornar ao clicker.");
            rematchButton.transform.parent.gameObject.SetActive(!session.IsLocal&&connected&&session.Net!=null&&session.Net.IsServer&&state.players.Count==2);
            if(state.wave!=lastWave) {lastWave=state.wave;if(lastWave>0)PlayTone(330+state.wave*60,.14f);}
            if(comboText!=null&&Time.unscaledTime>comboUntil)comboText.text="";
        }
        AudioSource audioSource;
        void CreateAudio() {audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.volume=.13f;}
        void PlayTone(float frequency,float duration)
        {
            if(audioSource==null)return;
            int count=(int)(22050*duration);var data=new float[count];
            for(int i=0;i<count;i++)data[i]=Mathf.Sin(i*frequency*2*Mathf.PI/22050)*(1-i/(float)count)*.4f;
            var clip=AudioClip.Create("Forge tone",count,1,22050,false);clip.SetData(data,0);audioSource.PlayOneShot(clip);Destroy(clip,duration+1);
        }
        void PlayHit()
        {
            if(audioSource==null||Time.unscaledTime<nextHitSound)return;nextHitSound=Time.unscaledTime+.06f;
            const int count=2205;var data=new float[count];
            for(int i=0;i<count;i++){float t=i/22050f;data[i]=(Mathf.Sin(t*2*Mathf.PI*(110-500*t))*.65f+UnityEngine.Random.Range(-1f,1f)*.25f)*Mathf.Exp(-t*40);}
            var clip=AudioClip.Create("Impacto de metal",count,1,22050,false);clip.SetData(data,0);audioSource.PlayOneShot(clip);Destroy(clip,1);
        }
        void OnDestroy()
        {
            DisposeDrawnHeroes();
            DestroyPolish();
            foreach(var sprite in generated)if(sprite!=null)Destroy(sprite);
            if(heroFrames!=null)foreach(var frames in heroFrames)frames.Dispose();
            if(heroAttackFrames!=null)foreach(var frames in heroAttackFrames)frames.Dispose();
            if(enemyFrames!=null)foreach(var frames in enemyFrames)frames.Dispose();
            if(worldTexture!=null){worldTexture.Release();Destroy(worldTexture);}if(backgroundPalette!=null)Destroy(backgroundPalette);if(inkMaterial!=null)Destroy(inkMaterial);if(palette!=null)Destroy(palette);if(lineMaterial!=null)Destroy(lineMaterial);
        }
    }
}






