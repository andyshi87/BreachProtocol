using System.Collections.Generic;
using BreachProtocol.Core;
using NUnit.Framework;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class NewModesRulesEditModeTests
    {
        [Test]
        public void 困难难度倍率与奖励缩放保持标准难度原值()
        {
            Assert.That(DifficultyRules.EnemyHealthMultiplier(DifficultyMode.Standard), Is.EqualTo(1f));
            Assert.That(DifficultyRules.EnemyDamageMultiplier(DifficultyMode.Standard), Is.EqualTo(1f));
            Assert.That(DifficultyRules.RewardMultiplier(DifficultyMode.Standard), Is.EqualTo(1f));
            Assert.That(DifficultyRules.EnemyHealthMultiplier(DifficultyMode.Hard), Is.EqualTo(1.20f));
            Assert.That(DifficultyRules.EnemyDamageMultiplier(DifficultyMode.Hard), Is.EqualTo(1.25f));
            Assert.That(DifficultyRules.RewardMultiplier(DifficultyMode.Hard), Is.EqualTo(1.30f));
            Assert.That(DifficultyRules.Next(DifficultyMode.Standard), Is.EqualTo(DifficultyMode.Hard));
            Assert.That(DifficultyRules.Next(DifficultyMode.Hard), Is.EqualTo(DifficultyMode.Standard));

            LootRewardSpec standard = new LootRewardSpec { Credits = 100, Alloy = 11, DataCores = 2 };
            LootRewardSpec scaled = DifficultyRules.ScaleReward(standard, DifficultyMode.Hard);
            Assert.That(scaled.Credits, Is.EqualTo(130));
            Assert.That(scaled.Alloy, Is.EqualTo(14));
            Assert.That(scaled.DataCores, Is.EqualTo(3));
            Assert.That(standard.Credits, Is.EqualTo(100), "奖励缩放不能改写原关卡奖励对象");
        }

        [Test]
        public void 无尽模式按五波首领循环并逐步提高强度()
        {
            Assert.That(ContainsBoss(EndlessRules.CreateWave(1)), Is.False);
            Assert.That(ContainsBoss(EndlessRules.CreateWave(5)), Is.True);
            Assert.That(EndlessRules.BossPatternForWave(5), Is.EqualTo(BossPattern.Breacher));
            Assert.That(EndlessRules.BossPatternForWave(10), Is.EqualTo(BossPattern.MoltenOverlord));
            Assert.That(EndlessRules.BossPatternForWave(15), Is.EqualTo(BossPattern.StormMarshal));
            Assert.That(EndlessRules.BossPatternForWave(20), Is.EqualTo(BossPattern.EclipseWarden));
            Assert.That(EndlessRules.BossPatternForWave(25), Is.EqualTo(BossPattern.Breacher));
            Assert.That(EndlessRules.BossPatternForWave(7), Is.EqualTo(BossPattern.Standard));

            WaveSpec early = EndlessRules.CreateWave(1);
            WaveSpec later = EndlessRules.CreateWave(18);
            WaveSpec boss = EndlessRules.CreateWave(15);
            Assert.That(early.TotalEnemies, Is.GreaterThan(0));
            Assert.That(later.TotalEnemies, Is.GreaterThan(early.TotalEnemies));
            Assert.That(later.TotalEnemies, Is.LessThanOrEqualTo(EndlessRules.MaximumEnemiesPerWave));
            Assert.That(boss.TotalEnemies, Is.LessThanOrEqualTo(EndlessRules.MaximumEnemiesPerWave));
            Assert.That(EndlessRules.EnemyHealthMultiplier(18),
                Is.GreaterThan(EndlessRules.EnemyHealthMultiplier(1)));
            Assert.That(EndlessRules.EnemyDamageMultiplier(18),
                Is.GreaterThan(EndlessRules.EnemyDamageMultiplier(1)));
            Assert.That(EndlessRules.AiDifficulty(18),
                Is.GreaterThan(EndlessRules.AiDifficulty(1)));
            Assert.That(EndlessRules.CalculateScore(3, 10), Is.EqualTo(2500));
            Assert.That(EndlessRules.CreateWave(12).Entries, Is.Not.SameAs(EndlessRules.CreateWave(12).Entries),
                "每次生成无尽波次都应创建独立配置，避免运行时状态相互污染");
        }

        [Test]
        public void 训练靶爆头积分翻倍且空伤害不产生负分()
        {
            Assert.That(TrainingRules.HitScore(36.4f, false), Is.EqualTo(36));
            Assert.That(TrainingRules.HitScore(36.4f, true), Is.EqualTo(72));
            Assert.That(TrainingRules.HitScore(-10f, false), Is.Zero);
            Assert.That(TrainingRules.DistanceLabel(25.6f), Is.EqualTo("26 m"));
        }

        [Test]
        public void 无尽三选一每轮提供三个不同方向且结果可复现()
        {
            EndlessUpgradeDefinition[] first = EndlessProgressionRules.CreateChoices(4, 20261224);
            EndlessUpgradeDefinition[] repeat = EndlessProgressionRules.CreateChoices(4, 20261224);
            EndlessUpgradeDefinition[] next = EndlessProgressionRules.CreateChoices(5, 20261224);
            Assert.That(first, Has.Length.EqualTo(EndlessProgressionRules.ChoicesPerWave));
            HashSet<EndlessUpgradeId> unique = new HashSet<EndlessUpgradeId>();
            bool changed = false;
            for (int i = 0; i < first.Length; i++)
            {
                Assert.That(unique.Add(first[i].Id), Is.True, "同一轮强化卡不能重复");
                Assert.That(repeat[i].Id, Is.EqualTo(first[i].Id), "相同波次与种子应得到相同候选");
                Assert.That(string.IsNullOrEmpty(first[i].Title), Is.False);
                Assert.That(string.IsNullOrEmpty(first[i].Description), Is.False);
                changed |= next[i].Id != first[i].Id;
            }
            Assert.That(changed, Is.True, "不同波次应重新抽取强化组合");
        }

        [Test]
        public void 精英事件避开首领波并按类别施加实际倍率()
        {
            Assert.That(EndlessProgressionRules.IsEliteEventWave(2), Is.False);
            Assert.That(EndlessProgressionRules.IsEliteEventWave(3), Is.True);
            Assert.That(EndlessProgressionRules.IsEliteEventWave(5), Is.False, "首领波不同时叠加普通精英事件");
            Assert.That(EndlessProgressionRules.IsEliteEventWave(15), Is.False);
            Assert.That(EndlessProgressionRules.EliteAffixForWave(3), Is.EqualTo(EliteAffix.Juggernaut));
            Assert.That(EndlessProgressionRules.EliteAffixForWave(6), Is.EqualTo(EliteAffix.Overclocked));
            Assert.That(EndlessProgressionRules.EliteAffixForWave(9), Is.EqualTo(EliteAffix.Suppressor));

            EnemySpec baseline = new EnemySpec
            {
                Kind = EnemyKind.Assault,
                DisplayName = "突击兵",
                MaxHealth = 100f,
                MoveSpeed = 4f,
                DamagePerShot = 10f,
                BurstInterval = 1.2f
            };
            EnemySpec juggernaut = EndlessProgressionRules.ApplyEliteAffix(baseline, EliteAffix.Juggernaut, 3);
            EnemySpec overclocked = EndlessProgressionRules.ApplyEliteAffix(baseline, EliteAffix.Overclocked, 6);
            EnemySpec suppressor = EndlessProgressionRules.ApplyEliteAffix(baseline, EliteAffix.Suppressor, 9);
            Assert.That(juggernaut.IsElite, Is.True);
            Assert.That(juggernaut.MaxHealth, Is.GreaterThan(180f));
            Assert.That(juggernaut.MoveSpeed, Is.LessThan(baseline.MoveSpeed));
            Assert.That(overclocked.DamagePerShot, Is.GreaterThan(baseline.DamagePerShot * 1.2f));
            Assert.That(overclocked.MoveSpeed, Is.GreaterThan(baseline.MoveSpeed));
            Assert.That(suppressor.MaxHealth, Is.GreaterThan(baseline.MaxHealth));
            Assert.That(juggernaut.DisplayName, Does.Contain("重装督军"));
            Assert.That(baseline.IsElite, Is.False, "应用精英词缀不能污染原始敌人目录");
        }

        [Test]
        public void 默认武器目录包含独立第五把AWM狙击枪()
        {
            WeaponSpec[] weapons = DefaultCatalog.Weapons();
            Assert.That(weapons, Has.Length.EqualTo(5));
            WeaponSpec sniper = weapons[4];
            Assert.That(sniper.Id, Is.EqualTo("awm"));
            Assert.That(sniper.DisplayName, Does.Contain("狙击"));
            Assert.That(sniper.Automatic, Is.False);
            Assert.That(sniper.BaseDamage, Is.GreaterThan(weapons[3].BaseDamage));
            Assert.That(sniper.AdsFovScale, Is.LessThan(GameRules.AdsFovScale));
            Assert.That(sniper.HeadMultiplier, Is.GreaterThan(2.5f));
        }

        [Test]
        public void 弹药模式三档循环且训练靶场不启用无限弹匣()
        {
            Assert.That(AmmoModeRules.Next(AmmoMode.Standard), Is.EqualTo(AmmoMode.InfiniteReserve));
            Assert.That(AmmoModeRules.Next(AmmoMode.InfiniteReserve), Is.EqualTo(AmmoMode.InfiniteMagazine));
            Assert.That(AmmoModeRules.Next(AmmoMode.InfiniteMagazine), Is.EqualTo(AmmoMode.Standard));
            Assert.That(AmmoModeRules.Normalize((AmmoMode)99), Is.EqualTo(AmmoMode.Standard));

            Assert.That(AmmoModeRules.HasInfiniteReserve(AmmoMode.InfiniteReserve, false), Is.True);
            Assert.That(AmmoModeRules.HasInfiniteMagazine(AmmoMode.InfiniteReserve, false), Is.False);
            Assert.That(AmmoModeRules.HasInfiniteMagazine(AmmoMode.InfiniteMagazine, false), Is.True);
            Assert.That(AmmoModeRules.HasInfiniteReserve(AmmoMode.Standard, true), Is.True, "训练场始终无限备弹");
            Assert.That(AmmoModeRules.HasInfiniteMagazine(AmmoMode.InfiniteMagazine, true), Is.False,
                "训练场保留换弹动作，不受无限弹匣设置影响");
        }

        [Test]
        public void 元素状态计时减速下限与扇形近战判定正确()
        {
            ElementStatusModel model = new ElementStatusModel();
            model.Apply(ElementEffectKind.Chill, 0f, 3f, 0.38f, 1f);
            model.Apply(ElementEffectKind.Shock, 0f, 3f, 0.22f, 1f);
            Assert.That(model.MoveSpeedMultiplier(), Is.EqualTo((1f - 0.38f) * (1f - 0.22f)).Within(0.001f));
            Assert.That(model.HudSummary(), Does.Contain("寒霜"));

            model.Apply(ElementEffectKind.Burn, 10f, 2f, 0f, 1f);
            float burn = model.Tick(1f);
            Assert.That(burn, Is.EqualTo(10f).Within(0.001f));
            Assert.That(model.BurnRemaining, Is.EqualTo(1f).Within(0.001f));
            model.Tick(3f);
            Assert.That(model.HasAny, Is.False, "持续时间结束后元素状态应自动清除");

            Assert.That(ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f, 1f, 2f, 3f, 62f, out _), Is.True);
            Assert.That(ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f, 0f, -2f, 3f, 62f, out _), Is.False,
                "背后的目标不应被正面扇形近战击中");
            Assert.That(SurvivalBalanceRules.CampaignDamageCurve(3.4f, 20), Is.LessThanOrEqualTo(1.38f));
        }

        private static bool ContainsBoss(WaveSpec wave)
        {
            if (wave == null || wave.Entries == null)
                return false;
            for (int i = 0; i < wave.Entries.Length; i++)
            {
                if (wave.Entries[i] != null && wave.Entries[i].Kind == EnemyKind.Boss &&
                    wave.Entries[i].Count > 0)
                    return true;
            }
            return false;
        }
    }
}
