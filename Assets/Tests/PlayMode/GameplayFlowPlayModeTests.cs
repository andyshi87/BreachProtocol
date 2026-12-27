using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class GameplayFlowPlayModeTests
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
                Path.Combine(Application.temporaryCachePath, "bp_playmode_campaign.json"), true);
            Assert.That(Object.FindObjectOfType<MainMenuController>(), Is.Not.Null);
            Assert.That(BreachGame.Instance.Input.GameplayEnabled, Is.False, "主菜单必须禁用 Player 映射");
        }

        private IEnumerator 进入训练场(int heroIndex)
        {
            BreachGame game = BreachGame.Instance;
            game.StartArena(heroIndex);
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena, Is.Not.Null);
            Assert.That(game.Arena.Player, Is.Not.Null);
            Assert.That(game.Arena.Player.Hero.Id, Is.EqualTo((HeroId)heroIndex));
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
        public IEnumerator Blender角色模型具备骨骼动画两级LOD且P9使用正式模型()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            Transform pistol = arena.Player.transform.Find(
                "第一人称相机/第一人称武器模型/P-9 视图模型/P-9 MW67 主武器");
            Assert.That(pistol, Is.Not.Null, "P-9 应优先加载 Blender 模型，而不是只能使用程序化回退");
            Assert.That(pistol.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThan(0));

            EnemyController soldier = arena.SpawnEnemy(EnemyKind.Assault,
                arena.Player.transform.position + arena.Player.transform.forward * 5f);
            Assert.That(soldier.HasSkeletalAnimation, Is.True, "普通敌人应带可切换状态的骨骼动画");
            Assert.That(soldier.AuthoredLodLevels, Is.EqualTo(2), "普通敌人应具备近景和远景两级 LOD");
            Assert.That(soldier.transform.Find("敌人模型/Blender 敌人外观"), Is.Not.Null);

            EnemyController boss = arena.SpawnEnemy(EnemyKind.Boss, arena.EnemySpawnPoints[3]);
            Assert.That(boss.HasSkeletalAnimation, Is.True, "首领也应使用带骨架的导入模型");
            Assert.That(boss.transform.Find("敌人模型/Blender 标准首领专属外观"), Is.Not.Null);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 蹲姿碰撞体与瞄准点一致且敌人仍能感知并造成实际伤害()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticCrouching(true);

            Assert.That(player.IsCrouching, Is.True);
            Assert.That(player.BodyHeight, Is.EqualTo(1.1f).Within(0.01f));
            Bounds body = player.Controller.bounds;
            Assert.That(body.Contains(player.TargetPoint), Is.True, "蹲姿躯干瞄准点必须位于自身碰撞体内");
            Assert.That(body.Contains(player.HeadPoint), Is.True, "蹲姿头部瞄准点必须位于自身碰撞体内");
            Assert.That(player.TargetPoint.y, Is.LessThan(player.transform.position.y + 0.9f),
                "目标点应随碰撞体高度下降，而不是继续沿用站姿胸口高度");

            Vector3 spawn = player.transform.position + player.transform.forward * 4f;
            spawn.y = 0.05f;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, spawn);
            Physics.SyncTransforms();
            enemy.Perception.Tick(1f);
            Assert.That(enemy.Perception.Visible, Is.True, "近距离且无遮挡时，敌人应能感知蹲姿玩家");
            Assert.That(enemy.Perception.Target, Is.SameAs(player));

            float before = player.Health.Health + player.Health.Shield +
                           player.Health.TemporaryShield + player.Health.TemporaryHealth;
            for (int i = 0; i < 80; i++)
            {
                enemy.Tick(0.1f);
                float current = player.Health.Health + player.Health.Shield +
                                player.Health.TemporaryShield + player.Health.TemporaryHealth;
                if (current < before - 0.01f)
                    break;
            }
            float after = player.Health.Health + player.Health.Shield +
                          player.Health.TemporaryShield + player.Health.TemporaryHealth;
            Assert.That(after, Is.LessThan(before - 0.01f), "蹲姿玩家仍应被敌人弹药实际命中并扣除护盾或生命");

            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 关卡战术终端可由武器射线击毁且只触发一次()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            StageInteractable device = Object.FindObjectOfType<StageInteractable>();
            Assert.That(device, Is.Not.Null, "第 1 关应生成可破坏的战术终端");
            Assert.That(device.Effect, Is.EqualTo(StageDeviceEffect.SupplyCache));
            Assert.That(arena.HasStageDevice, Is.True);

            HealthState health = player.Health;
            float damageToReachHealth = health.Shield + health.TemporaryShield + health.TemporaryHealth + 20f;
            health.ApplyDamage(damageToReachHealth);
            float healthBefore = health.Health;
            Vector3 front = device.transform.position + device.transform.forward * 2.2f;
            player.SetDiagnosticPosition(new Vector3(front.x, 0.05f, front.z));
            Physics.SyncTransforms();

            int shots = 0;
            int deviceHits = 0;
            for (int i = 0; i < 24 && device && device.IsAlive; i++)
            {
                player.SetDiagnosticAimPoint(device.AimTransform.position);
                if (player.Weapons.DiagnosticTryFire(true, out ShotOutcome outcome))
                {
                    shots++;
                    if (outcome.HitEnemy)
                        deviceHits++;
                }
                player.Tick(0.16f);
                Physics.SyncTransforms();
            }

            Assert.That(shots, Is.GreaterThan(0));
            Assert.That(deviceHits, Is.GreaterThanOrEqualTo(5), "终端 120 生命至少需要被 R-7 射线实际命中五次");
            Assert.That(device.IsAlive, Is.False);
            Assert.That(arena.StageDeviceActivated, Is.True);
            Assert.That(health.Health, Is.GreaterThan(healthBefore), "补给缓存应恢复被测试消耗的生命");
            Assert.That(health.Health, Is.LessThanOrEqualTo(health.MaxHealth));

            Vector3 devicePosition = device.transform.position;
            arena.ActivateStageDevice(StageDeviceEffect.OverdrivePulse, devicePosition);
            Assert.That(player.OverloadActive, Is.False, "已触发终端后再次调用不得叠加第二种关卡效果");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 最终关天穹执政官使用专属模型招式与二阶段召唤且可击杀()
        {
            yield return 进入指定关卡(0, 15);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            Assert.That(arena.CurrentStage.IsBossStage, Is.True);
            Assert.That(arena.CurrentStage.BossPattern, Is.EqualTo(BossPattern.StormMarshal));
            Assert.That(arena.LayoutVariant, Is.EqualTo(StageLayoutVariant.StormCorridor));
            Assert.That(arena.CurrentStage.DeviceEffect, Is.EqualTo(StageDeviceEffect.BossDisruptor));
            arena.Player.SetDiagnosticInvulnerable(true);

            Vector3 spawn = arena.Player.transform.position + arena.Player.transform.forward * 5f;
            spawn.y = 0.05f;
            EnemyController boss = arena.SpawnEnemy(EnemyKind.Boss, spawn);
            Assert.That(boss.Spec.BossPattern, Is.EqualTo(BossPattern.StormMarshal));
            Assert.That(boss.transform.Find("敌人模型/Blender 天穹执政官外观"), Is.Not.Null,
                "第 15 关首领应有独立模型，不复用普通首领或普通敌人外观");
            Assert.That(boss.HasSkeletalAnimation, Is.True);
            boss.Perception.Tick(1f);
            Assert.That(boss.Perception.Visible, Is.True);

            int specialsBefore = boss.Combat.SpecialAttackCount;
            bool sawSpecialWindup = false;
            for (int i = 0; i < 160; i++)
            {
                boss.Combat.Tick(0.1f);
                sawSpecialWindup |= boss.Combat.IsSpecialWindingUp;
                if (boss.Combat.SpecialAttackCount > specialsBefore && sawSpecialWindup)
                    break;
            }
            Assert.That(boss.Combat.SpecialAttackCount, Is.GreaterThan(specialsBefore),
                "天穹执政官应进入独立招式循环");
            Assert.That(sawSpecialWindup, Is.True, "专属招式应经过可观察的蓄力阶段");

            int beforePhaseSpecials = boss.Combat.SpecialAttackCount;
            int aliveBefore = arena.AliveEnemyCount;
            DamageInfo chip = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = boss.Health.MaxHealth * 0.5f - 1f,
                Point = boss.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "最终关测试"
            };
            boss.ReceiveDamage(in chip);
            boss.Combat.Tick(0.01f);
            Assert.That(boss.IsPhaseTwo, Is.False);
            DamageInfo phaseHit = chip;
            phaseHit.Amount = 2f;
            boss.ReceiveDamage(in phaseHit);
            boss.Combat.Tick(0.01f);
            Assert.That(boss.IsPhaseTwo, Is.True, "生命降到一半应进入二阶段");
            Assert.That(boss.Combat.SpecialAttackCount, Is.GreaterThan(beforePhaseSpecials),
                "二阶段应执行额外召唤或招式");
            Assert.That(arena.AliveEnemyCount, Is.GreaterThan(aliveBefore), "二阶段应实际生成护卫");
            Assert.That(arena.AliveEnemyCount, Is.LessThanOrEqualTo((int)GameRules.MaximumEnemiesOnField));

            DamageInfo kill = chip;
            kill.Amount = boss.Health.MaxHealth + 1000f;
            boss.ReceiveDamage(in kill);
            Assert.That(boss.IsAlive, Is.False, "专属招式启用后首领仍必须能正常被击杀");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 主菜单展示场景主视觉并能切换角色定妆照()
        {
            Image keyArt = GameObject.Find("训练场主视觉").GetComponent<Image>();
            Image detailScene = GameObject.Find("详情场景图").GetComponent<Image>();
            Image portrait = GameObject.Find("角色定妆照").GetComponent<Image>();
            Text title = GameObject.Find("详情标题").GetComponent<Text>();
            Assert.That(keyArt.sprite, Is.Not.Null);
            Assert.That(keyArt.GetComponent<AspectRatioFitter>().aspectMode,
                Is.EqualTo(AspectRatioFitter.AspectMode.EnvelopeParent));
            Assert.That(detailScene.sprite, Is.Not.Null);
            Assert.That(GameObject.Find("详情场景图裁切区").GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(portrait.enabled, Is.True);

            GameObject.Find("角色卡1").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(portrait.sprite.name, Is.EqualTo("Hunter"));
            Assert.That(title.text, Does.Contain("猎隼"));

            GameObject.Find("角色卡3").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(portrait.sprite.name, Is.EqualTo("Medic"));
            Assert.That(title.text, Does.Contain("灵医"));
        }

        [UnityTest]
        public IEnumerator 扩大场地地面尺寸边界与八个出生点路径均有效()
        {
            yield return 进入训练场(0);
            ArenaController arena = BreachGame.Instance.Arena;
            GameObject floor = GameObject.Find("地面");
            Assert.That(floor, Is.Not.Null);
            Collider floorCollider = floor.GetComponent<Collider>();
            Assert.That(floorCollider, Is.Not.Null);
            Physics.SyncTransforms();
            Bounds bounds = floorCollider.bounds;
            Assert.That(bounds.size.x, Is.EqualTo(54f).Within(0.1f), "地面 X 长度");
            Assert.That(bounds.size.z, Is.EqualTo(45f).Within(0.1f), "地面 Z 宽度");
            Assert.That(GameRules.PlayableHalfExtentX, Is.EqualTo(26.3f).Within(0.001f));
            Assert.That(GameRules.PlayableHalfExtentZ, Is.EqualTo(21.8f).Within(0.001f));

            Vector3 playerPosition = arena.Player.transform.position;
            Assert.That(NavMesh.SamplePosition(playerPosition, out _, 1f, NavMesh.AllAreas), Is.True,
                "玩家起点应落在导航网格上");
            Assert.That(arena.EnemySpawnPoints.Count, Is.GreaterThanOrEqualTo(8));
            NavMeshPath path = new NavMeshPath();
            for (int i = 0; i < arena.EnemySpawnPoints.Count; i++)
            {
                Vector3 spawn = arena.EnemySpawnPoints[i];
                Assert.That(NavMesh.SamplePosition(spawn, out NavMeshHit hit, 1f, NavMesh.AllAreas), Is.True,
                    "出生点 " + i + " 不在导航网格附近");
                Assert.That(NavMesh.CalculatePath(playerPosition, hit.position, NavMesh.AllAreas, path), Is.True,
                    "出生点 " + i + " 路径计算失败");
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), "出生点 " + i + " 必须完整可达");
            }

            PlayerController proxy = arena.EnsureLanProxy(0, 1);
            Assert.That(proxy, Is.Not.Null);
            for (int i = 0; i < 40; i++)
                proxy.ApplyNetworkPose(new Vector3(9999f, 0.05f, -19f), 0f, 0f, Vector3.zero);
            Assert.That(proxy.transform.position.x, Is.EqualTo(GameRules.PlayableHalfExtentX).Within(0.4f),
                "X 越界请求应被钳制在活动边界内");
            proxy.ApplyNetworkPose(new Vector3(26.4f, 0.05f, proxy.transform.position.z), 0f, 0f, Vector3.zero);
            for (int i = 0; i < 60; i++)
                proxy.ApplyNetworkPose(new Vector3(26.4f, 0.05f, 9999f), 0f, 0f, Vector3.zero);
            Assert.That(proxy.transform.position.x, Is.LessThanOrEqualTo(GameRules.PlayableHalfExtentX + 0.01f));
            Assert.That(proxy.transform.position.z, Is.LessThanOrEqualTo(GameRules.PlayableHalfExtentZ + 0.01f));
            // 墙边控制台、油桶与门框立柱补上实体碰撞后，贴死 x=26.3 的通道会被这些道具合法阻挡；
            // 改选一条无遮挡的通道验证 Z 向能抵达边界并被钳制住。
            float clearLaneX = -999f;
            float[] candidateXs = { 22.5f, 20f, 17f, 0f, -17f, -20f, -22.5f };
            for (int c = 0; c < candidateXs.Length && clearLaneX < -900f; c++)
            {
                bool clear = true;
                for (float sampleZ = -20f; sampleZ <= 20f; sampleZ += 2.5f)
                {
                    if (Physics.CheckCapsule(new Vector3(candidateXs[c], 0.5f, sampleZ),
                            new Vector3(candidateXs[c], 1.4f, sampleZ), 0.4f,
                            Layers.GroundMask, QueryTriggerInteraction.Ignore))
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear)
                    clearLaneX = candidateXs[c];
            }
            Assert.That(clearLaneX > -900f, Is.True, "应能找到一条测试 Z 边界的无遮挡通道");
            proxy.ApplyNetworkPose(new Vector3(clearLaneX, 0.05f, -19f), 0f, 0f, Vector3.zero);
            for (int i = 0; i < 80; i++)
                proxy.ApplyNetworkPose(new Vector3(clearLaneX, 0.05f, 9999f), 0f, 0f, Vector3.zero);
            Assert.That(proxy.transform.position.z, Is.EqualTo(GameRules.PlayableHalfExtentZ).Within(0.5f),
                "Z 越界请求应抵达但不得越过活动边界");
        }

        [UnityTest]
        public IEnumerator 霰弹枪八弹丸只扣一发弹匣且可耗尽装弹()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            WeaponController weapons = player.Weapons;
            Assert.That(weapons.WeaponCount, Is.EqualTo(5));
            Assert.That(weapons.IsWeaponUnlocked(2), Is.False, "S-12 初始应锁定在第三槽");
            Assert.That(weapons.IsWeaponUnlocked(3), Is.False, "V-4 初始应锁定在第四槽");
            Assert.That(arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponShotgun), Is.True, "首波应生成可拾取的 S-12");
            Assert.That(arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponRailgun), Is.True, "首波应生成可拾取的 V-4");
            Assert.That(arena.ActivePickups.Exists(pickup =>
                pickup && pickup.Kind == PickupKind.WeaponSniper), Is.True, "首波应生成可拾取的 AWM");
            Assert.That(weapons.ServerTrySwitch(2), Is.False, "未拾取时不能直接切到 S-12");
            Assert.That(weapons.ServerTrySwitch(3), Is.False, "未拾取时不能直接切到 V-4");
            Pickup shotgunPickup = Pickup.Create(arena, PickupKind.WeaponShotgun, player.transform.position + Vector3.up * 0.4f);
            arena.RegisterPickup(shotgunPickup);
            Assert.That(shotgunPickup.TryCollect(player), Is.True, "靠近 S-12 地面拾取物应完成解锁");
            Assert.That(weapons.IsWeaponUnlocked(2), Is.True);
            Assert.That(weapons.UnlockedMask, Is.EqualTo((byte)0b0111));
            Assert.That(weapons.CurrentWeaponIndex, Is.EqualTo(2));
            Assert.That(weapons.CurrentWeapon.Spec.PelletCount, Is.EqualTo(8));
            Assert.That(weapons.CurrentWeapon.Spec.Id, Is.EqualTo("s12"));
            Assert.That(weapons.MagazineAt(2), Is.EqualTo(6));
            Assert.That(weapons.ReserveAt(2), Is.EqualTo(24));

            Pickup duplicate = Pickup.Create(arena, PickupKind.WeaponShotgun, player.transform.position + Vector3.up * 0.4f);
            Assert.That(duplicate.TryCollect(player), Is.False, "已经解锁时不应重复消耗拾取物");
            Object.Destroy(duplicate.gameObject);

            EnemyController target = arena.SpawnEnemy(EnemyKind.Heavy,
                player.transform.position + player.transform.forward * 2.6f);
            Physics.SyncTransforms();
            Random.InitState(20261222);
            Vector3 origin = player.AimOrigin;
            Vector3 direction = (target.AimTransform.position - origin).normalized;
            int shotsBefore = BreachGame.Instance.Stats.ShotsFired;
            int hitsBefore = BreachGame.Instance.Stats.ShotsHit;
            Assert.That(weapons.ServerTryFire(2, origin, direction, true, out ShotOutcome firstShot), Is.True);
            Assert.That(firstShot.Accepted, Is.True);
            Assert.That(firstShot.HitEnemy, Is.True, "近距瞄准应命中目标");
            Assert.That(firstShot.Damage, Is.GreaterThan(14.1f), "一次扳机应结算多颗弹丸，而非只结算 1 颗");
            Assert.That(weapons.MagazineAt(2), Is.EqualTo(5), "八弹丸只应消耗一发弹匣");
            Assert.That(BreachGame.Instance.Stats.ShotsFired, Is.EqualTo(shotsBefore + 1));
            Assert.That(BreachGame.Instance.Stats.ShotsHit, Is.EqualTo(hitsBefore + 1), "一发多弹丸只计一次开火命中");

            for (int shot = 0; shot < 5; shot++)
            {
                weapons.TickProxy(0.8f);
                Assert.That(weapons.ServerTryFire(2, origin, direction, true, out _), Is.True, "第 " + (shot + 2) + " 发");
            }
            Assert.That(weapons.MagazineAt(2), Is.Zero);
            Assert.That(BreachGame.Instance.Stats.ShotsFired, Is.EqualTo(shotsBefore + 6));
            Assert.That(weapons.ServerTryFire(2, origin, direction, true, out _), Is.False, "空仓不得继续开火");
            Assert.That(weapons.ServerTryReload(2), Is.True);
            weapons.TickProxy(2.4f);
            Assert.That(weapons.IsReloading, Is.False);
            Assert.That(weapons.MagazineAt(2), Is.EqualTo(6));
            Assert.That(weapons.ReserveAt(2), Is.EqualTo(18));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 轨道步枪可拾取开火耗尽装弹并切回主武器()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            WeaponController weapons = player.Weapons;
            Assert.That(weapons.WeaponCount, Is.EqualTo(5));
            Assert.That(weapons.IsWeaponUnlocked(3), Is.False);
            Pickup railPickup = Pickup.Create(arena, PickupKind.WeaponRailgun,
                player.transform.position + Vector3.up * 0.4f);
            arena.RegisterPickup(railPickup);
            Assert.That(railPickup.TryCollect(player), Is.True, "靠近 V-4 地面拾取物应完成解锁");
            Assert.That(weapons.IsWeaponUnlocked(3), Is.True);
            Assert.That(weapons.UnlockedMask, Is.EqualTo((byte)0b1011));
            Assert.That(weapons.CurrentWeaponIndex, Is.EqualTo(3));
            Assert.That(weapons.CurrentWeapon.Spec.Id, Is.EqualTo("v4"));
            Assert.That(weapons.MagazineAt(3), Is.EqualTo(5));
            Assert.That(weapons.ReserveAt(3), Is.EqualTo(35));

            Pickup duplicate = Pickup.Create(arena, PickupKind.WeaponRailgun,
                player.transform.position + Vector3.up * 0.4f);
            Assert.That(duplicate.TryCollect(player), Is.False, "已经解锁时不应重复消耗轨道步枪");
            Object.Destroy(duplicate.gameObject);

            EnemyController target = arena.SpawnEnemy(EnemyKind.Boss,
                player.transform.position + player.transform.forward * 7f);
            Physics.SyncTransforms();
            Random.InitState(20261223);
            Vector3 origin = player.AimOrigin;
            Vector3 direction = (target.AimTransform.position - origin).normalized;
            Assert.That(weapons.ServerTryFire(3, origin, direction, true, out ShotOutcome firstShot), Is.True);
            Assert.That(firstShot.Accepted, Is.True);
            Assert.That(firstShot.HitEnemy, Is.True, "近距瞄准首领应命中");
            Assert.That(firstShot.Damage, Is.GreaterThanOrEqualTo(95.9f), "V-4 单发基础伤害应保持高伤害定位");
            Assert.That(weapons.MagazineAt(3), Is.EqualTo(4));

            for (int shot = 0; shot < 4; shot++)
            {
                weapons.TickProxy(1.0f);
                origin = player.AimOrigin;
                direction = (target.AimTransform.position - origin).normalized;
                Assert.That(weapons.ServerTryFire(3, origin, direction, true, out _), Is.True,
                    "第 " + (shot + 2) + " 发");
            }
            Assert.That(weapons.MagazineAt(3), Is.Zero);
            Assert.That(weapons.ServerTryFire(3, origin, direction, true, out _), Is.False, "空仓不得继续开火");
            Assert.That(weapons.ServerTryReload(3), Is.True);
            weapons.TickProxy(2.5f);
            Assert.That(weapons.IsReloading, Is.False);
            Assert.That(weapons.MagazineAt(3), Is.EqualTo(5));
            Assert.That(weapons.ReserveAt(3), Is.EqualTo(30));
            Assert.That(weapons.ServerTrySwitch(0), Is.True);
            Assert.That(weapons.CurrentWeaponIndex, Is.Zero, "按 1 应切回 R-7");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 未解锁武器按键给出明确提示且拾取后自动装备()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            WeaponController weapons = player.Weapons;

            Assert.That(weapons.CurrentWeaponIndex, Is.Zero);
            Assert.That(weapons.TrySelectWeapon(2), Is.False, "未解锁时按 3 不应切枪");
            Assert.That(weapons.CurrentWeaponIndex, Is.Zero);
            Assert.That(arena.LastToastMessage, Does.Contain("S-12"));
            Assert.That(arena.LastToastMessage, Does.Contain("尚未解锁"));
            Assert.That(arena.LastToastMessage, Does.Contain("橙色"));

            Assert.That(weapons.TrySelectWeapon(3), Is.False, "未解锁时按 4 不应切枪");
            Assert.That(weapons.CurrentWeaponIndex, Is.Zero);
            Assert.That(arena.LastToastMessage, Does.Contain("V-4"));
            Assert.That(arena.LastToastMessage, Does.Contain("青蓝色"));

            Pickup pickup = Pickup.Create(arena, PickupKind.WeaponShotgun,
                player.transform.position + Vector3.up * 0.4f);
            arena.RegisterPickup(pickup);
            Assert.That(pickup.TryCollect(player), Is.True);
            Assert.That(weapons.CurrentWeaponIndex, Is.EqualTo(2), "拾取后应自动装备对应武器");
            Assert.That(arena.LastToastMessage, Does.Contain("已解锁并装备"));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 震地重踏空放提示范围内没有敌人()
        {
            yield return 进入训练场(2);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (enemy)
                    Object.Destroy(enemy.gameObject);
            }
            Physics.SyncTransforms();

            Assert.That(arena.Player.Abilities.TryActivateE(), Is.True);
            Assert.That(arena.LastToastMessage, Is.EqualTo("震地重踏范围内没有敌人"));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 震地重踏命中敌人会结算伤害并提示命中数量()
        {
            yield return 进入训练场(2);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault,
                player.transform.position + player.transform.forward * 2f);
            Physics.SyncTransforms();
            float healthBefore = enemy.Health.Health;

            Assert.That(player.Abilities.TryActivateE(), Is.True);
            Assert.That(enemy.Health.Health, Is.LessThan(healthBefore), "范围内的敌人应实际受到伤害");
            Assert.That(arena.LastToastMessage, Is.EqualTo("震地重踏命中 1 名敌人"));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 敌人受击时全身渲染器闪光并在持续时间后恢复()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault,
                player.transform.position + player.transform.forward * 5f);
            Physics.SyncTransforms();

            Renderer[] renderers = enemy.GetComponentsInChildren<Renderer>(true);
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            int before = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].GetPropertyBlock(block);
                if (!block.isEmpty)
                    before++;
            }

            DamageInfo hit = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = 10f,
                Point = enemy.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Torso,
                SourceName = "受击闪光测试"
            };
            DamageSystem.Apply(enemy, in hit);
            Assert.That(enemy.HitFlashRemaining, Is.GreaterThan(0f));
            enemy.Tick(0.01f);

            int lit = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].GetPropertyBlock(block);
                if (!block.isEmpty)
                    lit++;
            }
            Assert.That(lit, Is.GreaterThan(before), "受击闪光应写入渲染器属性块");
            Assert.That(lit, Is.GreaterThanOrEqualTo(2), "闪光应覆盖多个身体渲染器，而不只点亮眼罩");

            enemy.Tick(0.3f);
            Assert.That(enemy.HitFlashRemaining, Is.Zero);
            int restored = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].GetPropertyBlock(block);
                if (!block.isEmpty)
                    restored++;
            }
            Assert.That(restored, Is.EqualTo(before), "闪光结束后应移除属性块并恢复原材质");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 首关八名敌人第二关十名敌人()
        {
            yield return 进入训练场(0);
            StageSpec first = BreachGame.Instance.Arena.CurrentStage;
            int firstTotal = 0;
            for (int i = 0; i < first.Waves.Length; i++)
                firstTotal += first.Waves[i].TotalEnemies;
            Assert.That(firstTotal, Is.EqualTo(8));
            Assert.That(BreachGame.Instance.Arena.Wave.RemainingEnemies, Is.EqualTo(3),
                "首关第一波应只安排 3 名敌人");

            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            yield return 进入指定关卡(0, 2);
            StageSpec second = BreachGame.Instance.Arena.CurrentStage;
            int secondTotal = 0;
            for (int i = 0; i < second.Waves.Length; i++)
                secondTotal += second.Waves[i].TotalEnemies;
            Assert.That(secondTotal, Is.EqualTo(10));
            Assert.That(BreachGame.Instance.Arena.Wave.RemainingEnemies, Is.EqualTo(5),
                "第二关第一波应安排 5 名敌人");
        }

        [UnityTest]
        public IEnumerator 阵亡按贡献发放行动补给且不解锁关卡()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault,
                player.transform.position + player.transform.forward * 4f);
            Physics.SyncTransforms();
            DamageInfo contribution = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = 60f,
                Point = enemy.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Torso,
                SourceName = "行动补给测试"
            };
            DamageSystem.Apply(enemy, in contribution);
            Assert.That(BreachGame.Instance.Stats.DamageDealt, Is.GreaterThanOrEqualTo(50f));

            BreachGame game = BreachGame.Instance;
            int creditsBefore = game.Progress.Credits;
            int unlockedBefore = game.Progress.HighestUnlockedStage;
            DamageInfo fatal = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = 9999f,
                Point = player.transform.position,
                Direction = Vector3.forward,
                SourceName = "行动补给失败测试"
            };
            player.ReceiveDamage(in fatal);

            Assert.That(arena.IsEnded, Is.True);
            int salvage = arena.LastFailureSalvageCredits;
            Assert.That(salvage, Is.InRange(5, 45));
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsBefore + salvage));
            Assert.That(game.Progress.HighestUnlockedStage, Is.EqualTo(unlockedBefore),
                "失败补给不能推进关卡解锁");
            Assert.That(game.Progress.StageCleared[0], Is.False);
            int creditsAfter = game.Progress.Credits;
            Assert.That(arena.AwardAbandonSalvage(), Is.Zero, "已经结算的失败不得再次发补给");
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsAfter));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 中途退出补给只发一次且不推进关卡()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault,
                player.transform.position + player.transform.forward * 4f);
            Physics.SyncTransforms();
            DamageInfo contribution = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = 60f,
                Point = enemy.AimTransform.position,
                Direction = Vector3.forward,
                HitZone = HitZoneType.Torso,
                SourceName = "中途退出补给测试"
            };
            DamageSystem.Apply(enemy, in contribution);

            BreachGame game = BreachGame.Instance;
            int creditsBefore = game.Progress.Credits;
            int unlockedBefore = game.Progress.HighestUnlockedStage;
            int salvage = arena.AwardAbandonSalvage();
            Assert.That(salvage, Is.InRange(5, 45));
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsBefore + salvage));
            Assert.That(game.Progress.HighestUnlockedStage, Is.EqualTo(unlockedBefore));
            Assert.That(game.Progress.StageCleared[0], Is.False);
            int creditsAfter = game.Progress.Credits;
            Assert.That(arena.AwardAbandonSalvage(), Is.Zero);
            Assert.That(game.Progress.Credits, Is.EqualTo(creditsAfter));
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 首领半血切换二阶段且连杀超过窗口后清零()
        {
            yield return 进入训练场(0);
            Time.timeScale = 0f;
            ArenaController arena = BreachGame.Instance.Arena;
            Assert.That(arena.AiProfile.Scalar, Is.EqualTo(0.85f).Within(0.001f));
            EnemyController boss = arena.SpawnEnemy(EnemyKind.Boss, arena.EnemySpawnPoints[3]);
            Assert.That(boss.Spec.IsBoss, Is.True);
            Assert.That(boss.IsPhaseTwo, Is.False);
            Assert.That(boss.transform.Find("敌人模型/Blender 标准首领专属外观"), Is.Not.Null,
                "标准首领应使用 Blender 专属装甲骨架而不是通用敌人模型");
            Transform bossCore = boss.transform.Find("敌人模型/首领胸部核心");
            Assert.That(bossCore, Is.Not.Null);
            Assert.That(bossCore.GetComponent<Renderer>().enabled, Is.False,
                "标准首领接入专属模型后应关闭旧胸核叠件");
            DamageInfo chip = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = boss.Health.MaxHealth * 0.5f - 1f,
                Point = boss.AimTransform.position,
                Direction = Vector3.forward,
                SourceName = "阶段测试"
            };
            boss.ReceiveDamage(in chip);
            boss.Combat.Tick(0.01f);
            Assert.That(boss.IsPhaseTwo, Is.False, "高于半血仍应保持一阶段");
            DamageInfo phaseHit = chip;
            phaseHit.Amount = 2f;
            boss.ReceiveDamage(in phaseHit);
            boss.Combat.Tick(0.01f);
            Assert.That(boss.IsPhaseTwo, Is.True, "首领生命降到一半应立即进入二阶段");

            arena.OnEnemyKilled(null);
            arena.OnEnemyKilled(null);
            Assert.That(arena.KillChainCount, Is.EqualTo(2));
            Assert.That(BreachGame.Instance.Stats.BestKillChain, Is.EqualTo(2));
            arena.TickGame(4.1f);
            Assert.That(arena.KillChainCount, Is.Zero, "4 秒窗口结束后当前连杀应清零");
            Assert.That(BreachGame.Instance.Stats.BestKillChain, Is.EqualTo(2), "最高连杀历史应保留");

            Time.timeScale = 1f;
            BreachGame.Instance.RestartArena();
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (BreachGame.Instance.Arena != null && BreachGame.Instance.Arena != arena)
                    break;
            }
            Assert.That(BreachGame.Instance.Arena, Is.Not.Null);
            Assert.That(BreachGame.Instance.Arena, Is.Not.EqualTo(arena));
            Assert.That(BreachGame.Instance.Stats.BestKillChain, Is.Zero, "重开应清空最高连杀");
            Assert.That(BreachGame.Instance.Arena.KillChainCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator 四名角色的QEX都能释放并按时结束()
        {
            for (int heroIndex = 0; heroIndex < 4; heroIndex++)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
                yield return null;
                yield return null;
                yield return 进入训练场(heroIndex);

                ArenaController arena = BreachGame.Instance.Arena;
                PlayerController player = arena.Player;
                AbilityController abilities = player.Abilities;
                Assert.That(abilities.UltimateCharge, Is.EqualTo(AbilityController.InitialUltimateCharge).Within(0.5f),
                    player.Hero.DisplayName + " 开局终极充能应为 30%");
                Assert.That(abilities.TryActivateQ(), Is.True, player.Hero.DisplayName + " Q 应可释放");
                Assert.That(abilities.QCooldownRemaining, Is.GreaterThan(0f));
                Assert.That(abilities.TryActivateE(), Is.True, player.Hero.DisplayName + " E 应可释放");
                Assert.That(abilities.ECooldownRemaining, Is.GreaterThan(0f));

                abilities.OnDealtDamage(1250f);
                Assert.That(abilities.UltimateCharge, Is.EqualTo(100f).Within(0.01f));
                Assert.That(abilities.TryActivateUltimate(), Is.True, player.Hero.DisplayName + " X 应可释放");
                Assert.That(abilities.UltimateActive, Is.True);
                Assert.That(abilities.UltimateCharge, Is.EqualTo(0f).Within(0.01f));
                Assert.That(abilities.QCooldownRemaining, Is.LessThanOrEqualTo(abilities.QCooldownDuration));

                for (int i = 0; i < 170; i++)
                    player.Tick(0.1f);
                Assert.That(abilities.UltimateActive, Is.False, player.Hero.DisplayName + " X 应按配置时间结束");
                Assert.That(abilities.QCooldownRemaining, Is.Zero, player.Hero.DisplayName + " Q 冷却应结束");
                Assert.That(abilities.ECooldownRemaining, Is.Zero, player.Hero.DisplayName + " E 冷却应结束");
            }
        }

        [UnityTest]
        public IEnumerator 灵医治疗不越过生命上限且Q冷却立即生效()
        {
            yield return 进入训练场(3);
            PlayerController player = BreachGame.Instance.Arena.Player;
            DamageInfo hit = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = 60f,
                Point = player.transform.position,
                Direction = Vector3.forward,
                SourceName = "测试伤害"
            };
            player.ReceiveDamage(in hit);
            Assert.That(player.Health.Health, Is.EqualTo(90f).Within(0.001f));
            Assert.That(player.Abilities.TryActivateQ(), Is.True);
            Assert.That(player.Health.Health, Is.EqualTo(120f).Within(0.001f));
            for (int i = 0; i < 40; i++)
                player.Tick(0.1f);
            Assert.That(player.Health.Health, Is.EqualTo(player.Health.MaxHealth).Within(0.001f));
            Assert.That(player.Health.Health, Is.LessThanOrEqualTo(player.Health.MaxHealth));
            Assert.That(player.Abilities.TryActivateQ(), Is.False, "冷却中不得重复释放");
        }

        [UnityTest]
        public IEnumerator 堡垒护盾挡敌方攻击不挡自己且重开清零()
        {
            yield return 进入训练场(2);
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            Assert.That(player.Abilities.TryActivateQ(), Is.True);
            Assert.That(arena.ActiveWallCount, Is.EqualTo(1));
            EnergyWall wall = Object.FindObjectOfType<EnergyWall>();
            Assert.That(wall, Is.Not.Null);
            Physics.SyncTransforms();
            Ray ray = new Ray(player.PlayerCamera.transform.position, player.transform.forward);
            Assert.That(CombatQueries.RaycastForTeam(Team.PlayerTeam, ray, 2.4f, out RaycastHit ownHit) &&
                        ownHit.collider.GetComponentInParent<EnergyWall>(), Is.False);
            Assert.That(CombatQueries.RaycastForTeam(Team.EnemyTeam, ray, 2.4f, out RaycastHit enemyHit), Is.True);
            Assert.That(enemyHit.collider.GetComponentInParent<EnergyWall>(), Is.EqualTo(wall));
            DamageInfo hit = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = 50f,
                Point = wall.transform.position,
                Direction = Vector3.forward,
                SourceName = "测试敌方枪火"
            };
            Assert.That(DamageSystem.Apply(wall, in hit), Is.EqualTo(50f).Within(0.001f));
            Assert.That(wall.Durability, Is.EqualTo(350f).Within(0.001f));

            EnergyWall enemyWall = EnergyWall.Create(arena, Team.EnemyTeam, new Vector3(8f, 1.2f, -8f),
                Quaternion.identity, 2f, 1.5f, 2f, 40f);
            DamageInfo wallKill = new DamageInfo
            {
                SourceTeam = Team.PlayerTeam,
                PlayerSource = player,
                Amount = 50f,
                Point = enemyWall.transform.position,
                Direction = Vector3.forward,
                SourceName = "测试破墙伤害"
            };
            Assert.That(DamageSystem.Apply(enemyWall, in wallKill), Is.EqualTo(40f).Within(0.001f));
            Assert.That(BreachGame.Instance.Stats.Kills, Is.Zero, "能量墙损毁不得计为击杀");
            Assert.That(BreachGame.Instance.Stats.DamageDealt, Is.Zero, "能量墙伤害不得计入对敌伤害");

            Time.timeScale = 1f;
            BreachGame.Instance.RestartArena();
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (BreachGame.Instance.Arena != null && BreachGame.Instance.Arena != arena)
                    break;
            }
            ArenaController restarted = BreachGame.Instance.Arena;
            Assert.That(restarted, Is.Not.Null);
            Assert.That(restarted, Is.Not.EqualTo(arena));
            Assert.That(restarted.ActiveWallCount, Is.Zero);
            Assert.That(restarted.ActiveBeaconCount, Is.Zero);
            Assert.That(restarted.ActiveProjectileCount, Is.Zero);
            Assert.That(restarted.Player.Abilities.UltimateCharge,
                Is.EqualTo(AbilityController.InitialUltimateCharge).Within(0.01f),
                "重开后的终极充能应回到 30% 初始值");
            Assert.That(restarted.Player.Abilities.QCooldownRemaining, Is.Zero);
            Assert.That(restarted.Player.Health.Health, Is.EqualTo(restarted.Player.Health.MaxHealth));
            Assert.That(BreachGame.Instance.Stats.Kills, Is.Zero);
        }

        [UnityTest]
        public IEnumerator 主目标位于左上且命中与受击方向反馈可见()
        {
            yield return 进入训练场(0);

            GameObject objective = GameObject.Find("波次面板");
            Assert.That(objective, Is.Not.Null);
            RectTransform objectiveRect = objective.GetComponent<RectTransform>();
            Assert.That(objectiveRect.anchorMin.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(objectiveRect.anchorMin.y, Is.EqualTo(1f).Within(0.001f));
            Assert.That(objectiveRect.anchoredPosition.x, Is.EqualTo(26f).Within(0.1f));

            HudController hud = Object.FindObjectOfType<HudController>();
            ArenaController arena = BreachGame.Instance.Arena;
            Assert.That(hud, Is.Not.Null);
            Assert.That(arena, Is.Not.Null);
            hud.NotifyHit(true, false, 40f);
            hud.NotifyDamageFrom(arena.Player, arena.Player.transform.position + Vector3.forward * 5f);
            yield return null;

            Image hitRing = GameObject.Find("命中扩散环").GetComponent<Image>();
            Image damageArrow = GameObject.Find("受击方向").GetComponent<Image>();
            Assert.That(hitRing.color.a, Is.GreaterThan(0f));
            Assert.That(damageArrow.gameObject.activeSelf, Is.True);
            Assert.That(damageArrow.color.a, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator 受击与低血量提示不再生成全屏红色遮罩()
        {
            yield return 进入训练场(0);
            ScreenPostFx postFx = Object.FindObjectOfType<ScreenPostFx>();
            Assert.That(postFx, Is.Not.Null);
            postFx.PulseDamage(1f);
            postFx.SetLowHealth(1f);
            yield return null;
            HudController hud = Object.FindObjectOfType<HudController>();
            ArenaController arena = BreachGame.Instance.Arena;
            Assert.That(hud, Is.Not.Null);
            Assert.That(arena, Is.Not.Null);
            hud.NotifyDamageFrom(arena.Player, arena.Player.transform.position + Vector3.forward * 5f);
            yield return null;
            Assert.That(GameObject.Find("受击与低血量屏幕边缘"), Is.Null,
                "受击时不应再生成全屏红色覆盖层");
            Assert.That(GameObject.Find("边缘红晕"), Is.Null,
                "低血量时不应再生成边缘红晕图片");
            Assert.That(GameObject.Find("受击方向"), Is.Not.Null,
                "HUD 的受击方向箭头需要保留");
            postFx.ResetEffect();
        }

        [UnityTest]
        public IEnumerator 阵亡进入失败结算并冻结玩家映射()
        {
            yield return 进入训练场(0);
            ArenaController arena = BreachGame.Instance.Arena;
            DamageInfo fatal = new DamageInfo
            {
                SourceTeam = Team.EnemyTeam,
                Amount = 9999f,
                Point = arena.Player.transform.position,
                Direction = Vector3.forward,
                SourceName = "失败结算测试"
            };
            arena.Player.ReceiveDamage(in fatal);
            yield return null;
            Assert.That(arena.IsEnded, Is.True);
            Assert.That(arena.Victory, Is.False);
            Assert.That(arena.Player.IsAlive, Is.False);
            Assert.That(BreachGame.Instance.Input.GameplayEnabled, Is.False);
            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.ResultVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator 已购补给强化在下一次部署实际生效()
        {
            BreachGame game = BreachGame.Instance;
            game.Progress.ArmorLevel = 2;
            game.Progress.AmmoLevel = 2;
            game.SaveCampaignProgress();

            yield return 进入训练场(0);

            PlayerController player = game.Arena.Player;
            Assert.That(player.Health.TemporaryShield, Is.EqualTo(40f).Within(0.001f));
            Assert.That(player.Weapons.ReserveAt(0), Is.EqualTo(156));
            Assert.That(player.Weapons.ReserveAt(1), Is.EqualTo(62));
        }

        [UnityTest]
        public IEnumerator 自动完成首关领取奖励后可进入下一关并重开清零()
        {
            yield return 进入训练场(0);
            ArenaController arena = BreachGame.Instance.Arena;
            int guard = 0;
            while (!arena.IsEnded && guard < 1000)
            {
                arena.TickGame(0.2f);
                for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
                {
                    EnemyController enemy = RuntimeRegistry.Enemies[i];
                    if (!enemy || !enemy.IsAlive)
                        continue;
                    DamageInfo kill = new DamageInfo
                    {
                        SourceTeam = Team.PlayerTeam,
                        PlayerSource = arena.Player,
                        Amount = 9999f,
                        Point = enemy.AimTransform.position,
                        Direction = Vector3.forward,
                        HitZone = HitZoneType.Torso,
                        SourceName = "自动试玩终结伤害"
                    };
                    DamageSystem.Apply(enemy, in kill);
                }
                guard++;
            }

            Assert.That(guard, Is.LessThan(1000), "首关流程应在限定步数内结束");
            Assert.That(arena.IsEnded, Is.True);
            Assert.That(arena.Victory, Is.True);
            Assert.That(arena.CurrentStage, Is.Not.Null);
            Assert.That(arena.CurrentStage.Index, Is.EqualTo(1));
            Assert.That(BreachGame.Instance.Stats.Kills, Is.EqualTo(8));
            Assert.That(BreachGame.Instance.Stats.WaveReached, Is.EqualTo(2));
            Assert.That(BreachGame.Instance.Progress.StageCleared[0], Is.True);
            Assert.That(BreachGame.Instance.Progress.HighestUnlockedStage, Is.EqualTo(2));
            Assert.That(arena.LastReward.Credits, Is.EqualTo(80));
            Assert.That(Object.FindObjectOfType<HudController>().ResultVisible, Is.True);

            yield return null;
            Time.timeScale = 1f;
            arena.AdvanceToNextStage();
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (BreachGame.Instance.Arena != null && BreachGame.Instance.Arena != arena)
                    break;
            }
            ArenaController second = BreachGame.Instance.Arena;
            Assert.That(second, Is.Not.Null);
            Assert.That(second.CurrentStage.Index, Is.EqualTo(2));
            Assert.That(second.IsEnded, Is.False);
            Assert.That(BreachGame.Instance.Stats.Kills, Is.EqualTo(8), "跨关保留本局累计统计");
            Assert.That(second.Wave.CurrentWaveNumber, Is.EqualTo(1));

            BreachGame.Instance.RestartArena();
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (BreachGame.Instance.Arena != null && BreachGame.Instance.Arena != second)
                    break;
            }
            ArenaController restarted = BreachGame.Instance.Arena;
            Assert.That(restarted, Is.Not.Null);
            Assert.That(restarted, Is.Not.EqualTo(second));
            Assert.That(restarted.CurrentStage.Index, Is.EqualTo(2));
            Assert.That(restarted.IsEnded, Is.False);
            Assert.That(BreachGame.Instance.Stats.Kills, Is.Zero);
            Assert.That(BreachGame.Instance.Stats.DamageDealt, Is.Zero);
            Assert.That(restarted.Wave.CurrentWaveNumber, Is.EqualTo(1));
        }
    }
}
