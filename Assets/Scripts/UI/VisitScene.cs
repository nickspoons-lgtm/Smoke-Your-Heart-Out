using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        GameObject bubble;
        Text words;
        float bubbleUntil;
        bool visiting;
        public bool Visiting=>visiting;
        internal void Speak(Transform target,string message,float seconds)
        {
            if(!bubble)
            {
                bubble=CreatePanel("Speech",_canvas.transform,Palette.Cream,Vector2.zero,Vector2.zero,default,default);
                var tail=CreateImage("Pointer",bubble.transform,Palette.Cream,new(.5f,0),new(.5f,0),new(-10,-8),new(10,12));
                tail.transform.localRotation=Quaternion.Euler(0,0,45);
                words=CreateText("Dialogue",bubble.transform,"",27,Pine,TextAnchor.MiddleCenter,FontStyle.Bold,new(.035f,.05f),new(.965f,.95f));
                words.resizeTextForBestFit=true;words.resizeTextMinSize=17;words.resizeTextMaxSize=27;
            }
            bubble.transform.SetAsLastSibling();
            speaker=target;
            words.text=message;
            bubbleUntil=Time.unscaledTime+seconds;
            PositionSpeech();
        }
        Transform speaker;
        void PositionSpeech()
        {
            if(!bubble)return;
            if(!speaker || Time.unscaledTime>=bubbleUntil || (GameManager.Instance.Paused && !visiting))
            {bubble.SetActive(false);return;}
            var p=Camera.main.WorldToViewportPoint(speaker.position+Vector3.up*(visiting?.51f:.58f));
            bool visible=p.z>0 && p.x>0 && p.x<1 && p.y>0 && p.y<1;
            bubble.SetActive(visible);
            if(!visible)return;
            var rect=((RectTransform)_canvas.transform).rect;
            bool longLine=words.text.Length>32;
            float w=visiting?458:longLine?430:316,h=visiting?91:longLine?88:64;
            float x=Mathf.Clamp(p.x*rect.width,w*.5f+12,rect.width-w*.5f-12);
            float y=Mathf.Min(p.y*rect.height,rect.height-h-(visiting?rect.height*.078f:62));
            SetRect((RectTransform)bubble.transform,Vector2.zero,Vector2.zero,new(x-w*.5f,y),new(x+w*.5f,y+h));
        }

        internal void VisitScene(bool pass)
        {
            if(!visiting)StartCoroutine(CoffeeFilm(pass));
        }
        IEnumerator CoffeeFilm(bool pass)
        {
            visiting=true;
            foreach(var pop in _pops)Destroy(pop.rect.gameObject);
            _pops.Clear();
            var g=GameManager.Instance;
            g.SetPaused(true);
            _hudRoot.SetActive(false);
            var view=g.Player.View;
            var oldPos=view.localPosition;var oldRot=view.localRotation;
            var cam=view.GetComponent<Camera>();float fov=cam.fieldOfView;
            var equipment=view.Find("Equipment Camera");
            bool held=equipment && equipment.gameObject.activeSelf;
            if(equipment)equipment.gameObject.SetActive(false);
            var set=new GameObject("Coffee visit").AddComponent<CoffeeActors>();
            set.transform.position=new(-47,.03f,-8.42f);
            set.Cast();
            var bars=CreateImage("Letterbox",_canvas.transform,Color.black,Vector2.zero,new(1,.067f),default,default);
            var top=CreateImage("Letterbox",_canvas.transform,Color.black,new(0,.933f),Vector2.one,default,default);
            CreateText("Skip",bars.transform,FarmInput.Pad?"A    Skip":"Space    Skip",23,Palette.Cream,TextAnchor.MiddleRight,FontStyle.Normal,new(.6f,0),new(.96f,1));
            var key=new GameObject("Porch bounce").AddComponent<Light>();
            key.transform.SetParent(set.transform,false);key.transform.localPosition=new(.12f,2.8f,2);
            key.color=new(1,.79f,.55f);key.range=5;key.intensity=1.28f;
            int beat=0;
            try
            {
                for(float t=0;t<6.65f && !g.RaidActive;t+=Time.unscaledDeltaTime)
                {
                    if(t>.22f && FarmInput.DownKey(KeyCode.Space))break;
                    float u=Mathf.SmoothStep(0,1,t/3);
                    float push=pass?0:Mathf.SmoothStep(0,1,(t-3.33f)/.53f);
                    var center=set.transform.position;
                    view.position=center+new Vector3(-.33f+.55f*u,1.47f-.19f*push,4.24f-1.24f*u-.35f*push);
                    view.LookAt(center+new Vector3(.3f*push,1.27f+.15f*push,0));
                    cam.fieldOfView=48;
                    set.Perform(t,pass);
                    if(t>1.04f && beat==0)
                    {
                        Speak(set.family[0].head,pass?"Mom     Look at those carrots!":"Mom     Hold on. Something’s off.",2.39f);
                        beat=1;
                    }
                    if(t>3.48f && beat==1)
                    {
                        Speak(set.family[1].head,pass?"Dad     Great coffee, kid. See you Sunday!":
                            !g.Data.eyeDrops?"Dad     Those red eyes! You’re grounded.":"Dad     Those aren’t carrots. You’re grounded!",2.78f);
                        beat=2;
                    }
                    PositionSpeech();
                    yield return null;
                }
            }
            finally
            {
                if(bubble)bubble.SetActive(false);
                speaker=null;visiting=false;
                Destroy(set.gameObject);Destroy(bars.gameObject);Destroy(top.gameObject);
                if(view){view.localPosition=oldPos;view.localRotation=oldRot;cam.fieldOfView=fov;}
                if(equipment)equipment.gameObject.SetActive(held);
                if(g && !g.RaidActive)
                {
                    _hudRoot.SetActive(true);g.SetPaused(false);
                    VisitResult(pass?"Your parents loved the carrot farm!":"Grounded! Your parents caught you.");
                }
            }
        }
    }
}
