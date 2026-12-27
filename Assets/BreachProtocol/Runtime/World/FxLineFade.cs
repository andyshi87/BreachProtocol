using UnityEngine;

namespace BreachProtocol
{
    public sealed class FxLineFade : MonoBehaviour
    {
        private LineRenderer _line;
        private Color _color;
        private float _lifetime;
        private float _remaining;
        private float _startScale;
        private float _endScale;

        public void Init(LineRenderer line, Color color, float lifetime, float startScale, float endScale)
        {
            _line = line;
            _color = color;
            _lifetime = Mathf.Max(0.01f, lifetime);
            _remaining = _lifetime;
            _startScale = startScale;
            _endScale = endScale;
            Apply(0f);
        }

        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            Apply(1f - Mathf.Clamp01(_remaining / _lifetime));
        }

        private void Apply(float t)
        {
            float eased = 1f - (1f - t) * (1f - t);
            float scale = Mathf.Lerp(_startScale, _endScale, eased);
            transform.localScale = new Vector3(scale, 1f, scale);
            float alpha = 1f - t * t;
            if (_line)
            {
                _line.startColor = new Color(_color.r, _color.g, _color.b, _color.a * alpha);
                _line.endColor = new Color(_color.r, _color.g, _color.b, _color.a * alpha * 0.4f);
            }
        }
    }
}
