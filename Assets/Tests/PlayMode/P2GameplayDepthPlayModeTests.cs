using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class P2GameplayDepthPlayModeTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator 进入干净主菜单并建立独立存档()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            Assert.That(BreachGame.Instance, Is.Not.Null);
            BreachGame game = BreachGame.Instance;
            game.SetAmmoMode(AmmoMode.Standard);
            game.SetDifficulty(DifficultyMode.Standard);
            _savePath = Path.Combine(Application.temporaryCachePath,
                "bp_p2_depth_" + System.Guid.NewGuid().ToString("N") + ".json");
            game.SetCampaignSavePath(_savePath, true);
        }

        [UnityTearDown]
        public IEnumerator 清理独立存档()
        {
            Time.timeScale = 1f;
            DeleteIfExists(_savePath);
            DeleteIfExists(_savePath + ".bak");
            DeleteIfExists(_savePath + ".tmp");
            yield return null;
        }

        [UnityTest]
        public IEnumerator 重武器弹匣强化同步扩容三把武器并按新容量装填()
        {
            yield return 进入战役(1, 1);
            BreachGame game = BreachGame.Instance;
            PlayerController player = game.Arena.Player;
            WeaponController weapons = player.Weapons;
            weapons.UnlockAllWeapons();

            int lightCapacity = weapons.CurrentWeapon.MagazineCapacity;
            int[] heavyIndices = { 2, 3, 4 };
            int[] baseCapacities = new int[heavyIndices.Length];
            for (int i = 0; i < heavyIndices.Length; i++)
            {
                Assert.That(weapons.TrySelectWeapon(heavyIndices[i]), Is.True);
                baseCapacities[i] = weapons.CurrentWeapon.MagazineCapacity;
            }

            for (int stack = 0; stack < 3; stack++)
                Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.HeavyMagazine), Is.True);
            Assert.That(player.GetEndlessStacks(EndlessUpgradeId.HeavyMagazine), Is.EqualTo(3));
            Assert.That(weapons.CurrentWeapon.MagazineCapacity,
                Is.EqualTo(baseCapacities[2] + 3), "升级时应立即增加当前重武器弹匣");

            for (int i = 0; i < heavyIndices.Length; i++)
            {
                Assert.That(weapons.TrySelectWeapon(heavyIndices[i]), Is.True);
                WeaponRuntime weapon = weapons.CurrentWeapon;
                Assert.That(weapon.MagazineCapacity, Is.EqualTo(baseCapacities[i] + 3),
                    "三把重武器都应按固定下标扩容");
                Assert.That(weapon.Magazine, Is.EqualTo(weapon.MagazineCapacity),
                    "扩容后应补入新增弹量");
            }
            Assert.That(weapons.TrySelectWeapon(0), Is.True);
            Assert.That(weapons.CurrentWeapon.MagazineCapacity, Is.EqualTo(lightCapacity),
                "轻武器弹匣不应被重武器强化影响");

            Assert.That(weapons.TrySelectWeapon(2), Is.True);
            WeaponRuntime shotgun = weapons.CurrentWeapon;
            shotgun.Magazine = 0;
            shotgun.Reserve = 50;
            Assert.That(weapons.ServerTryReload((byte)weapons.CurrentWeaponIndex), Is.True);
            weapons.Tick(20f, game.Input);
            Assert.That(shotgun.Magazine, Is.EqualTo(shotgun.MagazineCapacity),
                "换弹上限必须读取扩容后的容量");
            Assert.That(weapons.IsReloading, Is.False);
        }

        [UnityTest]
        public IEnumerator 破片终极清波护盾自愈与击杀回血通过战斗入口生效()
        {
            yield return 进入战役(1, 1);
            BreachGame game = BreachGame.Instance;
            ArenaController arena = game.Arena;
            PlayerController player = arena.Player;
            HealthState health = player.Health;

            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.GrenadeDamage), Is.True);
            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.GrenadeDamage), Is.True);
            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.GrenadeRadius), Is.True);
            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.GrenadeRadius), Is.True);
            AbilitySpec fragment = DefaultCatalog.Heroes()[0].Q;
            Projectile projectile = Projectile.Create(arena, player, ProjectileKind.FragmentGrenade,
                player.transform.position + Vector3.up * 6f, Vector3.up, fragment);
            Assert.That(projectile.BlastRadius,
                Is.EqualTo(fragment.Radius * EndlessUpgradeBalanceRules.FragmentGrenadeRadiusMultiplier(2))
                    .Within(0.001f));
            Assert.That(projectile.CenterDamage,
                Is.EqualTo(fragment.Amount * EndlessUpgradeBalanceRules.FragmentGrenadeDamageMultiplier(2))
                    .Within(0.001f));
            projectile.Tick(fragment.FuseDuration + 0.1f);

            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.UltimateDuration), Is.True);
            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.UltimateDuration), Is.True);
            player.Abilities.GrantUltimateCharge(100f);
            Assert.That(player.Abilities.UltimateCharge, Is.EqualTo(100f).Within(0.001f));
            Assert.That(player.Abilities.TryActivateUltimate(), Is.True);
            Assert.That(player.Abilities.UltimateRemaining,
                Is.EqualTo(player.Abilities.XAbility.Duration * 1.2f).Within(0.001f),
                "终极持续时间应按叠层延长");

            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.ShieldRecycle), Is.True);
            health.ApplyDamage(5f);
            player.RecoverBetweenWaves(0f);
            Assert.That(health.Shield, Is.EqualTo(health.MaxShield), "原有清波回满普通护盾规则不变");
            Assert.That(health.TemporaryShield, Is.EqualTo(10f).Within(0.001f));
            Assert.That(health.TemporaryShieldRemaining, Is.EqualTo(30f).Within(0.001f),
                "护盾回收应提供三十秒临时护盾，而不是重复回满普通护盾");

            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.FieldRecovery), Is.True);
            health.ApplyDamage(health.TemporaryShield + health.Shield + 10f);
            DamageInfo hurt = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = 1f,
                Point = player.TargetPoint,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Torso,
                SourceName = "自愈测试"
            };
            player.ReceiveDamage(in hurt);
            float damagedHealth = health.Health;
            for (int i = 0; i < 49; i++)
                player.Tick(0.1f);
            Assert.That(health.Health, Is.EqualTo(damagedHealth).Within(0.001f),
                "五秒脱战期内不应触发战地自愈");
            for (int i = 0; i < 3; i++)
                player.Tick(0.1f);
            Assert.That(health.Health, Is.GreaterThan(damagedHealth),
                "超过五秒未受伤后应按每秒三点恢复生命");

            Assert.That(player.ApplyEndlessUpgrade(EndlessUpgradeId.KillHeal), Is.True);
            health.ApplyDamage(5f);
            float healthBeforeKill = health.Health;
            EnemyController target = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[0]);
            DamageInfo kill = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = target.Health.MaxHealth + 1000f,
                Point = target.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "击杀回血测试"
            };
            DamageSystem.Apply(target, in kill);
            Assert.That(target.IsAlive, Is.False);
            Assert.That(health.Health, Is.EqualTo(healthBeforeKill + 2f).Within(0.01f),
                "击杀修复每次应恢复两点生命");
        }

        [UnityTest]
        public IEnumerator 高台点名锁定落点可躲避可打断并在首领死亡时清理预警()
        {
            yield return 进入战役(1, 15);
            BreachGame game = BreachGame.Instance;
            ArenaController arena = game.Arena;
            PlayerController player = arena.Player;
            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "P2高台点名测试台";
            platform.layer = Layers.World;
            platform.transform.position = new Vector3(60f, 4.75f, 8f);
            platform.transform.localScale = new Vector3(2f, 0.5f, 2f);
            GameObject sightProxy = null;
            try
            {
                Vector3 highGround = new Vector3(60f, 5.03f, 8f);
                player.transform.position = highGround;
                sightProxy = new GameObject("P2高台感知碰撞代理");
                sightProxy.layer = Layers.Player;
                sightProxy.transform.SetParent(player.transform, false);
                BoxCollider sightCollider = sightProxy.AddComponent<BoxCollider>();
                sightCollider.center = new Vector3(0f, 1.1f, 0f);
                sightCollider.size = new Vector3(0.8f, 1.8f, 0.8f);
                Physics.SyncTransforms();
                EnemyController boss = arena.SpawnEnemy(EnemyKind.Boss, new Vector3(60f, 0f, 0f));
                NavMeshAgent agent = boss.GetComponent<NavMeshAgent>();
                if (agent)
                    agent.enabled = false;
                boss.transform.position = new Vector3(60f, 0f, 0f);
                boss.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
                Physics.SyncTransforms();
                EnemySpec sourceBoss = null;
                EnemySpec[] catalogEnemies = DefaultCatalog.Enemies();
                for (int i = 0; i < catalogEnemies.Length; i++)
                    if (catalogEnemies[i].Kind == EnemyKind.Boss)
                        sourceBoss = catalogEnemies[i];
                Assert.That(sourceBoss, Is.Not.Null);
                StageSpec stage = arena.CurrentStage;
                float expectedHealth = sourceBoss.MaxHealth *
                                       SurvivalBalanceRules.CampaignHealthCurve(stage.EnemyHealthMultiplier,
                                           stage.Index) * stage.BossHealthMultiplier;
                Assert.That(boss.Health.MaxHealth, Is.EqualTo(expectedHealth).Within(0.1f),
                    "实际生成的首领应使用收敛后的后期生命倍率");
                boss.Perception.Tick(1f);
                Assert.That(boss.Spec.BossPattern, Is.EqualTo(BossPattern.StormMarshal));
                Vector3 eye = boss.AimTransform.position;
                Vector3 chest = player.TargetPoint;
                Vector3 toChest = chest - eye;
                bool hasRayHit = CombatQueries.RaycastForTeam(Team.EnemyTeam,
                    new Ray(eye, toChest.normalized), toChest.magnitude + 0.25f, out RaycastHit sightHit);
                string sightMessage = "首领位置 " + boss.transform.position + "，眼点 " + eye +
                                      "，玩家位置 " + player.transform.position + "，胸点 " + chest +
                                      "，射线命中 " + (hasRayHit ? sightHit.collider.name : "无") +
                                      "，目标数 " + RuntimeRegistry.Players.Count;
                Assert.That(boss.Perception.Visible, Is.True, sightMessage);

                for (int i = 0; i < 16 && !boss.Combat.IsHighGroundStrikeWindingUp; i++)
                    boss.Combat.Tick(0.1f);
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.True,
                    "连续暴露一点二五秒后应锁定位移");
                Assert.That(boss.Combat.HighGroundStrikeCount, Is.EqualTo(1));
                Assert.That(boss.Combat.HasHighGroundStrikeWarning, Is.True);
                Vector3 lockedPoint = boss.Combat.HighGroundStrikePoint;
                Assert.That(lockedPoint.y, Is.EqualTo(5f).Within(0.05f), "落点应吸附在平台表面");

                player.transform.position = new Vector3(150f, 0f, 0f);
                Physics.SyncTransforms();
                boss.Perception.Tick(1f);
                Assert.That(boss.Perception.Visible, Is.False);
                boss.Combat.Tick(0.5f);
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.True,
                    "锁定后的蓄力不能被短暂丢失视线取消");
                Assert.That(boss.Combat.HighGroundStrikePoint, Is.EqualTo(lockedPoint));
                boss.Combat.Tick(1f);
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.False);
                Assert.That(boss.Combat.HighGroundStrikeCooldown,
                    Is.EqualTo(BossCounterplayRules.CooldownSeconds).Within(0.01f));
                Assert.That(boss.Combat.HasHighGroundStrikeWarning, Is.False);
                Assert.That(player.Health.Health, Is.EqualTo(player.Health.MaxHealth),
                    "离开固定落点后不应受到高台点名伤害");

                boss.Combat.Tick(BossCounterplayRules.CooldownSeconds + 0.05f);
                player.transform.position = highGround;
                Physics.SyncTransforms();
                boss.Perception.Tick(1f);
                Assert.That(boss.Perception.Visible, Is.True);
                for (int i = 0; i < 16 && !boss.Combat.IsHighGroundStrikeWindingUp; i++)
                    boss.Combat.Tick(0.1f);
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.True);
                Assert.That(boss.Combat.HighGroundStrikeCount, Is.EqualTo(2));
                boss.InterruptAttack();
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.False);
                Assert.That(boss.Combat.HasHighGroundStrikeWarning, Is.False);
                Assert.That(boss.Combat.HighGroundStrikeCooldown,
                    Is.EqualTo(BossCounterplayRules.InterruptedCooldownSeconds).Within(0.01f),
                    "打断后应使用四秒短冷却");

                boss.Combat.Tick(BossCounterplayRules.InterruptedCooldownSeconds + 0.05f);
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.True,
                    "冷却结束且仍暴露时应重新点名");
                float totalBeforeImpact = player.Health.Health + player.Health.Shield +
                                          player.Health.TemporaryShield + player.Health.TemporaryHealth;
                boss.Combat.Tick(BossCounterplayRules.WindupSeconds + 0.1f);
                float totalAfterImpact = player.Health.Health + player.Health.Shield +
                                         player.Health.TemporaryShield + player.Health.TemporaryHealth;
                float expectedDamage = BossCounterplayRules.StrikeDamage(boss.Spec.DamagePerShot);
                Assert.That(totalBeforeImpact - totalAfterImpact,
                    Is.EqualTo(Mathf.Min(totalBeforeImpact, expectedDamage)).Within(0.05f),
                    "留在落点内应按首领单发伤害的倍率结算");

                boss.Combat.Tick(BossCounterplayRules.CooldownSeconds + 0.05f);
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.True);
                DamageInfo kill = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    Amount = boss.Health.MaxHealth + 1000f,
                    Point = boss.AimTransform.position,
                    Direction = Vector3.forward,
                    SourceName = "首领清理测试"
                };
                boss.ReceiveDamage(in kill);
                Assert.That(boss.IsAlive, Is.False);
                Assert.That(boss.Combat.IsHighGroundStrikeWindingUp, Is.False);
                Assert.That(boss.Combat.HasHighGroundStrikeWarning, Is.False,
                    "首领死亡后预警圈必须立即撤除");
            }
            finally
            {
                if (sightProxy)
                    Object.Destroy(sightProxy);
                if (platform)
                    Object.Destroy(platform);
            }
        }

        private IEnumerator 进入战役(int heroIndex, int stageIndex)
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
            game.Arena.Wave.Stop();
            Time.timeScale = 0f;
        }

        private static void DeleteIfExists(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
    }
}
