using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class WorkshopDisplay : MonoBehaviour
    {
        void Start() => GameManager.Instance.Player.StockWorkshop(transform);
    }
}
