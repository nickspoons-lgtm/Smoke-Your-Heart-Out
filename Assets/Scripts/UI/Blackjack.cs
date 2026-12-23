using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        bool blackjack,handLive,usingFriend,waitingFunds;
        bool Locked=>handLive || spinning || waitingFunds;
        int Wallet=>usingFriend?GameManager.Instance.Coop.PartnerWallet:GameManager.Instance.Data.vibes;
        Button borrowButton,hit,stand;
        Text casinoTitle,instruction,stakeHelp,houseScore,playerScore;
        GameObject cardArea;
        readonly List<int> playerCards=new(),dealerCards=new();
        readonly List<GameObject> faces=new();
        readonly int[] shoe=new int[52];
        int drawn;

        void BuildCardControls(Transform panel)
        {
            borrowButton=CreateButton("Borrow",panel,"Borrow Cash From Friends",new(.06f,.486f),new(.94f,.549f),Palette.Cream,Pine,23);
            borrowButton.onClick.AddListener(()=>{
                if(Locked)return;
                usingFriend=!usingFriend;halfStarted=typing=false;
                stake=Mathf.Clamp(stake,1,Mathf.Max(1,Limit(Wallet)));
                settlement=usingFriend?"Friend risks the stake. You keep the profit.":"";
                RefreshRoulette();
            });
            hit=CreateButton("Hit",panel,"Hit",new(.05f,.69f),new(.48f,.77f),Ochre,Pine,31);
            stand=CreateButton("Stand",panel,"Stand",new(.52f,.69f),new(.95f,.77f),Palette.Cream,Pine,31);
            hit.onClick.AddListener(()=>{
                if(!handLive)return;
                playerCards.Add(shoe[drawn++]);
                int total=Total(playerCards);
                if(total>21)EndHand(-1,"Bust");
                else if(total==21)Stand();
                else RefreshCards();
            });
            stand.onClick.AddListener(Stand);
            cardArea=CreatePanel("Card felt",casino.transform,new(.026f,.139f,.113f,.94f),new(.038f,.155f),new(.54f,.844f),default,default);
            houseScore=FieldText(cardArea.transform,"Dealer",34,Ochre,.05f,.864f,.95f,.975f,TextAnchor.MiddleCenter);
            playerScore=FieldText(cardArea.transform,"Player",34,Ochre,.05f,.377f,.95f,.491f,TextAnchor.MiddleCenter);
        }

        void StartWager()
        {
            if(Locked || !PlayingRoulette || (!blackjack && choice<0) || stake<1 || stake>Limit(Wallet))return;
            var g=GameManager.Instance;
            void Funded(bool ok)
            {
                waitingFunds=false;
                if(!PlayingRoulette || g.RaidActive || !ok)
                {
                    if(ok && usingFriend)g.Coop.Settle(true);
                    if(PlayingRoulette){settlement="Friend’s funds unavailable";RefreshRoulette();}
                    return;
                }
                if(blackjack)Deal();else SpinWheel();
            }
            if(!usingFriend){Funded(true);return;}
            waitingFunds=true;RefreshRoulette();
            g.Coop.Borrow(stake,Funded);
        }

        internal static int Total(List<int> cards)
        {
            int sum=0;bool ace=false;
            foreach(int card in cards)
            {
                int rank=card%13+1;
                sum+=Mathf.Min(rank,10);
                ace|=rank==1;
            }
            return ace && sum<=11?sum+10:sum;
        }

        void Deal()
        {
            var g=GameManager.Instance;
            if(!usingFriend)g.Data.vibes-=stake;
            g.Notify();g.SaveNow();
            handLive=true;typing=halfStarted=false;settlement="";
            for(int i=0;i<52;i++)
            {
                int j=Random.Range(0,i+1);
                shoe[i]=shoe[j];shoe[j]=i;
            }
            drawn=0;playerCards.Clear();dealerCards.Clear();
            for(int i=0;i<2;i++){playerCards.Add(shoe[drawn++]);dealerCards.Add(shoe[drawn++]);}
            bool natural=Total(playerCards)==21,house=Total(dealerCards)==21;
            if(natural && house)EndHand(0,"Push");
            else if(natural)EndHand(2,"Blackjack");
            else if(house)EndHand(-1,"Dealer blackjack");
            else RefreshRoulette();
        }

        void Stand()
        {
            if(!handLive)return;
            while(Total(dealerCards)<17)dealerCards.Add(shoe[drawn++]);
            int dealer=Total(dealerCards),mine=Total(playerCards);
            if(dealer>21 || mine>dealer)EndHand(1,dealer>21?"Dealer busts":"You win");
            else if(mine==dealer)EndHand(0,"Push");
            else EndHand(-1,"Dealer wins");
        }

        void EndHand(int verdict,string label)
        {
            var g=GameManager.Instance;
            handLive=false;
            long profit=verdict==2?stake*3L/2:verdict>0?stake:0;
            if(usingFriend)g.Coop.Settle(verdict>=0);
            long returned=profit+(!usingFriend && verdict>=0?stake:0);
            g.Data.vibes=(int)System.Math.Min(int.MaxValue,g.Data.vibes+returned);
            settlement=label+"   /   "+(verdict==0?"Stake returned":verdict>0?$"+{profit:N0} vibes":(usingFriend?"Friend lost ":"Lost ")+$"{stake:N0} vibes");
            g.Notify();g.SaveNow();RefreshRoulette();
        }

        void RefreshCards()
        {
            hit.gameObject.SetActive(blackjack);stand.gameObject.SetActive(blackjack);
            if(!blackjack)return;
            hit.interactable=stand.interactable=handLive;
            odds.text="Blackjack pays 3 to 2   /   Wins pay 1 to 1";
            outcome.text=handLive?"Hit for a card or stand to finish":settlement!=""?settlement:"Set a bet, then deal";
            foreach(var face in faces)Destroy(face);
            faces.Clear();
            houseScore.text=dealerCards.Count==0?"Dealer":handLive?"Dealer   /   ?":"Dealer   /   "+Total(dealerCards);
            playerScore.text=playerCards.Count==0?"Place your bet":"Your hand   /   "+Total(playerCards);
            void Show(List<int> cards,float y,bool hide)
            {
                float gap=Mathf.Min(.178f,.77f/Mathf.Max(1,cards.Count-1));
                for(int i=0;i<cards.Count;i++)
                {
                    int c=cards[i],suit=c/13;
                    bool covered=hide && i==1;
                    float x=.5f+gap*(i-(cards.Count-1)*.5f);
                    var face=CreatePanel("Playing card",cardArea.transform,Palette.Cream,new(x-.079f,y),new(x+.079f,y+.295f),default,default);
                    faces.Add(face);
                    if(covered)
                    {
                        var back=CreatePanel("Card back",face.transform,Palette.BarnDark,new(.05f,.04f),new(.95f,.96f),default,default);
                        FieldText(back.transform,"Seal",42,Ochre,.1f,.2f,.9f,.8f,TextAnchor.MiddleCenter).text="21";
                        continue;
                    }
                    Color ink=suit<2?Palette.BarnDark:Palette.Ink;
                    string rank="A23456789TJQK"[c%13].ToString().Replace("T","10");
                    string name=suit==0?"Hearts":suit==1?"Diamonds":suit==2?"Spades":"Clubs";
                    FieldText(face.transform,"Rank",60,ink,.02f,.31f,.98f,.96f,TextAnchor.MiddleCenter).text=rank;
                    FieldText(face.transform,"Suit",22,ink,.035f,.06f,.965f,.31f,TextAnchor.MiddleCenter).text=name;
                }
            }
            Show(dealerCards,.555f,handLive);Show(playerCards,.062f,false);
        }
    }
}
