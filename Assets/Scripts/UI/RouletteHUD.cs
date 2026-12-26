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
        bool spinning,typing,halfStarted;
        readonly Button[] stakeButtons=new Button[17];
        string settlement="";
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov;
        public bool PlayingRoulette=>casino && casino.activeSelf;
        const float SpinSeconds=3.35f;

        CanvasGroup resultBadge;
        Text resultTitle,resultValue;
        Image resultFelt;
        float resultTime;
        bool jackpotPending;
        int roundVerdict;
        long roundAmount;

        void BuildResult()
        {
            var edge=CreatePanel("Round result",casino.transform,Ochre,new(.085f,.777f),new(.49f,.935f),default,default);
            resultBadge=edge.AddComponent<CanvasGroup>();
            resultBadge.blocksRaycasts=false;resultBadge.interactable=false;
            var panel=CreatePanel("Result felt",edge.transform,Pine,new(.006f,.021f),new(.994f,.979f),default,default);
            resultFelt=panel.GetComponent<Image>();
            resultTitle=FieldText(panel.transform,"Verdict",52,Palette.Cream,.03f,.36f,.97f,.98f,TextAnchor.MiddleCenter);
            resultTitle.font=Resources.Load<Font>("Fonts/Rye-Regular");
            resultValue=FieldText(panel.transform,"Vibe change",28,Palette.Cream,.03f,.025f,.97f,.409f,TextAnchor.MiddleCenter);
            edge.SetActive(false);
        }
        void RevealResult()
        {
            if(!resultBadge)BuildResult();
            resultTitle.text=roundVerdict==2?"BLACKJACK!":roundVerdict>0?"YOU WIN":roundVerdict<0?"YOU LOSE":"PUSH";
            resultValue.text=roundVerdict==0?"Stake returned":
                (usingFriend && roundVerdict<0?"Friend   ":"")+(roundAmount>0?"+":"")+roundAmount.ToString("N0")+" vibes";
            resultFelt.color=roundVerdict>0?new Color32(12,116,65,255):roundVerdict<0?new Color32(163,39,29,255):new Color32(122,79,26,255);
            resultTime=Time.unscaledTime;
            resultBadge.gameObject.SetActive(true);
            AnimateResult();
        }
        void AnimateResult()
        {
            if(!resultBadge || !resultBadge.gameObject.activeSelf)return;
            float age=Time.unscaledTime-resultTime;
            float t=Mathf.Clamp01(age/.28f);
            float scale=1-.22f*(1-t)*(1-t)+.068f*Mathf.Sin(t*Mathf.PI);
            resultBadge.transform.localScale=Vector3.one*scale;
            resultBadge.alpha=Mathf.SmoothStep(.35f,1,t)*(1-Mathf.SmoothStep(0,1,(age-2.3f)/.45f));
            if(age>=2.75f)resultBadge.gameObject.SetActive(false);
        }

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
            casinoTitle=Line("Roulette",55,.893f,.989f,Palette.Cream);casinoTitle.font=Resources.Load<Font>("Fonts/Rye-Regular");
            chips=Line("Balance",33,.826f,.9f,Ochre);
            instruction=Line("Pick a color",23,.776f,.832f,Palette.Cream);
            for(int j=0;j<3;j++)
            {
                int i=j;
                var b=CreateButton(colors[i],card,colors[i],new(.045f+i*.31f,.683f),new(.335f+i*.31f,.773f),felt[i],Palette.Cream,30);
                bets[i]=b;
                b.onClick.AddListener(()=>{if(!Locked){choice=i;typing=false;settlement="";RefreshRoulette();}});
            }
            odds=Line("Odds",25,.618f,.68f,Palette.Cream);
            wagerLabel=Line("Wager",40,.537f,.618f,Ochre);
            stakeHelp=Line("Type an amount or use the buttons",22,.487f,.544f,Palette.Cream);
            BuildCardControls(card);
            string[] sizes={"1","10","100","1k","10k","100k","1M"};
            int step=1;
            for(int col=0;col<sizes.Length;col++,step*=10)
            {
                float x=.04f+col*.133f;
                for(int row=0;row<2;row++)
                {
                    int amount=row==0?step:-step;
                    float y=row==0?.406f:.319f;
                    string label=(row==0?"+":"-")+sizes[col];
                    var b=CreateButton("Stake "+amount,card,label,new(x,y),new(x+.12f,y+.076f),
                        row==0?Palette.Cream:new Color32(232,195,153,255),Pine,23);
                    var t=b.GetComponentInChildren<Text>();
                    t.resizeTextForBestFit=true;t.resizeTextMinSize=13;t.resizeTextMaxSize=23;
                    b.onClick.AddListener(()=>ChangeStake(amount));
                    stakeButtons[row*7+col]=b;
                }
            }
            string[] actions={"Reset","Half","Max"};
            for(int j=0;j<3;j++)
            {
                int action=j;
                var button=CreateButton("Stake "+actions[j],card,actions[j],
                    new(.04f+j*.311f,.222f),new(.336f+j*.311f,.303f),Palette.Cream,Pine,27);
                stakeButtons[14+j]=button;
                button.onClick.AddListener(()=>ChangeStake(0,action));
            }
            outcome=Line("Result",27,.143f,.218f,Palette.Cream);
            spinButton=CreateButton("Spin wheel",card,"Spin",new(.04f,.033f),new(.651f,.139f),Ochre,Pine,35);
            spinButton.onClick.AddListener(StartWager);
            leaveButton=CreateButton("Leave table",card,"Esc   Leave",new(.663f,.033f),new(.958f,.139f),Palette.Cream,Pine,24);
            leaveButton.onClick.AddListener(()=>{if(!Locked)CloseRoulette(GameManager.Instance);});
        }

        void ChangeStake(int amount,int action=-1)
        {
            if(Locked || !PlayingRoulette)return;
            int balance=Wallet;
            long next=(long)stake+amount;
            if(action==0){next=1;halfStarted=false;}
            if(action==1){next=(halfStarted?stake:balance)/2;halfStarted=true;}
            if(action==2){next=balance;halfStarted=false;}
            stake=(int)System.Math.Max(1L,System.Math.Min(next,Limit(balance)));
            typing=false;settlement="";
            RefreshRoulette();
        }

        internal void OpenRoulette(GameManager game)
        {
            bool upstairs=Farmhouse.NearCards(game.Player.transform.position);
            if(!game.Started || game.RaidActive || game.Paused || PlayingRoulette || game.World.Pickup.Driving ||
                !upstairs && !game.World.Roulette.Near(game.Player.transform.position))return;
            if(!casino)BuildRoulette();
            blackjack=upstairs;usingFriend=false;
            dealerCards.Clear();playerCards.Clear();
            cardArea.SetActive(blackjack);
            foreach(var button in bets)button.gameObject.SetActive(!blackjack);
            casinoTitle.text=blackjack?"Blackjack":"Roulette";
            instruction.text=blackjack?EmptyHand:"Pick a color";
            var view=game.Player.View;
            var cam=view.GetComponent<Camera>();
            savedPosition=view.localPosition;savedRotation=view.localRotation;savedFov=cam.fieldOfView;
            game.SetPaused(true);
            game.Player.ShowHands(false);
            cam.fieldOfView=61;
            float distance=Mathf.Max(1.65f,3f/cam.aspect);
            if(blackjack)
            {
                casinoTable=UnityEngine.Object.FindAnyObjectByType<Farmhouse>();
                cardDealer=casinoTable?.CardDealer;
                if(cardDealer)cardDealer.AtCardTable=true;
                view.rotation=Quaternion.Euler(39,270,0);
                view.position=Farmhouse.CardTable+new Vector3(1.56f,1.44f,0);
                FrameHands(cam);
            }
            else
            {
                view.rotation=Quaternion.Euler(74,180,0);
                view.position=game.World.Roulette.Center-view.forward*distance+view.right*(distance*.246f*cam.aspect);
            }
            _hudRoot.SetActive(false);
            casino.SetActive(true);
            choice=-1;typing=halfStarted=false;settlement="";
            stake=Mathf.Clamp(stake,1,Mathf.Max(1,Limit(game.Data.vibes)));
            RefreshRoulette();
        }

        internal void CloseRoulette(GameManager game)
        {
            if(!PlayingRoulette)return;
            if(handLive)EndHand(-1,"Forfeit");
            pendingHandResult=false;
            spinning=waitingFunds=jackpotPending=false;
            if(resultBadge)resultBadge.gameObject.SetActive(false);
            var view=game.Player.View;
            view.localPosition=savedPosition;view.localRotation=savedRotation;
            view.GetComponent<Camera>().fieldOfView=savedFov;
            if(blackjack)view.GetComponent<Camera>().ResetProjectionMatrix();
            if(cardDealer)cardDealer.AtCardTable=false;
            handsReady=0;cardInput.interactable=true;
            if(casinoTable)casinoTable.ClearChips();
            casinoTable=null;
            cardDealer=null;
            cardArea.SetActive(false);
            game.Player.ShowHands(true);
            casino.SetActive(false);
            _hudRoot.SetActive(true);
            game.SetPaused(false);
        }

        int Limit(int balance)
        {
            if(!blackjack && choice<0)return balance;
            long room=int.MaxValue-GameManager.Instance.Data.vibes;
            return (int)System.Math.Min(balance,blackjack?(2*room+1)/3:room/(RouletteTable.Multiplier(choice)-1));
        }
        void RefreshRoulette()
        {
            lastBalance=Wallet;
            chips.text=spinning?"Wheel in motion":$"{(usingFriend?"Friend":"You")}    {lastBalance:N0} vibes";
            for(int i=0;i<3;i++)
            {
                var label=bets[i].GetComponentInChildren<Text>();
                label.text=colors[i];
                label.color=i==choice?Ochre:Palette.Cream;
                bets[i].transform.localScale=Vector3.one*(i==choice?1.025f:.91f);
            }
            int multiplier=choice<0?0:RouletteTable.Multiplier(choice);
            if(choice<0)odds.text=$"Single zero    /    {RouletteTable.PocketCount} pockets";
            else
            {
                int wins=RouletteTable.WinningPockets(choice),count=RouletteTable.PocketCount;
                odds.text=$"{wins} in {count}    ({100.0*wins/count:F2}%)    /    Pays {multiplier-1} to 1";
            }
            wagerLabel.text=stake==1?"Bet   1 vibe":$"Bet   {stake:N0} vibes";
            var game=GameManager.Instance;
            bool linked=game.Coop && game.Coop.ConnectedToPartner;
            stakeHelp.gameObject.SetActive(!linked);
            borrowButton.gameObject.SetActive(linked);
            borrowButton.interactable=!Locked;
            borrowButton.GetComponentInChildren<Text>().text=usingFriend?"Use My Vibes":"Borrow Cash From Friends";
            leaveButton.interactable=!Locked;
            foreach(var button in stakeButtons)button.interactable=!Locked;
            spinButton.interactable=!Locked && (blackjack || choice>=0) && stake>=1 && stake<=Limit(lastBalance);
            spinButton.GetComponentInChildren<Text>().text=spinning?"Spinning…":blackjack?"Deal":"Spin";
            outcome.text=spinning?"Bets closed":settlement!=""?settlement:
                lastBalance<1?"Earn some vibes on the farm first.":choice<0?"":stake<1 || stake>Limit(lastBalance)?"Choose a valid stake.":$"Win returns {(long)stake*multiplier:N0} including your stake";
            RefreshCards();
            if(waitingFunds)outcome.text="Checking friend’s wallet...";
        }

        void SpinWheel()
        {
            if(!PlayingRoulette || blackjack || Locked || choice<0 || choice>=bets.Length)return;
            var game=GameManager.Instance;
            // Borrowed stakes were debited before the callback. Check the payout
            // headroom again without charging the lender a second time.
            if(game.RaidActive || stake<1 || stake>Limit(usingFriend?stake:game.Data.vibes))
            {
                if(usingFriend)game.Coop.Settle(true);
                RefreshRoulette();
                return;
            }
            result=RouletteTable.DrawPocket();
            int net=RouletteTable.Net(result,choice,stake);
            roundAmount=net;roundVerdict=net>0?1:-1;
            if(usingFriend)game.Coop.Settle(net>0);
            if(!usingFriend || net>0)game.Data.vibes+=net;
            spinning=true;typing=halfStarted=false;elapsed=nextClick=0;
            settlement=$"{RouletteTable.Number(result)}   {colors[RouletteTable.ColorIndex(result)]}     {(net>0?"+":"")}{net:N0} vibes";
            if(usingFriend)settlement=net>0?$"Stake returned   /   +{net:N0} vibes":$"Friend lost {stake:N0} vibes";
            game.World.Roulette.BeginSpin(result);
            game.Notify();
            game.SaveNow();
            RefreshRoulette();
        }

        void UpdateRoulette(GameManager game)
        {
            AnimateResult();
            if(jackpotPending)
            {
                if(Time.unscaledTime-resultTime<1.25f)return;
                jackpotPending=false;
                resultBadge.gameObject.SetActive(false);
                RefreshRoulette();
                ShowJackpot();
                return;
            }
            if(blackjack)
            {
                var cam=game.Player.View.GetComponent<Camera>();
                if(!Mathf.Approximately(seatAspect,cam.aspect))FrameHands(cam);
                if(handsReady>0)
                {
                    if(Time.unscaledTime<handsReady)return;
                    AnnounceHand();
                }
            }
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
                    jackpotPending=choice==2 && RouletteTable.ColorIndex(result)==2;
                    choice=-1;
                    RefreshRoulette();
                    RevealResult();
                }
                return;
            }
            if(waitingFunds || handLive)return;
            if(FarmInput.DownKey(KeyCode.Escape)){CloseRoulette(game);return;}
            if(lastBalance!=Wallet || borrowButton.gameObject.activeSelf!=(game.Coop && game.Coop.ConnectedToPartner))RefreshRoulette();
            foreach(char c in Input.inputString)
            {
                if(c>='0' && c<='9')
                {
                    long value=(typing?stake*10L:0)+c-'0';
                    stake=(int)System.Math.Min(value,int.MaxValue);
                }
                else if(c=='\b')stake/=10;
                else continue;
                typing=true;settlement="";
                RefreshRoulette();
            }
        }
    }
}
