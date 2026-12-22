using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // The whole entry can be inspected, even when its price button is disabled.
    // Only the actual price button can spend the player's balance.
    public sealed class SupplyRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        GameHUD ledger;
        Image paper;
        int index;
        public void Bind(GameHUD owner,int item)
        {
            ledger=owner;
            index=item;
            paper=GetComponent<Image>();
            paper.raycastTarget=true;
        }

        public void OnPointerEnter(PointerEventData e)=>ledger.InspectSupply(index);
        public void OnPointerExit(PointerEventData e)=>ledger.LeaveSupply(index);

        public void Highlight(bool on)
        {
            paper.color=on ? new Color32(239,163,39,56) : Color.clear;
        }
    }
}
