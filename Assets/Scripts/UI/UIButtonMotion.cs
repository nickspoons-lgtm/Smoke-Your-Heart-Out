using UnityEngine;
using UnityEngine.EventSystems;

namespace SmokeYourHeartOut
{
    public sealed class UIButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 _target = Vector3.one;

        private void OnEnable()
        {
            transform.localScale = Vector3.one;
            _target = Vector3.one;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _target, Time.unscaledDeltaTime * 18f);
        }

        public void OnPointerEnter(PointerEventData eventData) => _target = Vector3.one * 1.025f;
        public void OnPointerExit(PointerEventData eventData) => _target = Vector3.one;
        public void OnPointerDown(PointerEventData eventData) => _target = Vector3.one * .965f;
        public void OnPointerUp(PointerEventData eventData) => _target = Vector3.one * 1.025f;
    }
}
