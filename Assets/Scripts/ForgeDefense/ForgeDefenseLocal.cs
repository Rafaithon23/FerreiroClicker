using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ForgeDefense
{
    public sealed partial class ForgeDefenseSession
    {
        public bool IsLocal {get;private set;}
        public bool LocalPaused {get;set;}
        Gamepad firstPad,secondPad;
        bool secondKeyboard;
        float localClock;
        readonly bool[] dashHeld=new bool[2];
        public bool JoinLocal(Gamepad pad=null,bool keyboard=false)
        {
            if(!IsLocal||State.players.Count>=2||State.phase>=MatchPhase.Victory||(pad!=null&&pad==firstPad))return false;
            if(!simulation.JoinLocal(1,EquippedTier))return false;
            secondPad=pad;secondKeyboard=keyboard;return true;
        }
        void BeginLocal()
        {
            IsLocal=true;simulation=new ForgeSimulation();simulation.AddPlayer(0,EquippedTier);
            State=simulation.State;simulation.StartLocal();Stage=ConnectionStage.Connected;
            Status="Defenda a forja. P2: START no controle ou F2 no teclado.";
        }
        void UpdateLocal()
        {
            bool focused=Application.isFocused||TestInput!=null;
            if(!focused)return;
            if(focused)
            {
                foreach(var pad in Gamepad.all)
                {
                    if(!pad.startButton.wasPressedThisFrame)continue;
                    // Keyboard is P1 by default. Two controllers can also claim P1 and P2.
                    if(State.players.Count<2)JoinLocal(pad);
                    else if(secondPad!=null&&!secondPad.added&&pad!=firstPad)secondPad=pad;
                    else if((firstPad==null||!firstPad.added)&&pad!=secondPad)firstPad=pad;
                }
                if(Keyboard.current!=null&&Keyboard.current.f2Key.wasPressedThisFrame)JoinLocal(null,true);
            }
            if(LocalPaused)return;
            localClock=Mathf.Min(localClock+Time.unscaledDeltaTime,.2f);
            while(localClock>=Step)
            {
                localClock-=Step;
                ReadLocal(0,firstPad,false,focused);
                if(State.players.Count>1)ReadLocal(1,secondPad,secondKeyboard,focused);
                simulation.Tick(Step);
            }
            if(State.phase>=MatchPhase.Victory)LocalHordeFlow.Finish(State.phase==MatchPhase.Victory);
        }
        void ReadLocal(ulong id,Gamepad pad,bool keyboardTwo,bool focused)
        {
            if(id==0&&(pad==null||!pad.added))
                foreach(var available in Gamepad.all)if(available!=secondPad){pad=available;break;}
            Vector2 move=Vector2.zero,aim=Vector2.zero;bool attack=false,dash=false,revive=false;
            var kb=Keyboard.current;
            if(focused&&kb!=null&&(id==0||keyboardTwo))
            {
                move=id==0?new Vector2((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),(kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0)):
                    new Vector2((kb.rightArrowKey.isPressed?1:0)-(kb.leftArrowKey.isPressed?1:0),(kb.upArrowKey.isPressed?1:0)-(kb.downArrowKey.isPressed?1:0));
                attack=id==0?kb.spaceKey.isPressed:kb.enterKey.isPressed;
                dash=id==0?kb.leftShiftKey.isPressed:kb.rightShiftKey.isPressed;
                revive=id==0?kb.eKey.isPressed:kb.rightCtrlKey.isPressed;
            }
            if(focused&&id==0&&Mouse.current!=null)
            {
                var mouse=Mouse.current;var p=simulation.Find(id);
                if(ScreenToWorld!=null)aim=(ScreenToWorld(mouse.position.ReadValue())-p.position).normalized;
                attack|=mouse.leftButton.isPressed&&!(UnityEngine.EventSystems.EventSystem.current!=null&&UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
                dash|=mouse.rightButton.isPressed;
            }
            if(focused&&pad!=null&&pad.added)
            {
                move+=pad.leftStick.ReadValue()+pad.dpad.ReadValue();
                if(pad.rightStick.ReadValue().sqrMagnitude>.1f)aim=pad.rightStick.ReadValue().normalized;
                else if(move.sqrMagnitude>.01f)aim=move.normalized;
                attack|=pad.buttonSouth.isPressed||pad.rightTrigger.isPressed;dash|=pad.buttonEast.isPressed;revive|=pad.buttonWest.isPressed;
            }
            if(id==0&&TestInput!=null){var test=TestInput();move=test.move;attack=test.attack;aim=move.normalized;}
            if(aim.sqrMagnitude<.01f)aim=move.normalized;
            if(id==0){LocalMove=Vector2.ClampMagnitude(move,1);LocalAim=aim;LocalAttack=attack;LocalRevive=revive;}
            bool edge=dash&&!dashHeld[(int)id];dashHeld[(int)id]=dash;
            simulation.Input(id,move,attack,aim,edge,revive);
        }
        void ReturnLocal()
        {
            if(leaving)return;leaving=true;
            LocalHordeFlow.Finish(State.phase==MatchPhase.Victory);
            SceneManager.LoadScene("SampleScene");
        }
    }
}
