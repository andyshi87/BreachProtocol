using UnityEngine;

namespace BreachProtocol
{
    public enum HitZoneType
    {
        Torso = 0,
        Head = 1,
        Limb = 2
    }

    public struct DamageInfo
    {
        public Team SourceTeam;
        public PlayerController PlayerSource;
        public float Amount;
        public Vector3 Point;
        public Vector3 Direction;
        public HitZoneType HitZone;
        public string SourceName;
        public bool FromAbility;
        public bool FirstBurst;
    }

    public interface IDamageable
    {
        Team Team { get; }
        bool IsAlive { get; }
        Transform AimTransform { get; }
        float ReceiveDamage(in DamageInfo info);
    }

    // 所有伤害先在统一入口做存活与阵营判定，再交给目标扣除护盾或生命。
    public static class DamageSystem
    {
        public static float Apply(IDamageable target, in DamageInfo info)
        {
            if (target == null || !target.IsAlive)
                return 0f;
            if (target.Team == info.SourceTeam)
                return 0f;

            bool wasAlive = target.IsAlive;
            float applied = target.ReceiveDamage(in info);
            if (applied <= 0f || info.PlayerSource == null)
                return applied;

            info.PlayerSource.OnDealtDamage(target, applied, in info);
            if (wasAlive && !target.IsAlive)
                info.PlayerSource.OnKilledTarget(target, in info);
            return applied;
        }
    }
}
