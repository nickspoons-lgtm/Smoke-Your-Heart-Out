using UnityEngine;
using UnityEngine.UI;
namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        FieldIllustration clockFace;
        Text eveningTime, coffeeTitle, coffeeList, coffeeHint;
        GameObject memo;
        int shownMinute=-1, noteState=-1;

        void BuildCoffeeNote(Transform hud)
        {
            clockFace=FieldIllustration.Add(hud,18,new(.742f,.792f),new(.79f,.878f));
            eveningTime=FieldText(hud,"Farm time",22,Palette.Cream,.721f,.751f,.808f,.795f,TextAnchor.MiddleCenter);
            memo=CreatePanel("Coffee reminder",hud,new Color32(255,232,167,255),new(.8f,.737f),new(.977f,.86f),default,default);
            var t=memo.transform;
            t.localRotation=Quaternion.Euler(0,0,-2);
            var paper=memo.AddComponent<CanvasGroup>();
            paper.blocksRaycasts=false;
            var grain=new GameObject("Cotton paper",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RawImage>();
            grain.transform.SetParent(t,false);
            SetRect(grain.rectTransform,Vector2.zero,Vector2.one,default,default);
            grain.texture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper");
            grain.color=new Color(1,1,1,.48f);
            void Rule(string name,Color c,float x,float y,float w,float h)=>CreateImage(name,t,c,new(x,y),new(x+w,y+h),default,default);
            Rule("Margin",new Color32(197,73,51,120),.058f,0,.005f,1);
            for(int i=1;i<=3;i++)Rule("Line",new Color32(67,122,146,80),0,.235f*i,1,.009f);
            for(int i=0;i<9;i++)Rule("Binding",Umber,.078f+i*.103f,.938f,.019f,.106f);
            Text Line(string name,int size,float b,float h)
            {
                var l=FieldText(t,name,size,Pine,.083f,b,.984f,h);
                foreach(var shadow in l.GetComponents<Shadow>())shadow.enabled=false;
                return l;
            }
            coffeeTitle=Line("Visit",23,.69f,.937f);
            coffeeList=Line("Shopping list",22,.23f,.7f);
            coffeeHint=Line("Reminder",19,.012f,.238f);
            coffeeHint.color=new Color32(139,48,26,255);
        }

        internal void VisitResult(string message)
        {
            if(ShopOpen)
            {
                RefreshShop(GameManager.Instance);
                _receiptUntil=Time.unscaledTime+5;
            }
            Toast(message);
        }

        void UpdateCoffeeNote(GameManager game)
        {
            int minute=game.EveningMinute;
            if(minute!=shownMinute)
            {
                shownMinute=minute;
                clockFace.SetTime(minute);
                eveningTime.text=$"{DayNightWeather.StartHour+minute/60}:{minute%60:00} PM";
            }
            bool show=game.CoffeeState==GameManager.Visit.Expected || game.CoffeeMessage>0;
            if(memo.activeSelf!=show)memo.SetActive(show);
            if(!show)return;
            var d=game.Data;
            int state=d.coffeeVisit*4+(d.eyeDrops?1:0)+(d.carrotRow?2:0);
            if(noteState==state)return;
            noteState=state;
            if(game.CoffeeState==GameManager.Visit.Expected)
            {
                coffeeTitle.text="Mom & Dad coming for coffee at 7";
                coffeeList.text=(d.eyeDrops?"[x]  Visine applied":"[ ]  Visine for red eyes")+"\n"+
                    (d.carrotRow?"[x]  Carrots planted":"[ ]  Carrots for the first row");
                coffeeHint.text=d.eyeDrops && d.carrotRow?"All set for coffee!":"Buy both at barn or lose all vibes";
            }
            else if(game.CoffeeState==GameManager.Visit.Grounded)
            {
                coffeeTitle.text="Grounded!";
                coffeeList.text=!d.eyeDrops && !d.carrotRow?"You’re grounded.":!d.eyeDrops?"They noticed your red eyes.":"They saw the real crop.";
                coffeeHint.text=$"Lost {d.coffeeLoss:N0} vibes";
            }
            else
            {
                coffeeTitle.text="Thanks for the coffee!";
                coffeeList.text="Those carrots look great.\nLove, Mom & Dad";
                coffeeHint.text=d.carrotRow?"F at the row to clear carrots":"You kept your vibes.";
            }
        }
    }
}
