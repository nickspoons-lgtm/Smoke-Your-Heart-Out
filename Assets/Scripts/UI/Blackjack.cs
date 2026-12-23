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
        GameObject dealerPlaque,playerPlaque;
        Farmhand cardDealer;
        int shownPlayer,shownHouse;
        System.Collections.IEnumerator SlideCard(RectTransform face,float delay)
        {
            var origin=face.anchoredPosition;
            float start=Time.unscaledTime+delay;
            while(face && face.gameObject.activeInHierarchy)
            {
                float u=Mathf.Clamp01((Time.unscaledTime-start)/.255f);
                float remain=(1-u)*(1-u);
                face.anchoredPosition=origin+new Vector2(147,128)*remain;
                face.localRotation=Quaternion.Euler(0,0,-19*remain);
                face.localScale=Vector3.one*Mathf.SmoothStep(0,1,Mathf.Clamp01(u*3));
                if(u>=1)break;
                yield return null;
            }
        }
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
            cardArea=CreatePanel("Card felt",casino.transform,Color.clear,new(.038f,.042f),new(.54f,.571f),default,default);
            GameObject Plaque(float y)
            {
                var strip=CreateImage("Hand value",cardArea.transform,new(.022f,.089f,.075f,.96f),
                    new(.325f,y),new(.675f,y+.105f),default,default);
                CreateImage("Gilt edge",strip.transform,Ochre,new(0,0),new(1,.04f),default,default);
                return strip.gameObject;
            }
            dealerPlaque=Plaque(.875f);
            playerPlaque=Plaque(.403f);
            houseScore=FieldText(dealerPlaque.transform,"Dealer",33,Palette.Cream,0,0,1,1,TextAnchor.MiddleCenter);
            playerScore=FieldText(playerPlaque.transform,"Player",33,Palette.Cream,0,0,1,1,TextAnchor.MiddleCenter);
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
            shownPlayer=shownHouse=0;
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
            bool initial=shownHouse==0 && shownPlayer==0;
            if(cardDealer && (dealerCards.Count>shownHouse || playerCards.Count>shownPlayer))
                cardDealer.DealStarted=Time.unscaledTime;
            dealerPlaque.SetActive(dealerCards.Count>0);
            playerPlaque.SetActive(playerCards.Count>0);
            houseScore.text=dealerCards.Count==0?"":handLive?"Dealer   /   ?":"Dealer   /   "+Total(dealerCards);
            playerScore.text=playerCards.Count==0?"":"Your hand   /   "+Total(playerCards);
            void Show(List<int> cards,float y,bool hide)
            {
                float gap=Mathf.Min(.147f,.77f/Mathf.Max(1,cards.Count-1));
                for(int i=0;i<cards.Count;i++)
                {
                    int c=cards[i],suit=c/13;
                    bool covered=hide && i==1;
                    float x=.5f+gap*(i-(cards.Count-1)*.5f);
                    var face=CreatePanel("Playing card",cardArea.transform,Palette.Cream,new(x-.062f,y),new(x+.062f,y+.302f),default,default);
                    faces.Add(face);
                    bool house=cards==dealerCards;
                    if(i>=(house?shownHouse:shownPlayer))
                        StartCoroutine(SlideCard((RectTransform)face.transform,initial?(i*2+(house?1:0))*.087f:0));
                    Color ink=suit<2?Palette.BarnDark:Palette.Ink;
                    Transform paper=face.transform;
                    if(covered)paper=CreateImage("Back",paper,Palette.BarnDark,new(.055f,.04f),new(.945f,.96f),default,default).transform;
                    var symbol=new GameObject("Suit",typeof(RectTransform),typeof(CanvasRenderer),typeof(PlayingCardArt)).GetComponent<PlayingCardArt>();
                    symbol.transform.SetParent(paper,false);
                    SetRect(symbol.rectTransform,Vector2.zero,Vector2.one,default,default);
                    symbol.raycastTarget=false;symbol.suit=covered?-1:suit;symbol.color=ink;
                    if(covered)
                    {
                        FieldText(paper,"Seal",37,Ochre,.12f,.28f,.88f,.72f,TextAnchor.MiddleCenter).text="21";
                        continue;
                    }
                    string rank="A23456789TJQK"[c%13].ToString().Replace("T","10");
                    FieldText(paper,"Rank",rank=="10"?29:35,ink,0,.69f,.41f,.99f,TextAnchor.MiddleCenter).text=rank;
                    var lower=FieldText(paper,"Rank",rank=="10"?29:35,ink,.59f,.01f,1,.31f,TextAnchor.MiddleCenter);
                    lower.text=rank;lower.transform.localRotation=Quaternion.Euler(0,0,180);
                }
            }
            Show(dealerCards,.555f,handLive);Show(playerCards,.062f,false);
            shownPlayer=playerCards.Count;shownHouse=dealerCards.Count;
        }
    }
}
