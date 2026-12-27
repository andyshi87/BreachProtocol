using UnityEngine;

namespace BreachProtocol
{
    public sealed class FxShard : MonoBehaviour
    {
        private Vector3 _velocity;
        private Vector3 _spin;
        private float _gravity;
        private float _lifetime;
        private float _remaining;
        private Vector3 _baseScale;

        public void Init(Vector3 velocity, Vector3 spin, float gravity, float lifetime, float scale)
        {
            _velocity = velocity;
            _spin = spin;
            _gravity = gravity;
            _lifetime = Mathf.Max(0.05f, lifetime);
            _remaining = _lifetime;
            _baseScale = Vector3.one * scale;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _remaining -= deltaTime;
            if (_remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            _velocity += Vector3.down * (9.81f * _gravity * deltaTime);
            transform.position += _velocity * deltaTime;
            transform.Rotate(_spin * deltaTime, Space.Self);
            float t = Mathf.Clamp01(_remaining / _lifetime);
            transform.localScale = _baseScale * Mathf.Lerp(0.25f, 1f, t);
        }
    }
}
