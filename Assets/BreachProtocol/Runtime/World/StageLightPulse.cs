using UnityEngine;

namespace BreachProtocol
{
    /// <summary>只给少量主题重点光做低频呼吸，避免全场景灯带同时闪烁。</summary>
    public sealed class StageLightPulse : MonoBehaviour
    {
        private Light _target;
        private float _baseIntensity;
        private float _amplitude;
        private float _speed;
        private float _phase;

        public void Initialize(Light target, float baseIntensity, float amplitude = 0.12f,
            float speed = 0.85f, float phase = 0f)
        {
            _target = target;
            _baseIntensity = baseIntensity;
            _amplitude = Mathf.Clamp(amplitude, 0f, 0.35f);
            _speed = Mathf.Max(0.05f, speed);
            _phase = phase;
            Apply(0f);
        }

        private void Update()
        {
            if (_target)
                Apply(Time.time);
        }

        private void Apply(float time)
        {
            if (_target)
                _target.intensity = _baseIntensity * (1f + Mathf.Sin(time * _speed + _phase) * _amplitude);
        }
    }
}
