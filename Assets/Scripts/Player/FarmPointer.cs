using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // Windows XInput uses independent analog triggers, including through Steam Input.
    internal static class FarmInput
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct State
        {
            public uint packet;
            public ushort buttons;
            public byte lt,rt;
            public short lx,ly,rx,ry;
        }
        [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")]
        static extern uint Read(uint index,out State state);
        const int Up=1,Down=2,Left=4,Right=8,Start=16,View=32,LS=64,RS=128,
            LB=256,RB=512,A=4096,B=8192,X=16384,Y=32768,Cut=65536,Use=131072;
        static int held,pressed,released,frame=-1;
        static uint index;
        static bool connected,missing,pad,menu;
        static float nextScan;
        static Vector2 move,look,mouse;
        static float gas;
        internal static bool Pad {get{Poll();return pad;}}
        internal static bool Pointing=>Pad && menu;
        internal static bool Click=>Pointing && (pressed&A)!=0;
        internal static bool Release=>Pointing && (released&A)!=0;
        internal static bool Drag=>Pointing && (held&A)!=0;
        internal static Vector2 Stick=>move;
        internal static float Scroll=>look.y;
        internal static float Throttle {get{Poll();return connected && gas!=0?gas:Axis("Vertical");}}
        static Vector2 StickValue(short x,short y)
        {
            Vector2 v=new(x/32768f,y/32768f);
            float amount=Mathf.InverseLerp(.19f,.98f,v.magnitude);
            return v.normalized*amount;
        }
        static bool Sample(out State state)
        {
            state=default;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if(missing || (!connected && Time.unscaledTime<nextScan))return false;
            try
            {
                if(connected && Read(index,out state)==0)return true;
                nextScan=Time.unscaledTime+1;
                for(index=0;index<4;index++)if(Read(index,out state)==0)return true;
            }
            catch(System.DllNotFoundException){missing=true;}
            catch(System.EntryPointNotFoundException){missing=true;}
#endif
            return false;
        }
        static void Poll()
        {
            if(frame==Time.frameCount)return;
            frame=Time.frameCount;
            bool open=GameManager.Instance ? GameManager.Instance.Paused : Cursor.lockState!=CursorLockMode.Locked;
            bool changed=open!=menu;
            menu=open;
            bool was=connected;
            State s=default;
            connected=Application.isFocused && Sample(out s);
            if(!connected)s=default;
            Vector2 current=Input.mousePosition;
            bool desktop=(!changed && (current-mouse).sqrMagnitude>1) || Input.mouseScrollDelta.y!=0 ||
                Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) ||
                Input.GetAxisRaw("Mouse X")!=0 || Input.GetAxisRaw("Mouse Y")!=0 ||
                (Input.anyKeyDown && s.buttons==0);
            mouse=current;
            UpdateState(s,was,desktop);
        }
        static void UpdateState(State s,bool was,bool desktop)
        {
            move=StickValue(s.lx,s.ly);
            look=StickValue(s.rx,s.ry);
            gas=(Mathf.Max(0,s.rt-24)-Mathf.Max(0,s.lt-24))/231f;
            int bits=s.buttons|(s.rt>65?Cut:0)|(s.lt>65?Use:0);
            pressed=bits&~held;
            released=held&~bits;
            held=bits;
            if(!connected || desktop)pad=false;
            else if(!was || pressed!=0 || move!=Vector2.zero || look!=Vector2.zero || gas!=0)pad=true;
            if(menu)
            {
                Vector2 d=new(((held&Right)!=0?1:0)-((held&Left)!=0?1:0),
                              ((held&Up)!=0?1:0)-((held&Down)!=0?1:0));
                if(d!=Vector2.zero)move=d.normalized*.32f;
            }
        }
        static int Bind(KeyCode key)
        {
            if(key==KeyCode.Escape)return Start|(menu?B:0);
            if(key==KeyCode.Space)return A;
            if(menu)return 0;
            bool driving=GameManager.Instance?.World?.Pickup?.Driving==true;
            return key switch {
                KeyCode.F=>Y,KeyCode.E=>driving?Y:Cut,KeyCode.R=>X,KeyCode.G=>B,
                KeyCode.X=>driving?X:Right,KeyCode.Z=>Left,KeyCode.LeftShift=>LS,
                KeyCode.B=>RS,KeyCode.M=>View,KeyCode.T=>Up,
                KeyCode.C=>(held&LS)!=0?Down:0,KeyCode.V=>(held&LS)==0?Down:0,_=>0
            };
        }
        internal static bool Held(KeyCode k)
        {
            Poll();
            return Input.GetKey(k) || (held&Bind(k))!=0 || (k==KeyCode.W && move.y>.48f);
        }
        internal static bool DownKey(KeyCode k)
        {
            Poll();
            return Input.GetKeyDown(k) || (pressed&Bind(k))!=0;
        }
        internal static bool UseTool=>Input.GetMouseButton(0)||Input.GetMouseButton(1)||(!menu && (held&Use)!=0);
        internal static float Wheel=>Input.mouseScrollDelta.y+((pressed&LB)!=0?1:0)-((pressed&RB)!=0?1:0);
        internal static float Axis(string axis)
        {
            Poll();
            if(axis=="Horizontal"||axis=="Vertical")
            {
                if(!connected)return Input.GetAxisRaw(axis);
                bool h=axis=="Horizontal";
                int a=Input.GetKey(h?KeyCode.D:KeyCode.W)||Input.GetKey(h?KeyCode.RightArrow:KeyCode.UpArrow)?1:0;
                int b=Input.GetKey(h?KeyCode.A:KeyCode.S)||Input.GetKey(h?KeyCode.LeftArrow:KeyCode.DownArrow)?1:0;
                return a!=b?a-b:h?move.x:move.y;
            }
            float rate=axis=="Mouse X"?look.x*77:look.y*54;
            return Input.GetAxisRaw(axis)+rate*(.28f+.72f*look.magnitude)*Mathf.Min(.06f,Time.unscaledDeltaTime);
        }
    }

    // Feed the existing uGUI pointer path so dragging a slider, hovering and clicking
    // use the same event handlers as a mouse, even with the game paused.
    [DefaultExecutionOrder(-500)]
    public sealed class FarmPointer : BaseInput
    {
        Vector2 point;
        RectTransform marker;
        bool showing;
        public override bool mousePresent=>FarmInput.Pointing || base.mousePresent;
        public override Vector2 mousePosition=>FarmInput.Pointing?point:base.mousePosition;
        public override Vector2 mouseScrollDelta=>FarmInput.Pointing?new Vector2(0,FarmInput.Scroll*Time.unscaledDeltaTime*24):base.mouseScrollDelta;
        public override bool GetMouseButtonDown(int b)=>FarmInput.Pointing?b==0 && FarmInput.Click:base.GetMouseButtonDown(b);
        public override bool GetMouseButtonUp(int b)=>FarmInput.Pointing?b==0 && FarmInput.Release:base.GetMouseButtonUp(b);
        public override bool GetMouseButton(int b)=>FarmInput.Pointing?b==0 && FarmInput.Drag:base.GetMouseButton(b);
        public override float GetAxisRaw(string name)=>FarmInput.Pad?0:base.GetAxisRaw(name);
        public override bool GetButtonDown(string name)=>!FarmInput.Pad && base.GetButtonDown(name);

        void CreateMarker()
        {
            var layer=new GameObject("Controller cursor",typeof(Canvas)).GetComponent<Canvas>();
            layer.transform.SetParent(transform,false);
            layer.renderMode=RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder=31000;
            marker=new GameObject("Aim",typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(layer.transform,false);
            marker.anchorMin=marker.anchorMax=Vector2.zero;
            marker.sizeDelta=Vector2.one*26;
            for(int i=0;i<4;i++)
            {
                var bar=new GameObject("Edge",typeof(Image)).GetComponent<Image>();
                bar.raycastTarget=false;
                bar.rectTransform.SetParent(marker,false);
                bar.rectTransform.sizeDelta=new(5,13);
                var rotation=Quaternion.Euler(0,0,90*i+45);
                bar.rectTransform.localRotation=rotation;
                bar.rectTransform.anchoredPosition=rotation*(Vector3.right*9);
                bar.color=new Color32(255,217,94,255);
                var border=bar.gameObject.AddComponent<Outline>();
                border.effectColor=new Color32(32,25,18,255);
                border.effectDistance=new(1.5f,-1.5f);
            }
        }
        void Update()
        {
            bool active=FarmInput.Pointing;
            if(active)
            {
                if(!marker)CreateMarker();
                if(!showing)point=new(Screen.width*.5f,Screen.height*.5f);
                var stick=FarmInput.Stick;
                point+=stick*(.2f+.8f*stick.magnitude)*Screen.height*Mathf.Min(.06f,Time.unscaledDeltaTime);
                point=new(Mathf.Clamp(point.x,0,Screen.width-1),Mathf.Clamp(point.y,0,Screen.height-1));
                marker.anchoredPosition=point;
                marker.localScale=Vector3.one*Mathf.Max(.75f,Screen.height/1080f)*(FarmInput.Drag?.8f:1);
                Cursor.visible=false;
            }
            else if(showing)Cursor.visible=Cursor.lockState!=CursorLockMode.Locked;
            if(marker)marker.gameObject.SetActive(active);
            showing=active;
        }
    }
}
