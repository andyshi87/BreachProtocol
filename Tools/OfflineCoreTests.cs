using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BreachProtocol.Core;

internal static class OfflineCoreTests
{
    private sealed class CaseResult
    {
        public string Name;
        public bool Passed;
        public string Message;
    }

    private static readonly List<CaseResult> Results = new List<CaseResult>();

    public static int Main(string[] args)
    {
        string output = args.Length > 0 ? args[0] : Path.Combine("TestResults", "OfflineCoreTests.xml");
        Run("R7十秒三十帧补发", R7FireAt30Fps);
        Run("R7十秒六十帧补发", R7FireAt60Fps);
        Run("R7十秒百四十四帧补发", R7FireAt144Fps);
        Run("低帧率漏射补发", LowFrameCatchUp);
        Run("冷却不随步长变化", CooldownStepInvariance);
        Run("终极充能规则", UltimateChargeRules);
        Run("波次准备计时不随步长变化", WaveClockStepInvariance);
        Run("两把枪完整TTK表", TtkTable);
        Run("距离衰减边界", FalloffBoundaries);
        Run("霰弹枪八弹丸与距离衰减", ShotgunRules);
        Run("轨道步枪高单发伤害与射击间隔", RailgunRules);
        Run("三号四号武器持续输出高于一号基线", WeaponRoleBalance);
        Run("场地扩大后的尺寸与活动边界", ArenaDimensionRules);
        Run("AI难度曲线与首领二阶段", AiDifficultyRules);
        Run("连杀窗口与最高记录", KillChainRules);
        Run("临时池顺序与治疗上限", HealthPoolOrder);
        Run("同名临时池刷新规则", TemporaryPoolRefresh);
        Run("圆形散布采样", SpreadDiscSampling);
        Run("视野与开镜灵敏度公式", FovAndAdsFormula);
        Run("四名角色配置", HeroCatalog);
        Run("七类敌人配置", EnemyCatalog);
        Run("五波敌人组合", WaveCatalog);
        Run("二十关战役与首领节奏", CampaignCatalog);
        Run("首领掉落高于普通关", CampaignLootTiers);
        Run("战役进度与补给强化", CampaignProgressRules);
        Run("掉落强化与重复通关折算可叠加", CampaignRewardMultipliers);
        Run("冷却减免最低为零", CooldownReductionFloor);
        Run("无限弹药三档与训练豁免", AmmoModeRulesChecks);
        Run("无限弹药进度与纪录资格矩阵", AmmoEligibilityChecks);
        Run("重武器初始第三槽顺序与解锁掩码", HeavyLoadoutChecks);
        Run("重武器研发前置关卡与一次性扣费", HeavyResearchChecks);
        Run("版本二战役存档迁移到版本三", CampaignSaveMigrationChecks);
        Run("无限弹匣通关只发重复档补给", AssistedStageClearChecks);
        Run("元素异常计时与减速叠加", ElementStatusRulesChecks);
        Run("近战扇形角度距离边界", MeleeFanBoundaryChecks);
        Run("战役伤害曲线收敛与近战混编", SurvivalCurveChecks);
        Run("无尽强化池扩容到二十四张", ExpandedUpgradeCatalogChecks);
        Run("新增强化统一增伤池与重武器数值", ExpandedUpgradeBalanceChecks);
        Run("补给强化四五级递增价格与五级上限", SupplyUpgradeLateCostChecks);
        Run("战役后期敌血曲线逐关收敛", CampaignHealthCurveChecks);
        Run("高台点名边界与首领适用性", HighGroundCounterplayRuleChecks);
        Run("近战精英词缀保留元素字段", MeleeEliteAffixPreservesFields);
        Run("无尽满层卡过滤与上限", EndlessMaxStacksFiltering);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        WriteNUnitXml(output);
        int passed = 0;
        foreach (CaseResult result in Results)
        {
            Console.WriteLine((result.Passed ? "通过" : "失败") + "  " + result.Name +
                              (result.Passed ? "" : "  " + result.Message));
            if (result.Passed)
                passed++;
        }
        Console.WriteLine("离线核心测试：" + passed + "/" + Results.Count + " 通过，结果写入 " + Path.GetFullPath(output));
        return passed == Results.Count ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            Results.Add(new CaseResult { Name = name, Passed = true });
        }
        catch (Exception ex)
        {
            Results.Add(new CaseResult { Name = name, Passed = false, Message = ex.Message });
        }
    }

    private static void R7FireAt30Fps() => AssertFireRate(1f / 30f, 30 * 10);
    private static void R7FireAt60Fps() => AssertFireRate(1f / 60f, 60 * 10);
    private static void R7FireAt144Fps() => AssertFireRate(1f / 144f, 144 * 10);

    private static void AssertFireRate(float step, int frames)
    {
        FireScheduler scheduler = new FireScheduler();
        int shots = 0;
        for (int i = 0; i < frames; i++)
            shots += scheduler.Advance(step, true, 10f, 64);
        Assert(Math.Abs(shots - 100) <= 1, "应打出 100±1 发，实际 " + shots);
    }

    private static void LowFrameCatchUp()
    {
        FireScheduler scheduler = new FireScheduler();
        int first = scheduler.Advance(0.55f, true, 10f);
        int second = scheduler.Advance(0.045f, true, 10f);
        int third = scheduler.Advance(0.005f, true, 10f);
        Assert(first == 6, "0.55 秒应补发 6 发，实际 " + first);
        Assert(second == 0, "0.595 秒不应再发，实际 " + second);
        Assert(third == 1, "0.6 秒应补发第 7 发，实际 " + third);
    }

    private static void CooldownStepInvariance()
    {
        float[] steps = { 1f / 30f, 1f / 60f, 1f / 144f };
        for (int i = 0; i < steps.Length; i++)
        {
            CooldownTimer timer = new CooldownTimer();
            timer.Start(10f);
            int frames = (int)Math.Ceiling(9.9f / steps[i]);
            for (int f = 0; f < frames; f++)
                timer.Tick(steps[i]);
            Assert(!timer.Ready, "9.9 秒时不应就绪，步长 " + steps[i]);
            for (int f = 0; f < (int)Math.Ceiling(0.2f / steps[i]); f++)
                timer.Tick(steps[i]);
            Assert(timer.Ready, "10.1 秒时应就绪，步长 " + steps[i]);
        }
    }

    private static void UltimateChargeRules()
    {
        float[] steps = { 1f / 30f, 1f / 60f, 1f / 144f };
        for (int s = 0; s < steps.Length; s++)
        {
            AbilityClock clock = new AbilityClock();
            int frames = (int)Math.Round(10f / steps[s]);
            for (int i = 0; i < frames; i++)
                clock.Tick(steps[s]);
            AssertNear(8f, clock.UltimateCharge, 0.03f, "存活 10 秒应充 8%");
        }
        AbilityClock full = new AbilityClock();
        full.AddEffectiveDamage(1000f);
        AssertNear(80f, full.UltimateCharge, 0.001f, "有效伤害 1000 应加 80");
        full.AddKill();
        AssertNear(95f, full.UltimateCharge, 0.001f, "击杀应加 15");
        Assert(!full.TryUseUltimate(), "未满 100 不应释放");
        full.AddEffectiveDamage(1000f);
        AssertNear(100f, full.UltimateCharge, 0.001f, "充能应封顶 100");
        Assert(full.TryUseUltimate(), "满 100 应可释放");
        AssertNear(0f, full.UltimateCharge, 0.001f, "释放后应清空");
        full.Tick(5f);
        full.AddEffectiveDamage(500f);
        full.AddKill();
        AssertNear(0f, full.UltimateCharge, 0.001f, "持续期间不应充能");
        full.EndUltimate();
        full.Tick(1f);
        AssertNear(0.8f, full.UltimateCharge, 0.001f, "结束后应恢复存活充能");
    }

    private static void WaveClockStepInvariance()
    {
        float[] steps = { 1f / 30f, 1f / 60f, 1f / 144f };
        for (int s = 0; s < steps.Length; s++)
        {
            WaveFlowClock clock = new WaveFlowClock();
            clock.Start(3f);
            int frames = (int)Math.Round(3f / steps[s]);
            bool finished = false;
            for (int i = 0; i < frames; i++)
                finished = clock.Tick(steps[s]) || finished;
            Assert(finished, "3 秒准备应完成，步长 " + steps[s]);
        }
    }

    private static void TtkTable()
    {
        WeaponSpec r7 = WeaponSpec.R7();
        WeaponSpec p9 = WeaponSpec.P9();
        AssertTtk(100, r7, 2f, 2, 0.1f, "R7 100 头");
        AssertTtk(100, r7, 1f, 4, 0.3f, "R7 100 躯干");
        AssertTtk(100, r7, 0.75f, 5, 0.4f, "R7 100 四肢");
        AssertTtk(150, r7, 2f, 3, 0.2f, "R7 150 头");
        AssertTtk(150, r7, 1f, 6, 0.5f, "R7 150 躯干");
        AssertTtk(150, r7, 0.75f, 8, 0.7f, "R7 150 四肢");
        AssertTtk(300, r7, 2f, 6, 0.5f, "R7 300 头");
        AssertTtk(300, r7, 1f, 11, 1.0f, "R7 300 躯干");
        AssertTtk(300, r7, 0.75f, 15, 1.4f, "R7 300 四肢");

        AssertTtk(100, p9, 2f, 2, 0.25f, "P9 100 头");
        AssertTtk(100, p9, 1f, 3, 0.5f, "P9 100 躯干");
        AssertTtk(100, p9, 0.75f, 4, 0.75f, "P9 100 四肢");
        AssertTtk(150, p9, 2f, 2, 0.25f, "P9 150 头");
        AssertTtk(150, p9, 1f, 4, 0.75f, "P9 150 躯干");
        AssertTtk(150, p9, 0.75f, 6, 1.25f, "P9 150 四肢");
        AssertTtk(300, p9, 2f, 4, 0.75f, "P9 300 头");
        AssertTtk(300, p9, 1f, 8, 1.75f, "P9 300 躯干");
        AssertTtk(300, p9, 0.75f, 11, 2.5f, "P9 300 四肢");
    }

    private static void AssertTtk(float hp, WeaponSpec weapon, float multiplier, int shots, float seconds, string label)
    {
        TtkResult result = CombatMath.TimeToKill(hp, in weapon, multiplier);
        Assert(result.Shots == shots, label + " 发数应为 " + shots + "，实际 " + result.Shots);
        AssertNear(seconds, result.Seconds, 0.0001f, label + " 秒数");
    }

    private static void FalloffBoundaries()
    {
        WeaponSpec r7 = WeaponSpec.R7();
        WeaponSpec p9 = WeaponSpec.P9();
        AssertNear(1f, CombatMath.FalloffMultiplier(r7, 25f), 1e-5f, "R7 25m");
        AssertNear(0.85f, CombatMath.FalloffMultiplier(r7, 40f), 1e-4f, "R7 40m");
        AssertNear(0.7f, CombatMath.FalloffMultiplier(r7, 55f), 1e-5f, "R7 55m");
        AssertNear(0.7f, CombatMath.FalloffMultiplier(r7, 90f), 1e-5f, "R7 90m");
        AssertNear(1f, CombatMath.FalloffMultiplier(p9, 12f), 1e-5f, "P9 12m");
        AssertNear(0.825f, CombatMath.FalloffMultiplier(p9, 21f), 1e-4f, "P9 21m");
        AssertNear(0.65f, CombatMath.FalloffMultiplier(p9, 30f), 1e-5f, "P9 30m");
        AssertNear(0.65f, CombatMath.FalloffMultiplier(p9, 90f), 1e-5f, "P9 90m");
    }

    private static void ShotgunRules()
    {
        WeaponSpec s12 = WeaponSpec.S12();
        Assert(!s12.Automatic, "S-12 应为半自动");
        Assert(s12.PelletCount == 8, "S-12 每次扣扳机应发射 8 颗弹丸");
        Assert(s12.MagazineSize == 6 && s12.ReserveAmmo == 24, "S-12 弹药配置");
        AssertNear(152f, s12.DamagePerTrigger, 1e-4f, "S-12 满额单次扳机伤害");
        AssertTtk(100f, s12, 1f, 1, 0f, "S-12 100 躯干");
        AssertTtk(300f, s12, 1f, 2, 1f / 1.9f, "S-12 300 躯干");
        AssertTtk(300f, s12, 1.5f, 2, 1f / 1.9f, "S-12 300 头部");

        AssertNear(1f, CombatMath.FalloffMultiplier(s12, 12f), 1e-5f, "S-12 12m");
        AssertNear(0.7f, CombatMath.FalloffMultiplier(s12, 21f), 1e-4f, "S-12 21m");
        AssertNear(0.4f, CombatMath.FalloffMultiplier(s12, 30f), 1e-5f, "S-12 30m");
        AssertNear(0.4f, CombatMath.FalloffMultiplier(s12, 80f), 1e-5f, "S-12 80m");
        AssertNear(13.3f, CombatMath.DamagePerShot(s12, 21f, 1f), 1e-4f, "S-12 单颗弹丸中距离伤害");
    }

    private static void RailgunRules()
    {
        WeaponSpec v4 = WeaponSpec.V4();
        Assert(!v4.Automatic && v4.MagazineSize == 5 && v4.ReserveAmmo == 35, "V-4 应采用半自动五发弹匣");
        AssertNear(170f, v4.BaseDamage, 1e-5f, "V-4 基础伤害");
        AssertNear(2.3f, v4.HeadMultiplier, 1e-5f, "V-4 爆头倍率");
        AssertNear(1f, CombatMath.FalloffMultiplier(v4, 65f), 1e-5f, "V-4 65m 内无衰减");
        AssertNear(0.85f, CombatMath.FalloffMultiplier(v4, 110f), 1e-5f, "V-4 110m 衰减下限");
        AssertTtk(80f, v4, 1f, 1, 0f, "V-4 80 躯干");
        AssertTtk(300f, v4, 1f, 2, 1f / 1.7f, "V-4 300 躯干");
        AssertTtk(300f, v4, 2.3f, 1, 0f, "V-4 300 头部");
    }

    private static void WeaponRoleBalance()
    {
        WeaponSpec r7 = WeaponSpec.R7();
        WeaponSpec s12 = WeaponSpec.S12();
        WeaponSpec v4 = WeaponSpec.V4();
        float r7Dps = r7.BaseDamage * r7.FireRate;
        float s12Dps = s12.DamagePerTrigger * s12.FireRate;
        float v4Dps = v4.BaseDamage * v4.FireRate;
        Assert(s12Dps > r7Dps, "S-12 满命中持续输出应高于 R-7，实际 " + s12Dps + " 对 " + r7Dps);
        Assert(v4Dps > r7Dps, "V-4 持续输出应高于 R-7，实际 " + v4Dps + " 对 " + r7Dps);
        Assert(s12.DamagePerTrigger > r7.DamagePerTrigger, "S-12 单次扳机爆发应高于 R-7");
        Assert(v4.BaseDamage > r7.DamagePerTrigger, "V-4 单发伤害应高于 R-7 单发伤害");
    }

    private static void ArenaDimensionRules()
    {
        AssertNear(54f, GameRules.ArenaLengthX, 1e-4f, "场地 X 长度");
        AssertNear(45f, GameRules.ArenaWidthZ, 1e-4f, "场地 Z 宽度");
        AssertNear(1.35f, GameRules.ArenaScaleX, 1e-5f, "X 缩放");
        AssertNear(1.25f, GameRules.ArenaScaleZ, 1e-5f, "Z 缩放");
        Assert(GameRules.PlayableHalfExtentX < GameRules.ArenaLengthX * 0.5f, "X 活动边界必须位于场地内");
        Assert(GameRules.PlayableHalfExtentZ < GameRules.ArenaWidthZ * 0.5f, "Z 活动边界必须位于场地内");
        AssertNear(26.3f, GameRules.PlayableHalfExtentX, 1e-5f, "X 半边界");
        AssertNear(21.8f, GameRules.PlayableHalfExtentZ, 1e-5f, "Z 半边界");
    }

    private static void AiDifficultyRules()
    {
        AssertNear(0.85f, AiTactics.StageScalar(1), 1e-5f, "首关 AI 倍率");
        AssertNear(1.21f, AiTactics.StageScalar(10), 1e-5f, "第十关 AI 倍率");
        AssertNear(1.25f, AiTactics.StageScalar(99), 1e-5f, "AI 倍率上限");

        AiDifficultyProfile low = AiTactics.ProfileFor(AiTactics.StageScalar(1));
        AiDifficultyProfile high = AiTactics.ProfileFor(AiTactics.StageScalar(10));
        Assert(low.Scalar < high.Scalar, "关卡越高难度标量越大");
        Assert(low.ReactionMultiplier > high.ReactionMultiplier, "高难度应缩短反应时间");
        Assert(low.SpreadMultiplier > high.SpreadMultiplier, "高难度应收紧敌方散布");
        Assert(low.VisionBonus < high.VisionBonus, "高难度应扩大视觉距离");
        Assert(low.FlankDistance < high.FlankDistance, "高难度应扩大侧翼绕行距离");
        Assert(low.StrafePeriod > high.StrafePeriod, "高难度应缩短横移周期");
        Assert(low.AlertRadius < high.AlertRadius, "高难度应扩大协同警戒半径");
        Assert(low.HearingMultiplier < high.HearingMultiplier, "高难度应扩大听觉范围");
        Assert(AiTactics.HearingRange(EnemyKind.Rifleman, 1.2f) >
               AiTactics.HearingRange(EnemyKind.Rifleman, 0.8f), "听觉倍率应影响距离");

        CampaignSpec campaign = DefaultCatalog.Campaign();
        AssertNear(1.09f, campaign.GetStage(5).AiDifficulty, 1e-4f, "第五关首领 AI 倍率");
        AssertNear(1.29f, campaign.GetStage(10).AiDifficulty, 1e-4f, "第十关首领 AI 倍率");
        Assert(campaign.GetStage(10).AiDifficulty > campaign.GetStage(5).AiDifficulty, "首领关难度递增");
        Assert(!AiTactics.IsBossPhaseTwo(0.51f), "首领半血以上保持一阶段");
        Assert(AiTactics.IsBossPhaseTwo(0.5f), "首领半血进入二阶段");
        Assert(AiTactics.PhaseTwoBurstBonus(7) == 8, "二阶段连发数增加 1");
    }

    private static void KillChainRules()
    {
        KillChainTracker tracker = new KillChainTracker();
        Assert(tracker.RegisterKill() == 1, "首次击杀应开始连杀");
        tracker.Tick(3.9f);
        Assert(tracker.Count == 1 && tracker.Remaining > 0f, "窗口内保留连杀");
        Assert(tracker.RegisterKill() == 2, "4 秒内第二杀应续连杀");
        Assert(tracker.Best == 2, "最高连杀应更新");
        tracker.Tick(3.99f);
        Assert(tracker.Count == 2, "窗口结束前仍保留连杀");
        tracker.Tick(0.02f);
        Assert(tracker.Count == 0 && tracker.Remaining == 0f, "超过窗口应清零当前连杀");
        Assert(tracker.Best == 2, "清零当前连杀不得清掉最高记录");
        Assert(tracker.RegisterKill() == 1, "超时后重新从一连杀计算");
        tracker.Reset();
        Assert(tracker.Count == 0 && tracker.Best == 0 && tracker.Remaining == 0f, "重开应清空连杀");
    }

    private static void HealthPoolOrder()
    {
        HealthState health = new HealthState();
        health.Reset(150f, 40f);
        health.AddTemporaryShield(50f, 10f);
        health.AddTemporaryHealth(30f, 10f);
        AssertNear(60f, health.ApplyDamage(60f), 1e-4f, "第一击实扣");
        AssertNear(0f, health.TemporaryShield, 1e-4f, "临时护盾应先耗尽");
        AssertNear(20f, health.TemporaryHealth, 1e-4f, "临时生命应先于普通护盾扣除");
        AssertNear(40f, health.Shield, 1e-4f, "普通护盾未动");
        AssertNear(150f, health.Health, 1e-4f, "生命未动");
        health.ApplyDamage(70f);
        AssertNear(0f, health.TemporaryHealth, 1e-4f, "临时生命耗尽");
        AssertNear(0f, health.Shield, 1e-4f, "随后扣普通护盾");
        AssertNear(140f, health.Health, 1e-4f, "溢出伤害继续扣生命");
        AssertNear(20f, health.ApplyDamage(20f), 1e-4f, "只实扣剩余量");
        AssertNear(120f, health.Health, 1e-4f, "生命剩余");
        AssertNear(20f, health.Heal(20f), 1e-4f, "治疗不超过上限");
        AssertNear(140f, health.Health, 1e-4f, "生命剩余");
        AssertNear(10f, health.Heal(20f), 1e-4f, "再次治疗封顶");
        AssertNear(150f, health.Health, 1e-4f, "生命封顶");
        AssertNear(150f, health.ApplyDamage(9999f), 1e-4f, "致死伤害只按剩余生命结算");
        AssertNear(0f, health.Health, 1e-4f, "生命不会扣成负数");
        AssertNear(0f, health.ApplyDamage(10f), 1e-4f, "死亡后不再结算");
    }

    private static void TemporaryPoolRefresh()
    {
        HealthState health = new HealthState();
        health.Reset(150f, 40f);
        health.AddTemporaryShield(100f, 5f);
        health.Tick(2f);
        health.AddTemporaryShield(60f, 5f);
        AssertNear(100f, health.TemporaryShield, 1e-4f, "刷新时取较高值");
        AssertNear(5f, health.TemporaryShieldRemaining, 1e-4f, "刷新时重置持续时间");
        health.AddTemporaryHealth(30f, 4f);
        health.AddTemporaryHealth(50f, 4f);
        AssertNear(50f, health.TemporaryHealth, 1e-4f, "临时生命取较高值");
        health.Tick(5.1f);
        AssertNear(0f, health.TemporaryShield, 1e-4f, "临时护盾到期清空");
        AssertNear(0f, health.TemporaryHealth, 1e-4f, "临时生命到期清空");
    }

    private static void SpreadDiscSampling()
    {
        SpreadOffset center = CombatMath.SampleDisc(1.2f, 0f, 0.37f);
        AssertNear(0f, center.X, 1e-5f, "圆心 X");
        AssertNear(0f, center.Y, 1e-5f, "圆心 Y");
        SpreadOffset edge = CombatMath.SampleDisc(1.2f, 1f, 0f);
        AssertNear(1.2f, edge.X, 1e-4f, "圆周 X");
        AssertNear(0f, edge.Y, 1e-4f, "圆周 Y");
        for (int i = 1; i <= 100; i++)
        {
            float u = i / 100f;
            SpreadOffset p = CombatMath.SampleDisc(1.2f, u * u, 0.613f);
            double radius = Math.Sqrt(p.X * p.X + p.Y * p.Y);
            Assert(radius <= 1.2f + 1e-4f, "采样点必须位于圆盘内");
        }
    }

    private static void FovAndAdsFormula()
    {
        float vertical = CombatMath.VerticalFovFromHorizontal(90f, 16f / 9f);
        AssertNear(58.7155f, vertical, 0.01f, "16:9 下 90° 水平视野对应约 58.72° 垂直视野");
        AssertNear(90f, CombatMath.HorizontalFovFromVertical(vertical, 16f / 9f), 0.01f, "视野换算往返");
        float ratio = CombatMath.AdsSensitivityRatio(90f * 0.65f, 90f);
        float expected = (float)(Math.Tan(90.0 * 0.65 * Math.PI / 360.0) / Math.Tan(90.0 * Math.PI / 360.0));
        AssertNear(expected, ratio, 1e-5f, "开镜灵敏度倍率");
        Assert(ratio > 0.55f && ratio < 0.57f, "90° 到 58.5° 的倍率应约为 0.56");
    }

    private static void HeroCatalog()
    {
        HeroSpec[] heroes = DefaultCatalog.Heroes();
        Assert(heroes.Length == 4, "应有 4 名角色");
        Assert(heroes[0].Id == HeroId.Pozhen && heroes[0].MaxHealth == 175f && heroes[0].Q.Cooldown == 10f, "破阵数值");
        Assert(heroes[1].Id == HeroId.Hunter && heroes[1].MaxHealth == 155f && heroes[1].MaxShield == 45f && Math.Abs(heroes[1].MoveSpeedMultiplier - 1.08f) < 1e-5f, "猎隼数值");
        Assert(heroes[2].Id == HeroId.Fortress && heroes[2].MaxHealth == 220f && heroes[2].MaxShield == 70f &&
               Math.Abs(heroes[2].MoveSpeedMultiplier - 0.9f) < 1e-5f, "堡垒数值");
        Assert(heroes[3].Id == HeroId.Medic && heroes[3].MaxHealth == 150f && heroes[3].MaxShield == 0f && heroes[3].PassiveHealthRegenPerSecond == 22f && heroes[3].E.Cooldown == 16f, "灵医数值");
        Assert(heroes[0].E.DamageReduction == 0.3f && heroes[0].E.Amount == 6f && heroes[0].E.Duration == 0.2f, "战术突进");
        Assert(heroes[1].Q.Radius == 25f && heroes[1].X.Radius == 35f && heroes[1].X.Duration == 8f, "猎隼侦测");
        Assert(heroes[2].Q.ShieldDurability == 400f && heroes[2].Q.Duration == 6f && heroes[2].X.Amount == 150f, "堡垒护盾");
        Assert(heroes[3].Q.Amount == 30f && heroes[3].Q.SecondaryAmount == 30f && heroes[3].E.Duration == 8f, "灵医治疗");
    }

    private static void EnemyCatalog()
    {
        EnemySpec[] enemies = DefaultCatalog.Enemies();
        Assert(enemies.Length == 7, "应有 7 类敌人");
        Assert(enemies[0].MaxHealth == 80f && enemies[0].MoveSpeed == 4.8f && enemies[0].BurstCount == 3 && enemies[0].DamagePerShot == 8f, "突击兵");
        Assert(enemies[1].MaxHealth == 120f && enemies[1].MoveSpeed == 3.6f && enemies[1].BurstCount == 3 && enemies[1].DamagePerShot == 10f, "步枪兵");
        Assert(enemies[2].MaxHealth == 300f && enemies[2].MoveSpeed == 2.6f && enemies[2].BurstCount == 5 && enemies[2].DamagePerShot == 9f && enemies[2].WindupDuration == 0.8f, "重装兵");
        Assert(enemies[3].Kind == EnemyKind.Boss && enemies[3].IsBoss && enemies[3].MaxHealth == 1100f &&
               enemies[3].BurstCount == 7 && enemies[3].WindupDuration == 1.05f, "首领配置");
        Assert(enemies[4].Kind == EnemyKind.FlameRaider && enemies[4].IsMelee && enemies[4].Element == ElementEffectKind.Burn && enemies[4].IsElementalMelee, "炽刃突袭兵");
        Assert(enemies[5].Kind == EnemyKind.FrostBruiser && enemies[5].IsMelee && enemies[5].Element == ElementEffectKind.Chill && enemies[5].ElementSlowFraction > 0f, "霜甲重卫");
        Assert(enemies[6].Kind == EnemyKind.ShockStalker && enemies[6].IsMelee && enemies[6].Element == ElementEffectKind.Shock && enemies[6].LungeSpeed > 0f, "雷影双刃");
    }

    private static void WaveCatalog()
    {
        WaveSpec[] waves = DefaultCatalog.Waves();
        int[] expected = { 4, 5, 5, 8, 6 };
        Assert(waves.Length == 5, "应有 5 波");
        for (int i = 0; i < waves.Length; i++)
        {
            Assert(waves[i].TotalEnemies == expected[i], "第 " + (i + 1) + " 波人数");
            Assert(waves[i].PreparationSeconds == 3f && waves[i].WarningSeconds == 1.5f, "准备与预警时间");
        }
        Assert(waves[2].Entries[1].Kind == EnemyKind.Heavy && waves[2].Entries[1].Count == 1, "第 3 波重装兵");
        Assert(waves[4].Entries[0].Kind == EnemyKind.Heavy && waves[4].Entries[0].Count == 1, "第 5 波重装兵");
    }

    private static void CampaignCatalog()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        Assert(campaign.TotalStages == 20, "默认应有 20 关");
        Assert(campaign.BossInterval == 5, "每 5 关应设置首领关");
        for (int i = 0; i < campaign.TotalStages; i++)
        {
            StageSpec stage = campaign.Stages[i];
            Assert(stage.Index == i + 1 && stage.TotalWaves >= 2, "关卡编号与波次");
            bool hasBoss = false;
            for (int w = 0; w < stage.Waves.Length; w++)
                for (int e = 0; e < stage.Waves[w].Entries.Length; e++)
                    if (stage.Waves[w].Entries[e].Kind == EnemyKind.Boss && stage.Waves[w].Entries[e].Count > 0)
                        hasBoss = true;
            bool shouldBoss = (i + 1) % 5 == 0;
            Assert(hasBoss == shouldBoss && stage.IsBossStage == shouldBoss, "首领关节奏：第 " + (i + 1) + " 关");
        }
        Assert(campaign.GetStage(5).BossPattern == BossPattern.Breacher, "第 5 关首领类型");
        Assert(campaign.GetStage(10).BossPattern == BossPattern.MoltenOverlord, "第 10 关首领类型");
        Assert(campaign.GetStage(15).BossPattern == BossPattern.StormMarshal, "第 15 关独立首领类型");
        Assert(campaign.GetStage(15).LayoutVariant == StageLayoutVariant.StormCorridor, "第 15 关专属场地变体");
        Assert(campaign.GetStage(15).DeviceEffect == StageDeviceEffect.BossDisruptor, "第 15 关战术终端");
        Assert(campaign.GetStage(20).BossPattern == BossPattern.EclipseWarden, "第 20 关独立首领类型");
        Assert(campaign.GetStage(20).LayoutVariant == StageLayoutVariant.EclipseGate, "第 20 关专属场地变体");
        Assert(campaign.GetStage(20).DeviceEffect == StageDeviceEffect.NanoRepair, "第 20 关战术终端");
        Assert(campaign.GetStage(20).Rule == StageRule.FinalStand, "第 20 关独立终局规则");
        for (int i = 15; i < campaign.TotalStages; i++)
        {
            StageSpec stage = campaign.Stages[i];
            for (int earlier = 0; earlier < i; earlier++)
            {
                Assert(stage.LayoutVariant != campaign.Stages[earlier].LayoutVariant,
                    "新关卡不能复用旧场地变体：第 " + (i + 1) + " 关");
                if (earlier >= 15)
                    Assert(stage.Rule != campaign.Stages[earlier].Rule,
                        "新增五关应各用不同规则：第 " + (i + 1) + " 关");
            }
        }
        for (int i = 0; i < campaign.TotalStages; i++)
            Assert(campaign.Stages[i].DeviceEffect != StageDeviceEffect.None,
                "每关应配置可交互终端：" + (i + 1));
    }


    private static void AmmoModeRulesChecks()
    {
        Assert(AmmoModeRules.Next(AmmoMode.Standard) == AmmoMode.InfiniteReserve, "标准切到无限备弹");
        Assert(AmmoModeRules.Next(AmmoMode.InfiniteReserve) == AmmoMode.InfiniteMagazine, "无限备弹切到无限弹匣");
        Assert(AmmoModeRules.Next(AmmoMode.InfiniteMagazine) == AmmoMode.Standard, "无限弹匣循环回标准");
        Assert(AmmoModeRules.Normalize((AmmoMode)99) == AmmoMode.Standard, "非法档位回退标准");
        Assert(!AmmoModeRules.HasInfiniteReserve(AmmoMode.Standard, false), "标准模式备弹有限");
        Assert(AmmoModeRules.HasInfiniteReserve(AmmoMode.InfiniteReserve, false), "无限备弹模式开启");
        Assert(AmmoModeRules.HasInfiniteMagazine(AmmoMode.InfiniteMagazine, false), "无限弹匣模式开启");
        Assert(!AmmoModeRules.HasInfiniteMagazine(AmmoMode.InfiniteMagazine, true), "训练靶场保持无限备弹而非无限弹匣");
        Assert(AmmoModeRules.HasInfiniteReserve(AmmoMode.Standard, true), "训练靶场始终无限备弹");
    }

    private static void AmmoEligibilityChecks()
    {
        Assert(AmmoEligibilityRules.AllowsCampaignClear(AmmoMode.Standard), "标准弹药可正式通关");
        Assert(AmmoEligibilityRules.AllowsCampaignClear(AmmoMode.InfiniteReserve), "无限备弹可正式通关");
        Assert(!AmmoEligibilityRules.AllowsCampaignClear(AmmoMode.InfiniteMagazine), "无限弹匣不推进正式通关");
        Assert(AmmoEligibilityRules.AllowsFirstClearReward(AmmoMode.InfiniteReserve), "无限备弹保留首通奖励");
        Assert(!AmmoEligibilityRules.AllowsFirstClearReward(AmmoMode.InfiniteMagazine), "无限弹匣不发首通奖励");
        for (int i = 0; i < AmmoModeRules.OptionCount; i++)
        {
            AmmoMode mode = (AmmoMode)i;
            Assert(AmmoEligibilityRules.AllowsRepeatClearReward(mode), "三档弹药都保留重复通关补给");
            Assert(AmmoEligibilityRules.AllowsFailureSalvage(mode), "三档弹药都保留失败补给");
            Assert(AmmoEligibilityRules.AllowsEndlessRecord(mode) == (mode == AmmoMode.Standard),
                "只有标准弹药写无尽纪录");
            Assert(AmmoEligibilityRules.AllowsBossRushRecord(mode) == (mode == AmmoMode.Standard),
                "只有标准弹药写首领连战纪录");
        }
    }

    private static void HeavyLoadoutChecks()
    {
        string[] canonical = HeavyWeaponLoadoutRules.OrderedWeaponIds(InitialHeavyWeapon.None);
        Assert(string.Join(",", canonical) == "r7,p9,s12,v4,awm", "默认顺序保持不变");
        Assert(HeavyWeaponLoadoutRules.InitialUnlockedMask(InitialHeavyWeapon.None) == 0b011,
            "未选择重武器只解锁前两槽");

        string[] v4 = HeavyWeaponLoadoutRules.OrderedWeaponIds(InitialHeavyWeapon.V4);
        Assert(string.Join(",", v4) == "r7,p9,v4,s12,awm", "V-4 研发后进入第三槽");
        Assert(HeavyWeaponLoadoutRules.InitialUnlockedMask(InitialHeavyWeapon.V4) == 0b111,
            "选择重武器后解锁前三槽");

        string[] awm = HeavyWeaponLoadoutRules.OrderedWeaponIds(InitialHeavyWeapon.AWM);
        Assert(string.Join(",", awm) == "r7,p9,awm,s12,v4", "AWM 研发后进入第三槽");
        Assert(HeavyWeaponLoadoutRules.CanonicalIndex("r7") == 0 &&
               HeavyWeaponLoadoutRules.CanonicalIndex("awm") == 4 &&
               HeavyWeaponLoadoutRules.CanonicalIndex("unknown") == -1, "统计下标按武器 ID 固定");
        Assert(HeavyWeaponLoadoutRules.CanonicalIndexForSlot(InitialHeavyWeapon.V4, 2) == 3 &&
               HeavyWeaponLoadoutRules.CanonicalIndexForSlot(InitialHeavyWeapon.V4, 3) == 2 &&
               HeavyWeaponLoadoutRules.CanonicalIndexForSlot(InitialHeavyWeapon.AWM, 2) == 4 &&
               HeavyWeaponLoadoutRules.CanonicalIndexForSlot(InitialHeavyWeapon.AWM, 3) == 2 &&
               HeavyWeaponLoadoutRules.CanonicalIndexForSlot(InitialHeavyWeapon.AWM, 4) == 3,
            "物理槽位映射只改变切枪顺序，不改变武器固定下标");
        Assert(HeavyWeaponLoadoutRules.CanonicalUnlockedMask(InitialHeavyWeapon.None) == 0b011 &&
               HeavyWeaponLoadoutRules.CanonicalUnlockedMask(InitialHeavyWeapon.S12) == 0b111 &&
               HeavyWeaponLoadoutRules.CanonicalUnlockedMask(InitialHeavyWeapon.V4) == 0b1011 &&
               HeavyWeaponLoadoutRules.CanonicalUnlockedMask(InitialHeavyWeapon.AWM) == 0b10011,
            "固定解锁掩码随初始重武器的身份换算");
        Assert(HeavyWeaponLoadoutRules.NormalizeSelection(InitialHeavyWeapon.V4, 0, 0, 0) ==
               InitialHeavyWeapon.None, "未研发的选择会回退为不携带");
    }

    private static void HeavyResearchChecks()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        Assert(campaign.HeavyResearch != null && campaign.HeavyResearch.Length == 3,
            "默认目录包含三项重武器研发");
        CampaignRules.GetHeavyResearchCost(campaign, InitialHeavyWeapon.S12, out int credits,
            out int alloy, out int cores);
        Assert(credits == 360 && alloy == 12 && cores == 1, "S-12 研发费用");
        CampaignRules.GetHeavyResearchCost(campaign, InitialHeavyWeapon.V4, out credits,
            out alloy, out cores);
        Assert(credits == 720 && alloy == 28 && cores == 4, "V-4 研发费用");
        CampaignRules.GetHeavyResearchCost(campaign, InitialHeavyWeapon.AWM, out credits,
            out alloy, out cores);
        Assert(credits == 1200 && alloy == 48 && cores == 8, "AWM 研发费用");

        CampaignProgress progress = new CampaignProgress
        {
            Credits = 5000,
            Alloy = 200,
            DataCores = 30
        };
        CampaignRules.Normalize(progress, campaign);
        Assert(!CampaignRules.CanResearchHeavy(progress, campaign, InitialHeavyWeapon.S12,
            out string reason) && reason.Contains("第 5 关"), "未通关前置关卡时不能研发");
        Assert(!CampaignRules.TryResearchHeavy(progress, campaign, InitialHeavyWeapon.S12,
            out _, out _, out _), "前置关卡不足时拒绝研发");
        Assert(progress.HeavyS12Level == 0 && progress.Credits == 5000, "拒绝研发不扣资源");

        for (int stage = 1; stage <= 5; stage++)
            CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(stage), out _, out _);
        int beforeCredits = progress.Credits;
        int beforeAlloy = progress.Alloy;
        int beforeCores = progress.DataCores;
        Assert(CampaignRules.TryResearchHeavy(progress, campaign, InitialHeavyWeapon.S12,
            out credits, out alloy, out cores), "通关第 5 关后可研发 S-12");
        Assert(progress.HeavyS12Level == 1 && credits == 360 && alloy == 12 && cores == 1,
            "研发完成写入等级并返回实际费用");
        Assert(progress.Credits == beforeCredits - credits &&
               progress.Alloy == beforeAlloy - alloy &&
               progress.DataCores == beforeCores - cores, "研发只扣一次费用");
        int afterCredits = progress.Credits;
        Assert(!CampaignRules.TryResearchHeavy(progress, campaign, InitialHeavyWeapon.S12,
            out _, out _, out _) && progress.Credits == afterCredits, "已研发武器不能重复扣费");
        Assert(CampaignRules.TrySetInitialHeavy(progress, InitialHeavyWeapon.S12),
            "研发完成后可设为初始槽");
        Assert(!CampaignRules.TrySetInitialHeavy(progress, InitialHeavyWeapon.V4),
            "未研发武器不能设为初始槽");
    }

    private static void CampaignSaveMigrationChecks()
    {
        CampaignProgress progress = new CampaignProgress
        {
            Version = 2,
            HighestUnlockedStage = 12,
            Credits = 345,
            Alloy = 21,
            DataCores = 4,
            HeavyV4Level = 1,
            InitialHeavy = InitialHeavyWeapon.V4
        };
        Assert(CampaignSaveMigrations.TryMigrateToCurrent(progress), "版本二可迁移");
        Assert(progress.Version == CampaignRules.CurrentVersion, "迁移后版本号更新");
        Assert(progress.Credits == 345 && progress.Alloy == 21 && progress.DataCores == 4,
            "迁移不改已有资源");
        Assert(progress.HeavyV4Level == 1 && progress.InitialHeavy == InitialHeavyWeapon.V4,
            "迁移保留已研发与已选初始槽");

        CampaignProgress newer = new CampaignProgress { Version = CampaignRules.CurrentVersion + 1 };
        Assert(!CampaignSaveMigrations.TryMigrateToCurrent(newer), "高于当前程序的存档应拒绝");
    }

    private static void AssistedStageClearChecks()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        StageSpec stage = campaign.GetStage(1);
        CampaignProgress progress = new CampaignProgress { HighestUnlockedStage = 1 };
        LootRewardSpec expected = CampaignRules.CalculateStageReward(stage, false,
            campaign.RepeatClearRewardMultiplier, 0);
        Assert(CampaignRules.ApplyStageClearForMode(progress, campaign, stage, 1f,
            AmmoMode.InfiniteMagazine, out LootRewardSpec reward, out bool firstClear, out bool formalClear),
            "无限弹匣仍可结算辅助补给");
        Assert(!formalClear && !firstClear, "无限弹匣不发首通");
        Assert(!progress.StageCleared[0] && progress.HighestUnlockedStage == 1,
            "无限弹匣不写通关标记也不解锁下一关");
        Assert(progress.Credits == expected.Credits && progress.Alloy == expected.Alloy &&
               progress.DataCores == expected.DataCores, "辅助补给按重复通关档计算");
        Assert(reward.Credits == expected.Credits && reward.Alloy == expected.Alloy &&
               reward.DataCores == expected.DataCores, "返回的补给明细与入账一致");
    }

    private static void ElementStatusRulesChecks()
    {
        ElementStatusModel status = new ElementStatusModel();
        status.Apply(ElementEffectKind.Burn, 9f, 3f, 0f, 1f);
        status.Apply(ElementEffectKind.Chill, 0f, 3.2f, 0.38f, 1f);
        status.Apply(ElementEffectKind.Shock, 5f, 2.8f, 0.22f, 1f);
        float expectedSlow = (1f - 0.38f) * (1f - 0.22f);
        AssertNear(expectedSlow, status.MoveSpeedMultiplier(), 0.0001f, "寒霜与感电减速叠乘");
        float burn = status.Tick(1f);
        AssertNear(9f, burn, 0.0001f, "灼烧每秒伤害");
        Assert(status.HudSummary().Contains("灼烧") && status.HudSummary().Contains("寒霜"), "HUD 状态文本包含元素状态");
        status.Clear();
        Assert(!status.HasAny && Math.Abs(status.MoveSpeedMultiplier() - 1f) < 0.0001f && status.Tick(1f) == 0f, "清除后不再跳伤与减速");
    }

    private static void MeleeFanBoundaryChecks()
    {
        Assert(ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f, 0f, 2.8f, 3f, 62f, out float d1), "正前方射程内命中");
        Assert(d1 > 2.7f, "距离计算");
        Assert(!ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f, 0f, 3.2f, 3f, 62f, out _), "超出射程不命中");
        Assert(!ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f, 3f, 0f, 3.5f, 62f, out _), "背后与侧后扇形外不命中");
        Assert(ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f, 2.1f, 2.1f, 3.5f, 62f, out _), "45 度夹角内命中");
        Assert(!ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f, 2.9f, 1f, 3.5f, 62f, out _), "71 度夹角超扇形不命中");
        AssertMeleeFanBoundary(62f, "炽刃");
        AssertMeleeFanBoundary(85f, "霜卫");
        AssertMeleeFanBoundary(70f, "雷影");
        EnemySpec[] enemies = DefaultCatalog.Enemies();
        AssertNear(62f, FindEnemy(enemies, EnemyKind.FlameRaider).MeleeHalfAngle, 0.0001f, "炽刃半角");
        AssertNear(85f, FindEnemy(enemies, EnemyKind.FrostBruiser).MeleeHalfAngle, 0.0001f, "霜卫半角");
        AssertNear(70f, FindEnemy(enemies, EnemyKind.ShockStalker).MeleeHalfAngle, 0.0001f, "雷影半角");
    }

    private static void AssertMeleeFanBoundary(float halfAngle, string label)
    {
        double inside = (halfAngle - 0.5f) * Math.PI / 180.0;
        double outside = (halfAngle + 0.5f) * Math.PI / 180.0;
        Assert(ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f,
            (float)(Math.Sin(inside) * 2.4), (float)(Math.Cos(inside) * 2.4), 3f, halfAngle, out _),
            label + "扇形内缘命中");
        Assert(!ElementStatusRules.IsInsideMeleeFan(0f, 0f, 0f, 1f,
            (float)(Math.Sin(outside) * 2.4), (float)(Math.Cos(outside) * 2.4), 3f, halfAngle, out _),
            label + "扇形外缘不命中");
    }

    private static EnemySpec FindEnemy(EnemySpec[] enemies, EnemyKind kind)
    {
        for (int i = 0; i < enemies.Length; i++)
            if (enemies[i].Kind == kind)
                return enemies[i];
        throw new InvalidOperationException("缺少敌人配置：" + kind);
    }

    private static void SurvivalCurveChecks()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        float previous = 0f;
        for (int i = 1; i <= campaign.TotalStages; i++)
        {
            StageSpec stage = campaign.GetStage(i);
            Assert(stage.EnemyDamageMultiplier <= 1.38f + 0.001f, "第 " + i + " 关伤害倍率不超过 1.38");
            Assert(stage.EnemyDamageMultiplier >= previous - 0.001f, "伤害曲线随关卡单调不降");
            previous = stage.EnemyDamageMultiplier;
            if (i >= 3)
            {
                bool hasMelee = false;
                for (int w = 0; w < stage.Waves.Length; w++)
                    for (int e = 0; e < stage.Waves[w].Entries.Length; e++)
                        if (stage.Waves[w].Entries[e].Kind == EnemyKind.FlameRaider ||
                            stage.Waves[w].Entries[e].Kind == EnemyKind.FrostBruiser ||
                            stage.Waves[w].Entries[e].Kind == EnemyKind.ShockStalker)
                            hasMelee = true;
                Assert(hasMelee, "第 " + i + " 关应混入近战元素兵");
            }
        }
        AssertNear(1.75f, SurvivalBalanceRules.EndlessDamageMultiplier(80), 0.0001f, "无尽伤害倍率封顶");
    }

    private static void ExpandedUpgradeCatalogChecks()
    {
        Assert(EndlessProgressionRules.UpgradeCount == 24, "强化卡总数应为二十四张");
        Assert(Enum.GetValues(typeof(EndlessUpgradeId)).Length == EndlessProgressionRules.UpgradeCount,
            "枚举编号必须与强化池数量一致");
        HashSet<string> titles = new HashSet<string>();
        for (int i = 0; i < EndlessProgressionRules.UpgradeCount; i++)
        {
            EndlessUpgradeId id = (EndlessUpgradeId)i;
            EndlessUpgradeDefinition definition = EndlessProgressionRules.Get(id);
            Assert(definition.Id == id, "每张强化卡都应按连续编号取得");
            Assert(!string.IsNullOrWhiteSpace(definition.Title) &&
                   !string.IsNullOrWhiteSpace(definition.Description) &&
                   !string.IsNullOrWhiteSpace(definition.BuildLabel) &&
                   !string.IsNullOrWhiteSpace(definition.Rarity), "强化卡文案不能为空：" + id);
            Assert(definition.MaxStacks > 0, "强化卡必须声明叠层上限：" + id);
            Assert(titles.Add(definition.Title), "强化卡名称不可重复：" + definition.Title);
        }

        int[] stacks = new int[EndlessProgressionRules.UpgradeCount];
        EndlessUpgradeId cappedId = EndlessUpgradeId.HeavyMagazine;
        stacks[(int)cappedId] = EndlessProgressionRules.Get(cappedId).MaxStacks;
        for (int seed = 1; seed <= 40; seed++)
        {
            EndlessUpgradeDefinition[] choices =
                EndlessProgressionRules.CreateChoices(seed, seed * 131, stacks);
            for (int i = 0; i < choices.Length; i++)
                Assert(choices[i].Id != cappedId, "新增强化满层后也应退出常规候选");
        }
        for (int i = 0; i < stacks.Length; i++)
            stacks[i] = EndlessProgressionRules.Get((EndlessUpgradeId)i).MaxStacks;
        EndlessUpgradeDefinition[] fallback = EndlessProgressionRules.CreateChoices(90, 991, stacks);
        Assert(fallback.Length == 3 && fallback[0].Id != fallback[1].Id &&
               fallback[1].Id != fallback[2].Id && fallback[0].Id != fallback[2].Id,
            "二十四张全部满层时仍应返回三张不重复的兜底卡");
    }

    private static void ExpandedUpgradeBalanceChecks()
    {
        float expectedDamage = 1f + 2f * 0.18f + 3f * 0.15f + 4f * 0.08f +
                               6f * 0.10f + 7f * 0.08f;
        float actualDamage = EndlessUpgradeBalanceRules.WeaponDamageMultiplier(
            2, 3, true, 4, 9f, 5, 6, true, 7, true);
        AssertNear(expectedDamage, actualDamage, 0.0001f, "所有增伤词条必须在同一个加法池结算");
        float lightDamage = EndlessUpgradeBalanceRules.WeaponDamageMultiplier(
            2, 3, false, 4, 9f, 5, 6, true, 7, true);
        AssertNear(expectedDamage - 3f * 0.15f, lightDamage, 0.0001f, "轻型武器不享受重武器专属增伤");
        AssertNear(1.16f, EndlessUpgradeBalanceRules.WeaponDamageMultiplier(
            0, 0, false, 1, 18f, 2, 0, false, 0, false), 0.0001f, "十八米外触发远距校准");
        AssertNear(1f, EndlessUpgradeBalanceRules.WeaponDamageMultiplier(
            0, 0, false, 1, 9.01f, 1, 1, false, 1, false), 0.0001f, "近远距区间外不误触发词条");

        AssertNear(1.38f, EndlessUpgradeBalanceRules.FireRateMultiplier(2, 3, true), 0.0001f,
            "重武器射速与全局射速同池相加");
        AssertNear(1.2f, EndlessUpgradeBalanceRules.FireRateMultiplier(2, 3, false), 0.0001f,
            "轻型武器不享受重武器射速");
        AssertNear(0.5f, EndlessUpgradeBalanceRules.HeavySpreadMultiplier(99), 0.0001f,
            "重武器散布最低保留百分之五十");
        Assert(EndlessUpgradeBalanceRules.HeavyMagazineBonus(3) == 3 &&
               EndlessUpgradeBalanceRules.HeavyMagazineBonus(99) == 4, "重武器弹匣强化最多增加四发");
        AssertNear(18f, EndlessUpgradeBalanceRules.FieldRecoveryPerSecond(6), 0.0001f, "战地自愈每秒恢复");
        AssertNear(20f, EndlessUpgradeBalanceRules.ShieldOnWaveClear(2), 0.0001f, "清波临时护盾");
        AssertNear(1.3f, EndlessUpgradeBalanceRules.UltimateDurationMultiplier(3), 0.0001f,
            "终极持续时间倍率");
        AssertNear(1.36f, EndlessUpgradeBalanceRules.FragmentGrenadeDamageMultiplier(2), 0.0001f,
            "破片增伤");
        AssertNear(1.16f, EndlessUpgradeBalanceRules.FragmentGrenadeRadiusMultiplier(2), 0.0001f,
            "破片扩散");
        AssertNear(4f, EndlessUpgradeBalanceRules.KillHealing(2), 0.0001f, "击杀回血");
    }

    private static void SupplyUpgradeLateCostChecks()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        SupplyUpgradeKind[] kinds =
        {
            SupplyUpgradeKind.Armor, SupplyUpgradeKind.Ammo, SupplyUpgradeKind.Salvage
        };
        for (int i = 0; i < kinds.Length; i++)
            Assert(campaign.GetUpgrade(kinds[i]).MaxLevel == 5, "补给强化上限应为五级：" + kinds[i]);

        SupplyUpgradeSpec armor = campaign.GetUpgrade(SupplyUpgradeKind.Armor);
        CampaignProgress progress = new CampaignProgress { ArmorLevel = 3 };
        CampaignRules.GetUpgradeCost(progress, armor, out int credits, out int alloy, out int cores);
        Assert(credits == 416 && alloy == 13 && cores == 5, "第四级按基础递增费用乘一点六并远离零取整");
        progress.ArmorLevel = 4;
        CampaignRules.GetUpgradeCost(progress, armor, out credits, out alloy, out cores);
        Assert(credits == 640 && alloy == 20 && cores == 8, "第五级按基础递增费用乘二");

        progress.Credits = 640;
        progress.Alloy = 20;
        progress.DataCores = 8;
        Assert(CampaignRules.TryBuyUpgrade(progress, campaign, SupplyUpgradeKind.Armor,
            out _, out _, out _), "资源足够时应可购买第五级");
        Assert(progress.ArmorLevel == 5 && progress.Credits == 0 && progress.Alloy == 0 &&
               progress.DataCores == 0, "第五级正确扣费");
        Assert(!CampaignRules.TryBuyUpgrade(progress, campaign, SupplyUpgradeKind.Armor,
            out _, out _, out _), "达到五级后不能继续购买");
    }

    private static void CampaignHealthCurveChecks()
    {
        AssertNear(2.7f, SurvivalBalanceRules.CampaignHealthCurve(2.7f, 11), 0.0001f,
            "第十一关及以前保留作者倍率");
        AssertNear(1.92f, SurvivalBalanceRules.CampaignHealthCurve(2.7f, 12), 0.0001f,
            "第十二关开始按目标曲线收敛");
        AssertNear(2.48f, SurvivalBalanceRules.CampaignHealthCurve(3.4f, 20), 0.0001f,
            "第二十关目标倍率");
        AssertNear(1.5f, SurvivalBalanceRules.CampaignHealthCurve(1.5f, 20), 0.0001f,
            "作者倍率低于收敛线时不得反向抬高");
        AssertNear(1f, SurvivalBalanceRules.CampaignHealthCurve(0f, 20), 0.0001f,
            "无效倍率回退为一");
    }

    private static void HighGroundCounterplayRuleChecks()
    {
        Assert(BossCounterplayRules.SupportsHighGroundStrike(BossPattern.StormMarshal) &&
               BossCounterplayRules.SupportsHighGroundStrike(BossPattern.EclipseWarden),
            "天穹执政官与星蚀典狱长应支持高台点名");
        Assert(!BossCounterplayRules.SupportsHighGroundStrike(BossPattern.Standard) &&
               !BossCounterplayRules.SupportsHighGroundStrike(BossPattern.Breacher) &&
               !BossCounterplayRules.SupportsHighGroundStrike(BossPattern.MoltenOverlord),
            "其他首领不应误触发高台点名");
        Assert(BossCounterplayRules.IsHighGroundTarget(2.25f, 1f), "一点二五米高度差应可触发");
        Assert(!BossCounterplayRules.IsHighGroundTarget(2.24f, 1f), "低于高度阈值不触发");
        Assert(BossCounterplayRules.IsWithinTriggerRange(32f, 0f) &&
               !BossCounterplayRules.IsWithinTriggerRange(32.01f, 0f), "三十二米触发边界");
        Assert(BossCounterplayRules.IsInsideBlast(3.8f, 2f, 0f) &&
               !BossCounterplayRules.IsInsideBlast(3.81f, 0f, 0f) &&
               !BossCounterplayRules.IsInsideBlast(0f, 2.01f, 0f),
            "落弹半径与垂直容差边界");
        AssertNear(20f, BossCounterplayRules.StrikeDamage(8f), 0.0001f, "高台点名伤害倍率");
        AssertNear(0f, BossCounterplayRules.StrikeDamage(-5f), 0.0001f, "负伤害输入钳制为零");
    }

    private static void CampaignLootTiers()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        StageSpec normal4 = campaign.GetStage(4);
        StageSpec boss5 = campaign.GetStage(5);
        StageSpec normal9 = campaign.GetStage(9);
        StageSpec boss10 = campaign.GetStage(10);
        StageSpec normal14 = campaign.GetStage(14);
        StageSpec boss15 = campaign.GetStage(15);
        StageSpec normal19 = campaign.GetStage(19);
        StageSpec boss20 = campaign.GetStage(20);
        Assert(boss5.ClearReward.Credits >= normal4.ClearReward.Credits * 2, "第 5 关信用点应明显高于第 4 关");
        Assert(boss5.ClearReward.Alloy >= normal4.ClearReward.Alloy * 2, "第 5 关合金应明显高于第 4 关");
        Assert(boss5.ClearReward.DataCores >= 2, "第 5 关应掉落数据核心");
        Assert(boss10.ClearReward.Credits >= normal9.ClearReward.Credits * 2, "第 10 关信用点应明显高于第 9 关");
        Assert(boss10.ClearReward.Alloy >= normal9.ClearReward.Alloy * 2, "第 10 关合金应明显高于第 9 关");
        Assert(boss10.ClearReward.DataCores >= 4, "第 10 关应掉落更多数据核心");
        Assert(boss15.ClearReward.Credits >= normal14.ClearReward.Credits * 2, "第 15 关信用点应明显高于第 14 关");
        Assert(boss15.ClearReward.Alloy >= normal14.ClearReward.Alloy * 2, "第 15 关合金应明显高于第 14 关");
        Assert(boss15.ClearReward.DataCores >= 8, "第 15 关应掉落最终档数据核心");
        Assert(boss20.ClearReward.Credits >= normal19.ClearReward.Credits * 2, "第 20 关信用点应明显高于第 19 关");
        Assert(boss20.ClearReward.Alloy >= normal19.ClearReward.Alloy * 2, "第 20 关合金应明显高于第 19 关");
        Assert(boss20.ClearReward.DataCores >= 14, "第 20 关应掉落终局档数据核心");
    }

    private static void CampaignProgressRules()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        CampaignProgress progress = new CampaignProgress();
        CampaignRules.Normalize(progress, campaign);
        Assert(progress.HighestUnlockedStage == 1 && progress.StageCleared.Length == 20, "新档解锁第一关");

        LootRewardSpec firstReward;
        bool firstClear;
        Assert(CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(1), out firstReward, out firstClear), "首关结算");
        Assert(firstClear && firstReward.Credits == 80 && progress.HighestUnlockedStage == 2, "首关奖励与解锁");

        LootRewardSpec repeatReward;
        CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(1), out repeatReward, out firstClear);
        Assert(!firstClear && repeatReward.Credits < firstReward.Credits && repeatReward.Credits == 28, "重复通关折算");

        for (int stage = 2; stage <= 5; stage++)
        {
            LootRewardSpec ignored;
            CampaignRules.ApplyStageClear(progress, campaign, campaign.GetStage(stage), out ignored, out firstClear);
        }
        Assert(progress.HighestUnlockedStage == 6 && progress.BossKills == 1, "首领关解锁下一段");

        SupplyUpgradeKind kind = SupplyUpgradeKind.Armor;
        int credits;
        int alloy;
        int cores;
        Assert(CampaignRules.TryBuyUpgrade(progress, campaign, kind, out credits, out alloy, out cores), "购买第一级反应装甲");
        Assert(progress.ArmorLevel == 1 && credits == 80 && alloy == 2 && cores == 0, "装甲费用");
        Assert(CampaignRules.TryBuyUpgrade(progress, campaign, kind, out credits, out alloy, out cores), "购买第二级反应装甲");
        Assert(progress.ArmorLevel == 2 && cores == 1, "第二级装甲需要数据核心");
    }

    private static void CampaignRewardMultipliers()
    {
        CampaignSpec campaign = DefaultCatalog.Campaign();
        StageSpec boss5 = campaign.GetStage(5);
        LootRewardSpec firstWithSalvage = CampaignRules.CalculateStageReward(
            boss5, true, campaign.RepeatClearRewardMultiplier, 3);
        Assert(firstWithSalvage.Credits == 416 && firstWithSalvage.Alloy == 26 && firstWithSalvage.DataCores == 3,
            "三级解码器应把首次首领奖励提高 30%");
        LootRewardSpec repeatWithSalvage = CampaignRules.CalculateStageReward(
            boss5, false, campaign.RepeatClearRewardMultiplier, 3);
        Assert(repeatWithSalvage.Credits == 146 && repeatWithSalvage.Alloy == 9 && repeatWithSalvage.DataCores == 1,
            "重复通关 35% 应与三级解码器 130% 相乘");
    }

    private static void CooldownReductionFloor()
    {
        CooldownTimer timer = new CooldownTimer();
        timer.Start(1f);
        timer.Tick(0.2f);
        timer.Reduce(1.5f);
        Assert(timer.Ready && timer.Remaining == 0f, "冷却减免后最低为零");
    }

    private static void MeleeEliteAffixPreservesFields()
    {
        EnemyKind[] kinds = { EnemyKind.FlameRaider, EnemyKind.FrostBruiser, EnemyKind.ShockStalker };
        EliteAffix[] affixes = { EliteAffix.Juggernaut, EliteAffix.Overclocked, EliteAffix.Suppressor };
        EnemySpec[] catalog = DefaultCatalog.Enemies();
        foreach (EnemyKind kind in kinds)
        {
            EnemySpec source = null;
            foreach (EnemySpec candidate in catalog)
                if (candidate.Kind == kind) source = candidate;
            Assert(source != null && source.IsMelee, "目录应包含近战兵 " + kind);
            foreach (EliteAffix affix in affixes)
            {
                EnemySpec elite = EndlessProgressionRules.ApplyEliteAffix(source, affix, 12);
                Assert(elite.IsMelee && elite.Element == source.Element, "精英化必须保留近战与元素");
                AssertNear(source.MeleeRange, elite.MeleeRange, 0.0001f, "近战距离");
                AssertNear(source.MeleeHalfAngle, elite.MeleeHalfAngle, 0.0001f, "扇形角度");
                AssertNear(source.ElementDps, elite.ElementDps, 0.0001f, "元素伤害");
                AssertNear(source.LungeSpeed, elite.LungeSpeed, 0.0001f, "突进速度");
                AssertNear(source.LungeDuration, elite.LungeDuration, 0.0001f, "突进时长");
                Assert(elite.Elite == affix && !source.IsElite, "词缀写入副本且不改原目录");
            }
        }
    }

    private static void EndlessMaxStacksFiltering()
    {
        int[] stacks = new int[EndlessProgressionRules.UpgradeCount];
        stacks[(int)EndlessUpgradeId.Armor] = EndlessProgressionRules.Get(EndlessUpgradeId.Armor).MaxStacks;
        stacks[(int)EndlessUpgradeId.FastReload] = EndlessProgressionRules.Get(EndlessUpgradeId.FastReload).MaxStacks;
        for (int seed = 1; seed <= 60; seed++)
        {
            EndlessUpgradeDefinition[] choices = EndlessProgressionRules.CreateChoices(seed, seed * 97, stacks);
            Assert(choices.Length == 3, "候选必须三张");
            for (int i = 0; i < choices.Length; i++)
            {
                Assert(choices[i].Id != EndlessUpgradeId.Armor && choices[i].Id != EndlessUpgradeId.FastReload,
                    "满层卡不应进入候选");
                for (int j = i + 1; j < choices.Length; j++)
                    Assert(choices[i].Id != choices[j].Id, "候选不可重复");
            }
        }
        Assert(!EndlessProgressionRules.CanApplyUpgrade(EndlessUpgradeId.Armor, 8), "装甲8层封顶");
        Assert(EndlessProgressionRules.CanApplyUpgrade(EndlessUpgradeId.Armor, 7), "装甲7层仍可叠加");
    }
    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    private static void AssertNear(float expected, float actual, float tolerance, string message)
    {
        if (Math.Abs(expected - actual) > tolerance)
            throw new Exception(message + "，期望 " + expected.ToString("F5", CultureInfo.InvariantCulture) +
                              "，实际 " + actual.ToString("F5", CultureInfo.InvariantCulture));
    }

    private static void WriteNUnitXml(string path)
    {
        int passed = 0;
        foreach (CaseResult result in Results)
            if (result.Passed)
                passed++;
        StringBuilder xml = new StringBuilder();
        xml.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        xml.AppendLine("<test-run id=\"0\" testcasecount=\"" + Results.Count + "\" total=\"" + Results.Count +
                       "\" passed=\"" + passed + "\" failed=\"" + (Results.Count - passed) + "\" result=\"" +
                       (passed == Results.Count ? "Passed" : "Failed") + "\">");
        xml.AppendLine("  <test-suite type=\"Assembly\" name=\"BreachProtocol.OfflineCoreTests\" total=\"" + Results.Count +
                       "\" passed=\"" + passed + "\" failed=\"" + (Results.Count - passed) + "\">");
        foreach (CaseResult result in Results)
        {
            xml.Append("    <test-case name=\"").Append(Escape(result.Name)).Append("\" fullname=\"OfflineCoreTests.")
                .Append(Escape(result.Name)).Append("\" result=\"").Append(result.Passed ? "Passed" : "Failed").Append('"');
            if (result.Passed)
            {
                xml.AppendLine(" />");
            }
            else
            {
                xml.AppendLine(">");
                xml.Append("      <failure><message>").Append(Escape(result.Message)).AppendLine("</message></failure>");
                xml.AppendLine("    </test-case>");
            }
        }
        xml.AppendLine("  </test-suite>");
        xml.AppendLine("</test-run>");
        File.WriteAllText(path, xml.ToString(), new UTF8Encoding(false));
    }

    private static string Escape(string text)
    {
        return (text ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
            .Replace("\"", "&quot;").Replace("'", "&apos;");
    }
}
