namespace BreachProtocol.Core
{
    public static class DefaultCatalog
    {
        public static WeaponSpec[] Weapons()
        {
            return new[] { WeaponSpec.R7(), WeaponSpec.P9(), WeaponSpec.S12(), WeaponSpec.V4(), WeaponSpec.AWM() };
        }

        public static HeroSpec[] Heroes()
        {
            return new[]
            {
                CreatePozhen(),
                CreateHunter(),
                CreateFortress(),
                CreateMedic()
            };
        }

        private static HeroSpec CreatePozhen()
        {
            return new HeroSpec
            {
                Id = HeroId.Pozhen,
                DisplayName = "破阵",
                Role = "突击位",
                MaxHealth = 175f,
                MaxShield = 0f,
                MoveSpeedMultiplier = 1f,
                PassiveName = "连破",
                PassiveDescription = "击杀后 3 秒内换弹缩短 25%、Q/E 冷却各减 1.5 秒，并立刻恢复 14 点生命。",
                PassiveReloadMultiplier = 0.75f,
                PassiveFlatCooldownRefund = 1.5f,
                PassiveKillWindow = 3f,
                Q = new AbilitySpec
                {
                    Kind = AbilityKind.FlameGrenade,
                    DisplayName = "爆燃弹",
                    Description = "发射 22m/s 弹体，命中或 0.9 秒后爆炸。半径 4m，中心 80、2m 处 55、边缘 35，不伤自己。",
                    Cooldown = 10f,
                    Speed = 22f,
                    FuseDuration = 0.9f,
                    Radius = 4f,
                    Amount = 80f,
                    SecondaryAmount = 55f,
                    TertiaryAmount = 35f
                },
                E = new AbilitySpec
                {
                    Kind = AbilityKind.TacticalDash,
                    DisplayName = "战术突进",
                    Description = "0.2 秒内沿输入方向移动 6m，无输入则向前；期间减伤 30%。",
                    Cooldown = 6f,
                    Duration = 0.2f,
                    Amount = 6f,
                    DamageReduction = 0.3f
                },
                X = new AbilitySpec
                {
                    Kind = AbilityKind.Overload,
                    DisplayName = "超载",
                    Description = "10 秒内射速提高 25%，换弹耗时缩短 30%，后坐力降低 25%。",
                    Cooldown = 0f,
                    Duration = 10f,
                    FireRateMultiplier = 1.25f,
                    ReloadMultiplier = 0.7f,
                    Amount = 0.25f
                }
            };
        }

        private static HeroSpec CreateHunter()
        {
            return new HeroSpec
            {
                Id = HeroId.Hunter,
                DisplayName = "猎隼",
                Role = "侦察位",
                MaxHealth = 155f,
                MaxShield = 45f,
                MoveSpeedMultiplier = 1.08f,
                PassiveName = "轻装",
                PassiveDescription = "移动速度提高 8%，45 点轻量护盾在 4.5 秒未受伤后以每秒 22 点恢复。",
                PassiveShieldDelay = 4.5f,
                PassiveShieldRegenPerSecond = 22f,
                Q = new AbilitySpec
                {
                    Kind = AbilityKind.PulseScan,
                    DisplayName = "脉冲扫描",
                    Description = "扫描自身 25m 内敌人，穿墙标记 5 秒。",
                    Cooldown = 12f,
                    Radius = 25f,
                    Duration = 5f
                },
                E = new AbilitySpec
                {
                    Kind = AbilityKind.ShockGrenade,
                    DisplayName = "震荡雷",
                    Description = "发射 18m/s 弹体，命中或 0.8 秒后爆炸。5m 内敌人移速降低 35% 持续 3 秒，并打断开火。",
                    Cooldown = 11f,
                    Speed = 18f,
                    FuseDuration = 0.8f,
                    Radius = 5f,
                    SlowFraction = 0.35f,
                    SecondaryDuration = 3f
                },
                X = new AbilitySpec
                {
                    Kind = AbilityKind.HuntVision,
                    DisplayName = "猎杀视界",
                    Description = "8 秒内 35m 内敌人穿墙可见；两把枪爆头倍率再乘 1.5；开镜移速提高 20%。",
                    Cooldown = 0f,
                    Duration = 8f,
                    Radius = 35f,
                    HeadshotBonusMultiplier = 1.5f,
                    AdsMoveMultiplier = 1.2f
                }
            };
        }

