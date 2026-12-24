using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    internal static class FarmerStyle
    {
        static readonly Color[] shirts={new(.11f,.31f,.5f),new(.78f,.21f,.09f),new(.08f,.51f,.36f),new(.48f,.19f,.57f),new(.92f,.56f,.11f),new(.19f,.16f,.2f)};
        static readonly Color[] skins={new(.78f,.462f,.261f),new(.96f,.72f,.56f),new(.93f,.57f,.39f),new(.62f,.34f,.19f),new(.38f,.19f,.12f),new(.22f,.11f,.08f)};
        static readonly Color[] hair={new(.25f,.09f,.04f),new(.074f,.042f,.027f),new(.86f,.61f,.27f),new(.68f,.22f,.07f),new(.65f,.63f,.56f),new(.36f,.12f,.46f)};
        public static Color Shirt(int id)=>shirts[(id&7)%6];
        public static Color Skin(int id)=>skins[((id>>3)&7)%6];
        public static void Apply(Farmhand farmer,int id)
        {
            farmer.DressVisitor(Shirt(id),Skin(id),hair[((id>>6)&7)%6],new(.12f,.22f,.29f),(id&512)!=0,true,1);
        }
    }

    public sealed partial class GameHUD
    {
        Farmhand model;
        Camera portrait;
        RenderTexture photo;
        readonly Text[] styleLabels=new Text[4];
        void RefreshOutfit()
        {
            var game=GameManager.Instance;
            if(!model)
            {
                var panel=CreatePanel("Wardrobe",_pauseRoot.transform,Pine,new(.024f,.135f),new(.23f,.865f),default,default).transform;
                var label=FieldText(panel,"Your farmer",33,Ochre,.02f,.87f,.98f,.99f,TextAnchor.MiddleCenter);
                label.text="Your farmer";
                label.font=Resources.Load<Font>("Fonts/Rye-Regular");
                model=Farmhand.Create(transform,false,shopper:true).GetComponent<Farmhand>();
                model.transform.position=new Vector3(0,-400,0);
                model.transform.rotation=Quaternion.Euler(0,-17,0);
                model.gameObject.SetActive(true);
                photo=new RenderTexture(480,512,24);
                portrait=new GameObject("Portrait camera").AddComponent<Camera>();
                portrait.enabled=false;
                var key=portrait.gameObject.AddComponent<Light>();
                key.type=LightType.Point;key.range=5;key.intensity=2.8f;
                key.color=new Color(1,.93f,.85f);
                portrait.transform.SetParent(transform,false);
                portrait.transform.position=model.transform.position+new Vector3(0,1.32f,3);
                portrait.transform.rotation=Quaternion.Euler(0,180,0);
                portrait.orthographic=true;portrait.orthographicSize=.72f;
                portrait.nearClipPlane=.1f;portrait.farClipPlane=5;
                portrait.clearFlags=CameraClearFlags.SolidColor;
                portrait.backgroundColor=new Color(.85f,.69f,.45f,1);
                portrait.targetTexture=photo;
                var view=new GameObject("Farmer portrait",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                view.transform.SetParent(panel,false);
                SetRect(view.rectTransform,new(.06f,.435f),new(.94f,.87f),default,default);
                view.rectTransform.pivot=new(.5f,.5f);
                view.texture=photo;
                for(int i=0;i<4;i++)
                {
                    int index=i;
                    float y=.322f-.096f*i;
                    var b=CreateButton("Outfit "+i,panel,"",new(.055f,y),new(.945f,y+.081f),Palette.Cream,Pine,22);
                    styleLabels[i]=b.GetComponentInChildren<Text>();
                    b.onClick.AddListener(()=>{
                        int shift=index*3,mask=7<<shift;
                        int id=game.Data.outfit;
                        game.Data.outfit=(id&~mask)|((1+((id>>shift)&7))%(index==3?2:6)<<shift);
                        RefreshOutfit();
                        game.SavePurchase();
                    });
                }
            }
            int look=game.Data.outfit;
            FarmerStyle.Apply(model,look);
            game.Player.Wear(look);
            styleLabels[0].text="Shirt    "+new[]{"Denim","Rust","Pine","Plum","Honey","Coal"}[(look&7)%6]+"   >";
            styleLabels[1].text="Skin tone    "+(1+((look>>3)&7)%6)+"   >";
            styleLabels[2].text="Hair    "+new[]{"Brown","Black","Blond","Copper","Silver","Violet"}[((look>>6)&7)%6]+"   >";
            styleLabels[3].text=((look&512)==0?"Straw hat":"Ball cap")+"   >";
            portrait.Render();
        }

        void OnDestroy()
        {
            if(photo){photo.Release();Destroy(photo);}
        }
    }
}
