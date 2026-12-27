using System;
using BreachProtocol.Core;
using NUnit.Framework;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class CoreRulesEditModeTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void R7连续射击十秒的补发数正确(int fps)
        {
            FireScheduler scheduler = new FireScheduler();
            float step = 1f / fps;
            int shots = 0;
            for (int i = 0; i < fps * 10; i++)
                shots += scheduler.Advance(step, true, 10f);
            Assert.That(shots, Is.InRange(99, 101));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void 冷却与波次准备按游戏时间结算(int fps)
        {
            float step = 1f / fps;
            CooldownTimer cooldown = new CooldownTimer();
            cooldown.Start(10f);
            WaveFlowClock wave = new WaveFlowClock();
            wave.Start(3f);
            bool waveDone = false;
            for (int i = 0; i < fps * 10; i++)
            {
                cooldown.Tick(step);
                waveDone = wave.Tick(step) || waveDone;
            }
            Assert.That(cooldown.Ready, Is.True);
            Assert.That(waveDone, Is.True);
        }

        [TestCase(100, 2, 0.1f, 4, 0.3f, 5, 0.4f)]
        [TestCase(150, 3, 0.2f, 6, 0.5f, 8, 0.7f)]
        [TestCase(300, 6, 0.5f, 11, 1.0f, 15, 1.4f)]
        public void R7完整TTK表(int hp, int headShots, float headTime, int bodyShots, float bodyTime, int limbShots, float limbTime)
        {
            WeaponSpec weapon = WeaponSpec.R7();
            AssertTtk(hp, weapon, 2f, headShots, headTime);
            AssertTtk(hp, weapon, 1f, bodyShots, bodyTime);
            AssertTtk(hp, weapon, 0.75f, limbShots, limbTime);
        }

        [TestCase(100, 2, 0.25f, 3, 0.5f, 4, 0.75f)]
        [TestCase(150, 2, 0.25f, 4, 0.75f, 6, 1.25f)]
        [TestCase(300, 4, 0.75f, 8, 1.75f, 11, 2.5f)]
        public void P9完整TTK表(int hp, int headShots, float headTime, int bodyShots, float bodyTime, int limbShots, float limbTime)
        {
            WeaponSpec weapon = WeaponSpec.P9();
            AssertTtk(hp, weapon, 2f, headShots, headTime);
            AssertTtk(hp, weapon, 1f, bodyShots, bodyTime);
            AssertTtk(hp, weapon, 0.75f, limbShots, limbTime);
        }

        [Test]
        public void S12八弹丸伤害弹匣与半自动参数一致()
        {
            WeaponSpec weapon = WeaponSpec.S12();
            Assert.That(weapon.Automatic, Is.False);
            Assert.That(weapon.PelletCount, Is.EqualTo(8));
            Assert.That(weapon.MagazineSize, Is.EqualTo(6));
            Assert.That(weapon.ReserveAmmo, Is.EqualTo(24));
            Assert.That(weapon.DamagePerTrigger, Is.EqualTo(152f).Within(0.001f));
            AssertTtk(100, weapon, 1f, 1, 0f);
            AssertTtk(300, weapon, 1f, 2, 1f / 1.9f);
            Assert.That(CombatMath.FalloffMultiplier(weapon, 21f), Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(CombatMath.FalloffMultiplier(weapon, 30f), Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void 三号四号武器持续输出高于一号基线()
        {
            WeaponSpec r7 = WeaponSpec.R7();
            WeaponSpec s12 = WeaponSpec.S12();
            WeaponSpec v4 = WeaponSpec.V4();
            float r7Dps = r7.BaseDamage * r7.FireRate;
            Assert.That(s12.DamagePerTrigger * s12.FireRate, Is.GreaterThan(r7Dps));
            Assert.That(v4.BaseDamage * v4.FireRate, Is.GreaterThan(r7Dps));
            Assert.That(v4.BaseDamage, Is.EqualTo(170f).Within(0.001f));
            Assert.That(v4.MagazineSize, Is.EqualTo(5));
        }

        [Test]
        public void 关卡AI倍率与首领二阶段规则按配置换算()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            Assert.That(campaign.GetStage(1).AiDifficulty, Is.EqualTo(0.85f).Within(0.0001f));
            Assert.That(campaign.GetStage(5).AiDifficulty, Is.EqualTo(1.09f).Within(0.0001f));
            Assert.That(campaign.GetStage(10).AiDifficulty, Is.EqualTo(1.29f).Within(0.0001f));
            AiDifficultyProfile low = AiTactics.ProfileFor(campaign.GetStage(1).AiDifficulty);
            AiDifficultyProfile high = AiTactics.ProfileFor(campaign.GetStage(10).AiDifficulty);
            Assert.That(high.ReactionMultiplier, Is.LessThan(low.ReactionMultiplier));
            Assert.That(high.SpreadMultiplier, Is.LessThan(low.SpreadMultiplier));
            Assert.That(high.AlertRadius, Is.GreaterThan(low.AlertRadius));
            Assert.That(AiTactics.IsBossPhaseTwo(0.51f), Is.False);
            Assert.That(AiTactics.IsBossPhaseTwo(0.5f), Is.True);
            Assert.That(AiTactics.PhaseTwoBurstBonus(7), Is.EqualTo(8));
        }

        [Test]
        public void 扩大后的场地尺寸与玩家活动边界一致()
        {
            Assert.That(GameRules.ArenaLengthX, Is.EqualTo(54f).Within(0.001f));
            Assert.That(GameRules.ArenaWidthZ, Is.EqualTo(45f).Within(0.001f));
            Assert.That(GameRules.PlayableHalfExtentX, Is.LessThan(GameRules.ArenaLengthX * 0.5f));
            Assert.That(GameRules.PlayableHalfExtentZ, Is.LessThan(GameRules.ArenaWidthZ * 0.5f));
        }

        private static void AssertTtk(int hp, WeaponSpec weapon, float multiplier, int shots, float seconds)
        {
            TtkResult result = CombatMath.TimeToKill(hp, in weapon, multiplier);
            Assert.That(result.Shots, Is.EqualTo(shots));
            Assert.That(result.Seconds, Is.EqualTo(seconds).Within(0.0001f));
        }

        [Test]
        public void 临时池顺序和同名刷新符合规则()
        {
            HealthState health = new HealthState();
            health.Reset(150f, 40f);
            health.AddTemporaryShield(50f, 5f);
            health.AddTemporaryHealth(30f, 5f);
            Assert.That(health.ApplyDamage(60f), Is.EqualTo(60f).Within(0.001f));
            Assert.That(health.TemporaryShield, Is.Zero);
            Assert.That(health.TemporaryHealth, Is.EqualTo(20f).Within(0.001f));
            Assert.That(health.Shield, Is.EqualTo(40f).Within(0.001f));
            Assert.That(health.Health, Is.EqualTo(150f).Within(0.001f));

            Assert.That(health.ApplyDamage(70f), Is.EqualTo(70f).Within(0.001f));
            Assert.That(health.TemporaryHealth, Is.Zero);
            Assert.That(health.Shield, Is.Zero);
            Assert.That(health.Health, Is.EqualTo(140f).Within(0.001f));
            Assert.That(health.Heal(999f), Is.EqualTo(10f).Within(0.001f));
            Assert.That(health.Health, Is.EqualTo(150f).Within(0.001f));

            health.AddTemporaryShield(100f, 5f);
            health.Tick(2f);
            health.AddTemporaryShield(60f, 5f);
            Assert.That(health.TemporaryShield, Is.EqualTo(100f));
            Assert.That(health.TemporaryShieldRemaining, Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void 终极充能和持续期锁定正确()
        {
            AbilityClock clock = new AbilityClock();
            clock.Tick(10f);
            Assert.That(clock.UltimateCharge, Is.EqualTo(8f).Within(0.001f));
            clock.AddEffectiveDamage(1000f);
            clock.AddKill();
            Assert.That(clock.UltimateCharge, Is.EqualTo(100f).Within(0.001f));
            Assert.That(clock.TryUseUltimate(), Is.True);
            Assert.That(clock.UltimateCharge, Is.Zero);
            clock.Tick(3f);
            clock.AddEffectiveDamage(500f);
            clock.AddKill();
            Assert.That(clock.UltimateCharge, Is.Zero);
        }

        [Test]
        public void 视野换算和开镜灵敏度符合公式()
        {
            float vertical = CombatMath.VerticalFovFromHorizontal(90f, 16f / 9f);
            Assert.That(vertical, Is.EqualTo(58.7155f).Within(0.01f));
            float ratio = CombatMath.AdsSensitivityRatio(90f * 0.65f, 90f);
            float expected = (float)(Math.Tan(90.0 * 0.65 * Math.PI / 360.0) / Math.Tan(90.0 * Math.PI / 360.0));
            Assert.That(ratio, Is.EqualTo(expected).Within(0.00001f));
        }

        [Test]
        public void 默认目录覆盖四英雄四敌人五波训练与十五关战役()
        {
            HeroSpec[] heroes = DefaultCatalog.Heroes();
            EnemySpec[] enemies = DefaultCatalog.Enemies();
            WaveSpec[] waves = DefaultCatalog.Waves();
            Assert.That(heroes, Has.Length.EqualTo(4));
            Assert.That(enemies, Has.Length.EqualTo(7));
            Assert.That(waves, Has.Length.EqualTo(5));
            Assert.That(heroes[2].MaxHealth, Is.EqualTo(220f));
            Assert.That(heroes[2].MaxShield, Is.EqualTo(70f));
            Assert.That(enemies[2].WindupDuration, Is.EqualTo(0.8f));
            Assert.That(enemies[3].Kind, Is.EqualTo(EnemyKind.Boss));
            Assert.That(enemies[3].MaxHealth, Is.EqualTo(1100f));
            CollectionAssert.AreEqual(new[] { 4, 5, 5, 8, 6 }, Array.ConvertAll(waves, w => w.TotalEnemies));
        }

        [Test]
        public void 二十关战役每五关出现首领()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            Assert.That(campaign.TotalStages, Is.EqualTo(20));
            for (int i = 0; i < campaign.TotalStages; i++)
            {
                StageSpec stage = campaign.Stages[i];
                bool hasBoss = false;
                for (int w = 0; w < stage.Waves.Length; w++)
                    for (int e = 0; e < stage.Waves[w].Entries.Length; e++)
                        if (stage.Waves[w].Entries[e].Kind == EnemyKind.Boss &&
                            stage.Waves[w].Entries[e].Count > 0)
                            hasBoss = true;
                bool expectedBoss = (i + 1) % 5 == 0;
                Assert.That(stage.IsBossStage, Is.EqualTo(expectedBoss), "第 " + (i + 1) + " 关");
                Assert.That(hasBoss, Is.EqualTo(expectedBoss), "第 " + (i + 1) + " 关敌人表");
            }
            Assert.That(campaign.GetStage(20).BossPattern, Is.EqualTo(BossPattern.EclipseWarden));
            Assert.That(campaign.GetStage(20).LayoutVariant, Is.EqualTo(StageLayoutVariant.EclipseGate));
            Assert.That(campaign.GetStage(20).Rule, Is.EqualTo(StageRule.FinalStand));
        }

        [Test]
        public void 首领关奖励明显高于相邻普通关()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            AssertBossReward(campaign.GetStage(5), campaign.GetStage(4));
            AssertBossReward(campaign.GetStage(10), campaign.GetStage(9));
            AssertBossReward(campaign.GetStage(15), campaign.GetStage(14));
            AssertBossReward(campaign.GetStage(20), campaign.GetStage(19));
        }

        private static void AssertBossReward(StageSpec boss, StageSpec normal)
        {
            Assert.That(boss.ClearReward.Credits, Is.GreaterThanOrEqualTo(normal.ClearReward.Credits * 2));
            Assert.That(boss.ClearReward.Alloy, Is.GreaterThanOrEqualTo(normal.ClearReward.Alloy * 2));
            Assert.That(boss.ClearReward.DataCores, Is.GreaterThan(0));
        }

        [Test]
        public void 战役进度重复通关与补给强化可配置生效()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            CampaignProgress progress = new CampaignProgress();
            CampaignRules.Normalize(progress, campaign);
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(1));
            Assert.That(CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(1),
                out LootRewardSpec first, out bool firstClear), Is.True);
            Assert.That(firstClear, Is.True);
            Assert.That(first.Credits, Is.EqualTo(80));
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(2));
            CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(1),
                out LootRewardSpec repeat, out firstClear);
            Assert.That(firstClear, Is.False);
            Assert.That(repeat.Credits, Is.EqualTo(28));

            for (int stage = 2; stage <= 5; stage++)
                CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(stage),
                    out _, out _);
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(6));
            Assert.That(progress.BossKills, Is.EqualTo(1));
            Assert.That(CampaignRules.TryBuyUpgrade(progress, campaign, SupplyUpgradeKind.Armor,
                out _, out _, out _), Is.True);
            Assert.That(CampaignRules.TryBuyUpgrade(progress, campaign, SupplyUpgradeKind.Armor,
                out _, out _, out int cores), Is.True);
            Assert.That(cores, Is.EqualTo(1));
            Assert.That(progress.ArmorLevel, Is.EqualTo(2));
        }

        [Test]
        public void 重武器研发遵守前置关卡且只扣费一次()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            CampaignProgress progress = new CampaignProgress
            {
                Credits = 5000,
                Alloy = 200,
                DataCores = 30
            };
            CampaignRules.Normalize(progress, campaign);
            Assert.That(CampaignRules.CanResearchHeavy(progress, campaign, InitialHeavyWeapon.V4,
                out string reason), Is.False);
            Assert.That(reason, Does.Contain("第 10 关"));
            for (int stage = 1; stage <= 10; stage++)
                CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(stage), out _, out _);
            int creditsBefore = progress.Credits;
            int alloyBefore = progress.Alloy;
            int coresBefore = progress.DataCores;
            Assert.That(CampaignRules.TryResearchHeavy(progress, campaign, InitialHeavyWeapon.V4,
                out int credits, out int alloy, out int cores), Is.True);
            Assert.That(credits, Is.EqualTo(720));
            Assert.That(alloy, Is.EqualTo(28));
            Assert.That(cores, Is.EqualTo(4));
            Assert.That(progress.Credits, Is.EqualTo(creditsBefore - credits));
            Assert.That(progress.Alloy, Is.EqualTo(alloyBefore - alloy));
            Assert.That(progress.DataCores, Is.EqualTo(coresBefore - cores));
            Assert.That(progress.HeavyV4Level, Is.EqualTo(1));
            Assert.That(CampaignRules.TryResearchHeavy(progress, campaign, InitialHeavyWeapon.V4,
                out _, out _, out _), Is.False);
            Assert.That(progress.Credits, Is.EqualTo(creditsBefore - credits));
        }

        [Test]
        public void 通关二十关记录四次首领击破与一个完整周目()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            CampaignProgress progress = new CampaignProgress();
            CampaignRules.Normalize(progress, campaign);
            for (int stage = 1; stage <= campaign.TotalStages; stage++)
                Assert.That(CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(stage),
                    out _, out _), Is.True, "第 " + stage + " 关");
            Assert.That(progress.BossKills, Is.EqualTo(4));
            Assert.That(progress.CompletedRuns, Is.EqualTo(1));
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(20));
            Assert.That(Array.TrueForAll(progress.StageCleared, cleared => cleared), Is.True);
        }

        [Test]
        public void 首关八名敌人第二关十名敌人且开局压力已下调()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            StageSpec first = campaign.GetStage(1);
            StageSpec second = campaign.GetStage(2);
            int firstEnemies = 0;
            int secondEnemies = 0;
            for (int i = 0; i < first.Waves.Length; i++)
                firstEnemies += first.Waves[i].TotalEnemies;
            for (int i = 0; i < second.Waves.Length; i++)
                secondEnemies += second.Waves[i].TotalEnemies;

            Assert.That(firstEnemies, Is.EqualTo(8));
            Assert.That(first.Waves[0].PreparationSeconds, Is.EqualTo(5f).Within(0.01f));
            Assert.That(first.EnemyDamageMultiplier, Is.EqualTo(0.72f).Within(0.001f));
            Assert.That(secondEnemies, Is.EqualTo(10));
            Assert.That(second.Waves[0].PreparationSeconds, Is.EqualTo(4f).Within(0.01f));
            Assert.That(second.EnemyDamageMultiplier, Is.EqualTo(0.95f).Within(0.001f));
        }

        [Test]
        public void 行动补给按贡献计算并限制在五到四十五()
        {
            Assert.That(CampaignRules.CalculateFailureSalvageCredits(0, 0f, 1), Is.Zero);
            Assert.That(CampaignRules.CalculateFailureSalvageCredits(1, 0f, 1), Is.EqualTo(5));
            Assert.That(CampaignRules.CalculateFailureSalvageCredits(0, 50f, 1), Is.EqualTo(5));
            Assert.That(CampaignRules.CalculateFailureSalvageCredits(50, 9999f, 9), Is.EqualTo(45));
        }

        [Test]
        public void 行动补给只增加信用点不解锁关卡()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            CampaignProgress progress = new CampaignProgress();
            CampaignRules.Normalize(progress, campaign);
            int alloyBefore = progress.Alloy;
            int coresBefore = progress.DataCores;
            int credits = CampaignRules.ApplyFailureSalvage(progress, campaign, 1, 60f, 1);

            Assert.That(credits, Is.EqualTo(5));
            Assert.That(progress.Credits, Is.EqualTo(5));
            Assert.That(progress.Alloy, Is.EqualTo(alloyBefore));
            Assert.That(progress.DataCores, Is.EqualTo(coresBefore));
            Assert.That(progress.HighestUnlockedStage, Is.EqualTo(1));
            Assert.That(progress.StageCleared[0], Is.False);
        }

        [Test]
        public void 二十四张强化卡使用连续编号且增伤统一进加法池()
        {
            Assert.That(EndlessProgressionRules.UpgradeCount, Is.EqualTo(24));
            Assert.That(Enum.GetValues(typeof(EndlessUpgradeId)), Has.Length.EqualTo(24));
            for (int i = 0; i < EndlessProgressionRules.UpgradeCount; i++)
            {
                EndlessUpgradeId id = (EndlessUpgradeId)i;
                EndlessUpgradeDefinition definition = EndlessProgressionRules.Get(id);
                Assert.That(definition.Id, Is.EqualTo(id));
                Assert.That(definition.Title, Is.Not.Null.And.Not.Empty);
                Assert.That(definition.MaxStacks, Is.GreaterThan(0));
            }

            float expected = 1f + 2f * EndlessUpgradeBalanceRules.WeaponDamagePerStack +
                             3f * EndlessUpgradeBalanceRules.HeavyDamagePerStack +
                             4f * EndlessUpgradeBalanceRules.CloseQuartersDamagePerStack +
                             5f * EndlessUpgradeBalanceRules.MarkedDamagePerStack +
                             6f * EndlessUpgradeBalanceRules.BossDamagePerStack;
            float actual = EndlessUpgradeBalanceRules.WeaponDamageMultiplier(
                2, 3, true, 4, 8f, 6, 5, true, 6, true);
            Assert.That(actual, Is.EqualTo(expected).Within(0.0001f));
            Assert.That(EndlessUpgradeBalanceRules.HeavySpreadMultiplier(99), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(EndlessUpgradeBalanceRules.HeavyMagazineBonus(99), Is.EqualTo(4));
        }

        [Test]
        public void 补给后两级费用敌血收敛与高台点名边界一致()
        {
            CampaignSpec campaign = DefaultCatalog.Campaign();
            SupplyUpgradeSpec armor = campaign.GetUpgrade(SupplyUpgradeKind.Armor);
            CampaignProgress progress = new CampaignProgress { ArmorLevel = 3 };
            CampaignRules.GetUpgradeCost(progress, armor, out int credits, out int alloy, out int cores);
            Assert.That(new[] { credits, alloy, cores }, Is.EqualTo(new[] { 416, 13, 5 }));
            progress.ArmorLevel = 4;
            CampaignRules.GetUpgradeCost(progress, armor, out credits, out alloy, out cores);
            Assert.That(new[] { credits, alloy, cores }, Is.EqualTo(new[] { 640, 20, 8 }));

            Assert.That(SurvivalBalanceRules.CampaignHealthCurve(2.7f, 11), Is.EqualTo(2.7f));
            Assert.That(SurvivalBalanceRules.CampaignHealthCurve(2.7f, 12), Is.EqualTo(1.92f));
            Assert.That(SurvivalBalanceRules.CampaignHealthCurve(3.4f, 20), Is.EqualTo(2.48f));

            Assert.That(BossCounterplayRules.SupportsHighGroundStrike(BossPattern.StormMarshal), Is.True);
            Assert.That(BossCounterplayRules.SupportsHighGroundStrike(BossPattern.EclipseWarden), Is.True);
            Assert.That(BossCounterplayRules.SupportsHighGroundStrike(BossPattern.MoltenOverlord), Is.False);
            Assert.That(BossCounterplayRules.IsHighGroundTarget(2.25f, 1f), Is.True);
            Assert.That(BossCounterplayRules.IsInsideBlast(3.8f, 2f, 0f), Is.True);
            Assert.That(BossCounterplayRules.IsInsideBlast(3.81f, 0f, 0f), Is.False);
        }
    }
}
