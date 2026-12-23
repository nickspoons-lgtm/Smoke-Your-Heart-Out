using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        GameObject casino;
        Text chips, wagerLabel, outcome, odds;
        Button spinButton,leaveButton;
        readonly Button[] bets=new Button[3];
        readonly string[] colors={"Red","Black","Green"};
        readonly Color[] felt={new Color32(179,41,26,255),new Color32(31,24,31,255),new Color32(13,108,71,255)};
        int choice=-1,stake=1,result,lastBalance;
        float elapsed,nextClick;
        bool spinning,typing;
        string settlement="";
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov;
        public bool PlayingRoulette=>casino && casino.activeSelf;
        const float SpinSeconds=3.35f;

        void BuildRoulette()
        {
            casino=CreateRoot("Roulette");
            var edge=CreatePanel("Brass trim",casino.transform,Ochre,new(.577f,.057f),new(.972f,.943f),default,default);
            var card=CreatePanel("Betting slip",edge.transform,Pine,new(.005f,.005f),new(.995f,.995f),default,default).transform;
            Text Line(string title,int size,float low,float high,Color ink)
            {
                var text=FieldText(card,title,size,ink,.038f,low,.962f,high,TextAnchor.MiddleCenter);
                text.text=title;
                return text;
            }
            Line("Roulette",64,.865f,.986f,Palette.Cream).font=Resources.Load<Font>("Fonts/Rye-Regular");
            chips=Line("Balance",34,.8f,.875f,Ochre);
            Line("Pick a color",24,.737f,.8f,Palette.Cream);
            for(int j=0;j<3;j++)
            {
                int i=j;
                var b=CreateButton(colors[i],card,colors[i],new(.045f+i*.31f,.622f),new(.335f+i*.31f,.735f),felt[i],Palette.Cream,30);
                bets[i]=b;
                b.onClick.AddListener(()=>{if(!spinning){choice=i;typing=false;settlement="";RefreshRoulette();}});
            }
            odds=Line("Odds",26,.549f,.619f,Palette.Cream);
            wagerLabel=Line("Wager",40,.447f,.549f,Ochre);
            Line("Type an amount or use the buttons",23,.396f,.456f,Palette.Cream);
            string[] sizes={"−1","+1","+10","Half","Max"};
            for(int j=0;j<5;j++)
            {
                int i=j;
                var b=CreateButton("Stake "+i,card,sizes[i],new(.046f+i*.185f,.31f),new(.215f+i*.185f,.391f),Palette.Cream,Pine,25);
                b.onClick.AddListener(()=>
                {
                    if(spinning)return;
                    int balance=GameManager.Instance.Data.vibes;
                    typing=false;settlement="";
                    stake=Mathf.Clamp(i switch {0=>stake-1,1=>stake+1,2=>stake+10,3=>stake/2,_=>balance},1,Mathf.Max(1,Limit(balance)));
                    RefreshRoulette();
                });
            }
            outcome=Line("Result",29,.198f,.308f,Palette.Cream);
            spinButton=CreateButton("Spin wheel",card,"Spin",new(.045f,.059f),new(.652f,.185f),Ochre,Pine,38);
            spinButton.onClick.AddListener(SpinWheel);
            leaveButton=CreateButton("Leave table",card,"Esc   Leave",new(.677f,.059f),new(.954f,.185f),Palette.Cream,Pine,24);
            leaveButton.onClick.AddListener(()=>{if(!spinning)CloseRoulette(GameManager.Instance);});
        }

        internal void OpenRoulette(GameManager game)
        {
            if(!game.Started || game.RaidActive || game.Paused || PlayingRoulette || game.World.Pickup.Driving ||
                !game.World.Roulette.Near(game.Player.transform.position))return;
            if(!casino)BuildRoulette();
            var view=game.Player.View;
            var cam=view.GetComponent<Camera>();
            savedPosition=view.localPosition;savedRotation=view.localRotation;savedFov=cam.fieldOfView;
            game.SetPaused(true);
            game.Player.ShowHands(false);
            cam.fieldOfView=61;
            float distance=Mathf.Max(1.65f,3f/cam.aspect);
            view.rotation=Quaternion.Euler(74,180,0);
            view.position=game.World.Roulette.Center-view.forward*distance+view.right*(distance*.246f*cam.aspect);
            _hudRoot.SetActive(false);
            casino.SetActive(true);
            choice=-1;typing=false;settlement="";
            stake=Mathf.Clamp(stake,1,Mathf.Max(1,Limit(game.Data.vibes)));
            RefreshRoulette();
        }

        internal void CloseRoulette(GameManager game)
        {
            if(!PlayingRoulette)return;
            spinning=false;
            var view=game.Player.View;
            view.localPosition=savedPosition;view.localRotation=savedRotation;
            view.GetComponent<Camera>().fieldOfView=savedFov;
            game.Player.ShowHands(true);
            casino.SetActive(false);
            _hudRoot.SetActive(true);
            game.SetPaused(false);
        }

        int Limit(int balance)=>choice<0?balance:Mathf.Min(balance,(int.MaxValue-balance)/(RouletteTable.Multiplier(choice)-1));
        void RefreshRoulette()
        {
            lastBalance=GameManager.Instance.Data.vibes;
            chips.text=spinning?"Wheel in motion":$"{lastBalance:N0} vibes available";
            for(int i=0;i<3;i++)
            {
                var label=bets[i].GetComponentInChildren<Text>();
                label.text=colors[i];
                label.color=i==choice?Ochre:Palette.Cream;
                bets[i].transform.localScale=Vector3.one*(i==choice?1.025f:.91f);
            }
            int multiplier=choice<0?0:RouletteTable.Multiplier(choice);
            odds.text=choice<0?"Choose red, black or green":$"{colors[choice]}   /   {(choice==2?"Zero only":"18 pockets")}   /   Pays {multiplier-1} to 1";
            wagerLabel.text=stake==1?"Bet   1 vibe":$"Bet   {stake:N0} vibes";
            leaveButton.interactable=!spinning;
            spinButton.interactable=!spinning && choice>=0 && stake>=1 && stake<=Limit(lastBalance);
            spinButton.GetComponentInChildren<Text>().text=spinning?"Spinning…":"Spin";
            outcome.text=spinning?"Bets closed":settlement!=""?settlement:
                lastBalance<1?"Earn some vibes on the farm first.":choice<0?"":stake<1 || stake>Limit(lastBalance)?"Choose a valid stake.":$"Win returns {(long)stake*multiplier:N0} including your stake";
        }

        void SpinWheel()
        {
            if(!PlayingRoulette || spinning || choice<0)return;
            var game=GameManager.Instance;
            if(game.RaidActive || stake<1 || stake>Limit(game.Data.vibes))return;
            result=Random.Range(0,37);
            int net=RouletteTable.Net(result,choice,stake);
            game.Data.vibes+=net;
            spinning=true;typing=false;elapsed=nextClick=0;
            settlement=$"{RouletteTable.Number(result)}   {colors[RouletteTable.ColorIndex(result)]}     {(net>0?"+":"")}{net:N0} vibes";
            game.World.Roulette.BeginSpin(result);
            game.Notify();
            game.SaveNow();
            RefreshRoulette();
        }

        void UpdateRoulette(GameManager game)
        {
            if(spinning)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.Clamp01(elapsed/SpinSeconds);
                game.World.Roulette.AnimateSpin(t);
                if(elapsed>=nextClick)
                {
                    JuiceSystem.Instance.WheelClick();
                    nextClick=elapsed+.045f+t*t*.23f;
                }
                if(elapsed>=SpinSeconds)
                {
                    spinning=false;
                    if(RouletteTable.ColorIndex(result)==choice)JuiceSystem.Instance.Doorbell();
                    choice=-1;
                    RefreshRoulette();
                }
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape)){CloseRoulette(game);return;}
            if(lastBalance!=game.Data.vibes)RefreshRoulette();
            foreach(char c in Input.inputString)
            {
                if(c>='0' && c<='9')
                {
                    long value=(typing?stake*10L:0)+c-'0';
                    stake=(int)System.Math.Min(value,int.MaxValue/2);
                }
                else if(c=='\b')stake/=10;
                else continue;
                typing=true;settlement="";
                RefreshRoulette();
            }
        }
    }
}
