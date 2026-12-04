using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ForgeDefense
{
    public sealed partial class ForgeDefenseView
    {
        Sprite[] forgeLoop;
        SpriteRenderer forgeFire;
        RectTransform help;
        readonly List<(LineRenderer line,float until)> strikeLines=new List<(LineRenderer,float)>();
        readonly Dictionary<Actor,LineRenderer> feet=new Dictionary<Actor,LineRenderer>();
        int visiblePlayers;
        void CreatePolish()
        {
            var texture=Resources.Load<Texture2D>("ForgeDefense/Polished/ForgeIdle");
            if(texture!=null)
            {
                forgeLoop=new Sprite[8];float w=texture.width/4f,h=texture.height/2f;
                int split=Mathf.RoundToInt(h*.66f),baseBottom=Mathf.RoundToInt(texture.height-h);
                var forge=actors["forge"];
                forge.renderer.sprite=MakeSprite(texture,new Rect(0,baseBottom,Mathf.Round(w),split),new Vector2(.5f,h*.07f/split),h);
                var fire=new GameObject("Chama animada");fire.transform.SetParent(forge.body.transform,false);fire.transform.localPosition=Vector3.up*(split/h-.07f);
                forgeFire=fire.AddComponent<SpriteRenderer>();forgeFire.sharedMaterial=palette;
                for(int i=0;i<8;i++)
                {
                    int left=Mathf.RoundToInt(i%4*w),right=Mathf.RoundToInt((i%4+1)*w);
                    int bottom=Mathf.RoundToInt(texture.height-(i/4+1)*h),top=Mathf.RoundToInt(texture.height-i/4*h);
                    forgeLoop[i]=MakeSprite(texture,new Rect(left,bottom+split,right-left,top-bottom-split),new Vector2(.5f,0),h);
                }
            }
            Button(hud,"?",435,222,56,32,ToggleHelp);
            help=Frame(canvas.transform,"Controles e pausa",0,0,900,430);
            Label(help,"DEFESA DA FORJA",0,168,820,40,27,3,TextAnchor.MiddleCenter,pixelFont);
            Label(help,"PAUSADO  •  PROTEJAM A CHAMA JUNTOS",0,125,820,30,12,2,TextAnchor.MiddleCenter,pixelFont);
            Label(help,"P1  •  FERREIRO",-220,77,380,32,17,3,TextAnchor.MiddleCenter,pixelFont);
            Label(help,"WASD — mover\nMouse — mirar\nClique / Espaço — martelar\nShift esquerdo / botão direito — dash\nE — reanimar parceiro",-220,-17,380,150,17,2,TextAnchor.MiddleCenter,textFont);
            Label(help,"P2  •  APRENDIZ",220,77,380,32,17,3,TextAnchor.MiddleCenter,pixelFont);
            Label(help,"START no controle / F2 — entrar\nAnalógicos — mover / mirar\nA ou RT — martelar • B — dash\nX — reanimar parceiro\nTeclado: setas, Enter, Shift dir., Ctrl dir.",220,-17,390,150,17,2,TextAnchor.MiddleCenter,textFont);
            Button(help,"CONTINUAR",-175,-163,300,42,ToggleHelp,true);
            Button(help,"REVER TUTORIAL",175,-163,300,42,()=>{help.gameObject.SetActive(false);BeginOnboarding();});
            help.gameObject.SetActive(false);
            help.gameObject.AddComponent<ModalNavigationScope>();
        }
        void PolishInput()
        {
            if(session.IsLocal&&((Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.selectButton.wasPressedThisFrame)))ToggleHelp();
        }
        void ToggleHelp()
        {
            if(help==null||!session.IsLocal)return;
            if(OnboardingOpen){CloseOnboarding();return;}
            bool open=!help.gameObject.activeSelf;help.gameObject.SetActive(open);session.LocalPaused=open;
            if(open){help.SetAsLastSibling();var options=help.GetComponentsInChildren<UnityEngine.UI.Button>();if(options.Length>0&&UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(options[0].gameObject);}
        }
        void AnimateForge(Actor forge)
        {
            if(forgeLoop!=null){forgeFire.sprite=forgeLoop[(int)(Time.unscaledTime*8)%8];forgeFire.sortingOrder=forge.renderer.sortingOrder+1;forgeFire.SetPropertyBlock(forgeProperties);}
            forge.body.transform.localScale=Vector3.one*2.6f;
        }
        void PolishFighter(Actor actor,Fighter fighter,float elapsed,bool attacking,bool moving,int index)
        {
            actor.properties.SetFloat("_Flash",fighter.hurt>.12f?1:0);actor.renderer.SetPropertyBlock(actor.properties);
            if(!feet.TryGetValue(actor,out var marker))
            {
                var go=new GameObject("Marca de P"+(index+1));go.transform.SetParent(actor.root.transform,false);
                marker=go.AddComponent<LineRenderer>();marker.sharedMaterial=lineMaterial;marker.useWorldSpace=false;marker.loop=true;
                marker.positionCount=index==0?4:6;marker.startWidth=marker.endWidth=1f/32;
                for(int j=0;j<marker.positionCount;j++)
                {float angle=j*Mathf.PI*2/marker.positionCount;marker.SetPosition(j,new Vector3(Mathf.Cos(angle)*.34f,Mathf.Sin(angle)*.13f,0));}
                feet.Add(actor,marker);
            }
            marker.sortingOrder=actor.renderer.sortingOrder-1;marker.enabled=fighter.health>0;
            if(attacking&&elapsed+.0001f>=ForgeSimulation.AttackWindup&&actor.impactId!=fighter.attackId)
            {
                actor.impactId=fighter.attackId;
                HammerArc(fighter.position,fighter.facing,fighter.combo==3);
            }
            if(moving&&!actor.dashing&&fighter.health>0&&Time.unscaledTime>=actor.nextDust)
            {Impact(fighter.position+Vector2.down*.04f,1);actor.nextDust=Time.unscaledTime+.24f;}
            if(actor.dashing&&Time.unscaledTime-actor.dashStarted<.03f)Impact(fighter.position-actor.dashFacing*.2f,2);
        }
        void HammerArc(Vector2 position,Vector2 facing,bool heavy)
        {
            // A planted hammer produces a short ground burst, not a sword-shaped slash.
            Vector2 point=position+facing.normalized*.65f;
            Impact(point,heavy?6:3);
            if(heavy)shakeTime=Mathf.Max(shakeTime,.065f);
        }
        void TickPolish()
        {
            for(int i=strikeLines.Count-1;i>=0;i--)
                if(Time.unscaledTime>=strikeLines[i].until){Destroy(strikeLines[i].line.gameObject);strikeLines.RemoveAt(i);}
            if(session.State.players.Count!=visiblePlayers)
            {
                if(visiblePlayers>0&&session.State.players.Count>1){comboText.text="P2 ENTROU  •  A FORJA TEM REFORÇOS!";comboUntil=Time.unscaledTime+2;}
                visiblePlayers=session.State.players.Count;
            }
        }
        void DestroyPolish()
        {
            if(session!=null)session.LocalPaused=false;
        }
    }
}
