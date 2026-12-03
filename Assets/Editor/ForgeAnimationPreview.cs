using ForgeDefense;
using UnityEditor;
using UnityEngine;
public sealed class ForgeAnimationPreview : EditorWindow
{
    static readonly string[] Names={"Blacksmith","Apprentice","Goblin","Skeleton","Orc","Knight"};
    static readonly string[] Labels={"Ferreiro + martelo","Aprendiz + martelo","Goblin","Esqueleto","Orc","Cavaleiro"};
    static readonly string[] Directions={"Frente / Sul","Frente-esquerda","Perfil esquerdo","Costas-esquerda","Costas / Norte","Costas-direita","Perfil direito","Frente-direita"};
    static readonly string[] Modes={"Caminhada","Parado","Martelada completa","Frame de ataque","Dash","Dano"};
    static readonly string[] Poses={"0 Repouso","1 Preparar","2 Erguer","3 Descer","4 Impacto","5 Rebote","6 Recuperar","7 Repouso"};
    static readonly Vector2[] Vectors={Vector2.down,new Vector2(-1,-1),Vector2.left,new Vector2(-1,1),Vector2.up,new Vector2(1,1),Vector2.right,new Vector2(1,-1)};
    ForgeDirectionalFrames[] frames,attacks;
    int direction=0,mode=2,attackPose;bool rotate=true;
    [MenuItem("Tools/Defesa da Forja/Prévia das animações")]
    public static void Open(){var w=GetWindow<ForgeAnimationPreview>("Marteladas por frame");w.minSize=new Vector2(780,580);w.Show();}
    void OnEnable()
    {
        frames=new ForgeDirectionalFrames[6];attacks=new ForgeDirectionalFrames[2];
        for(int i=0;i<6;i++)
        {
            var tex=Resources.Load<Texture2D>(i<2?"ForgeDefense/Armed/"+Names[i]+"Move":"ForgeDefense/Animations/"+Names[i]);
            if(tex!=null)frames[i]=new ForgeDirectionalFrames(tex,i<2);
            if(i<2){var attack=Resources.Load<Texture2D>("ForgeDefense/Armed/"+Names[i]+"Attack");if(attack!=null)attacks[i]=new ForgeDirectionalFrames(attack,true);}
        }
        EditorApplication.update+=Tick;
    }
    void Tick()=>Repaint();
    void OnDisable(){EditorApplication.update-=Tick;if(frames!=null)foreach(var f in frames)f?.Dispose();if(attacks!=null)foreach(var f in attacks)f?.Dispose();}
    void OnGUI()
    {
        EditorGUILayout.LabelField("MARTELO DESENHADO EM CADA FRAME • 8 DIREÇÕES",EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();rotate=EditorGUILayout.ToggleLeft("Girar direções",rotate,GUILayout.Width(115));
        direction=EditorGUILayout.Popup(direction,Directions);mode=EditorGUILayout.Popup(mode,Modes,GUILayout.Width(170));EditorGUILayout.EndHorizontal();
        if(mode==3)attackPose=EditorGUILayout.Popup("Frame",attackPose,Poses);
        int d=rotate?(int)(EditorApplication.timeSinceStartup/2.4)%8:direction;
        float cycle=(float)(EditorApplication.timeSinceStartup%.65);
        int strike=cycle<ForgeSimulation.AttackDuration?ForgeCombatMotion.HammerFrame(cycle):0;
        int step=1+(int)(EditorApplication.timeSinceStartup*8)%4;
        EditorGUILayout.LabelField(Directions[d]+" | "+(mode==2?Poses[strike]:"Inspecione a mão, o cabo e o apoio dos pés."));
        float width=position.width/3,height=(position.height-95)/2;
        for(int i=0;i<6;i++)
        {
            var card=new Rect(i%3*width+8,94+i/3*height,width-16,height-10);EditorGUI.DrawRect(card,new Color(.13f,.08f,.18f));
            GUI.Label(new Rect(card.x+10,card.y+5,card.width-20,25),Labels[i],EditorStyles.whiteBoldLabel);
            if(frames[i]==null)continue;
            bool attack=i<2&&(mode==2||mode==3);
            int pose=mode==0?step:mode==1?0:mode==2?(i<2?strike:cycle<.1f?5:6):mode==3?(i<2?attackPose:6):mode==4?(i<2?5:step):i<2?6:7;
            var sprite=(attack?attacks[i]:frames[i])?.Frame(Vectors[d],pose);if(sprite==null)continue;var source=sprite.rect;
            float scale=Mathf.Min(card.height-65,140)/sprite.pixelsPerUnit;float baseline=card.yMax-20;
            var target=new Rect(card.center.x-sprite.pivot.x*scale,baseline-(source.height-sprite.pivot.y)*scale,source.width*scale,source.height*scale);
            EditorGUI.DrawRect(new Rect(card.x+10,baseline,card.width-20,1),new Color(.4f,.22f,.47f));
            GUI.DrawTextureWithTexCoords(target,sprite.texture,new Rect(source.x/sprite.texture.width,source.y/sprite.texture.height,source.width/sprite.texture.width,source.height/sprite.texture.height));
        }
    }
}

