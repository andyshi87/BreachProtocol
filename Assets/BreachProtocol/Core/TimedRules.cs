using System;

namespace BreachProtocol.Core
{
    public sealed class FireScheduler
    {
        private const double Tolerance = 1e-7;
        private double _clock;
        private double _nextShotAt;
        private bool _held;

        public int ShotIndex { get; private set; }

        public void Reset()
        {
            _clock = 0d;
            _nextShotAt = 0d;
            _held = false;
            ShotIndex = 0;
        }

        public void Release()
        {
            _held = false;
        }

        public void ResetCadence()
        {
            _nextShotAt = _clock;
        }

        public int Advance(float deltaTime, bool triggerHeld, float shotsPerSecond, int shotLimit = 64)
        {
            if (deltaTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (shotsPerSecond <= 0f || shotLimit <= 0)
                return 0;

            if (!triggerHeld)
            {
                _held = false;
                _clock += deltaTime;
                return 0;
            }

            if (!_held)
            {
                _held = true;
                _nextShotAt = _clock;
            }

            _clock += deltaTime;
            double interval = 1.0 / shotsPerSecond;
            int shots = 0;
            while (_nextShotAt <= _clock + Tolerance && shots < shotLimit)
            {
                shots++;
                ShotIndex++;
                _nextShotAt += interval;
            }

            if (shots == shotLimit && _nextShotAt <= _clock)
                _nextShotAt = _clock + interval;
            return shots;
        }
    }

    public sealed class CooldownTimer
    {
        public float Duration { get; private set; }
        public float Remaining { get; private set; }
        public bool Ready => Remaining <= 0f;
        public float Normalized => Duration <= 0f ? 0f : Math.Max(0f, Math.Min(1f, Remaining / Duration));

        public void Start(float duration)
        {
            Duration = Math.Max(0f, duration);
            Remaining = Duration;
        }

        public void Tick(float deltaTime, float recoveryRate = 1f)
        {
            if (Remaining <= 0f || deltaTime <= 0f)
                return;
            Remaining = Math.Max(0f, Remaining - deltaTime * Math.Max(0f, recoveryRate));
        }

        public void Reduce(float seconds)
        {
            Remaining = Math.Max(0f, Remaining - Math.Max(0f, seconds));
        }

        public void SetRemaining(float seconds, float duration)
        {
            Duration = Math.Max(0f, duration);
            Remaining = Math.Max(0f, Math.Min(Duration > 0f ? Duration : float.MaxValue, seconds));
        }

        public void Clear()
        {
            Duration = 0f;
            Remaining = 0f;
        }
    }

    public sealed class AbilityClock
    {
        public const float ChargePerDamage = 0.08f;
        public const float ChargePerKill = 15f;
        public const float ChargePerSecondAlive = 0.8f;
        public const float MaximumUltimateCharge = 100f;

        public readonly CooldownTimer Q = new CooldownTimer();
        public readonly CooldownTimer E = new CooldownTimer();

        public float UltimateCharge { get; private set; }
        public bool UltimateActive { get; private set; }

        public void Tick(float deltaTime, float qRecoveryRate = 1f, float eRecoveryRate = 1f, bool alive = true)
        {
            Q.Tick(deltaTime, qRecoveryRate);
            E.Tick(deltaTime, eRecoveryRate);
            if (alive && !UltimateActive && deltaTime > 0f)
                UltimateCharge = Math.Min(MaximumUltimateCharge, UltimateCharge + ChargePerSecondAlive * deltaTime);
        }

        public void AddEffectiveDamage(float effectiveDamage)
        {
            if (UltimateActive || effectiveDamage <= 0f)
                return;
            UltimateCharge = Math.Min(MaximumUltimateCharge, UltimateCharge + effectiveDamage * ChargePerDamage);
        }

        public void AddKill()
        {
            if (UltimateActive)
                return;
            UltimateCharge = Math.Min(MaximumUltimateCharge, UltimateCharge + ChargePerKill);
        }

        public bool TryUseUltimate()
        {
            if (UltimateActive || UltimateCharge < MaximumUltimateCharge - 0.0001f)
                return false;
            UltimateCharge = 0f;
            UltimateActive = true;
            return true;
        }

        public void EndUltimate()
        {
            UltimateActive = false;
        }

        public void ForceUltimateActive()
        {
            UltimateCharge = 0f;
            UltimateActive = true;
        }

        public void SetUltimateCharge(float charge)
        {
            UltimateCharge = Math.Max(0f, Math.Min(MaximumUltimateCharge, charge));
        }

        public void Reset()
        {
            Q.Clear();
            E.Clear();
            UltimateCharge = 0f;
            UltimateActive = false;
        }
    }

    public sealed class WaveFlowClock
    {
        public float Remaining { get; private set; }
        public bool Running { get; private set; }

        public void Start(float duration)
        {
            Remaining = Math.Max(0f, duration);
            Running = true;
        }

        public bool Tick(float deltaTime)
        {
            if (!Running)
                return false;
            Remaining -= Math.Max(0f, deltaTime);
            if (Remaining > 0.0001f)
                return false;
            Remaining = 0f;
            Running = false;
            return true;
        }

        public void Clear()
        {
            Remaining = 0f;
            Running = false;
        }
    }
}