        private static HeroSpec CreateFortress()
        {
            return new HeroSpec
            {
                Id = HeroId.Fortress,
                DisplayName = "堡垒",
                Role = "重装位",
                MaxHealth = 220f,
                MaxShield = 70f,
                MoveSpeedMultiplier = 0.9f,
                PassiveName = "重型护盾",
                PassiveDescription = "70 点护盾在 3.8 秒未受伤后以每秒 30 点恢复，生命上限 220。",
                PassiveShieldDelay = 3.8f,
                PassiveShieldRegenPerSecond = 30f,
                Q = new AbilitySpec
                {
                    Kind = AbilityKind.DeployShield,
                    DisplayName = "展开护盾",
                    Description = "在面前 2.4m 的合法地面放置宽 4m、高 2.2m 能量墙，持续 6 秒，耐久 400。挡敌方攻击，己方攻击可穿过。",
                    Cooldown = 14f,
                    Duration = 6f,
                    PlacementDistance = 2.4f,
                    ShieldDurability = 400f,
                    Amount = 4f,
                    SecondaryAmount = 2.2f,
                    TertiaryAmount = 0.2f
                },
                E = new AbilitySpec
                {
                    Kind = AbilityKind.GroundSlam,
                    DisplayName = "震地重踏",
                    Description = "对自身 4m 内、高低差不超过 1.5m 的敌人造成 45 伤害并减速 30%，持续 2 秒。",
                    Cooldown = 9f,
                    Radius = 4f,
                    Amount = 45f,
                    SlowFraction = 0.3f,
                    SecondaryDuration = 2f,
                    MaximumHeightDifference = 1.5f
                },
                X = new AbilitySpec
                {
                    Kind = AbilityKind.FortressForm,
                    DisplayName = "堡垒形态",
                    Description = "10 秒内获得 150 点临时护盾，受到伤害降低 20%，Q 冷却恢复速度翻倍。",
                    Cooldown = 0f,
                    Duration = 10f,
                    Amount = 150f,
                    DamageReduction = 0.2f,
                    CooldownRecoveryMultiplier = 2f
                }
            };
        }

        private static HeroSpec CreateMedic()
        {
            return new HeroSpec
            {
                Id = HeroId.Medic,
                DisplayName = "灵医",
                Role = "支援位",
                MaxHealth = 150f,
                MaxShield = 0f,
                MoveSpeedMultiplier = 1f,
                PassiveName = "战地恢复",
                PassiveDescription = "4 秒未受伤后每秒恢复 22 点生命，每波清场回复比例提高，医疗技能不变。",
                PassiveHealthDelay = 4f,
                PassiveHealthRegenPerSecond = 22f,
                Q = new AbilitySpec
                {
                    Kind = AbilityKind.RegenPulse,
                    DisplayName = "再生脉冲",
                    Description = "立刻恢复 30 点生命值，随后 3 秒共恢复 30 点。",
                    Cooldown = 11f,
                    Duration = 3f,
                    Amount = 30f,
                    SecondaryAmount = 30f
                },
                E = new AbilitySpec
                {
                    Kind = AbilityKind.HealingBeacon,
                    DisplayName = "治疗信标",
                    Description = "在面前 2 到 6m 的合法地面放置持续 8 秒的信标，5m 内每秒恢复 15 点生命值，最多存在 1 个。",
                    Cooldown = 16f,
                    Duration = 8f,
                    Radius = 5f,
                    PlacementDistance = 2f,
                    MaximumPlacementDistance = 6f,
                    Amount = 15f
                },
                X = new AbilitySpec
                {
                    Kind = AbilityKind.LifeOverload,
                    DisplayName = "生命超载",
                    Description = "10 秒内自身获得 100 点临时生命，6m 内友军获得 50 点；换弹耗时缩短 25%，Q 冷却恢复速度提高 50%。",
                    Cooldown = 0f,
                    Duration = 10f,
                    Radius = 6f,
                    Amount = 100f,
                    SecondaryAmount = 50f,
                    ReloadMultiplier = 0.75f,
                    CooldownRecoveryMultiplier = 1.5f
                }
            };
        }

