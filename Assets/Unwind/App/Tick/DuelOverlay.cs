using UnityEngine;
using UnityEngine.InputSystem;
using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>Round callouts and match controls. Reads the attached simulation only while it is alive.</summary>
    internal sealed class DuelOverlay : MonoBehaviour
    {
        internal CombatSession Session;
        internal bool Paused;
        internal bool Leave;
        float _messageUntil;
        string _message;
        int _round;

        void Update()
        {
            if (Session == null) return;
            var state=Session.Sim.State;
            if (state.Round != _round)
            {
                _round=state.Round;
                _message = _round switch { 1 => "ROUND   I", 2 => "ROUND   II", _ => "FINAL ROUND" };
                _messageUntil=Time.unscaledTime+1.35f;
            }
            var keys=Keyboard.current;
            var pad=Gamepad.current;
            if (keys?.escapeKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true)
            {
                if(Session.IsOver) Leave=true;
                else Paused=!Paused;
            }
            if (!Paused && !Session.IsOver) return;
            if(keys?.qKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true) Leave=true;
            else if(keys?.rKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true)
            {
                Session.Start();
                _round=0;
                Paused=false;
            }
        }

        static void Fill(Rect area,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        GUIStyle _style;
        static readonly Color Ink = new(.055f,.04f,.084f,.97f);
        static readonly Color Gold = new(1f,.84f,.56f);

        void Label(float x, float y, float width, int size, string text, Color color,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            _style.fontSize = size;
            _style.alignment = align;
            _style.normal.textColor = color;
            GUI.Label(new Rect(x,y,width,58),text,_style);
        }

        void Command(int column, int row, string action, string input, string cost)
        {
            float x = 209 + column * 782;
            float y = 321 + row * 47;
            Label(x,y,310,24,action,Color.white,TextAnchor.MiddleLeft);
            Label(x+310,y,350,input.Length > 25 ? 20 : 23,input,Gold,TextAnchor.MiddleLeft);
            Label(x+645,y,76,23,cost,Color.white,TextAnchor.MiddleRight);
        }

        void OnGUI()
        {
            if (Session == null || Event.current.type != EventType.Repaint) return;
            bool menu = Paused || Session.IsOver;
            if (!menu && Time.unscaledTime >= _messageUntil) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            var previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            if (menu) Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.01f,.01f,.03f,.52f));
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width/2f-960*scale,Screen.height/2f-540*scale),
                Quaternion.identity,Vector3.one*scale);
            if (menu)
            {
                Fill(new Rect(154,133,1612,814),Gold);
                Fill(new Rect(157,136,1606,808),Ink);
                Label(157,163,1606,43,Session.IsOver ? $"P{Session.Sim.State.MatchWinner+1}   VICTORIOUS" : "DUEL PAUSED",Gold);
                Label(157,222,1606,24,"WASD / STICK    Move       Double tap    Dash       Hold away    Manual block       J / LT    Change stance",Color.white);
                Fill(new Rect(206,281,1508,2),Gold);
                Fill(new Rect(959,302,2,430),Gold);
                Command(0,0,"GROUND","KEYBOARD  /  PAD","COST");
                Command(0,1,"Punch","U  /  X","10");
                Command(0,2,"Chain sweep","I  /  Y","18");
                Command(0,3,"Iron bell","O  /  B","28");
                Command(0,4,"Shield bash","L  /  A","16");
                Command(0,5,"Knee tap   ·   Low","Down + U  /  X","9");
                Command(0,6,"Ankle reap   ·   Low","Down + I  /  Y","24");
                Command(0,7,"Crown breaker (high)","Forward + O  /  B","26");
                Command(0,8,"Chain special   ×3","Down, down-back, back + U / X","18");
                Command(1,0,"TECHNIQUE","KEYBOARD  /  PAD","COST");
                Command(1,1,"Bulwark   ·   Guarded","Forward + L  /  A","20");
                Command(1,2,"Wide hook (Unguarded)","Forward + L  /  A","22");
                Command(1,3,"Parry into riposte","Back + L  /  A","14");
                Command(1,4,"Throw  /  Escape","K  /  RT","18 / 0");
                Command(1,5,"Falling strike","Air + U  /  X","15");
                Command(1,6,"Air shield","Air + L  /  A","14");
                Command(1,7,"Plummet","Air + O  /  B","23");
                Command(1,8,"Rising shield","Hold L  /  A while down","20");
                Fill(new Rect(206,759,1508,2),Gold);
                Label(157,763,1606,23,"GUARDED    Auto-block, 25% slower movement       UNGUARDED    Double stamina recovery",Gold);
                Label(157,806,1606,23,"Stand to block overheads. Crouch to block lows. Hold away while down to roll back.",Color.white);
                Label(157,870,1606,26,"R / Y    Rematch          Q / B    Menu" + (Paused ? "          ESC / START    Resume" : ""),Gold);
            }
            else
            {
                Fill(new Rect(765,192,390,64),Ink);
                Fill(new Rect(825,254,270,2),Gold);
                Label(765,195,390,36,_message,Gold);
                if (_round == 1)
                {
                    Fill(new Rect(675,991,570,58),Ink);
                    Label(675,991,570,24,"J / LT    Stance        ESC / START    Moves",Gold);
                }
            }
            GUI.matrix = previous;
        }
    }
}
