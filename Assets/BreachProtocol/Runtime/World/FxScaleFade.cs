using UnityEngine;

namespace BreachProtocol
{
    public sealed class FxScaleFade : MonoBehaviour
    {
        private Vector3 _startScale;
        private Vector3 _endScale;
        private float _lifetime;
        private float _remaining;

        public void Init(Vector3 startScale, Vector3 endScale, float lifetime)
        {
            _startScale = startScale;
            _endScale = endScale;
            _lifetime = Mathf.Max(0.01f, lifetime);
            _remaining = _lifetime;
            transform.localScale = _startScale;
        }

        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            float t = 1f - Mathf.Clamp01(_remaining / _lifetime);
            transform.localScale = Vector3.Lerp(_startScale, _endScale, t * t);
        }
    }
}
