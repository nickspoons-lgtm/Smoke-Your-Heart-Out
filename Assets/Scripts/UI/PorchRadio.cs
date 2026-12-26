using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        GameObject _resetWarning, _radioControls;
        RectTransform _needle;

        void ConfirmReset(bool show)
        {
            _resetWarning.SetActive(show);
            _radioControls.SetActive(!show);
        }

        GameObject padReference;

        void BuildPadReference()
        {
            padReference=CreateRoot("Controller guide");
            padReference.transform.SetParent(_pauseRoot.transform,false);
            void Card(float x,string heading,string[] rows)
            {
                var rim=CreatePanel(heading,padReference.transform,Ochre,new(x,.205f),new(x+.205f,.795f),default,default);
                var face=CreatePanel("Key list",rim.transform,Pine,Vector2.zero,Vector2.one,new(3,3),new(-3,-3)).transform;
                FieldText(face,"Heading",34,Palette.Cream,.04f,.863f,.96f,.99f,TextAnchor.MiddleCenter).text=heading;
                CreateImage("Line",face,Ochre,new(.07f,.862f),new(.93f,.866f),default,default);
                for(int i=0;i<rows.Length;i+=2)
                {
                    float y=.847f-.034f*i;
                    FieldText(face,"Button",23,Palette.Gold,.061f,y-.063f,.399f,y).text=rows[i];
                    FieldText(face,"Action",23,Palette.Cream,.41f,y-.063f,.94f,y).text=rows[i+1];
                }
            }
            Card(.023f,"On foot",new[]{
                "Left stick","Walk","Right stick","Look","LS click","Hold to run","A","Jump / jetpack",
                "RT","Cut / press","LT","Use tool","LB / RB","Change tool","X","Roll joint",
                "Y","Interact","B","Enter truck","View","Toggle map","RS click","Hold to travel"});
            Card(.772f,"Truck & gear",new[]{
                "RT / LT","Drive / reverse","Left stick","Steer","Right stick","Look around","LS click","Hold to boost",
                "A","Brake","B","Exit","Y","Toggle cutter","X","Take bud",
                "Up","Tobacco","Down","Toggle roller","LS + Down","Bud reserve","Right / Left","Load / collect"});
            FieldText(padReference.transform,"Menu controls",25,Palette.Cream,.05f,.037f,.95f,.112f,TextAnchor.MiddleCenter).text=
                "Left stick   Cursor       D-pad   Fine aim       A   Select / drag       B   Back       Menu   Resume";
            padReference.SetActive(false);
        }

        void TuneRadio()
        {
            padReference.SetActive(FarmInput.Pad);
            if (!_needle || !JuiceSystem.Instance) return;
            float t=JuiceSystem.Instance.SongPosition;
            _needle.anchorMin=new(t-.004f,0);
            _needle.anchorMax=new(t+.004f,1);
        }

        void BuildPause()
        {
            _pauseRoot=CreateRoot("Pause Menu");
            CreateImage("Pause Dim",_pauseRoot.transform,Palette.WithAlpha(Palette.Ink,.74f),Vector2.zero,Vector2.one,default,default);
            Color walnut=new Color32(67,32,29,255), brass=new Color32(212,143,66,255);
            Color enamel=new Color32(16,52,49,255), shade=new Color32(22,24,31,255);
            BuildPadReference();
            var cabinet=CreatePanel("Porch radio",_pauseRoot.transform,walnut,new(.249f,.135f),new(.751f,.865f),default,default).transform;
            Transform Part(Transform parent,string label,Color tint,float x,float y,float u,float v)
            {
                var image=CreateImage(label,parent,tint,new(x,y),new(u,v),default,default);
                image.raycastTarget=false;
                return image.transform;
            }
            void Legend(Transform root,string text,int size,Color tint,float x,float y,float u,float v,bool headline=false)
            {
                var label=FieldText(root,text,size,tint,x,y,u,v,TextAnchor.MiddleCenter);
                label.text=text;
                if(headline) label.font=Resources.Load<Font>("Fonts/Rye-Regular") ?? _font;
            }
            Button Key(Transform parent,string name,string label,float x,float y,float u,float v,bool dark)
            {
                var control=CreateButton(name,parent,label,new(x,y),new(u,v),Ochre,dark?Palette.Cream:Palette.Ink,29);
                var text=control.GetComponentInChildren<Text>();
                text.resizeTextForBestFit=true;
                text.resizeTextMinSize=13;text.resizeTextMaxSize=29;
                text.rectTransform.anchorMin=new(.16f,.04f); text.rectTransform.anchorMax=new(.84f,.96f);
                TitleOrnament.Plate(control,dark);
                return control;
            }
            var veneer=new GameObject("Cedar veneer",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<RawImage>();
            veneer.transform.SetParent(cabinet,false);
            SetRect(veneer.rectTransform,new(.012f,.022f),new(.988f,.987f),default,default);
            veneer.texture=Resources.Load<Texture2D>("Textures/Generated/CedarGrain");
            veneer.color=new Color32(185,106,72,255);
            veneer.raycastTarget=false;
            Part(cabinet,"Brass rim",brass,.035f,.054f,.965f,.948f);
            Part(cabinet,"Inner bevel",shade,.04f,.061f,.96f,.941f);
            var face=Part(cabinet,"Painted face",enamel,.046f,.069f,.954f,.934f);
            foreach(float start in new[]{.032f,.769f})
            {
                var grille=Part(face,"Speaker",shade,start,.685f,start+.199f,.949f);
                for(int j=0;j<8;j++)
                {
                    float baseY=.045f+j*.119f;
                    var rib=Part(grille,"Speaker rib",new Color32(142,79,41,255),.042f,baseY,.958f,baseY+.062f);
                    Part(rib,"Brass edge",brass,0,.56f,1,.98f);
                }
            }
            Legend(face,"Farm paused",51,Palette.Cream,.235f,.813f,.765f,.983f,true);
            Legend(face,"NOW PLAYING    /    PORCHLIGHT",20,Ochre,.23f,.749f,.77f,.829f);
            var dial=Part(face,"Song position",shade,.258f,.685f,.742f,.748f);
            for(int i=0;i<=40;i++)
                Part(dial,"Scale",brass,i/40f-.0035f,.1f,i/40f+.0035f,i%5==0?.85f:.5f);
            _needle=(RectTransform)Part(dial,"Tuning needle",new Color32(255,102,57,255),0,0,.008f,1);
            Part(face,"Trim",brass,.031f,.64f,.969f,.645f);

            _radioControls=Part(face,"Controls",Color.clear,0,0,1,1).gameObject;
            var controls=_radioControls.transform;
            void Mix(string name,string caption,float y,float initial,UnityEngine.Events.UnityAction<float> set)
            {
                var label=FieldText(controls,caption,29,Palette.Cream,.063f,y,.333f,y+.097f);
                label.text=caption;
                if(name=="Music")
                {
                    label.rectTransform.anchorMin=new(.063f,y+.028f);
                    var note=FieldText(controls,"Streamer-safe music",20,Ochre,.063f,y-.02f,.347f,y+.033f);
                    note.text="Copyright free";
                }
                var slider=CreateSlider(name+" Volume",controls,new(.349f,y),new(.825f,y+.097f),initial);
                var level=FieldText(controls,name+" Level",26,Ochre,.836f,y,.939f,y+.097f,TextAnchor.MiddleRight);
                void Display(float value)=>level.text=value==0?"Off":$"{Mathf.Max(1,Mathf.RoundToInt(value*100))}%";
                Display(initial);
                slider.onValueChanged.AddListener(Display);
                slider.onValueChanged.AddListener(set);
            }
            Mix("Music","Music",.496f,JuiceSystem.SavedMusicVolume,v=>JuiceSystem.Instance.SetMusicVolume(v));
            Mix("SFX","Effects",.367f,JuiceSystem.SavedEffectsVolume,v=>JuiceSystem.Instance.SetSfxVolume(v));
            Mix("Ambient","Farm ambience",.238f,JuiceSystem.SavedAmbientVolume,v=>JuiceSystem.Instance.SetAmbientVolume(v));
            Key(controls,"Resume","Resume",.045f,.052f,FarmCoop.Enabled?.426f:.227f,.191f,false).onClick.AddListener(Resume);
            if(!FarmCoop.Enabled)
            {
                Key(controls,"Save and exit","Save & title",.245f,.052f,.511f,.191f,false).onClick.AddListener(()=>GameManager.Instance.OpenSlot(SaveSystem.Slot));
                Key(controls,"Restart","New farm",.529f,.052f,.735f,.191f,true).onClick.AddListener(()=>ConfirmReset(true));
            }
            Key(controls,"Quit","Quit",.757f,.052f,.955f,.191f,true).onClick.AddListener(()=>Application.Quit());

            _resetWarning=Part(face,"New farm warning",Color.clear,0,0,1,1).gameObject;
            var warning=_resetWarning.transform;
            Legend(warning,$"Reset farm {SaveSystem.Slot}?",42,Ochre,.06f,.415f,.94f,.594f,true);
            Legend(warning,"Erase this slot’s saved farm, even in test mode.",27,Palette.Cream,.056f,.27f,.944f,.435f);
            Key(warning,"Keep farm","Keep farm",.062f,.072f,.482f,.226f,false).onClick.AddListener(()=>ConfirmReset(false));
            Key(warning,"Delete farm","Delete and restart",.518f,.072f,.938f,.226f,true).onClick.AddListener(()=>GameManager.Instance.NewGame(true));
            ConfirmReset(false);
        }
    }
}
