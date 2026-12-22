using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class WorkshopDisplay : MonoBehaviour
    {
        private PressView _press;
        private FirstPersonFarmer _player;

        private void Start()
        {
            _player=GameManager.Instance.Player;
            _player.StockWorkshop(transform);
            _press=new PressView(transform);
            _press.Root.localScale=Vector3.one*1.55f;
            _press.Root.gameObject.SetActive(true);
            Demonstrate(0);
        }

        private void Demonstrate(float cycle)
        {
            _press.Animate(cycle,0);
            _press.Root.localPosition=new(-2.12f,1.656f,-.18f);
            _press.Root.localRotation=Quaternion.identity;
        }

        private void Update()
        {
            if ((_player.transform.position-transform.position).sqrMagnitude>625) return;
            Demonstrate(Mathf.Clamp01((Time.time%8-1)/3.4f));
        }

        private void OnDestroy() => _press?.Dispose();
    }
}