        public static EnemySpec[] Enemies()
        {
            return new[]
            {
                new EnemySpec
                {
                    Kind = EnemyKind.Assault,
                    DisplayName = "突击兵",
                    MaxHealth = 80f,
                    MoveSpeed = 4.8f,
                    BurstCount = 3,
                    DamagePerShot = 8f,
                    BurstSpacing = 0.1f,
                    BurstInterval = 1.3f,
                    PreferredMinRange = 8f,
                    PreferredMaxRange = 15f,
                    ReactionMin = 0.65f,
                    ReactionMax = 1.00f,
                    FirstBurstSpreadDegrees = 4.5f,
                    RegularSpreadDegrees = 2f
                },
                new EnemySpec
                {
                    Kind = EnemyKind.Rifleman,
                    DisplayName = "步枪兵",
                    MaxHealth = 120f,
                    MoveSpeed = 3.6f,
                    BurstCount = 3,
                    DamagePerShot = 10f,
                    BurstSpacing = 0.11f,
                    BurstInterval = 1.6f,
                    PreferredMinRange = 12f,
                    PreferredMaxRange = 24f,
                    ReactionMin = 0.80f,
                    ReactionMax = 1.20f,
                    FirstBurstSpreadDegrees = 4f,
                    RegularSpreadDegrees = 1.7f
                },
                new EnemySpec
                {
                    Kind = EnemyKind.Heavy,
                    DisplayName = "重装兵",
                    MaxHealth = 300f,
                    MoveSpeed = 2.6f,
                    BurstCount = 5,
                    DamagePerShot = 9f,
                    BurstSpacing = 0.1f,
                    BurstInterval = 2.4f,
                    PreferredMinRange = 6f,
                    PreferredMaxRange = 14f,
                    WindupDuration = 0.8f,
                    ReactionMin = 0.95f,
                    ReactionMax = 1.35f,
                    FirstBurstSpreadDegrees = 3.5f,
                    RegularSpreadDegrees = 1.5f
                },
                new EnemySpec
                {
                    Kind = EnemyKind.Boss,
                    BossPattern = BossPattern.Standard,
                    DisplayName = "破城首领",
                    MaxHealth = 1100f,
                    MoveSpeed = 3.0f,
                    BurstCount = 7,
                    DamagePerShot = 8.5f,
                    BurstSpacing = 0.085f,
                    BurstInterval = 1.75f,
                    PreferredMinRange = 8f,
                    PreferredMaxRange = 22f,
                    WindupDuration = 1.05f,
                    FirstBurstSpreadDegrees = 4.8f,
                    RegularSpreadDegrees = 2.2f,
                    ReactionMin = 0.55f,
                    ReactionMax = 0.85f,
                    VisionRange = 60f,
                    VisionHalfAngle = 82f
                },
                CreateMeleeEnemy(EnemyKind.FlameRaider, "炽刃突袭兵", 115f, 6.4f, 22f,
                    1.85f, 2.9f, 0.68f, 1.6f, 62f, ElementEffectKind.Burn, 9f, 3f, 0f, 12.5f, 0.22f),
                CreateMeleeEnemy(EnemyKind.FrostBruiser, "霜甲重卫", 260f, 4.2f, 26f,
                    2.45f, 3.4f, 0.95f, 2.4f, 85f, ElementEffectKind.Chill, 0f, 3.2f, 0.38f, 0f, 0f),
                CreateMeleeEnemy(EnemyKind.ShockStalker, "雷影双刃", 135f, 6.8f, 17f,
                    1.9f, 2.75f, 0.52f, 1.45f, 70f, ElementEffectKind.Shock, 5f, 2.8f, 0.22f, 18f, 0.20f)
            };
        }

        private static EnemySpec CreateMeleeEnemy(EnemyKind kind, string name, float health, float speed,
            float damage, float interval, float range, float windup, float preferredMin, float halfAngle,
            ElementEffectKind element, float elementDps, float elementDuration, float slowFraction,
            float lungeSpeed, float lungeDuration)
        {
            return new EnemySpec
            {
                Kind = kind,
                DisplayName = name,
                MaxHealth = health,
                MoveSpeed = speed,
                BurstCount = 1,
                DamagePerShot = damage,
                BurstSpacing = 0.2f,
                BurstInterval = interval,
                PreferredMinRange = preferredMin,
                // 近战追击使用独立的贴身环绕逻辑，这里保留与近战距离一致的语义值。
                PreferredMaxRange = range,
                WindupDuration = windup,
                FirstBurstSpreadDegrees = 0f,
                RegularSpreadDegrees = 0f,
                ReactionMin = 0.35f,
                ReactionMax = 0.60f,
                VisionRange = 42f,
                VisionHalfAngle = 90f,
                IsMelee = true,
                Element = element,
                MeleeRange = range,
                MeleeHalfAngle = halfAngle,
                ElementDps = elementDps,
                ElementDuration = elementDuration,
                ElementSlowFraction = slowFraction,
                LungeSpeed = lungeSpeed,
                LungeDuration = lungeDuration
            };
        }

