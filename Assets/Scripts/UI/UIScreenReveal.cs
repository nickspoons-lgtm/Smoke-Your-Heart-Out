using UnityEngine;

namespace SmokeYourHeartOut
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIScreenReveal : MonoBehaviour
    {
        private CanvasGroup _group;
        private Vector3 _homePosition;
        private float _duration = .28f;
        private float _verticalOffset = -18f;
        private float _startScale = .975f;
        private float _elapsed;
        private bool _configured;

        public void Configure(string screenName)
        {
            _group = GetComponent<CanvasGroup>();
            _homePosition = transform.localPosition;
            switch (screenName)
            {
                case "Title Screen": _duration = .52f; _verticalOffset = -24f; _startScale = .985f; break;
                case "Gameplay HUD": _duration = .3f; _verticalOffset = -10f; _startScale = .992f; break;
                case "Farm Supply": _duration = .34f; _verticalOffset = -34f; _startScale = .955f; break;
                case "Pause Menu": _duration = .26f; _verticalOffset = -20f; _startScale = .965f; break;
                case "Raid Ending": _duration = .58f; _verticalOffset = -38f; _startScale = .94f; break;
            }
            _configured = true;
            BeginReveal();
        }

        private void Awake() => _group = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            if (_configured) BeginReveal();
        }

        private void BeginReveal()
        {
            _elapsed = 0f;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            transform.localPosition = _homePosition + Vector3.up * _verticalOffset;
            transform.localScale = Vector3.one * _startScale;
        }

        private void Update()
        {
            if (_elapsed >= _duration) return;
            _elapsed = Mathf.Min(_duration, _elapsed + Time.unscaledDeltaTime);
            float p = Mathf.Clamp01(_elapsed / Mathf.Max(.001f, _duration));
            float fade = 1f - Mathf.Pow(1f - p, 3f);
            float settle = EaseOutBack(p);
            _group.alpha = fade;
            transform.localPosition = Vector3.LerpUnclamped(_homePosition + Vector3.up * _verticalOffset, _homePosition, settle);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(_startScale, 1f, settle);
            bool ready = p >= .72f;
            _group.blocksRaycasts = ready;
            _group.interactable = ready;
        }

        private static float EaseOutBack(float value)
        {
            const float overshoot = 1.70158f;
            float x = value - 1f;
            return 1f + (overshoot + 1f) * x * x * x + overshoot * x * x;
        }
    }
}
