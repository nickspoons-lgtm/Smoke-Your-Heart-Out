using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class HorizonDrift : MonoBehaviour
    {
        private Vector3 _home;
        private float _phase, _speed, _span;

        public void Initialize(float phase, float speed, float span)
        {
            _home = transform.position;
            _phase = phase; _speed = speed; _span = span;
        }

        private void Update()
        {
            float wave = Time.time * _speed + _phase;
            transform.position = _home + Vector3.right * (Mathf.Sin(wave) * _span) + Vector3.up * (Mathf.Sin(wave * .63f) * .22f);
            transform.rotation = Quaternion.Euler(0f, Mathf.Sin(wave * .41f) * 1.5f, Mathf.Sin(wave * .77f) * .4f);
        }
    }
}
