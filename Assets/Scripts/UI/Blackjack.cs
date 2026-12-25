using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        bool blackjack,handLive,usingFriend,waitingFunds;
        bool Locked=>handLive || spinning || waitingFunds || jackpotPending;
        bool pendingHandResult;
        int Wallet=>usingFriend?GameManager.Instance.Coop.PartnerWallet:GameManager.Instance.Data.vibes;
        Button borrowButton,hit,stand;
        Text casinoTitle,instruction,stakeHelp;
        GameObject cardArea;
        bool holeDown;
        float seatAspect;
        float handsReady;
        CanvasGroup cardInput;
        string handSummary,handOutcome,settledBalance;
        void AnnounceHand()
        {
            if(!handLive && casinoTable)casinoTable.ResolveChips();
            handsReady=0;
            cardInput.interactable=true;
            instruction.text=handSummary;
            outcome.text=handOutcome;
            chips.text=settledBalance;
            if(pendingHandResult && !handLive)
            {
                pendingHandResult=false;
                RevealResult();
            }
        }
        // Keep the seat square to the cards and reserve the right-hand side for betting.
        void FrameHands(Camera cam)
        {
            seatAspect=cam.aspect;
            cam.ResetProjectionMatrix();
            var projection=cam.projectionMatrix;
            projection.m02=.46f;
            cam.projectionMatrix=projection;
        }
        Farmhouse casinoTable;
        Farmhand cardDealer;
        int shownPlayer,shownHouse;
        // Canvas axes are the player's right and away from the player.
        // Negative local Z rises above the felt, even when game time is paused.
        System.Collections.IEnumerator SlideCard(RectTransform face,float delay,GameObject back)
        {
            var end=face.localPosition;
            var tilt=face.localRotation;
            float start=Time.unscaledTime+delay;
            while(face && face.gameObject.activeInHierarchy)
            {
                if(Time.unscaledTime<start)
                {
                    face.localScale=Vector3.zero;
                    yield return null;
                    continue;
                }
                face.localScale=Vector3.one;
                float t=Mathf.Clamp01((Time.unscaledTime-start)/.39f);
                float u=1-(1-t)*(1-t);
                float roll=back?Mathf.SmoothStep(0,1,t):0;
                float arc=Mathf.Sin(Mathf.PI*roll);
                if(back)back.SetActive(roll<.5f);
                var from=back?end:new Vector3(423,278,-106);
                face.localPosition=Vector3.Lerp(from,end,u)+new Vector3(0,back?0:-49*Mathf.Sin(Mathf.PI*u),-72*arc);
                face.localRotation=tilt*Quaternion.Euler(0,roll<.5f?180*roll:180*(roll-1),back?0:-24*(1-u));
                if(t>=1)break;
                yield return null;
            }
        }

        GameObject CardBack(Transform face)
        {
            var sheet=CreateImage("Ivory border",face,Palette.Cream,Vector2.zero,Vector2.one,default,default);
            var paper=CreateImage("Back",sheet.transform,Palette.BarnDark,new(.055f,.04f),new(.945f,.96f),default,default).transform;
            SuitMark(paper,-1,Palette.Cream);
            FieldText(paper,"Seal",37,Ochre,.12f,.28f,.88f,.72f,TextAnchor.MiddleCenter).text="21";
            return sheet.gameObject;
        }

        void SuitMark(Transform paper,int suit,Color ink,int rank=0)
        {
            var symbol=new GameObject("Suit",typeof(RectTransform),typeof(CanvasRenderer),typeof(PlayingCardArt)).GetComponent<PlayingCardArt>();
            symbol.transform.SetParent(paper,false);
            SetRect(symbol.rectTransform,Vector2.zero,Vector2.one,default,default);
            symbol.raycastTarget=false;symbol.suit=suit;symbol.rank=rank;symbol.color=ink;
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
                if(!handLive || handsReady>0)return;
                playerCards.Add(shoe[drawn++]);
                int total=Total(playerCards);
                if(total>21)EndHand(-1,"Bust");
                else if(total==21)Stand();
                else RefreshCards();
            });
            stand.onClick.AddListener(Stand);
            cardInput=panel.gameObject.AddComponent<CanvasGroup>();
            cardArea=new GameObject("High Meadow hands",typeof(RectTransform),typeof(Canvas));
            var cloth=cardArea.GetComponent<Canvas>();
            cloth.renderMode=RenderMode.WorldSpace;
            var layout=(RectTransform)cardArea.transform;
            layout.SetParent(GameManager.Instance.transform,false);
            layout.sizeDelta=new(1000,600);
            layout.localScale=Vector3.one*.00186f;
            layout.SetPositionAndRotation(Farmhouse.CardTable+new Vector3(.28f,.013f,0),Quaternion.Euler(90,270,0));
            cardArea.SetActive(false);
        }

        void StartWager()
        {
            if(handsReady>0 || Locked || !PlayingRoulette || (!blackjack && choice<0) || stake<1 || stake>Limit(Wallet))return;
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
                if(resultBadge)resultBadge.gameObject.SetActive(false);
                if(blackjack)Deal();else SpinWheel();
            }
            if(!usingFriend){Funded(true);return;}
            waitingFunds=true;RefreshRoulette();
            g.Coop.Borrow(stake,Funded);
        }

        internal static int Total(List<int> cards)=>Total(cards,out _);

        static int Total(List<int> cards,out bool soft)
        {
            int sum=0;bool ace=false;
            foreach(int card in cards)
            {
                int rank=card%13+1;
                sum+=Mathf.Min(rank,10);
                ace|=rank==1;
            }
            soft=ace && sum<=11;
            return soft?sum+10:sum;
        }

        const string EmptyHand="Your hand   —        Dealer   —";

        string ScoreLine()
        {
            if(playerCards.Count==0)return EmptyHand;
            int value=Total(playerCards,out bool soft);
            string mine=handLive && soft?$"{value-10} or {value}":value.ToString();
            if(!handLive)return $"Your hand   {mine}        Dealer   {Total(dealerCards)}";
            int up=dealerCards[0]%13+1;
            string visible=up==1?"A":Mathf.Min(up,10).ToString();
            return $"Your hand   {mine}        Dealer shows   {visible}";
        }

        void Deal()
        {
            var g=GameManager.Instance;
            if(casinoTable)casinoTable.PlaceChips(stake);
            if(!usingFriend)g.Data.vibes-=stake;
            g.Notify();g.SaveNow();
            shownPlayer=shownHouse=0;holeDown=false;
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
            if(!handLive || handsReady>0)return;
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
            roundVerdict=verdict;
            roundAmount=verdict<0?-stake:profit;
            pendingHandResult=true;
            if(casinoTable)casinoTable.QueueChips(verdict,(int)profit);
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
            if(!handLive && settlement=="")
            {
                if(casinoTable)casinoTable.ClearChips();
                playerCards.Clear();dealerCards.Clear();
                shownPlayer=shownHouse=0;
                holeDown=false;
            }
            hit.interactable=stand.interactable=handLive;
            odds.text="Blackjack pays 3 to 2   /   Wins pay 1 to 1";
            outcome.text=handLive?"Hit for a card or stand to finish":settlement!=""?settlement:Wallet<1?"Earn some vibes on the farm first.":stake<1 || stake>Limit(Wallet)?"Choose a valid stake.":"Set a bet, then deal";
            foreach(var face in faces)Destroy(face);
            faces.Clear();
            bool initial=shownHouse==0 && shownPlayer==0;
            if(cardDealer && (dealerCards.Count>shownHouse || playerCards.Count>shownPlayer))
                cardDealer.DealStarted=Time.unscaledTime;
            bool reveal=holeDown && !handLive;
            holeDown=handLive;
            handSummary=ScoreLine();
            void Show(List<int> cards,float y,bool hide)
            {
                float gap=Mathf.Min(.147f,.625f/Mathf.Max(1,cards.Count-1));
                for(int i=0;i<cards.Count;i++)
                {
                    int c=cards[i],suit=c/13;
                    bool covered=hide && i==1;
                    float x=.5f+gap*(i-(cards.Count-1)*.5f);
                    var face=CreatePanel("Playing card",cardArea.transform,Palette.Cream,new(x-.052f,y),new(x+.052f,y+.254f),default,default);
                    faces.Add(face);
                    bool house=cards==dealerCards;
                    var rect=(RectTransform)face.transform;
                    var shade=face.GetComponent<Shadow>();
                    shade.effectColor=new Color(.035f,.018f,.008f,.64f);
                    shade.effectDistance=new Vector2(2,-4);
                    rect.localPosition+=Vector3.back*i*.65f;
                    rect.localRotation=Quaternion.Euler(0,0,(i-(cards.Count-1)*.5f)*-2.25f);
                    bool flip=reveal && house && i==1;
                    if(i>=(house?shownHouse:shownPlayer))
                        StartCoroutine(SlideCard(rect,initial?(i*2+(house?1:0))*.138f:house?.32f+(i-2)*.19f:0,null));
                    if(covered){CardBack(rect);continue;}
                    Color ink=suit<2?Palette.BarnDark:Palette.Ink;
                    Transform paper=face.transform;
                    SuitMark(paper,suit,ink,c%13+1);
                    string rank="A23456789TJQK"[c%13].ToString().Replace("T","10");
                    FieldText(paper,"Rank",rank=="10"?29:35,ink,0,.734f,.361f,1,TextAnchor.MiddleCenter).text=rank;
                    var lower=FieldText(paper,"Rank",rank=="10"?29:35,ink,.639f,0,1,.266f,TextAnchor.MiddleCenter);
                    lower.text=rank;lower.transform.localRotation=Quaternion.Euler(0,0,180);
                    if(flip)StartCoroutine(SlideCard(rect,0,CardBack(rect)));
                }
            }
            Show(dealerCards,.669f,handLive);Show(playerCards,.243f,false);
            handOutcome=outcome.text;
            settledBalance=chips.text;
            float duration=initial?.82f:reveal?.39f:0;
            if(playerCards.Count>shownPlayer)duration=Mathf.Max(duration,.39f);
            if(dealerCards.Count>2 && dealerCards.Count>shownHouse)
                duration=Mathf.Max(duration,.71f+.19f*(dealerCards.Count-3));
            shownPlayer=playerCards.Count;shownHouse=dealerCards.Count;
            if(duration==0 || playerCards.Count==0){AnnounceHand();return;}
            // The wager is settled immediately, but the result follows the last card.
            handsReady=Time.unscaledTime+duration;
            cardInput.interactable=false;
            instruction.text=initial?EmptyHand:reveal?"Revealing dealer cards…":"Drawing your card…";
            outcome.text=initial?"Dealing":reveal?"Dealer’s turn":"Drawing";
            if(!handLive)chips.text="";
        }
    }
}
