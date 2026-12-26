using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    internal static class FarmerStyle
    {
        internal const int Female=1<<30;
        static readonly Color[] shirts={new(.11f,.31f,.5f),new(.78f,.21f,.09f),new(.08f,.51f,.36f),new(.48f,.19f,.57f),new(.92f,.56f,.11f),new(.19f,.16f,.2f),new(.96f,.74f,.25f),new(.96f,.86f,.68f)};
        static readonly Color[] skins={new(.78f,.462f,.261f),new(.96f,.72f,.56f),new(.93f,.57f,.39f),new(.62f,.34f,.19f),new(.38f,.19f,.12f),new(.22f,.11f,.08f),new(.49f,.27f,.165f),new(.98f,.84f,.75f)};
        static readonly Color[] hair={new(.25f,.09f,.04f),new(.074f,.042f,.027f),new(.86f,.61f,.27f),new(.68f,.22f,.07f),new(.65f,.63f,.56f),new(.36f,.12f,.46f),new(.82f,.33f,.5f),new(.12f,.5f,.52f)};
        static readonly Color[] pants={new(.12f,.22f,.29f),new(.32f,.43f,.54f),new(.19f,.21f,.2f),new(.37f,.4f,.2f),new(.61f,.36f,.18f),new(.52f,.16f,.08f),new(.73f,.6f,.4f),new(.31f,.21f,.36f)};
        static readonly Color[] shoes={new(.305f,.14f,.059f),new(.09f,.08f,.08f),new(.84f,.52f,.22f),new(.31f,.38f,.16f),new(.6f,.075f,.06f),new(.22f,.29f,.35f),new(.84f,.76f,.59f),new(.39f,.22f,.14f)};
        public static Color Shirt(int id)=>shirts[id&7];
        public static Color Skin(int id)=>skins[(id>>3)&7];
        public static Color Hair(int id)=>hair[(id>>6)&7];
        public static Color Pants(int id)=>pants[(id>>18)&7];
        public static Color Boots(int id)=>shoes[(id>>21)&7];
        public static Color HatColor(int id)=>shirts[(id>>27)&7];
        public static void Apply(Farmhand farmer,int id)=>farmer.Style(id);
    }

    public sealed partial class GameHUD
    {
        static readonly string[] labels={"Skin tone","Hair","Hair color","Face","Hat","Hat color","Shirt","Shirt color","Pants","Boots"};
        static readonly int[] shifts={3,12,6,24,9,27,15,0,18,21};
        static readonly int[] toneOrder={7,1,2,0,3,6,4,5};
        static readonly string[] dyes={"Denim","Rust","Pine","Plum","Honey","Coal","Sunflower","Cream"};
        static readonly string[][] names={
            null,
            new[]{"Crop","Buzz cut","Side part","Curls","Braids","Shoulder length","Ponytail","Shaved"},
            new[]{"Brown","Black","Blond","Copper","Silver","Violet","Rose","Teal"},
            new[]{"Glasses","Shades","Mustache","Full beard","Chin beard","Beard & glasses","Studs","Clean shave"},
            new[]{"Straw hat","Ball cap","Propeller hat","Knit beanie","Bucket hat","Cowboy hat","Conductor cap","None"},
            dyes,
            new[]{"Plaid overalls","Plain overalls","Flannel","Work shirt","Stripes","Diagonal stripes","Work vest","Hoodie"},
            dyes,
            new[]{"Indigo","Faded blue","Charcoal","Olive","Canvas","Brick","Khaki","Plum"},
            new[]{"Leather","Black","Tan","Olive","Cherry","Slate","Ivory","Chestnut"}
        };
        GameObject wardrobe;
        Farmhand model;
        Camera portrait;
        RenderTexture photo;
        Light portraitKey;
        readonly Text[] values=new Text[10];
        readonly Image[] lookChips=new Image[10];
        Text hatCaption,confirmText,zoomText;
        Button cancelLook,manButton,womanButton;
        bool firstLook,closeUp;
        int draft;
        float yaw,renderAt;
        internal void VisitWardrobe()
        {
            var game=GameManager.Instance;
            if(!game.Started || game.Paused || game.RaidActive || !TestWorkshop.AtMirror(game.Player.transform.position))return;
            _hudRoot.SetActive(false);
            game.SetPaused(true);
            OpenWardrobe(false);
        }
        void OpenWardrobe(bool first)
        {
            firstLook=first;draft=GameManager.Instance.Data.outfit;
            yaw=-16;closeUp=false;
            if(!wardrobe)BuildWardrobe();
            _titleRoot.SetActive(false);_pauseRoot.SetActive(false);
            wardrobe.SetActive(true);model.gameObject.SetActive(true);portraitKey.enabled=true;
            confirmText.text=first?"Start farming":"Save outfit";
            cancelLook.gameObject.SetActive(!first || !FarmCoop.Guest);
            RefreshOutfit();
        }
        void EndWardrobe(bool accept)
        {
            var g=GameManager.Instance;
            if(!wardrobe.activeSelf || (!accept && firstLook && FarmCoop.Guest))return;
            wardrobe.SetActive(false);model.gameObject.SetActive(false);portraitKey.enabled=false;
            if(accept)
            {
                g.Data.outfit=draft;g.Data.outfitChosen=true;
                g.Player.Wear(draft);
            }
            if(firstLook)
            {
                if(accept)g.StartGame();
                else _titleRoot.SetActive(true);
            }
            else Resume();
            if(accept && g.Started && !g.Testing)
            {
                if(FarmCoop.Guest)g.Coop.Profile();
                else if(!g.SaveNow())Toast("Outfit changed, but the farm could not be saved.");
            }
        }
        bool TickWardrobe()
        {
            if(!wardrobe || !wardrobe.activeSelf)return false;
            if(FarmInput.DownKey(KeyCode.Escape))EndWardrobe(false);
            else if(FarmInput.DownKey(KeyCode.Return) || FarmInput.DownKey(KeyCode.KeypadEnter))EndWardrobe(true);
            else if(((draft>>9)&7)==2 && Time.unscaledTime>=renderAt)
            {
                model.SpinPropeller(Mathf.Min(.08f,Time.unscaledTime-renderAt+.033f));
                renderAt=Time.unscaledTime+.033f;portrait.Render();
            }
            return true;
        }
        void BuildWardrobe()
        {
            wardrobe=CreateRoot("Farmer wardrobe");
            CreateImage("Shade",wardrobe.transform,Palette.WithAlpha(Palette.Ink,.55f),Vector2.zero,Vector2.one,default,default);
            var panel=CreatePanel("Fitting room",wardrobe.transform,Pine,new(.15f,.057f),new(.85f,.943f),default,default).transform;
            var title=FieldText(panel,"Your farmer",48,Ochre,.04f,.878f,.7f,.99f);
            title.text="Your farmer";title.font=Resources.Load<Font>("Fonts/Rye-Regular");
            manButton=CreateButton("Male farmer",panel,"Male",new(.567f,.89f),new(.755f,.968f),Ochre,Pine,23);
            womanButton=CreateButton("Female farmer",panel,"Female",new(.767f,.89f),new(.962f,.968f),Palette.Cream,Pine,23);
            manButton.onClick.AddListener(()=>SelectFarmer(false));
            womanButton.onClick.AddListener(()=>SelectFarmer(true));
            model=Farmhand.Create(transform,false,player:true).GetComponent<Farmhand>();
            model.transform.position=new Vector3(0,-400,0);
            model.enabled=false;
            photo=new RenderTexture(648,768,24);
            portrait=new GameObject("Portrait camera").AddComponent<Camera>();
            portrait.enabled=false;
            portraitKey=portrait.gameObject.AddComponent<Light>();
            portraitKey.type=LightType.Point;portraitKey.range=5;portraitKey.intensity=4.6f;
            portraitKey.color=new Color(.86f,.97f,1);
            portrait.transform.SetParent(transform,false);
            portrait.transform.rotation=Quaternion.Euler(0,180,0);
            portrait.orthographic=true;portrait.nearClipPlane=.1f;portrait.farClipPlane=5;
            portrait.clearFlags=CameraClearFlags.SolidColor;
            portrait.backgroundColor=new Color(.85f,.69f,.45f,1);
            portrait.targetTexture=photo;
            var view=new GameObject("Farmer portrait",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            var frame=new GameObject("Portrait frame",typeof(RectTransform)).GetComponent<RectTransform>();
            frame.SetParent(panel,false);
            SetRect(frame,new(.038f,.22f),new(.435f,.865f),default,default);
            view.transform.SetParent(frame,false);
            var aspect=view.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio=648f/768;
            view.texture=photo;
            hatCaption=FieldText(panel,"Hat caption",25,Ochre,.025f,.127f,.45f,.212f,TextAnchor.MiddleCenter);
            for(int i=0;i<10;i++)
            {
                int row=i;float y=.797f-i*.073f;
                FieldText(panel,labels[i],23,Palette.Cream,.461f,y,.636f,y+.066f).text=labels[i];
                values[i]=FieldText(panel,labels[i]+" choice",22,Palette.Cream,.705f,y,.907f,y+.066f,TextAnchor.MiddleCenter);
                values[i].resizeTextForBestFit=true;values[i].resizeTextMaxSize=22;values[i].resizeTextMinSize=14;
                lookChips[i]=CreateImage(labels[i]+" swatch",panel,Palette.Cream,new(.695f,y+.016f),new(.723f,y+.054f),default,default);
                for(int side=-1;side<=1;side+=2)
                {
                    int step=side;float l=side<0?.63f:.913f;
                    CreateButton(labels[i]+(side<0?" previous":" next"),panel,side<0?"<":">",new(l,y+.003f),new(l+.05f,y+.062f),Palette.Cream,Pine,24)
                        .onClick.AddListener(()=>CycleLook(row,step));
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                int turn=s;float l=s<0?.038f:.354f;
                CreateButton("Turn "+s,panel,s<0?"<":">",new(l,.04f),new(l+.081f,.117f),Palette.Cream,Pine,26)
                    .onClick.AddListener(()=>{yaw+=45*turn;RefreshOutfit();});
            }
            var zoom=CreateButton("Zoom",panel,"",new(.13f,.04f),new(.341f,.117f),Palette.Cream,Pine,23);
            zoomText=zoom.GetComponentInChildren<Text>();
            zoom.onClick.AddListener(()=>{closeUp=!closeUp;RefreshOutfit();});
            cancelLook=CreateButton("Cancel outfit",panel,"Back",new(.46f,.04f),new(.623f,.117f),Palette.Cream,Pine,24);
            cancelLook.onClick.AddListener(()=>EndWardrobe(false));
            var confirm=CreateButton("Confirm outfit",panel,"",new(.636f,.04f),new(.962f,.117f),Ochre,Pine,27);
            confirmText=confirm.GetComponentInChildren<Text>();
            confirm.onClick.AddListener(()=>EndWardrobe(true));
        }
        void SelectFarmer(bool female)
        {
            if(female==((draft&FarmerStyle.Female)!=0))return;
            const int features=(7<<12)|(7<<24),braids=(4<<12)|(6<<24);
            if(female && (draft&features)==0)draft|=braids;
            else if(!female && (draft&features)==braids)draft&=~features;
            draft=female?draft|FarmerStyle.Female:draft&~FarmerStyle.Female;
            RefreshOutfit();
        }
        void CycleLook(int row,int delta)
        {
            int shift=shifts[row],v=(draft>>shift)&7;
            int next=row==0?toneOrder[(System.Array.IndexOf(toneOrder,v)+delta+8)%8]:(v+delta+8)%8;
            draft=(draft&~(7<<shift))|(next<<shift);
            closeUp=row<6;
            RefreshOutfit();
        }
        void RefreshOutfit()
        {
            bool female=(draft&FarmerStyle.Female)!=0;
            manButton.image.color=female?Palette.Cream:Ochre;
            womanButton.image.color=female?Ochre:Palette.Cream;
            model.Style(draft);
            model.transform.rotation=Quaternion.Euler(0,yaw,0);
            portrait.transform.position=model.transform.position+new Vector3(0,closeUp?1.56f:1.02f,3);
            portrait.orthographicSize=closeUp?.62f:1.16f;
            zoomText.text=closeUp?"Full body":"Close-up";
            int hat=(draft>>9)&7;
            hatCaption.text=hat==2?"For the milk bag":"";
            for(int i=0;i<10;i++)
            {
                int index=(draft>>shifts[i])&7;
                values[i].text=i==0?$"{System.Array.IndexOf(toneOrder,index)+1} / 8":names[i][index];
                var color=i switch {0=>FarmerStyle.Skin(draft),2=>FarmerStyle.Hair(draft),5=>FarmerStyle.HatColor(draft),
                    7=>FarmerStyle.Shirt(draft),8=>FarmerStyle.Pants(draft),9=>FarmerStyle.Boots(draft),_=>Color.clear};
                lookChips[i].enabled=color.a>0;lookChips[i].color=color;
            }
            portrait.Render();
        }
        void OnDestroy()
        {
            if(photo){photo.Release();Destroy(photo);}
        }
    }
}
