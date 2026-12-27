using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class NewFeaturePlayModeTests
    {
        [UnitySetUp]
        public IEnumerator 返回主菜单()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            Assert.That(BreachGame.Instance, Is.Not.Null);
            BreachGame.Instance.SetCampaignSavePath(
                Path.Combine(Application.temporaryCachePath, "bp_new_feature_campaign.json"), true);
        }

        private IEnumerator 进入指定关卡(int heroIndex, int stageIndex)
        {
            BreachGame game = BreachGame.Instance;
            game.Progress.HighestUnlockedStage = Mathf.Max(game.Progress.HighestUnlockedStage, stageIndex);
            Assert.That(game.StartCampaign(heroIndex, stageIndex), Is.True);
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena, Is.Not.Null);
            Assert.That(game.Arena.CurrentStage, Is.Not.Null);
            Assert.That(game.Arena.CurrentStage.Index, Is.EqualTo(stageIndex));
        }

        [UnityTest]
        public IEnumerator 敌人掉落可拾取并跨波保留()
        {
            yield return 进入指定关卡(0, 16);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            Vector3 dropPosition = player.transform.position + Vector3.up * 0.42f;

            int creditsBefore = BreachGame.Instance.Progress.Credits;
            Pickup chip = Pickup.Create(arena, PickupKind.CreditChip, dropPosition, true);
            Assert.That(chip.CreditValue, Is.EqualTo(14), "补给争夺关的信用芯片价值应翻倍");
            Assert.That(chip.TryCollect(player), Is.True);
            Assert.That(BreachGame.Instance.Progress.Credits, Is.EqualTo(creditsBefore + 14));

            HealthState health = player.Health;
            health.ApplyDamage(health.Shield + health.TemporaryShield + health.TemporaryHealth + 25f);
            float healthBefore = health.Health;
            Pickup medical = Pickup.Create(arena, PickupKind.MiniMedical,
                player.transform.position + Vector3.up * 0.42f, true);
            Assert.That(medical.TryCollect(player), Is.True);
            Assert.That(health.Health,
                Is.EqualTo(Mathf.Min(health.MaxHealth, healthBefore + Core.SurvivalBalanceRules.MiniMedicalHeal)).Within(0.01f));

            WeaponRuntime activeWeapon = player.Weapons.CurrentWeapon;
            activeWeapon.Reserve = 0;
            Pickup ammo = Pickup.Create(arena, PickupKind.MiniAmmo,
                player.transform.position + Vector3.up * 0.42f, true);
            Assert.That(ammo.TryCollect(player), Is.True);
            Assert.That(activeWeapon.Reserve, Is.GreaterThan(0), "应急弹药包应补充备弹");

            Pickup keptDrop = Pickup.Create(arena, PickupKind.MiniAmmo,
                player.transform.position + Vector3.right * 2f, true);
            Pickup waveSupply = Pickup.Create(arena, PickupKind.Medical,
                player.transform.position + Vector3.left * 2f, false);
            arena.RegisterPickup(keptDrop);
            arena.RegisterPickup(waveSupply);
            arena.RefreshWaveSupplies(1);
            Assert.That(arena.ActivePickups.Contains(keptDrop), Is.True,
                "下一波刷新物资时应保留尚未拾取的敌人掉落");
            Assert.That(arena.ActivePickups.Contains(waveSupply), Is.False,
                "波次固定补给应正常替换，避免无限累积");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 空投终端会补充三种应急物资()
        {
            yield return 进入指定关卡(0, 16);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            int before = arena.ActivePickups.Count;
            arena.ActivateStageDevice(StageDeviceEffect.AirdropBeacon, arena.Player.transform.position);

            Assert.That(arena.StageDeviceActivated, Is.True);
            Assert.That(arena.ActivePickups.Count, Is.EqualTo(before + 3));
            bool hasMedical = false;
            bool hasAmmo = false;
            bool hasCredit = false;
            for (int i = 0; i < arena.ActivePickups.Count; i++)
            {
                Pickup pickup = arena.ActivePickups[i];
                if (!pickup)
                    continue;
                hasMedical |= pickup.Kind == PickupKind.MiniMedical;
                hasAmmo |= pickup.Kind == PickupKind.MiniAmmo;
                hasCredit |= pickup.Kind == PickupKind.CreditChip;
            }
            Assert.That(hasMedical && hasAmmo && hasCredit, Is.True);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 星蚀典狱长终端修复与专属招式实际生效()
        {
            yield return 进入指定关卡(0, 20);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            Assert.That(arena.CurrentStage.BossPattern, Is.EqualTo(BossPattern.EclipseWarden));
            Assert.That(arena.LayoutVariant, Is.EqualTo(StageLayoutVariant.EclipseGate));
            Assert.That(arena.CurrentStage.DeviceEffect, Is.EqualTo(StageDeviceEffect.NanoRepair));
            Assert.That(arena.CurrentStage.Rule, Is.EqualTo(StageRule.FinalStand));

            HealthState health = player.Health;
            health.ApplyDamage(health.Shield + health.TemporaryShield + health.TemporaryHealth + 40f);
            float healthBefore = health.Health;
            player.Weapons.CurrentWeapon.Reserve = 0;
            arena.ActivateStageDevice(StageDeviceEffect.NanoRepair, player.transform.position);
            Assert.That(health.Health, Is.GreaterThan(healthBefore));
            Assert.That(player.Weapons.CurrentWeapon.Reserve, Is.GreaterThan(0));
            Assert.That(health.TemporaryShield, Is.GreaterThanOrEqualTo(34.99f));

            player.SetDiagnosticInvulnerable(true);
            Vector3 spawn = player.transform.position + player.transform.forward * 5f;
            spawn.y = 0.05f;
            EnemyController boss = arena.SpawnEnemy(EnemyKind.Boss, spawn);
            Assert.That(boss.Spec.BossPattern, Is.EqualTo(BossPattern.EclipseWarden));
            bool hasHalo = false;
            Transform[] children = boss.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
                if (children[i] && children[i].name.Contains("星蚀环"))
                    hasHalo = true;
            Assert.That(hasHalo, Is.True, "星蚀典狱长应带有专属双环外观");

            boss.Perception.Tick(1f);
            Assert.That(boss.Perception.Visible, Is.True);
            int specialsBefore = boss.Combat.SpecialAttackCount;
            bool sawWindup = false;
            for (int i = 0; i < 160; i++)
            {
                boss.Combat.Tick(0.1f);
                sawWindup |= boss.Combat.IsSpecialWindingUp;
                if (boss.Combat.SpecialAttackCount > specialsBefore && sawWindup)
                    break;
            }
            Assert.That(boss.Combat.SpecialAttackCount, Is.GreaterThan(specialsBefore));
            Assert.That(sawWindup, Is.True);

            int aliveBefore = arena.AliveEnemyCount;
            DamageInfo phaseChip = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = boss.Health.MaxHealth * 0.5f - 1f,
                Point = boss.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "新功能测试"
            };
            boss.ReceiveDamage(in phaseChip);
            boss.Combat.Tick(0.01f);
            Assert.That(boss.IsPhaseTwo, Is.False);
            phaseChip.Amount = 2f;
            boss.ReceiveDamage(in phaseChip);
            boss.Combat.Tick(0.01f);
            Assert.That(boss.IsPhaseTwo, Is.True);
            Assert.That(arena.AliveEnemyCount, Is.GreaterThan(aliveBefore),
                "二阶段应实际生成护卫");
            Assert.That(arena.SummonedEscortCount, Is.GreaterThanOrEqualTo(2),
                "首领召唤的护卫应进入精确计数");

            DamageInfo kill = phaseChip;
            kill.Amount = boss.Health.MaxHealth + 1000f;
            boss.ReceiveDamage(in kill);
            Assert.That(boss.IsAlive, Is.False);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 新关卡规则倍率会写入玩家状态()
        {
            BreachGame game = BreachGame.Instance;
            game.StartArena(0);
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null)
                    break;
            }
            Time.timeScale = 0f;
            PlayerController player = game.Arena.Player;
            player.ApplyStageRule(StageRule.AbilitySurge);
            Assert.That(player.QCooldownRecoveryMultiplier, Is.EqualTo(1.35f).Within(0.001f));
            player.ApplyStageRule(StageRule.PrecisionTrial);
            Assert.That(player.HeadshotBonusMultiplier, Is.EqualTo(1.25f).Within(0.001f));
            player.ApplyStageRule(StageRule.UltimateSurge);
            Assert.That(player.UltimateChargeMultiplier, Is.EqualTo(1.30f).Within(0.001f));
            player.ApplyStageRule(StageRule.FinalStand);
            Assert.That(player.QCooldownRecoveryMultiplier, Is.EqualTo(1.20f).Within(0.001f));
            Assert.That(player.UltimateChargeMultiplier, Is.EqualTo(1.20f).Within(0.001f));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 连杀超频会在三杀启动并随连杀续期()
        {
            yield return 进入指定关卡(1, 1);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            float baseFireRate = player.FireRateMultiplier;
            float baseReload = player.ReloadDurationMultiplier;

            for (int i = 0; i < 3; i++)
                击杀测试敌人(arena, player);

            Assert.That(arena.KillChainCount, Is.EqualTo(3));
            Assert.That(player.ComboOverdriveActive, Is.True);
            Assert.That(player.ComboOverdriveRemaining, Is.EqualTo(4f).Within(0.02f));
            Assert.That(player.FireRateMultiplier, Is.EqualTo(baseFireRate * 1.20f).Within(0.001f));
            Assert.That(player.ReloadDurationMultiplier, Is.EqualTo(baseReload * 0.80f).Within(0.001f));

            击杀测试敌人(arena, player);
            Assert.That(arena.KillChainCount, Is.EqualTo(4));
            Assert.That(player.ComboOverdriveRemaining, Is.EqualTo(4.5f).Within(0.02f),
                "第四次连杀应把超频延长到 4.5 秒");

            float ultimateBefore = player.Abilities.UltimateCharge;
            击杀测试敌人(arena, player);
            Assert.That(arena.KillChainCount, Is.EqualTo(5));
            Assert.That(player.ComboOverdriveRemaining, Is.EqualTo(5f).Within(0.02f),
                "第五次连杀应把超频延长到 5 秒");
            Assert.That(player.Abilities.UltimateCharge,
                Is.GreaterThanOrEqualTo(Mathf.Min(100f, ultimateBefore + 15f) - 0.01f),
                "×5 连杀应额外提供 15% 终极充能");

            Time.timeScale = 10f;
            yield return new WaitForSeconds(6.5f);
            Assert.That(player.ComboOverdriveActive, Is.False, "超频应在倒计时结束后关闭");
            Assert.That(arena.KillChainCount, Is.Zero, "连杀窗口结束后应清零");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 悬赏目标会提升生命并在击破后发放奖励()
        {
            yield return 进入指定关卡(0, 2);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            Vector3 position = player.transform.position + player.transform.forward * 7f;
            position.y = 0.05f;
            EnemyController target = arena.SpawnEnemy(EnemyKind.Assault, position);
            float baseHealth = target.Health.MaxHealth;
            arena.PrepareWaveBounty(0, 4);
            arena.NotifyWaveEnemySpawned(target);

            Assert.That(target.IsBounty, Is.True);
            Assert.That(arena.BountyActive, Is.True);
            Assert.That(target.Health.MaxHealth, Is.GreaterThan(baseHealth * 1.29f),
                "悬赏目标应比普通敌人更耐打");
            int reward = arena.BountyCredits;
            int creditsBefore = BreachGame.Instance.Progress.Credits;
            float chargeBefore = player.Abilities.UltimateCharge;
            DamageInfo kill = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = target.Health.MaxHealth + 1000f,
                Point = target.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "悬赏测试"
            };
            DamageSystem.Apply(target, in kill);

            Assert.That(arena.BountyActive, Is.False);
            Assert.That(BreachGame.Instance.Progress.Credits, Is.EqualTo(creditsBefore + reward));
            Assert.That(player.Abilities.UltimateCharge,
                Is.GreaterThanOrEqualTo(Mathf.Min(100f, chargeBefore + 20f) - 0.01f));
            Assert.That(BreachGame.Instance.Stats.BountyRewards, Is.EqualTo(1));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 超频期间击杀会触发范围爆裂()
        {
            yield return 进入指定关卡(1, 1);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            Vector3 firstPosition = player.transform.position + player.transform.forward * 8f;
            Vector3 secondPosition = firstPosition + player.transform.right * 1.5f;
            firstPosition.y = 0.05f;
            secondPosition.y = 0.05f;
            EnemyController source = arena.SpawnEnemy(EnemyKind.Assault, firstPosition);
            EnemyController nearby = arena.SpawnEnemy(EnemyKind.Assault, secondPosition);
            float nearbyHealth = nearby.Health.Health;
            player.GrantComboOverdrive(5f);
            DamageInfo kill = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = source.Health.MaxHealth + 1000f,
                Point = source.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "爆裂测试"
            };
            DamageSystem.Apply(source, in kill);

            Assert.That(BreachGame.Instance.Stats.OverdriveBursts, Is.GreaterThanOrEqualTo(1));
            Assert.That(nearby.Health.Health, Is.LessThan(nearbyHealth),
                "超频爆裂应伤害附近的敌人");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 第十六至二十关生成不同大轮廓地标()
        {
            BreachGame game = BreachGame.Instance;
            int[] stages = { 16, 17, 18, 19, 20 };
            string[] landmarks =
            {
                "双桥分流_", "四角熔铸_炉塔", "检修沟_西检修廊", "环形护盾_主能量环", "星蚀门廊_主星蚀环"
            };
            GameObject root = new GameObject("地标验证根");
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    StageSpec stage = game.Campaign.GetStage(stages[i]);
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, stage);
                    Transform landmark = null;
                    Transform[] children = layout.GeometryRoot.GetComponentsInChildren<Transform>(true);
                    for (int j = 0; j < children.Length; j++)
                    {
                        if (children[j] && children[j].name.Contains(landmarks[i]))
                        {
                            landmark = children[j];
                            break;
                        }
                    }
                    Assert.That(landmark, Is.Not.Null,
                        "第 " + stages[i] + " 关应生成 " + landmarks[i] + " 地标");
                    Assert.That(landmark.GetComponentsInChildren<Collider>(true).Length, Is.Zero,
                        "大轮廓地标不能加入碰撞或导航几何");
                    Object.Destroy(layout.GeometryRoot.gameObject);
                    yield return null;
                }
            }
            finally
            {
                if (root)
                    Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 第十六至二十关使用独立场地结构与可达路线()
        {
            BreachGame game = BreachGame.Instance;
            int[] stages = { 16, 17, 18, 19, 20 };
            string[] uniqueCovers =
            {
                "双桥中央隔离墩南", "熔铸西南内斜掩体", "检修沟南侧西墙",
                "环形护盾弧形掩体0", "星蚀南门西墙"
            };
            string[] genericObjects = { "中央平台", "西侧掩体A", "南侧出生甲板", "平台中央识别章" };
            GameObject root = new GameObject("独立场地验证根");
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, game.Campaign.GetStage(stages[i]));
                    Transform[] children = layout.GeometryRoot.GetComponentsInChildren<Transform>(true);
                    bool foundUnique = false;
                    for (int j = 0; j < children.Length; j++)
                    {
                        Transform child = children[j];
                        if (!child)
                            continue;
                        for (int k = 0; k < genericObjects.Length; k++)
                        {
                            Assert.That(child.name, Is.Not.EqualTo(genericObjects[k]),
                                "第 " + stages[i] + " 关不应继续复用通用场景件 " + genericObjects[k]);
                        }
                        if (child.name == uniqueCovers[i])
                        {
                            foundUnique = true;
                            Assert.That(child.GetComponentsInChildren<Collider>(true).Length, Is.GreaterThan(0),
                                uniqueCovers[i] + " 应作为真实碰撞掩体参与走位");
                        }
                    }
                    Assert.That(foundUnique, Is.True, "第 " + stages[i] + " 关缺少独立路线结构 " + uniqueCovers[i]);
                    AssertReachable(layout.PlayerStart, "第 " + stages[i] + " 关玩家出生点");
                    Assert.That(layout.MedicalPickups.Count, Is.GreaterThanOrEqualTo(2));
                    Assert.That(layout.AmmoPickups.Count, Is.GreaterThanOrEqualTo(2));
                    Assert.That(layout.WeaponPickups.Count, Is.GreaterThanOrEqualTo(2));
                    Assert.That(layout.RailPickups.Count, Is.GreaterThanOrEqualTo(2));
                    for (int point = 0; point < Mathf.Min(4, layout.EnemySpawns.Count); point++)
                        AssertReachable(layout.EnemySpawns[point], "第 " + stages[i] + " 关敌人出生点");
                    for (int point = 0; point < layout.MedicalPickups.Count; point++)
                        AssertReachable(layout.MedicalPickups[point], "第 " + stages[i] + " 关医疗补给点");
                    for (int point = 0; point < layout.WeaponPickups.Count; point++)
                        AssertReachable(layout.WeaponPickups[point], "第 " + stages[i] + " 关武器补给点");
                    Object.Destroy(layout.GeometryRoot.gameObject);
                    yield return null;
                }
            }
            finally
            {
                if (root)
                    Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 第十六至二十关高层路线接入碰撞与导航网格()
        {
            BreachGame game = BreachGame.Instance;
            int[] stages = { 16, 17, 18, 19, 20 };
            string[] deckNames =
            {
                "双桥上层路线_西桥", "熔炉上层路线_北天桥", "沟槽上层路线_西跨桥",
                "护盾上层路线_西翼桥", "门廊上层路线_星蚀桥"
            };
            string[] rampNames =
            {
                "双桥上层路线_西坡道", "熔炉上层路线_西坡道", "沟槽上层路线_西跨桥_南坡道",
                "护盾上层路线_西翼桥_南坡道", "门廊上层路线_中央坡道"
            };
            GameObject root = new GameObject("高层路线导航验证根");
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, game.Campaign.GetStage(stages[i]));
                    Transform deck = FindExact(layout.GeometryRoot, deckNames[i]);
                    Transform ramp = FindExact(layout.GeometryRoot, rampNames[i]);
                    Assert.That(deck, Is.Not.Null, "第 " + stages[i] + " 关缺少高层甲板 " + deckNames[i]);
                    Assert.That(ramp, Is.Not.Null, "第 " + stages[i] + " 关缺少登高坡道 " + rampNames[i]);
                    Assert.That(deck.GetComponentsInChildren<Collider>(true).Length, Is.GreaterThan(0),
                        deckNames[i] + " 必须带真实碰撞");
                    Assert.That(ramp.GetComponentsInChildren<Collider>(true).Length, Is.GreaterThan(0),
                        rampNames[i] + " 必须带真实碰撞");

                    Transform deckPoint = FindExact(deck, deckNames[i] + "_上层落点");
                    Transform rampTop = FindExact(ramp, rampNames[i] + "_上端点");
                    Transform rampBottom = FindExact(ramp, rampNames[i] + "_下端点");
                    Assert.That(deckPoint, Is.Not.Null);
                    Assert.That(rampTop, Is.Not.Null);
                    Assert.That(rampBottom, Is.Not.Null);
                    Assert.That(deckPoint.position.y, Is.GreaterThanOrEqualTo(2.4f),
                        deckNames[i] + " 应明显高于地面");
                    Collider deckCollider = deck.GetComponent<Collider>();
                    Assert.That(deckCollider, Is.Not.Null, deckNames[i] + " 缺少主碰撞体");
                    Bounds deckBounds = deckCollider.bounds;
                    Assert.That(rampTop.position.x, Is.InRange(deckBounds.min.x - 0.25f, deckBounds.max.x + 0.25f),
                        rampNames[i] + " 顶端横向未接入 " + deckNames[i]);
                    Assert.That(rampTop.position.z, Is.InRange(deckBounds.min.z - 0.25f, deckBounds.max.z + 0.25f),
                        rampNames[i] + " 顶端纵向未接入 " + deckNames[i]);
                    Assert.That(Mathf.Abs(rampTop.position.y - deckPoint.position.y), Is.LessThan(0.20f),
                        rampNames[i] + " 顶端高度与 " + deckNames[i] + " 不一致");
                    Assert.That(Vector3.Distance(rampBottom.position, rampTop.position), Is.GreaterThan(5.5f),
                        rampNames[i] + " 应提供可通行的长坡，而不是垂直台阶");
                    if (stages[i] == 16)
                    {
                        Assert.That(FindExact(layout.GeometryRoot, "双桥上层路线_西桥_北护栏_Blender段0"),
                            Is.Not.Null, "第 16 关应使用 Blender 护栏模块");
                        Assert.That(FindExact(layout.GeometryRoot, "双桥上层路线_西桥_支撑柱0_-1"),
                            Is.Not.Null, "第 16 关应使用 Blender 支撑塔模块");
                    }
                    if (stages[i] == 20)
                    {
                        Assert.That(FindExact(layout.GeometryRoot, "门廊入口 Blender 门架"),
                            Is.Not.Null, "第 20 关应使用 Blender 门廊入口架");
                    }

                    bool sampled = NavMesh.SamplePosition(deckPoint.position, out NavMeshHit deckHit, 1.2f,
                        NavMesh.AllAreas);
                    Assert.That(sampled, Is.True, deckNames[i] + " 未进入导航网格");
                    Assert.That(Mathf.Abs(deckHit.position.y - deckPoint.position.y), Is.LessThan(0.45f),
                        deckNames[i] + " 的导航高度与甲板不一致");
                    NavMeshPath path = new NavMeshPath();
                    bool foundPath = NavMesh.CalculatePath(layout.PlayerStart, deckHit.position,
                        NavMesh.AllAreas, path);
                    Assert.That(foundPath, Is.True, "无法计算到 " + deckNames[i] + " 的路径");
                    NavMesh.SamplePosition(rampBottom.position, out NavMeshHit bottomHit, 1.2f,
                        NavMesh.AllAreas);
                    NavMesh.SamplePosition(rampTop.position, out NavMeshHit topHit, 1.2f,
                        NavMesh.AllAreas);
                    Vector3 rampQuarter = Vector3.Lerp(rampBottom.position, rampTop.position, 0.25f);
                    Vector3 rampMiddle = Vector3.Lerp(rampBottom.position, rampTop.position, 0.5f);
                    Vector3 rampThreeQuarter = Vector3.Lerp(rampBottom.position, rampTop.position, 0.75f);
                    bool quarterSampled = NavMesh.SamplePosition(rampQuarter, out NavMeshHit quarterHit,
                        1.2f, NavMesh.AllAreas);
                    bool middleSampled = NavMesh.SamplePosition(rampMiddle, out NavMeshHit middleHit,
                        1.2f, NavMesh.AllAreas);
                    bool threeQuarterSampled = NavMesh.SamplePosition(rampThreeQuarter,
                        out NavMeshHit threeQuarterHit, 1.2f, NavMesh.AllAreas);
                    NavMeshPath groundToRamp = new NavMeshPath();
                    NavMesh.CalculatePath(layout.PlayerStart, quarterHit.position, NavMesh.AllAreas,
                        groundToRamp);
                    NavMeshPath rampToTop = new NavMeshPath();
                    NavMesh.CalculatePath(middleHit.position, topHit.position, NavMesh.AllAreas,
                        rampToTop);
                    NavMeshPath topToDeck = new NavMeshPath();
                    NavMesh.CalculatePath(topHit.position, deckHit.position, NavMesh.AllAreas,
                        topToDeck);
                    string upperSamples = "";
                    float[] sampleRatios = { 0.80f, 0.85f, 0.90f, 0.95f };
                    for (int sampleIndex = 0; sampleIndex < sampleRatios.Length; sampleIndex++)
                    {
                        Vector3 point = Vector3.Lerp(rampBottom.position, rampTop.position,
                            sampleRatios[sampleIndex]);
                        bool sampledPoint = NavMesh.SamplePosition(point, out NavMeshHit sampleHit,
                            1.2f, NavMesh.AllAreas);
                        NavMeshPath samplePath = new NavMeshPath();
                        if (sampledPoint)
                            NavMesh.CalculatePath(bottomHit.position, sampleHit.position, NavMesh.AllAreas,
                                samplePath);
                        upperSamples += "，" + (sampleRatios[sampleIndex] * 100f).ToString("0") +
                                        "%=" + sampledPoint + "/" + sampleHit.position + "/" + samplePath.status;
                    }
                    string pathDetail = "；坡底标记=" + rampBottom.position +
                                        "，坡顶标记=" + rampTop.position +
                                        "，甲板落点=" + deckPoint.position +
                                        "，坡底导航点=" + bottomHit.position +
                                        "，坡顶导航点=" + topHit.position +
                                        "，25%=" + quarterSampled + "/" + quarterHit.position +
                                        "，50%=" + middleSampled + "/" + middleHit.position +
                                        "，75%=" + threeQuarterSampled + "/" + threeQuarterHit.position +
                                        "，地面到25%=" + groundToRamp.status +
                                        "，中段到坡顶=" + rampToTop.status +
                                        "，坡顶到甲板=" + topToDeck.status +
                                        upperSamples +
                                        "，路径拐点数=" + path.corners.Length;
                    Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete),
                        deckNames[i] + " 必须能从地面完整走到，不能只是孤立高台" + pathDetail);

                    RaycastHit supportHit;
                    bool hasSupport = Physics.Raycast(deckPoint.position + Vector3.up * 1.5f, Vector3.down,
                        out supportHit, 4.0f, Layers.GroundMask, QueryTriggerInteraction.Ignore);
                    Assert.That(hasSupport, Is.True, deckNames[i] + " 下方没有可站立碰撞面");
                    Assert.That(supportHit.point.y, Is.EqualTo(deckPoint.position.y).Within(0.16f),
                        deckNames[i] + " 的碰撞面高度与可见甲板不符");

                    Object.Destroy(layout.GeometryRoot.gameObject);
                    yield return null;
                }
            }
            finally
            {
                if (root)
                    Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 玩家控制器能沿双桥和星蚀门廊坡道走上高层()
        {
            Time.timeScale = 1f;
            BreachGame game = BreachGame.Instance;
            int[] stages = { 16, 20 };
            string[] rampNames = { "双桥上层路线_西坡道", "门廊上层路线_中央坡道" };
            GameObject root = new GameObject("高层坡道物理验证根");
            GameObject walker = null;
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, game.Campaign.GetStage(stages[i]));
                    Transform ramp = FindExact(layout.GeometryRoot, rampNames[i]);
                    Transform bottom = FindExact(ramp, rampNames[i] + "_下端点");
                    Transform top = FindExact(ramp, rampNames[i] + "_上端点");

                    walker = new GameObject("坡道运动测试玩家");
                    CharacterController controller = walker.AddComponent<CharacterController>();
                    controller.height = 1.8f;
                    controller.radius = 0.38f;
                    controller.center = new Vector3(0f, 0.9f, 0f);
                    controller.stepOffset = 0.35f;
                    controller.slopeLimit = 48f;
                    controller.skinWidth = 0.03f;
                    controller.minMoveDistance = 0f;
                    walker.transform.position = bottom.position;
                    Physics.SyncTransforms();

                    bool reached = false;
                    for (int frame = 0; frame < 360; frame++)
                    {
                        Vector3 toTop = top.position - walker.transform.position;
                        Vector3 planar = new Vector3(toTop.x, 0f, toTop.z);
                        if (planar.magnitude < 0.45f && walker.transform.position.y > top.position.y - 0.35f)
                        {
                            reached = true;
                            break;
                        }
                        Vector3 direction = planar.sqrMagnitude > 0.001f ? planar.normalized : Vector3.forward;
                        controller.Move(direction * 4.8f * 0.02f + Vector3.down * 0.04f);
                        yield return null;
                    }

                    Assert.That(reached, Is.True,
                        "玩家控制器未能沿 " + rampNames[i] + " 走到高层，最终位置 " + walker.transform.position);
                    Assert.That(walker.transform.position.y, Is.GreaterThan(top.position.y - 0.45f),
                        rampNames[i] + " 终点高度不足");

                    Object.Destroy(walker);
                    walker = null;
                    Object.Destroy(layout.GeometryRoot.gameObject);
                    yield return null;
                }
            }
            finally
            {
                if (walker)
                    Object.Destroy(walker);
                if (root)
                    Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 新一轮贴图进入铺装与独立结构掩体()
        {
            BreachGame game = BreachGame.Instance;
            int[] stages = { 16, 17, 18, 19, 20 };
            string[] floorObjects =
            {
                "双桥西桥面铺装", "四角熔铸中央熔池铺装", "检修沟主槽铺装",
                "环形护盾内圈铺装_00", "星蚀门廊中轴铺装"
            };
            string[] coverObjects =
            {
                "双桥中央隔离墩南倒角箱体", "熔铸西南内斜掩体倒角箱体", "检修沟南侧西墙倒角箱体",
                "环形护盾弧形掩体0倒角箱体", "星蚀南门西墙倒角箱体"
            };
            string[] textureNames =
            {
                "BridgeDeckGrip", "FoundryBasinTile", "TrenchGrateDeck", "AegisRingInlay", "EclipseObsidianTile"
            };
            GameObject root = new GameObject("新一轮贴图验证根");
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, game.Campaign.GetStage(stages[i]));
                    Transform[] children = layout.GeometryRoot.GetComponentsInChildren<Transform>(true);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        string objectName = pass == 0 ? floorObjects[i] : coverObjects[i];
                        Transform target = null;
                        for (int j = 0; j < children.Length; j++)
                        {
                            if (children[j] && children[j].name == objectName)
                            {
                                target = children[j];
                                break;
                            }
                        }
                        Assert.That(target, Is.Not.Null, "第 " + stages[i] + " 关应生成 " + objectName);
                        Renderer renderer = target.GetComponent<Renderer>();
                        Assert.That(renderer, Is.Not.Null, objectName + " 缺少渲染器");
                        Assert.That(renderer.sharedMaterial.mainTexture, Is.Not.Null);
                        Assert.That(renderer.sharedMaterial.mainTexture.name, Is.EqualTo(textureNames[i]));
                        if (pass == 0)
                        {
                            Assert.That(target.GetComponentsInChildren<Collider>(true).Length, Is.Zero,
                                objectName + " 铺装应保持纯视觉");
                        }
                        else
                        {
                            Assert.That(target.GetComponentInParent<Collider>(), Is.Not.Null,
                                objectName + " 应属于真实碰撞掩体");
                        }
                    }
                    Object.Destroy(layout.GeometryRoot.gameObject);
                    yield return null;
                }
            }
            finally
            {
                if (root)
                    Object.Destroy(root);
            }
            yield return null;
        }

        private static void AssertReachable(Vector3 position, string label)
        {
            bool sampled = NavMesh.SamplePosition(position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas);
            Assert.That(sampled, Is.True, label + " 未落在可行走导航区域");
        }

        private static Transform FindExact(Transform root, string name)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] && children[i].name == name)
                    return children[i];
            }
            return null;
        }

        [UnityTest]
        public IEnumerator 场景贴图进入关键构件且结构碰撞保持不变()
        {
            BreachGame game = BreachGame.Instance;
            GameObject root = new GameObject("新场景贴图验证根");
            try
            {
                ArenaLayout layout = ArenaBuilder.Build(root.transform, game.Campaign.GetStage(1));
                string[] objectNames =
                {
                    "屋面桁架衬板-1_0", "高位侧墙百叶-1_0", "墙基承重墩-1_0",
                    "南侧出生甲板", "西侧风管", "北墙上层嵌板0",
                    "地面", "南墙", "西侧掩体B倒角箱体", "中央平台", "墙体雕塑肋-1_0",
                    "北墙战术沙盘屏画面", "东墙冷却站态势屏画面", "西墙熔铸区态势屏画面"
                };
                string[] textureNames =
                {
                    "CeilingTruss", "WallLouver", "SupportPier",
                    "TrenchCover", "PipeJacket", "BunkerConcrete",
                    "FloorSlab", "LowerWallPanel", "CoverArmor", "PlatformDeck", "ColumnCladding",
                    "RailDepotArena_Screen", "CryoPumpStation_Screen", "FoundryArena_Screen"
                };
                bool[] expectedCollider =
                {
                    false, false, false, false, false, false,
                    true, true, false, true, false,
                    false, false, false
                };
                for (int i = 0; i < objectNames.Length; i++)
                {
                    Transform target = null;
                    Transform[] children = layout.GeometryRoot.GetComponentsInChildren<Transform>(true);
                    for (int j = 0; j < children.Length; j++)
                    {
                        if (children[j] && children[j].name == objectNames[i])
                        {
                            target = children[j];
                            break;
                        }
                    }
                    Assert.That(target, Is.Not.Null, "应生成 " + objectNames[i]);
                    Renderer renderer = target.GetComponent<Renderer>();
                    Assert.That(renderer, Is.Not.Null, objectNames[i] + " 缺少渲染器");
                    Assert.That(renderer.sharedMaterial.mainTexture, Is.Not.Null, objectNames[i] + " 未绑定贴图");
                    Assert.That(renderer.sharedMaterial.mainTexture.name, Is.EqualTo(textureNames[i]),
                        objectNames[i] + " 应使用 " + textureNames[i]);
                    int colliderCount = target.GetComponentsInChildren<Collider>(true).Length;
                    if (expectedCollider[i])
                        Assert.That(colliderCount, Is.GreaterThan(0), objectNames[i] + " 应保留结构碰撞");
                    else
                        Assert.That(colliderCount, Is.Zero, objectNames[i] + " 不能加入碰撞或导航几何");
                }
                Object.Destroy(layout.GeometryRoot.gameObject);
            }
            finally
            {
                if (root)
                    Object.Destroy(root);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 后期地标贴图进入对应关卡且保持纯视觉()
        {
            BreachGame game = BreachGame.Instance;
            int[] stages = { 16, 17, 18, 19, 20 };
            string[] objectNames =
            {
                "双桥分流_西桥体_桥面", "四角熔铸_炉塔西南_炉体",
                "检修沟_西检修廊_立柱0", "环形护盾_主能量环_环段01", "星蚀门廊_西塔"
            };
            string[] textureNames =
            {
                "BridgeGirder", "FoundryShell", "TrenchLiner", "AegisArmor", "EclipseArmor"
            };
            GameObject root = new GameObject("后期地标贴图验证根");
            try
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    ArenaLayout layout = ArenaBuilder.Build(root.transform, game.Campaign.GetStage(stages[i]));
                    Transform target = null;
                    Transform[] children = layout.GeometryRoot.GetComponentsInChildren<Transform>(true);
                    for (int j = 0; j < children.Length; j++)
                    {
                        if (children[j] && children[j].name == objectNames[i])
                        {
                            target = children[j];
                            break;
                        }
                    }
                    Assert.That(target, Is.Not.Null, "第 " + stages[i] + " 关应生成 " + objectNames[i]);
                    Renderer renderer = target.GetComponent<Renderer>();
                    Assert.That(renderer, Is.Not.Null, objectNames[i] + " 缺少渲染器");
                    Assert.That(renderer.sharedMaterial.mainTexture, Is.Not.Null, objectNames[i] + " 未绑定贴图");
                    Assert.That(renderer.sharedMaterial.mainTexture.name, Is.EqualTo(textureNames[i]),
                        objectNames[i] + " 应使用 " + textureNames[i]);
                    Assert.That(target.GetComponentsInChildren<Collider>(true).Length, Is.Zero,
                        objectNames[i] + " 不能加入碰撞或导航几何");
                    ReflectionProbe probe = layout.GeometryRoot.GetComponentInChildren<ReflectionProbe>(true);
                    Assert.That(probe, Is.Not.Null, "场景缺少反射探针");
                    Assert.That(probe.mode, Is.EqualTo(ReflectionProbeMode.Realtime));
                    Assert.That(probe.resolution, Is.GreaterThanOrEqualTo(128));
                    Object.Destroy(layout.GeometryRoot.gameObject);
                    yield return null;
                }
            }
            finally
            {
                if (root)
                    Object.Destroy(root);
            }
            yield return null;
        }

        private static void 击杀测试敌人(ArenaController arena, PlayerController player)
        {
            Vector3 position = player.transform.position + player.transform.forward * 4f;
            position.y = 0.05f;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, position);
            DamageInfo hit = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = enemy.Health.MaxHealth + 1000f,
                Point = enemy.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "连杀测试"
            };
            DamageSystem.Apply(enemy, in hit);
        }

        [UnityTest]
        public IEnumerator 玩家站上第16至20关高层桥面时敌人会主动登桥追击()
        {
            Time.timeScale = 1f;
            int[] stages = { 16, 17, 18, 19, 20 };
            string[] decks =
            {
                "双桥上层路线_西桥", "熔炉上层路线_北天桥", "沟槽上层路线_西跨桥",
                "护盾上层路线_西翼桥", "门廊上层路线_星蚀桥"
            };
            for (int s = 0; s < stages.Length; s++)
            {
                yield return 进入指定关卡(0, stages[s]);
                ArenaController arena = BreachGame.Instance.Arena;
                PlayerController player = arena.Player;
                player.SetDiagnosticInvulnerable(true);
                GameObject deckObject = GameObject.Find(decks[s]);
                Assert.That(deckObject, Is.Not.Null);
                Vector3 deckCenter = deckObject.transform.position;
                Bounds deckBounds = deckObject.GetComponent<Collider>().bounds;
                deckCenter.y = deckBounds.max.y;
                float halfX = Mathf.Min(0.6f, deckBounds.extents.x * 0.25f);
                Vector3 deckAim = new Vector3(deckCenter.x - halfX, deckCenter.y, deckCenter.z);
                player.SetDiagnosticPosition(deckCenter);
                Physics.SyncTransforms();

                for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                    if (RuntimeRegistry.Enemies[i] && RuntimeRegistry.Enemies[i].IsAlive)
                        RuntimeRegistry.Enemies[i].ReceiveDamage(new DamageInfo
                        {
                            SourceTeam = Team.PlayerTeam,
                            PlayerSource = player,
                            Amount = 99999f,
                            Point = RuntimeRegistry.Enemies[i].AimTransform.position,
                            Direction = Vector3.up,
                            SourceName = "AI基线清理"
                        });

                float sx = GameRules.ArenaScaleX;
                float sz = GameRules.ArenaScaleZ;
                Vector3[] spawns = s == 0
                    ? new[]
                    {
                        new Vector3(-14f * sx, 0.05f, -2f * sz),
                        new Vector3(-11f * sx, 0.05f, 4f * sz),
                        new Vector3(0f, 0.05f, -6f * sz)
                    }
                    : s == 1
                    ? new[]
                    {
                        new Vector3(-14f * sx, 0.05f, 13.5f * sz),
                        new Vector3(13f * sx, 0.05f, 13.5f * sz),
                        new Vector3(0f, 0.05f, 3f * sz)
                    }
                    : s == 2
                    ? new[]
                    {
                        new Vector3(-7.2f * sx, 0.05f, -14f * sz),
                        new Vector3(-4.5f * sx, 0.05f, -14.5f * sz),
                        new Vector3(4f, 0.05f, -12f * sz)
                    }
                    : s == 3
                    ? new[]
                    {
                        new Vector3(-11f * sx, 0.05f, -15f * sz),
                        new Vector3(-7f * sx, 0.05f, -14f * sz),
                        new Vector3(4f, 0.05f, -12f * sz)
                    }
                    : new[]
                    {
                        new Vector3(-6f * sx, 0.05f, 0f),
                        new Vector3(6f * sx, 0.05f, 0f),
                        new Vector3(0f, 0.05f, -6f * sz)
                    };
                System.Collections.Generic.List<EnemyController> spawned =
                    new System.Collections.Generic.List<EnemyController>();
                for (int i = 0; i < spawns.Length; i++)
                    spawned.Add(arena.SpawnEnemy(i == 1 ? EnemyKind.Rifleman : EnemyKind.Assault, spawns[i]));

                Time.captureDeltaTime = 0.05f;
                Time.timeScale = 1f;
                float simulated = 0f;
                float gameStartTime = Time.time;
                float maxHeight = 0f;
                for (int step = 0; step < 5000 && Time.time - gameStartTime < 14f; step++)
                {
                    Time.timeScale = 1f;
                    player.SetDiagnosticPosition(deckCenter);
                    yield return null;
                    simulated = Time.time - gameStartTime;
                    for (int i = 0; i < spawned.Count; i++)
                    {
                        if (spawned[i] && spawned[i].IsAlive)
                            maxHeight = Mathf.Max(maxHeight, spawned[i].transform.position.y);
                    }
                }
                Time.captureDeltaTime = 0f;
                Physics.SyncTransforms();
                int reachedUpper = 0;
                string positions = "";
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] && spawned[i].IsAlive && spawned[i].transform.position.y > deckCenter.y - 0.6f)
                        reachedUpper++;
                    if (spawned[i])
                        positions += spawned[i].transform.position.ToString("F1") +
                                     "(" + spawned[i].Brain.State + ") ";
                    else
                        positions += "死亡 ";
                }
                Debug.Log($"[AI登桥] 关卡{stages[s]} 耗时={simulated:F1}s 桥面Y={deckCenter.y:F2} 最高敌人Y={maxHeight:F2} 桥面上敌人数={reachedUpper}/{spawned.Count}");
                Assert.That(maxHeight, Is.GreaterThanOrEqualTo(deckCenter.y - 0.55f),
                    $"第 {stages[s]} 关没有敌人沿高层路线登上桥面，最终位置 {positions}");
                Assert.That(reachedUpper, Is.GreaterThanOrEqualTo(2),
                    $"第 {stages[s]} 关登桥敌人数不足，最终位置 {positions}");
                player.SetDiagnosticInvulnerable(false);
            }
        }

        [UnityTest]
        public IEnumerator 队友共享高处位置时未目击玩家的敌人也会登桥()
        {
            Time.timeScale = 1f;
            yield return 进入指定关卡(0, 20);
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);

            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                if (RuntimeRegistry.Enemies[i] && RuntimeRegistry.Enemies[i].IsAlive)
                    RuntimeRegistry.Enemies[i].ReceiveDamage(new DamageInfo
                    {
                        SourceTeam = Team.PlayerTeam,
                        PlayerSource = player,
                        Amount = 99999f,
                        Point = RuntimeRegistry.Enemies[i].AimTransform.position,
                        Direction = Vector3.up,
                        SourceName = "共享登桥清理"
                    });

            GameObject deckObject = GameObject.Find("门廊上层路线_星蚀桥");
            Assert.That(deckObject, Is.Not.Null);
            Bounds deckBounds = deckObject.GetComponent<Collider>().bounds;
            Vector3 deckCenter = new Vector3(deckObject.transform.position.x, deckBounds.max.y,
                deckObject.transform.position.z);
            player.SetDiagnosticPosition(deckCenter);
            Physics.SyncTransforms();

            // 放在远离玩家且背向玩家的位置，并用屏蔽视线的外部容器暂避，仅通过 ShareContact 获知坐标。
            Vector3 spawn = new Vector3(-5.5f * GameRules.ArenaScaleX, 0.05f, -7f * GameRules.ArenaScaleZ);
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, spawn);
            Time.captureDeltaTime = 0.05f;
            try
            {
                for (int i = 0; i < 10; i++)
                    yield return null;
                enemy.Perception.ShareContact(deckCenter, 12f);
                enemy.Brain.Tick(0.05f);
                Assert.That(enemy.Brain.State, Is.EqualTo(EnemyState.PursueUpper),
                    "收到高处位置共享但尚未目击玩家时，应进入攀登追击而不是地面重定位");

                float startTime = Time.time;
                float maxY = enemy.transform.position.y;
                bool sawPursue = true;
                for (int step = 0; step < 800 && Time.time - startTime < 14f; step++)
                {
                    Time.timeScale = 1f;
                    player.SetDiagnosticPosition(deckCenter);
                    // 周期性续期警报，模拟队友持续报告高处位置。
                    if (step % 60 == 0)
                        enemy.Perception.ShareContact(deckCenter, 6f);
                    yield return null;
                    if (enemy && enemy.IsAlive)
                        maxY = Mathf.Max(maxY, enemy.transform.position.y);
                    if (enemy && enemy.Brain.State == EnemyState.PursueUpper)
                        sawPursue = true;
                }
                Assert.That(sawPursue, Is.True);
                Assert.That(maxY, Is.GreaterThanOrEqualTo(deckCenter.y - 0.55f),
                    $"仅通过共享坐标获知位置的敌人未能爬上桥，最高高度 {maxY:F2}");
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                player.SetDiagnosticInvulnerable(false);
            }
        }

        [UnityTest]
        public IEnumerator 救援队友会沿坡道追上高层桥面的玩家()
        {
            Time.timeScale = 1f;
            yield return 进入指定关卡(0, 16);
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            arena.Wave.Stop();

            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                if (RuntimeRegistry.Enemies[i] && RuntimeRegistry.Enemies[i].IsAlive)
                    RuntimeRegistry.Enemies[i].ReceiveDamage(new DamageInfo
                    {
                        SourceTeam = Team.PlayerTeam,
                        PlayerSource = player,
                        Amount = 99999f,
                        Point = RuntimeRegistry.Enemies[i].AimTransform.position,
                        Direction = Vector3.up,
                        SourceName = "救援登桥清理"
                    });
            yield return null;

            float sx = GameRules.ArenaScaleX;
            float sz = GameRules.ArenaScaleZ;
            Vector3 ground = new Vector3(0f, 0.05f, -6f * sz);
            player.SetDiagnosticPosition(ground);
            Physics.SyncTransforms();
            EnemyController trigger = arena.SpawnEnemy(EnemyKind.Assault,
                new Vector3(7f * sx, 0.05f, -6f * sz));
            Assert.That(trigger, Is.Not.Null);
            yield return null;
            Assert.That(player.Rescue.TryCall(), Is.True, "玩家在地面时应能呼叫救援队友");
            RescueAllyController ally = player.Rescue.ActiveAlly;
            Assert.That(ally, Is.Not.Null);
            trigger.ReceiveDamage(new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = 99999f,
                Point = trigger.AimTransform.position,
                Direction = Vector3.up,
                SourceName = "救援登桥清场"
            });

            GameObject deckObject = GameObject.Find("双桥上层路线_西桥");
            Assert.That(deckObject, Is.Not.Null);
            Bounds deckBounds = deckObject.GetComponent<Collider>().bounds;
            Vector3 deckCenter = new Vector3(deckObject.transform.position.x, deckBounds.max.y,
                deckObject.transform.position.z);
            player.SetDiagnosticAimPoint(deckCenter + Vector3.right * 10f);
            player.SetDiagnosticPosition(deckCenter);
            Physics.SyncTransforms();

            Time.captureDeltaTime = 0.05f;
            try
            {
                float startTime = Time.time;
                float maxHeight = ally.transform.position.y;
                for (int step = 0; step < 300 && Time.time - startTime < 14f; step++)
                {
                    Time.timeScale = 1f;
                    player.SetDiagnosticPosition(deckCenter);
                    yield return null;
                    if (ally && ally.IsActive)
                        maxHeight = Mathf.Max(maxHeight, ally.transform.position.y);
                }
                Assert.That(ally, Is.Not.Null);
                Assert.That(maxHeight, Is.GreaterThanOrEqualTo(deckCenter.y - 0.7f),
                    $"救援队友应沿坡道追上桥面，最高高度 {maxHeight:F2}，目标高度 {deckCenter.y:F2}，" +
                    $"当前位置 {(ally ? ally.transform.position.ToString("F2") : "已撤离")}");
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                player.SetDiagnosticInvulnerable(false);
            }
        }

        [UnityTest]
        public IEnumerator 敌人生成在掩体正上方时落点会避开孤立箱顶()
        {
            yield return 进入指定关卡(0, 16);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            Vector3 requested = new Vector3(-11f * GameRules.ArenaScaleX, 3.2f, -7f * GameRules.ArenaScaleZ);
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, requested);
            Physics.SyncTransforms();
            Assert.That(enemy.transform.position.y, Is.LessThan(0.75f),
                "刷在掩体附近或上方的普通敌人不应落到箱顶孤岛上");
            enemy.Perception.ShareContact(arena.Player.transform.position, 3f);
            enemy.Brain.Tick(0.1f);
            enemy.Locomotion.Tick(0.1f, enemy.Brain.Destination, enemy.Brain.HasDestination, 1f);
            Assert.That(enemy.Locomotion.IsOnNavMesh, Is.True, "安全落点应位于有效导航网格上");
        }

        [UnityTest]
        public IEnumerator 悬赏目标在玩家站上高处时也会登桥追击()
        {
            Time.timeScale = 1f;
            yield return 进入指定关卡(0, 16);
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);

            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                if (RuntimeRegistry.Enemies[i] && RuntimeRegistry.Enemies[i].IsAlive)
                    RuntimeRegistry.Enemies[i].ReceiveDamage(new DamageInfo
                    {
                        SourceTeam = Team.PlayerTeam,
                        PlayerSource = player,
                        Amount = 99999f,
                        Point = RuntimeRegistry.Enemies[i].AimTransform.position,
                        Direction = Vector3.up,
                        SourceName = "悬赏登桥清理"
                    });

            GameObject deckObject = GameObject.Find("双桥上层路线_西桥");
            Assert.That(deckObject, Is.Not.Null);
            Bounds deckBounds = deckObject.GetComponent<Collider>().bounds;
            Vector3 deckCenter = new Vector3(deckObject.transform.position.x, deckBounds.max.y,
                deckObject.transform.position.z);
            player.SetDiagnosticPosition(deckCenter);
            Physics.SyncTransforms();

            EnemyController bounty = arena.SpawnEnemy(EnemyKind.Rifleman,
                new Vector3(-14f * GameRules.ArenaScaleX, 0.05f, -2f * GameRules.ArenaScaleZ));
            bounty.PromoteToBounty();
            Assert.That(bounty.IsBounty, Is.True);

            Time.captureDeltaTime = 0.05f;
            try
            {
                float startTime = Time.time;
                float maxY = bounty.transform.position.y;
                for (int step = 0; step < 500 && Time.time - startTime < 14f; step++)
                {
                    Time.timeScale = 1f;
                    player.SetDiagnosticPosition(deckCenter);
                    yield return null;
                    if (bounty && bounty.IsAlive)
                        maxY = Mathf.Max(maxY, bounty.transform.position.y);
                }
                Assert.That(maxY, Is.GreaterThanOrEqualTo(deckCenter.y - 0.55f),
                    $"悬赏目标应能沿坡道追上高层桥面，最高高度 {maxY:F2}，桥面高度 {deckCenter.y:F2}");
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                player.SetDiagnosticInvulnerable(false);
            }
        }

        [UnityTest]
        public IEnumerator 主菜单联机说明明确仅开放竞技场地图()
        {
            MainMenuController menu = Object.FindObjectOfType<MainMenuController>();
            Assert.That(menu, Is.Not.Null, "主菜单控制器应已加载");
            Text note = null;
            Text[] texts = menu.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] && texts[i].name == "联机说明")
                {
                    note = texts[i];
                    break;
                }
            }
            Assert.That(note, Is.Not.Null, "主菜单应包含联机说明文本");
            Assert.That(note.text, Does.Contain("竞技场地图"),
                "联机入口应明确当前仅开放竞技场地图");
            Assert.That(note.text, Does.Contain("不含战役关卡与终端机制"),
                "联机入口应明确不含战役关卡与终端机制");
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator 围墙防坠碰撞完整且玩家坠落后自动拉回()
        {
            yield return 进入指定关卡(0, 1);
            Time.timeScale = 0f;
            PlayerController player = BreachGame.Instance.Arena.Player;
            GameObject guard = GameObject.Find("边界防坠碰撞");
            Assert.That(guard, Is.Not.Null, "场地四周应生成隐形防坠围墙");
            Assert.That(guard.layer, Is.EqualTo(Layers.World));
            Physics.SyncTransforms();
            BoxCollider[] boxes = guard.GetComponentsInChildren<BoxCollider>(true);
            Renderer[] renderers = guard.GetComponentsInChildren<Renderer>(true);
            Assert.That(boxes.Length, Is.EqualTo(4), "外围应保留四向防坠碰撞体");
            Assert.That(renderers.Length, Is.Zero, "防坠围墙不应生成可见网格");
            for (int i = 0; i < boxes.Length; i++)
            {
                Bounds bounds = boxes[i].bounds;
                Assert.That(boxes[i].gameObject.layer, Is.EqualTo(Layers.World));
                Assert.That(bounds.min.y, Is.LessThanOrEqualTo(0.1f), "防坠墙底部应覆盖地面高度");
                Assert.That(bounds.max.y, Is.GreaterThanOrEqualTo(15.9f), "防坠墙顶部应覆盖高层路线");
            }

            Vector3 safe = player.transform.position;
            player.SetDiagnosticPosition(safe);
            player.SetDiagnosticPosition(new Vector3(0f, -10f, 0f));
            Assert.That(player.transform.position.y, Is.LessThan(-2.5f));
            player.Tick(0.02f);
            Assert.That(player.IsAlive, Is.True);
            Assert.That(player.transform.position.y, Is.GreaterThanOrEqualTo(-0.25f),
                "玩家掉出安全高度后应被自动拉回最近落地位置");
            Assert.That(Mathf.Abs(player.transform.position.x - safe.x), Is.LessThan(0.05f));
            Assert.That(Mathf.Abs(player.transform.position.z - safe.z), Is.LessThan(0.05f));
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator 蹲姿上方有障碍时保持蹲姿且移开障碍后可站起()
        {
            yield return 进入指定关卡(0, 1);
            Time.timeScale = 0f;
            PlayerController player = BreachGame.Instance.Arena.Player;
            player.SetDiagnosticCrouching(true);
            Assert.That(player.IsCrouching, Is.True);
            Assert.That(player.BodyHeight, Is.EqualTo(1.1f).Within(0.01f));

            GameObject blocker = new GameObject("蹲姿净空测试障碍");
            blocker.layer = Layers.World;
            blocker.transform.position = player.transform.position + Vector3.up * 1.55f;
            BoxCollider box = blocker.AddComponent<BoxCollider>();
            box.size = new Vector3(1.4f, 0.2f, 1.4f);
            Physics.SyncTransforms();
            player.Tick(0.02f);
            Assert.That(player.IsCrouching, Is.True, "头顶被遮挡时不应强行站起");
            Assert.That(player.BodyHeight, Is.EqualTo(1.1f).Within(0.01f));

            Object.Destroy(blocker);
            yield return null;
            Physics.SyncTransforms();
            player.Tick(0.02f);
            Assert.That(player.IsCrouching, Is.False, "净空恢复后应恢复站姿");
            Assert.That(player.BodyHeight, Is.EqualTo(1.8f).Within(0.01f));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 战术终端受击后状态屏短暂关闭并恢复()
        {
            yield return 进入指定关卡(0, 1);
            Time.timeScale = 1f;
            StageInteractable device = BreachGame.Instance.Arena.StageDevice;
            Assert.That(device, Is.Not.Null, "第 1 关应生成战术终端");
            Transform screenTransform = device.transform.Find("终端状态屏");
            Assert.That(screenTransform, Is.Not.Null, "战术终端应包含状态屏子对象");
            Renderer screen = screenTransform.GetComponent<Renderer>();
            Assert.That(screen, Is.Not.Null);
            Assert.That(screen.enabled, Is.True);

            DamageInfo hit = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                Amount = 10f,
                Point = device.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "终端屏幕恢复测试"
            };
            device.ReceiveDamage(in hit);
            Assert.That(device.IsAlive, Is.True);
            Assert.That(screen.enabled, Is.False, "终端受击后状态屏应立即熄灭作反馈");
            yield return new WaitForSeconds(0.2f);
            Assert.That(screen.enabled, Is.True, "约 0.12 秒后状态屏应自动恢复");
        }

        [UnityTest]
        public IEnumerator 后期关卡终端生命降低且三发步枪伤害可触发()
        {
            yield return 进入指定关卡(0, 19);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            StageInteractable device = arena.StageDevice;
            Assert.That(device, Is.Not.Null, "第 19 关应生成战术终端");
            Assert.That(device.Effect, Is.EqualTo(StageDeviceEffect.ArcDischarge));

            DamageInfo rifleHit = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                Amount = 28f,
                Point = device.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "R-7 终端测试"
            };
            device.ReceiveDamage(in rifleHit);
            device.ReceiveDamage(in rifleHit);
            Assert.That(device.IsAlive, Is.True, "80 生命终端在两次步枪命中后仍应存活");
            Assert.That(device.HealthNormalized, Is.GreaterThan(0f));
            device.ReceiveDamage(in rifleHit);
            Assert.That(device.IsAlive, Is.False, "后期关卡终端应在三发 R-7 命中内触发");
            Assert.That(arena.StageDeviceActivated, Is.True);
            Assert.That(arena.HasStageDevice, Is.False);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 战术终端面向出生点且首领关不阻挡中央通道()
        {
            yield return 进入指定关卡(0, 15);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            StageInteractable device = arena.StageDevice;
            Assert.That(device, Is.Not.Null, "第 15 关应生成战术终端");
            Assert.That(Mathf.Abs(device.transform.position.x), Is.GreaterThan(2f),
                "第 15 关终端应偏离出生点正前方的中央坡道");

            Vector3 toSpawn = arena.Player.transform.position - device.transform.position;
            toSpawn.y = 0f;
            toSpawn.Normalize();
            Transform screen = device.transform.Find("终端状态屏");
            Assert.That(screen, Is.Not.Null, "终端应包含状态屏子对象");
            Assert.That(Vector3.Dot(device.transform.forward, toSpawn), Is.GreaterThan(0.85f),
                "终端机身应正面朝向玩家出生点");
            Assert.That(Vector3.Dot(screen.forward, toSpawn), Is.GreaterThan(0.85f),
                "状态屏应朝向玩家，避免出生点只看到终端背面");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 战斗统计按武器和技能分账并记录弱点击中()
        {
            yield return 进入指定关卡(0, 1);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[0]);
            Assert.That(enemy, Is.Not.Null, "测试敌人应正常生成");
            SessionStats stats = BreachGame.Instance.Stats;
            float weaponBefore = stats.WeaponDamage[0];

            DamageInfo normal = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = 10f,
                Point = enemy.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Head,
                SourceName = "R-7 统计测试"
            };
            Assert.That(DamageSystem.Apply(enemy, normal), Is.GreaterThan(0f));
            Assert.That(stats.WeaponDamage[0], Is.GreaterThan(weaponBefore), "普通武器伤害应记入当前武器分账");
            Assert.That(stats.HeadshotHits, Is.EqualTo(1), "弱点命中应单独计数");

            DamageInfo ability = normal;
            ability.Amount = 5000f;
            ability.FromAbility = true;
            ability.SourceName = "震地重踏";
            Assert.That(DamageSystem.Apply(enemy, ability), Is.GreaterThan(0f));
            Assert.That(stats.AbilityDamage, Is.GreaterThan(0f), "技能伤害应单独分账");
            Assert.That(stats.AbilityKills, Is.EqualTo(1), "技能击杀应单独计数");
            Assert.That(stats.Kills, Is.EqualTo(1));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 投掷物范围伤害受墙体遮挡与高度差限制()
        {
            yield return 进入指定关卡(0, 1);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            AbilitySpec ability = player.Abilities.QAbility;
            Assert.That(ability, Is.Not.Null);
            Assert.That(ability.Kind, Is.EqualTo(AbilityKind.FlameGrenade));

            Vector3 origin = new Vector3(80f, 10f, 0f);
            Vector3 blockedPosition = origin + new Vector3(2.5f, 0f, 0f);
            Vector3 openPosition = origin + new Vector3(0f, 0f, 2.2f);
            Vector3 highPosition = origin + new Vector3(0.5f, 2.2f, 0f);
            EnemyController blocked = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[0]);
            EnemyController open = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[1]);
            EnemyController high = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[2]);
            PlaceTestEnemy(blocked, blockedPosition);
            PlaceTestEnemy(open, openPosition);
            PlaceTestEnemy(high, highPosition);

            GameObject wall = new GameObject("投掷物遮挡测试墙");
            wall.layer = Layers.World;
            wall.transform.position = origin + new Vector3(1.1f, 0f, 0f);
            BoxCollider wallBox = wall.AddComponent<BoxCollider>();
            wallBox.size = new Vector3(0.4f, 3f, 3f);
            Physics.SyncTransforms();

            float blockedBefore = blocked.Health.Health;
            float openBefore = open.Health.Health;
            float highBefore = high.Health.Health;
            try
            {
                Projectile projectile = Projectile.Create(arena, player, ProjectileKind.FlameGrenade,
                    origin, Vector3.right, ability);
                Assert.That(projectile, Is.Not.Null);
                projectile.Tick(ability.FuseDuration + 0.1f);
                Assert.That(open.Health.Health, Is.LessThan(openBefore - 0.01f),
                    "无遮挡且高度一致的敌人应承受范围伤害");
                Assert.That(blocked.Health.Health, Is.EqualTo(blockedBefore).Within(0.01f),
                    "范围伤害不得穿过实体墙");
                Assert.That(high.Health.Health, Is.EqualTo(highBefore).Within(0.01f),
                    "高度差超过 3 米的敌人应免疫本次范围伤害");
            }
            finally
            {
                if (wall)
                    Object.Destroy(wall);
                player.SetDiagnosticInvulnerable(false);
                Time.timeScale = 1f;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 超频爆裂受墙体遮挡与高度差限制()
        {
            yield return 进入指定关卡(0, 1);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            Vector3 forward = player.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 sourceRequest = player.transform.position + forward * 8f;
            sourceRequest.y = 0.05f;
            EnemyController source = arena.SpawnEnemy(EnemyKind.Assault, sourceRequest);
            Vector3 origin = source.transform.position;
            EnemyController nearby = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[1]);
            EnemyController blocked = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[2]);
            EnemyController high = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[3]);
            PlaceTestEnemy(nearby, origin + right * 1.5f);
            PlaceTestEnemy(blocked, origin + forward * 2.5f);
            PlaceTestEnemy(high, origin - right * 2.0f + Vector3.up * 3.2f);

            GameObject wall = new GameObject("超频爆裂遮挡测试墙");
            wall.layer = Layers.World;
            wall.transform.position = origin + forward * 1.25f + Vector3.up * 1.5f;
            wall.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            BoxCollider wallBox = wall.AddComponent<BoxCollider>();
            wallBox.size = new Vector3(2.4f, 3f, 0.35f);
            Physics.SyncTransforms();

            float nearbyBefore = nearby.Health.Health;
            float blockedBefore = blocked.Health.Health;
            float highBefore = high.Health.Health;
            try
            {
                player.GrantComboOverdrive(5f);
                DamageInfo kill = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    PlayerSource = player,
                    Amount = source.Health.MaxHealth + 1000f,
                    Point = source.AimTransform.position,
                    Direction = forward,
                    SourceName = "超频爆裂遮挡测试"
                };
                DamageSystem.Apply(source, in kill);
                Assert.That(BreachGame.Instance.Stats.OverdriveBursts, Is.GreaterThanOrEqualTo(1));
                Assert.That(nearby.Health.Health, Is.LessThan(nearbyBefore - 0.01f),
                    "无遮挡且高度一致的敌人应承受超频爆裂伤害");
                Assert.That(blocked.Health.Health, Is.EqualTo(blockedBefore).Within(0.01f),
                    "超频爆裂不得穿过实体墙");
                Assert.That(high.Health.Health, Is.EqualTo(highBefore).Within(0.01f),
                    "高度差超过 2.5 米的敌人应免疫超频爆裂");
            }
            finally
            {
                if (wall)
                    Object.Destroy(wall);
                player.SetDiagnosticInvulnerable(false);
                Time.timeScale = 1f;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 刷怪点会排除玩家正面弧内候选位置()
        {
            yield return 进入指定关卡(0, 1);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            arena.Wave.Start();

            Vector3 candidate = default;
            bool found = false;
            for (int i = 0; i < arena.EnemySpawnPoints.Count; i++)
            {
                if (!NavMesh.SamplePosition(arena.EnemySpawnPoints[i], out NavMeshHit hit, 5f, NavMesh.AllAreas))
                    continue;
                Vector3 flat = hit.position - player.transform.position;
                flat.y = 0f;
                if (flat.magnitude < GameRules.MinimumSpawnDistance + 0.5f)
                    continue;
                candidate = hit.position;
                found = true;
                break;
            }
            Assert.That(found, Is.True, "应存在满足最小距离的导航网格刷怪候选点");
            player.SetDiagnosticAimPoint(candidate);
            Physics.SyncTransforms();

            arena.Wave.Tick(100f);
            arena.Wave.Tick(0.01f);
            Assert.That(arena.Wave.WarningActive, Is.True, "准备结束后应进入刷怪预警");
            Vector3 warningDelta = arena.Wave.WarningPosition - player.transform.position;
            warningDelta.y = 0f;
            float angle = Vector3.Angle(player.transform.forward, warningDelta);
            Assert.That(angle, Is.GreaterThanOrEqualTo(44.9f),
                "刷怪候选应避开玩家正面 45 度弧线，实际夹角 " + angle.ToString("0.0") + " 度");
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator 战场奖励延迟批量写盘且手动刷新后落盘()
        {
            BreachGame game = BreachGame.Instance;
            string originalPath = game.CampaignSavePath;
            string path = Path.Combine(Application.temporaryCachePath, "bp_deferred_save_test.json");
            string[] files = { path, path + ".bak", path + ".tmp" };
            for (int i = 0; i < files.Length; i++)
                if (File.Exists(files[i]))
                    File.Delete(files[i]);

            try
            {
                game.SetCampaignSavePath(path, true);
                int creditsBefore = game.Progress.Credits;
                game.AwardFieldLoot(12, 3, 1);
                Assert.That(game.Progress.Credits, Is.EqualTo(creditsBefore + 12));
                Assert.That(game.Progress.Alloy, Is.EqualTo(3));
                Assert.That(game.Progress.DataCores, Is.EqualTo(1));
                Assert.That(File.Exists(path), Is.False, "战场奖励不应在拾取瞬间直接写盘");

                game.FlushDeferredSave();
                Assert.That(File.Exists(path), Is.True, "刷新延迟保存后应生成档案文件");
                CampaignProgress loaded = CampaignSaveStore.Load(game.Campaign, path);
                Assert.That(loaded.Credits, Is.EqualTo(creditsBefore + 12));
                Assert.That(loaded.Alloy, Is.EqualTo(3));
                Assert.That(loaded.DataCores, Is.EqualTo(1));
            }
            finally
            {
                game.SetCampaignSavePath(originalPath, false);
                for (int i = 0; i < files.Length; i++)
                    if (File.Exists(files[i]))
                        File.Delete(files[i]);
                Time.timeScale = 1f;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 设置滑条拖动时不保存而松手后写盘()
        {
            const string sensitivityKey = "bp.mouseSensitivity";
            const string fovKey = "bp.horizontalFov";
            const string volumeKey = "bp.masterVolume";
            const string shakeKey = "bp.cameraShake";
            const string widthKey = "bp.resolutionWidth";
            const string heightKey = "bp.resolutionHeight";
            const string qualityKey = "bp.graphicsQuality";

            bool hadSensitivity = PlayerPrefs.HasKey(sensitivityKey);
            float oldSensitivity = PlayerPrefs.GetFloat(sensitivityKey, 0.12f);
            bool hadFov = PlayerPrefs.HasKey(fovKey);
            float oldFov = PlayerPrefs.GetFloat(fovKey, GameRules.BaseHorizontalFov);
            bool hadVolume = PlayerPrefs.HasKey(volumeKey);
            float oldVolume = PlayerPrefs.GetFloat(volumeKey, 1f);
            bool hadShake = PlayerPrefs.HasKey(shakeKey);
            int oldShake = PlayerPrefs.GetInt(shakeKey, 1);
            bool hadWidth = PlayerPrefs.HasKey(widthKey);
            int oldWidth = PlayerPrefs.GetInt(widthKey, 1920);
            bool hadHeight = PlayerPrefs.HasKey(heightKey);
            int oldHeight = PlayerPrefs.GetInt(heightKey, 1080);
            bool hadQuality = PlayerPrefs.HasKey(qualityKey);
            int oldQuality = PlayerPrefs.GetInt(qualityKey, (int)GraphicsPreset.High);

            BreachGame game = BreachGame.Instance;
            SettingsPanel panel = Object.FindObjectOfType<SettingsPanel>();
            Assert.That(panel, Is.Not.Null, "主菜单应挂载设置面板");
            float originalSetting = game.Settings.MouseSensitivity;
            float target = Mathf.Abs(originalSetting - 0.53f) > 0.05f ? 0.53f : 0.47f;
            float sentinel = Mathf.Abs(originalSetting - 0.21f) > 0.05f &&
                             Mathf.Abs(target - 0.21f) > 0.05f ? 0.21f : 0.27f;
            Slider slider = null;
            EventTrigger.Entry saveEntry = null;
            try
            {
                panel.Open();
                Slider[] sliders = panel.GetComponentsInChildren<Slider>(true);
                for (int i = 0; i < sliders.Length; i++)
                {
                    if (sliders[i] && sliders[i].gameObject.name == "鼠标灵敏度滑条")
                    {
                        slider = sliders[i];
                        break;
                    }
                }
                Assert.That(slider, Is.Not.Null, "设置面板应包含鼠标灵敏度滑条");
                EventTrigger trigger = slider.GetComponent<EventTrigger>();
                Assert.That(trigger, Is.Not.Null, "灵敏度滑条应挂载松手保存事件");
                for (int i = 0; i < trigger.triggers.Count; i++)
                {
                    if (trigger.triggers[i].eventID == EventTriggerType.PointerUp)
                    {
                        saveEntry = trigger.triggers[i];
                        break;
                    }
                }
                Assert.That(saveEntry, Is.Not.Null, "灵敏度滑条应监听 PointerUp 松手事件");

                PlayerPrefs.SetFloat(sensitivityKey, sentinel);
                slider.value = target;
                Assert.That(game.Settings.MouseSensitivity, Is.EqualTo(target).Within(0.001f),
                    "拖动滑条时内存设置应立即更新");
                Assert.That(PlayerPrefs.GetFloat(sensitivityKey, -1f), Is.EqualTo(sentinel).Within(0.0001f),
                    "拖动过程中不得立即写入 PlayerPrefs");

                saveEntry.callback.Invoke(new BaseEventData(EventSystem.current));
                Assert.That(PlayerPrefs.GetFloat(sensitivityKey, -1f), Is.EqualTo(target).Within(0.001f),
                    "松开滑条后应将灵敏度保存到 PlayerPrefs");
            }
            finally
            {
                if (slider)
                    slider.value = originalSetting;
                game.Settings.MouseSensitivity = originalSetting;
                game.ApplySettings();
                panel.CloseSilently();
                RestoreFloatPref(sensitivityKey, hadSensitivity, oldSensitivity);
                RestoreFloatPref(fovKey, hadFov, oldFov);
                RestoreFloatPref(volumeKey, hadVolume, oldVolume);
                RestoreIntPref(shakeKey, hadShake, oldShake);
                RestoreIntPref(widthKey, hadWidth, oldWidth);
                RestoreIntPref(heightKey, hadHeight, oldHeight);
                RestoreIntPref(qualityKey, hadQuality, oldQuality);
                PlayerPrefs.Save();
                Time.timeScale = 1f;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 设置页提供按键绑定面板且返回只关闭子面板()
        {
            BreachGame game = BreachGame.Instance;
            SettingsPanel panel = Object.FindObjectOfType<SettingsPanel>();
            Assert.That(panel, Is.Not.Null, "主菜单应挂载设置面板");
            Assert.That(game.Input.GetKeyBindingLabel("Fire"), Is.Not.Null.And.Not.Empty.And.Not.EqualTo("未绑定"));
            Assert.That(game.Input.GetKeyBindingLabel("AbilityQ"), Is.Not.Null.And.Not.Empty.And.Not.EqualTo("未绑定"));

            panel.Open();
            panel.OpenBindings();
            Assert.That(panel.IsBindingPanelOpen, Is.True, "设置页应能打开按键绑定子面板");
            Text[] texts = panel.GetComponentsInChildren<Text>(true);
            bool hasFireLabel = false;
            bool hasRebindLabel = false;
            bool hasDefaultRestore = false;
            for (int i = 0; i < texts.Length; i++)
            {
                if (!texts[i])
                    continue;
                if (texts[i].text == "开火")
                    hasFireLabel = true;
                if (texts[i].text == "改键")
                    hasRebindLabel = true;
                if (texts[i].text == "恢复默认键位")
                    hasDefaultRestore = true;
            }
            Assert.That(hasFireLabel, Is.True, "按键面板应列出开火动作");
            Assert.That(hasRebindLabel, Is.True, "按键面板应提供改键按钮");
            Assert.That(hasDefaultRestore, Is.True, "按键面板应提供恢复默认键位");

            Assert.That(panel.HandleBack(), Is.True);
            Assert.That(panel.IsBindingPanelOpen, Is.False, "第一次返回应关闭按键子面板");
            Assert.That(panel.IsOpen, Is.True, "关闭按键子面板后应保留设置页");
            panel.CloseSilently();
            yield return null;
        }

        [UnityTest]
        public IEnumerator 手雷撞击后保留短暂安全延迟再爆炸()
        {
            yield return 进入指定关卡(0, 1);
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            AbilitySpec ability = player.Abilities.QAbility;
            Assert.That(ability, Is.Not.Null);
            int projectileCountBefore = arena.ActiveProjectileCount;

            Vector3 origin = new Vector3(80f, 10f, 0f);
            GameObject wall = new GameObject("手雷撞击延迟测试墙");
            wall.layer = Layers.World;
            wall.transform.position = origin + new Vector3(0f, 0f, 3.2f);
            BoxCollider wallBox = wall.AddComponent<BoxCollider>();
            wallBox.size = new Vector3(2f, 2f, 1f);
            Physics.SyncTransforms();

            Projectile projectile = null;
            Time.timeScale = 0.1f;
            try
            {
                projectile = Projectile.Create(arena, player, ProjectileKind.FlameGrenade,
                    origin, Vector3.forward, ability);
                Assert.That(projectile, Is.Not.Null);
                float impactDeadline = Time.realtimeSinceStartup + 6f;
                bool impactObserved = false;
                while (projectile && Time.realtimeSinceStartup < impactDeadline && !impactObserved)
                {
                    yield return null;
                    if (!projectile)
                        break;
                    Rigidbody body = projectile.GetComponent<Rigidbody>();
                    impactObserved = body && body.isKinematic;
                }
                Assert.That(impactObserved, Is.True, "手雷应在 6 秒内撞上测试墙");
                Assert.That(projectile, Is.Not.Null,
                    "撞击后应保留约 0.08 秒延迟，弹体不应在碰撞帧立即消失");

                float impactObservedAt = Time.time;
                float explosionDeadline = Time.realtimeSinceStartup + 3f;
                while (projectile && Time.realtimeSinceStartup < explosionDeadline)
                    yield return null;
                float delay = Time.time - impactObservedAt;
                Assert.That(projectile == null, Is.True, "手雷应在短延迟后爆炸并销毁");
                Assert.That(delay, Is.GreaterThanOrEqualTo(0.02f),
                    "撞击后应保留接近 0.08 秒的安全延迟时间");
                Assert.That(delay, Is.LessThanOrEqualTo(0.25f), "安全延迟不应被明显拉长");
                Assert.That(arena.ActiveProjectileCount, Is.EqualTo(projectileCountBefore),
                    "爆炸后应正确注销活跃弹体");
            }
            finally
            {
                if (projectile)
                    Object.Destroy(projectile.gameObject);
                if (wall)
                    Object.Destroy(wall);
                player.SetDiagnosticInvulnerable(false);
                Time.timeScale = 1f;
            }
            yield return null;
        }

        private static void PlaceTestEnemy(EnemyController enemy, Vector3 position)
        {
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent)
                agent.enabled = false;
            enemy.transform.position = position;
        }

        private static void RestoreFloatPref(string key, bool existed, float value)
        {
            if (existed)
                PlayerPrefs.SetFloat(key, value);
            else
                PlayerPrefs.DeleteKey(key);
        }

        private static void RestoreIntPref(string key, bool existed, int value)
        {
            if (existed)
                PlayerPrefs.SetInt(key, value);
            else
                PlayerPrefs.DeleteKey(key);
        }
    }
}