        public static WaveSpec[] Waves()
        {
            return new[]
            {
                Wave(1, Entry(EnemyKind.Assault, 4)),
                Wave(2, Entry(EnemyKind.Assault, 3), Entry(EnemyKind.Rifleman, 2)),
                Wave(3, Entry(EnemyKind.Rifleman, 3), Entry(EnemyKind.Heavy, 1), Entry(EnemyKind.FlameRaider, 1)),
                Wave(4, Entry(EnemyKind.Assault, 4), Entry(EnemyKind.Rifleman, 2), Entry(EnemyKind.FlameRaider, 2)),
                Wave(5, Entry(EnemyKind.Heavy, 1), Entry(EnemyKind.Rifleman, 3), Entry(EnemyKind.FrostBruiser, 1), Entry(EnemyKind.ShockStalker, 1))
            };
        }

        private static WaveEntrySpec Entry(EnemyKind kind, int count)
        {
            return new WaveEntrySpec { Kind = kind, Count = count };
        }

        private static WaveSpec Wave(int index, params WaveEntrySpec[] entries)
        {
            return new WaveSpec { Index = index, Entries = entries };
        }

        private static WaveSpec WaveTimed(int index, float preparationSeconds, float warningSeconds,
            params WaveEntrySpec[] entries)
        {
            return new WaveSpec
            {
                Index = index,
                Entries = entries,
                PreparationSeconds = preparationSeconds,
                WarningSeconds = warningSeconds
            };
        }

