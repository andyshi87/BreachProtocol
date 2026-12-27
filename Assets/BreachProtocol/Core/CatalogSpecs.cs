using System;

namespace BreachProtocol.Core
{
    public enum HeroId
    {
        Pozhen = 0,
        Hunter = 1,
        Fortress = 2,
        Medic = 3
    }

    public enum AbilityKind
    {
        FlameGrenade,
        TacticalDash,
        Overload,
        PulseScan,
        ShockGrenade,
        HuntVision,
        DeployShield,
        GroundSlam,
        FortressForm,
        RegenPulse,
        HealingBeacon,
        LifeOverload
    }

    public enum EnemyKind
    {
        Assault = 0,
        Rifleman = 1,
        Heavy = 2,
        Boss = 3,
        FlameRaider = 4,
        FrostBruiser = 5,
        ShockStalker = 6
    }

    public enum AmmoMode
    {
        Standard = 0,
        InfiniteReserve = 1,
        InfiniteMagazine = 2
    }

    public enum ElementEffectKind
    {
        None = 0,
        Burn = 1,
        Chill = 2,
        Shock = 3
    }

    public enum BossPattern
    {
        Standard = 0,
        Breacher = 1,
        MoltenOverlord = 2,
        StormMarshal = 3,
        EclipseWarden = 4
    }

    [Serializable]
    public sealed class AbilitySpec
    {
        public AbilityKind Kind;
        public string DisplayName;
        public string Description;
        public float Cooldown;
        public float Duration;
        public float Radius;
        public float Speed;
        public float FuseDuration;
        public float Amount;
        public float SecondaryAmount;
        public float TertiaryAmount;
        public float SecondaryDuration;
        public float SlowFraction;
        public float ReloadMultiplier = 1f;
        public float DamageReduction;
        public float FireRateMultiplier = 1f;
        public float CooldownRecoveryMultiplier = 1f;
        public float FlatCooldownRefund;
        public float HeadshotBonusMultiplier = 1f;
        public float AdsMoveMultiplier = 1f;
        public float ShieldDurability;
        public float PlacementDistance;
        public float MaximumPlacementDistance;
        public float MaximumHeightDifference;
    }

    [Serializable]
    public sealed class HeroSpec
    {
        public HeroId Id;
        public string DisplayName;
        public string Role;
        public float MaxHealth;
        public float MaxShield;
        public float MoveSpeedMultiplier = 1f;
        public string PassiveName;
        public string PassiveDescription;
        public float PassiveReloadMultiplier = 1f;
        public float PassiveFlatCooldownRefund;
        public float PassiveKillWindow;
        public float PassiveShieldDelay;
        public float PassiveShieldRegenPerSecond;
        public float PassiveHealthDelay;
        public float PassiveHealthRegenPerSecond;
        public AbilitySpec Q;
        public AbilitySpec E;
        public AbilitySpec X;
    }

    [Serializable]
    public sealed class EnemySpec
    {
        public EnemyKind Kind;
        public BossPattern BossPattern;
        public string DisplayName;
        public float MaxHealth;
        public float MoveSpeed;
        public int BurstCount;
        public float DamagePerShot;
        public float BurstSpacing;
        public float BurstInterval;
        public float PreferredMinRange;
        public float PreferredMaxRange;
        public float WindupDuration;
        public float FirstBurstSpreadDegrees;
        public float RegularSpreadDegrees;
        public float ReactionMin;
        public float ReactionMax;
        public float VisionRange = 45f;
        public float VisionHalfAngle = 70f;
        public EliteAffix Elite;
        public bool IsMelee;
        public ElementEffectKind Element;
        public float MeleeRange;
        public float MeleeHalfAngle;
        public float ElementDps;
        public float ElementDuration;
        public float ElementSlowFraction;
        public float LungeSpeed;
        public float LungeDuration;

        /// <summary>值类型与字符串全量拷贝，后续给敌人配置加新字段时只需同步维护这里。</summary>
        public EnemySpec Clone()
        {
            return new EnemySpec
            {
                Kind = Kind,
                BossPattern = BossPattern,
                DisplayName = DisplayName,
                MaxHealth = MaxHealth,
                MoveSpeed = MoveSpeed,
                BurstCount = BurstCount,
                DamagePerShot = DamagePerShot,
                BurstSpacing = BurstSpacing,
                BurstInterval = BurstInterval,
                PreferredMinRange = PreferredMinRange,
                PreferredMaxRange = PreferredMaxRange,
                WindupDuration = WindupDuration,
                FirstBurstSpreadDegrees = FirstBurstSpreadDegrees,
                RegularSpreadDegrees = RegularSpreadDegrees,
                ReactionMin = ReactionMin,
                ReactionMax = ReactionMax,
                VisionRange = VisionRange,
                VisionHalfAngle = VisionHalfAngle,
                Elite = Elite,
                IsMelee = IsMelee,
                Element = Element,
                MeleeRange = MeleeRange,
                MeleeHalfAngle = MeleeHalfAngle,
                ElementDps = ElementDps,
                ElementDuration = ElementDuration,
                ElementSlowFraction = ElementSlowFraction,
                LungeSpeed = LungeSpeed,
                LungeDuration = LungeDuration
            };
        }

        public bool IsBoss => Kind == EnemyKind.Boss;
        public bool IsElite => Elite != EliteAffix.None;
        public bool IsElementalMelee => IsMelee && Element != ElementEffectKind.None;
        public bool IsStormMarshal => IsBoss && BossPattern == BossPattern.StormMarshal;
        public bool IsEclipseWarden => IsBoss && BossPattern == BossPattern.EclipseWarden;
    }

    [Serializable]
    public sealed class WaveEntrySpec
    {
        public EnemyKind Kind;
        public int Count;
    }

    [Serializable]
    public sealed class WaveSpec
    {
        public int Index;
        public WaveEntrySpec[] Entries;
        public float PreparationSeconds = 3f;
        public float WarningSeconds = 1.5f;

        public int TotalEnemies
        {
            get
            {
                int total = 0;
                if (Entries != null)
                    for (int i = 0; i < Entries.Length; i++)
                        total += Entries[i].Count;
                return total;
            }
        }
    }

    public static class GameRules
    {
        public const float WalkSpeed = 5.5f;
        public const float SprintSpeed = 7.5f;
        public const float AdsSpeed = 3.2f;
        public const float CrouchSpeed = 2.8f;
        public const float JumpHeight = 1.1f;
        public const float Gravity = 24f;
        public const float PitchLimit = 89f;
        public const float BaseHorizontalFov = 90f;
        public const float MinimumHorizontalFov = 70f;
        public const float MaximumHorizontalFov = 110f;
        public const float AdsFovScale = 0.65f;
        public const float AdsSensitivityScale = 1f;
        public const float RecoilResetDelay = 0.4f;
        public const float ArenaBaseLengthX = 40f;
        public const float ArenaBaseWidthZ = 36f;
        public const float ArenaScaleX = 1.35f;
        public const float ArenaScaleZ = 1.25f;
        public const float ArenaLengthX = ArenaBaseLengthX * ArenaScaleX;
        public const float ArenaWidthZ = ArenaBaseWidthZ * ArenaScaleZ;
        public const float PlayableHalfExtentX = 26.3f;
        public const float PlayableHalfExtentZ = 21.8f;
        public const float MaxPlayableHeight = 6f;
        public const float MaximumEnemiesOnField = 6f;
        public const float MinimumSpawnDistance = 15f;
        public const float EnemyVisionInterval = 0.2f;
        public const float EnemyRepathInterval = 0.35f;
        public const int MedicPickupHeal = 40;
        public const float BeaconHealPerSecond = 15f;
        public const float FortressShieldRegenPerSecond = 20f;
        public const float MedicPassiveHealPerSecond = 20f;
    }
}