        public static CampaignSpec Campaign()
        {
            return new CampaignSpec
            {
                Id = "outer_ring_campaign",
                DisplayName = "外环破阵行动",
                BossInterval = 5,
                RepeatClearRewardMultiplier = 0.35f,
                Stages = new[]
                {
                    Layout(Stage(1, "外环接驳", "A-01", "确认干员武器与技能状态，清理接驳区的首批警戒单位。", 0.90f, 0.72f,
                        Reward(80, 4, 0),
                        WaveTimed(1, 5f, 2.0f, Entry(EnemyKind.Assault, 3)),
                        Wave(2, Entry(EnemyKind.Assault, 3), Entry(EnemyKind.Rifleman, 2))),
                        StageLayoutVariant.Standard, StageDeviceEffect.SupplyCache),
                    Layout(Stage(2, "冷却泵站", "A-02", "步枪兵开始组成交叉火力，利用掩体推进泵站走廊。", 1.00f, 0.95f,
                        Reward(95, 5, 0),
                        WaveTimed(1, 4f, 1.8f, Entry(EnemyKind.Assault, 3), Entry(EnemyKind.Rifleman, 2)),
                        Wave(2, Entry(EnemyKind.Rifleman, 3), Entry(EnemyKind.Assault, 2))),
                        StageLayoutVariant.Crossfire, StageDeviceEffect.JammerPulse),
                    Layout(Stage(3, "货运栈桥", "A-03", "重装单位首次进入战场，寻找其蓄力间隙集中输出。", 1.10f, 1.10f,
                        Reward(110, 6, 0),
                        Wave(1, Entry(EnemyKind.Assault, 5), Entry(EnemyKind.Rifleman, 2)),
                        Wave(2, Entry(EnemyKind.Heavy, 1), Entry(EnemyKind.Rifleman, 3), Entry(EnemyKind.Assault, 2))),
                        StageLayoutVariant.FreightYard, StageDeviceEffect.SupplyCache),
                    Layout(Stage(4, "熔切车间", "A-04", "高热通道内的混编小队会持续压缩活动空间。", 1.16f, 1.15f,
                        Reward(130, 7, 0),
                        Wave(1, Entry(EnemyKind.Assault, 5), Entry(EnemyKind.Rifleman, 3)),
                        Wave(2, Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 3))),
                        StageLayoutVariant.ReactorRing, StageDeviceEffect.CoolantBurst),
                    WithBossPattern(Layout(BossStage(5, "破城者", "B-05", "精英首领「破城者」携带重型连射武器驻守核心闸门。", 1.22f, 1.22f,
                        1.00f, 1.00f, Reward(320, 20, 2),
                        Wave(1, Entry(EnemyKind.Assault, 3), Entry(EnemyKind.Rifleman, 2), Entry(EnemyKind.Heavy, 1)),
                        Wave(2, Entry(EnemyKind.Boss, 1), Entry(EnemyKind.Rifleman, 2))),
                        StageLayoutVariant.BreacherGate, StageDeviceEffect.BossDisruptor), BossPattern.Breacher),
                    Layout(Stage(6, "深层管廊", "A-06", "穿过首领闸门后，敌方增援强度进一步提高。", 1.30f, 1.28f,
                        Reward(150, 8, 1),
                        Wave(1, Entry(EnemyKind.Rifleman, 4), Entry(EnemyKind.Assault, 3)),
                        Wave(2, Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 4))),
                        StageLayoutVariant.TwinLaneDepot, StageDeviceEffect.JammerPulse),
                    Layout(Stage(7, "反应堆外壁", "A-07", "重装与突击单位轮番施压，留意技能冷却节奏。", 1.38f, 1.35f,
                        Reward(170, 9, 1),
                        Wave(1, Entry(EnemyKind.Assault, 6), Entry(EnemyKind.Rifleman, 3)),
                        Wave(2, Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 3), Entry(EnemyKind.Assault, 2))),
                        StageLayoutVariant.CoolingTowerYard, StageDeviceEffect.SupplyCache),
                    Layout(Stage(8, "磁场装卸区", "A-08", "高密度步枪火力封锁通道，优先清除高台与侧翼目标。", 1.46f, 1.42f,
                        Reward(190, 10, 1),
                        Wave(1, Entry(EnemyKind.Rifleman, 5), Entry(EnemyKind.Heavy, 1)),
                        Wave(2, Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Rifleman, 4))),
                        StageLayoutVariant.DockPlatform, StageDeviceEffect.CoolantBurst),
                    Layout(Stage(9, "熔核前廊", "A-09", "最终首领前的压力测试，补给管理会直接影响成败。", 1.56f, 1.50f,
                        Reward(220, 12, 2),
                        Wave(1, Entry(EnemyKind.Assault, 6), Entry(EnemyKind.Rifleman, 4)),
                        Wave(2, Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Rifleman, 4))),
                        StageLayoutVariant.OperationsHub, StageDeviceEffect.OverdrivePulse),
                    WithBossPattern(Layout(BossStage(10, "熔核主宰", "B-10", "最终首领「熔核主宰」率领亲卫封锁核心出口。", 1.68f, 1.60f,
                        1.15f, 1.12f, Reward(520, 32, 4),
                        Wave(1, Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 4), Entry(EnemyKind.Assault, 2)),
                        Wave(2, Entry(EnemyKind.Boss, 1), Entry(EnemyKind.Heavy, 1), Entry(EnemyKind.Rifleman, 2))),
                        StageLayoutVariant.MoltenCore, StageDeviceEffect.BossDisruptor), BossPattern.MoltenOverlord),
                    Layout(Stage(11, "断轨枢纽", "A-11", "穿过熔核核心后进入外环轨道枢纽，混编小队会从两翼同时压上。", 1.85f, 1.78f,
                        Reward(260, 14, 2),
                        Wave(1, Entry(EnemyKind.Assault, 6), Entry(EnemyKind.Rifleman, 4)),
                        Wave(2, Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 4), Entry(EnemyKind.Assault, 2))),
                        StageLayoutVariant.BrokenRailHub, StageDeviceEffect.JammerPulse),
                    Layout(Stage(12, "低温泵环", "A-12", "冷却管线限制了走位宽度，需要保留掩体撤离路线并控制换弹节奏。", 2.02f, 1.95f,
                        Reward(310, 16, 2),
                        Wave(1, Entry(EnemyKind.Rifleman, 5), Entry(EnemyKind.Heavy, 2)),
                        Wave(2, Entry(EnemyKind.Assault, 5), Entry(EnemyKind.Rifleman, 4), Entry(EnemyKind.Heavy, 1))),
                        StageLayoutVariant.CryoPumpRing, StageDeviceEffect.CoolantBurst),
                    Layout(Stage(13, "雷达井", "A-13", "远程火力覆盖中央通道，优先利用侧翼掩体接近高威胁目标。", 2.20f, 2.12f,
                        Reward(360, 18, 3),
                        Wave(1, Entry(EnemyKind.Assault, 5), Entry(EnemyKind.Rifleman, 5)),
                        Wave(2, Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Rifleman, 4))),
                        StageLayoutVariant.RadarWell, StageDeviceEffect.OverdrivePulse),
                    Layout(Stage(14, "外环指挥廊", "A-14", "抵达执政官座舰前的最后一道防线，补给消耗已接近行动上限。", 2.40f, 2.32f,
                        Reward(420, 20, 3),
                        Wave(1, Entry(EnemyKind.Assault, 6), Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 2)),
                        Wave(2, Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Rifleman, 5))),
                        StageLayoutVariant.OuterCommandGallery, StageDeviceEffect.SupplyCache),
                    WithBossPattern(Layout(BossStage(15, "天穹执政官", "B-15", "外环最高指挥官「天穹执政官」在指挥廊终端启动封锁协议。", 2.62f, 2.50f,
                        1.35f, 1.30f, Reward(920, 54, 8),
                        Wave(1, Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 4), Entry(EnemyKind.Assault, 3)),
                        Wave(2, Entry(EnemyKind.Boss, 1), Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 3))),
                        StageLayoutVariant.StormCorridor, StageDeviceEffect.BossDisruptor), BossPattern.StormMarshal),
                    WithRule(Layout(Stage(16, "补给争夺", "A-16", "双桥通路被切割成两条推进线，击破空投信标终端可立即获得应急物资。", 2.76f, 2.64f,
                        Reward(480, 22, 3),
                        WaveTimed(1, 1.8f, 1.1f, Entry(EnemyKind.Assault, 5), Entry(EnemyKind.Rifleman, 3)),
                        WaveTimed(2, 1.2f, 1.0f, Entry(EnemyKind.Assault, 4), Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 2)),
                        Wave(3, Entry(EnemyKind.Assault, 2), Entry(EnemyKind.Rifleman, 3), Entry(EnemyKind.Heavy, 3))),
                        StageLayoutVariant.SplitBridge, StageDeviceEffect.AirdropBeacon), StageRule.SupplyHunt),
                    WithRule(Layout(Stage(17, "超频回廊", "A-17", "四角熔铸炉压缩走位空间，技能冷却恢复加快，适合连续释放技能清理交叉火力。", 2.92f, 2.76f,
                        Reward(540, 26, 4),
                        WaveTimed(1, 1.5f, 1.0f, Entry(EnemyKind.Rifleman, 6), Entry(EnemyKind.Assault, 4)),
                        WaveTimed(2, 1.2f, 0.9f, Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Assault, 4)),
                        Wave(3, Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 6), Entry(EnemyKind.Assault, 3))),
                        StageLayoutVariant.CornerFoundry, StageDeviceEffect.ShieldGenerator), StageRule.AbilitySurge),
                    WithRule(Layout(Stage(18, "猎杀试炼", "A-18", "检修沟两侧不断涌出重装小队，终极充能速度提高，适合用连续击杀滚起技能节奏。", 3.08f, 2.90f,
                        Reward(610, 30, 5),
                        WaveTimed(1, 1.2f, 0.9f, Entry(EnemyKind.Assault, 8), Entry(EnemyKind.Rifleman, 4)),
                        WaveTimed(2, 1.0f, 0.8f, Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Rifleman, 5), Entry(EnemyKind.Assault, 2)),
                        Wave(3, Entry(EnemyKind.Heavy, 4), Entry(EnemyKind.Rifleman, 4), Entry(EnemyKind.Assault, 2))),
                        StageLayoutVariant.ServiceTrench, StageDeviceEffect.BountyScanner), StageRule.UltimateSurge),
                    WithRule(Layout(Stage(19, "精准封锁", "A-19", "环形护盾区域只留下四个射界缺口，爆头收益提高，电弧终端可一次压低整片敌人的血线。", 3.24f, 3.02f,
                        Reward(700, 36, 6),
                        WaveTimed(1, 1.2f, 0.9f, Entry(EnemyKind.Rifleman, 7), Entry(EnemyKind.Heavy, 2)),
                        WaveTimed(2, 1.0f, 0.8f, Entry(EnemyKind.Assault, 6), Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Rifleman, 3)),
                        Wave(3, Entry(EnemyKind.Heavy, 4), Entry(EnemyKind.Rifleman, 6))),
                        StageLayoutVariant.AegisRing, StageDeviceEffect.ArcDischarge), StageRule.PrecisionTrial),
                    WithBossPattern(WithRule(Layout(BossStage(20, "星蚀典狱长", "B-20", "星蚀门廊的最终封锁者「星蚀典狱长」会用交叠轨道炮与旋转环弹幕交替压制。", 3.40f, 3.16f,
                        1.50f, 1.40f, Reward(1560, 84, 14),
                        WaveTimed(1, 1.5f, 1.0f, Entry(EnemyKind.Heavy, 3), Entry(EnemyKind.Rifleman, 5), Entry(EnemyKind.Assault, 4)),
                        WaveTimed(2, 1.2f, 1.0f, Entry(EnemyKind.Boss, 1), Entry(EnemyKind.Heavy, 2), Entry(EnemyKind.Rifleman, 4))),
                        StageLayoutVariant.EclipseGate, StageDeviceEffect.NanoRepair), StageRule.FinalStand), BossPattern.EclipseWarden)
                },
                SupplyUpgrades = new[]
                {
                    new SupplyUpgradeSpec
                    {
                        Kind = SupplyUpgradeKind.Armor,
                        DisplayName = "反应装甲",
                        Description = "每次部署额外获得 20 点初始护盾。",
                        MaxLevel = 5,
                        BaseCostCredits = 80,
                        CostStepCredits = 60,
                        BaseCostAlloy = 2,
                        CostStepAlloy = 2,
                        BaseCostDataCores = 0,
                        CostStepDataCores = 1,
                        BonusPerLevel = CampaignRules.ArmorShieldPerLevel
                    },
                    new SupplyUpgradeSpec
                    {
                        Kind = SupplyUpgradeKind.Ammo,
                        DisplayName = "扩容备弹",
                        Description = "每次部署额外获得 15% 初始备弹。",
                        MaxLevel = 5,
                        BaseCostCredits = 90,
                        CostStepCredits = 70,
                        BaseCostAlloy = 2,
                        CostStepAlloy = 2,
                        BaseCostDataCores = 0,
                        CostStepDataCores = 1,
                        BonusPerLevel = CampaignRules.AmmoBonusPerLevel
                    },
                    new SupplyUpgradeSpec
                    {
                        Kind = SupplyUpgradeKind.Salvage,
                        DisplayName = "战利品解码器",
                        Description = "关卡结算获得的信用点、合金与数据核心提高 10%。",
                        MaxLevel = 5,
                        BaseCostCredits = 110,
                        CostStepCredits = 80,
                        BaseCostAlloy = 3,
                        CostStepAlloy = 2,
                        BaseCostDataCores = 0,
                        CostStepDataCores = 1,
                        BonusPerLevel = CampaignRules.SalvageBonusPerLevel
                    }
                },
                HeavyResearch = new[]
                {
                    new HeavyResearchSpec
                    {
                        Weapon = InitialHeavyWeapon.S12,
                        DisplayName = "S-12 破门霰弹枪",
                        Description = "研发后可在单人战役中设为初始第 3 槽；未选择时仍从地面拾取。",
                        RequiredStage = 5,
                        CostCredits = 360,
                        CostAlloy = 12,
                        CostDataCores = 1
                    },
                    new HeavyResearchSpec
                    {
                        Weapon = InitialHeavyWeapon.V4,
                        DisplayName = "V-4 轨道步枪",
                        Description = "研发后可在单人战役中设为初始第 3 槽；未选择时仍从地面拾取。",
                        RequiredStage = 10,
                        CostCredits = 720,
                        CostAlloy = 28,
                        CostDataCores = 4
                    },
                    new HeavyResearchSpec
                    {
                        Weapon = InitialHeavyWeapon.AWM,
                        DisplayName = "AWM 反器材狙击枪",
                        Description = "研发后可在单人战役中设为初始第 3 槽；未选择时仍从地面拾取。",
                        RequiredStage = 15,
                        CostCredits = 1200,
                        CostAlloy = 48,
                        CostDataCores = 8
                    }
                }
            };
        }

        private static LootRewardSpec Reward(int credits, int alloy, int dataCores)
        {
            return new LootRewardSpec { Credits = credits, Alloy = alloy, DataCores = dataCores };
        }

        private static StageSpec Layout(StageSpec stage, StageLayoutVariant variant, StageDeviceEffect device)
        {
            stage.LayoutVariant = variant;
            stage.Skeleton = CampaignRules.SkeletonForLayout(variant);
            stage.DeviceEffect = device;
            return stage;
        }

        private static StageSpec WithBossPattern(StageSpec stage, BossPattern pattern)
        {
            stage.BossPattern = pattern;
            return stage;
        }

        private static StageSpec WithRule(StageSpec stage, StageRule rule)
        {
            stage.Rule = rule;
            return stage;
        }

        private static StageSpec Stage(int index, string name, string sector, string description,
            float healthMultiplier, float damageMultiplier, LootRewardSpec reward, params WaveSpec[] waves)
        {
            return new StageSpec
            {
                Index = index,
                DisplayName = name,
                SectorCode = sector,
                Description = description,
                EnemyHealthMultiplier = healthMultiplier,
                EnemyDamageMultiplier = SurvivalBalanceRules.CampaignDamageCurve(damageMultiplier, index),
                AiDifficulty = AiTactics.StageScalar(index),
                Waves = InjectCampaignMelee(index, waves),
                ClearReward = reward
            };
        }

        private static StageSpec BossStage(int index, string bossName, string sector, string description,
            float healthMultiplier, float damageMultiplier, float bossHealthMultiplier, float bossDamageMultiplier,
            LootRewardSpec reward, params WaveSpec[] waves)
        {
            StageSpec stage = Stage(index, bossName, sector, description, healthMultiplier, damageMultiplier, reward, waves);
            stage.BossStage = true;
            stage.BossName = bossName;
            stage.BossHealthMultiplier = bossHealthMultiplier;
            stage.BossDamageMultiplier = bossDamageMultiplier > 1.15f ? 1.15f : bossDamageMultiplier;
            stage.AiDifficulty = AiTactics.StageScalar(index) + 0.08f;
            return stage;
        }

        /// <summary>第 3 关起把部分远程小兵替换为元素近战兵，总人数不变，避免近战与弹幕同时叠数量。</summary>
        private static WaveSpec[] InjectCampaignMelee(int stageIndex, WaveSpec[] waves)
        {
            if (stageIndex < 3 || waves == null)
                return waves;
            for (int w = 0; w < waves.Length; w++)
            {
                WaveSpec wave = waves[w];
                if (wave == null || wave.Entries == null)
                    continue;
                System.Collections.Generic.List<WaveEntrySpec> list =
                    new System.Collections.Generic.List<WaveEntrySpec>(wave.Entries);
                int flame = stageIndex >= 3 ? (stageIndex >= 11 ? 2 : 1) : 0;
                int frost = stageIndex >= 5 ? (stageIndex >= 13 ? 2 : 1) : 0;
                int shock = stageIndex >= 8 ? 1 : 0;
                if (WaveHasBoss(wave))
                {
                    // Boss 所在波只放一名轻近战，给玩家留出处理首领弹幕的空间。
                    flame = 0;
                    frost = 0;
                    shock = stageIndex >= 10 ? 1 : 0;
                }
                ReplaceRangedEntries(list, ref flame, EnemyKind.FlameRaider);
                ReplaceRangedEntries(list, ref frost, EnemyKind.FrostBruiser);
                ReplaceRangedEntries(list, ref shock, EnemyKind.ShockStalker);
                wave.Entries = list.ToArray();
            }
            return waves;
        }

        private static bool WaveHasBoss(WaveSpec wave)
        {
            for (int i = 0; i < wave.Entries.Length; i++)
                if (wave.Entries[i].Kind == EnemyKind.Boss)
                    return true;
            return false;
        }

        private static void ReplaceRangedEntries(System.Collections.Generic.List<WaveEntrySpec> list,
            ref int amount, EnemyKind meleeKind)
        {
            while (amount > 0)
            {
                int replaceIndex = FindReplaceableRanged(list);
                if (replaceIndex < 0)
                    return;
                WaveEntrySpec entry = list[replaceIndex];
                entry.Count--;
                if (entry.Count <= 0)
                    list.RemoveAt(replaceIndex);
                MergeEntry(list, meleeKind);
                amount--;
            }
        }

        private static int FindReplaceableRanged(System.Collections.Generic.List<WaveEntrySpec> list)
        {
            int fallback = -1;
            for (int i = 0; i < list.Count; i++)
            {
                EnemyKind kind = list[i].Kind;
                if (kind != EnemyKind.Assault && kind != EnemyKind.Rifleman)
                    continue;
                if (kind == EnemyKind.Assault)
                    return i;
                fallback = i;
            }
            return fallback;
        }

        private static void MergeEntry(System.Collections.Generic.List<WaveEntrySpec> list, EnemyKind kind)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Kind != kind)
                    continue;
                list[i].Count++;
                return;
            }
            list.Add(Entry(kind, 1));
        }
    }
}
