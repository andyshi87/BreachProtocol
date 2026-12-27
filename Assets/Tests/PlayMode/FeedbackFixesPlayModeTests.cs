using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class FeedbackFixesPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator 进入干净主菜单并恢复标准设置()
        {
            Time.timeScale = 1f;
            if (BreachGame.Instance)
            {
                BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
                BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            }
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            Assert.That(BreachGame.Instance, Is.Not.Null);
            BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
            BreachGame.Instance.SetDifficulty(DifficultyMode.Standard);
            BreachGame.Instance.SetCampaignSavePath(
                Path.Combine(Application.temporaryCachePath, "bp_feedback_fixes_campaign.json"), true);
            BreachGame.Instance.Progress.HighestUnlockedStage = 20;
        }

        [UnityTearDown]
        public IEnumerator 清理时间缩放与弹药模式()
        {
            Time.timeScale = 1f;
            if (BreachGame.Instance)
                BreachGame.Instance.SetAmmoMode(AmmoMode.Standard);
            yield return null;
        }

        private IEnumerator 进入竞技场并清场(int stageIndex = 1)
        {
            BreachGame game = BreachGame.Instance;
            Assert.That(game.StartCampaign(0, stageIndex), Is.True);
            for (int i = 0; i < 240; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null &&
                    game.Arena.Player != null && game.Arena.Wave != null)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena, Is.Not.Null);
            game.Arena.Wave.Stop();
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (enemy)
                    Object.Destroy(enemy.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator 平底锅可近战命中且墙体能挡住锅沿()
        {
            yield return 进入竞技场并清场();
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            Assert.That(FindOpenLine(player.transform.position, 8f, out Vector3 start, out Vector3 end), Is.True,
                "场地内应找到可布置近战测试的无遮挡通道");
            Vector3 direction = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
            PlacePlayer(player, start, direction);

            Transform pan = FindDeepChild(player.PlayerCamera.transform, "平底锅 MW67 近战武器");
            Assert.That(pan, Is.Not.Null, "第一人称相机下应挂载平底锅近战模型");
            Assert.That(FindDeepChild(player.PlayerCamera.transform, "水纹战术刀 MW67 真模"), Is.Null,
                "玩家第一人称近战不应再显示旧战术刀");
            Assert.That(FindDeepChild(pan, "平底锅锅沿"), Is.Not.Null, "平底锅应有可辨认的圆形锅沿");
            Assert.That(FindDeepChild(pan, "平底锅锅体"), Is.Not.Null, "平底锅应有独立锅体");
            Assert.That(FindDeepChild(pan, "平底锅长柄"), Is.Not.Null, "平底锅应有长柄");
            Assert.That(FindDeepChild(pan, "平底锅握把"), Is.Not.Null, "平底锅应有握把");
            Assert.That(pan.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(7),
                "平底锅应由锅体、锅沿、长柄、握把和五金件组成");
            GameObject meleeBadge = GameObject.Find("近战状态");
            Assert.That(meleeBadge, Is.Not.Null, "HUD 应显示近战状态");
            Assert.That(meleeBadge.activeSelf, Is.True);

            Vector3 enemyPosition = start + direction * 1.75f;
            enemyPosition.y = start.y;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, enemyPosition);
            Assert.That(enemy, Is.Not.Null);
            player.SetDiagnosticAimPoint(enemy.TargetPoint);
            Physics.SyncTransforms();
            float healthBefore = enemy.Health.Health;
            Assert.That(player.Melee.TryAttack(), Is.True, "近战应进入攻击结算");
            Assert.That(player.Melee.LastHitCount, Is.EqualTo(1), "正前方近距离敌人应被平底锅命中");
            float expectedDamage = MeleeController.Damage * player.DamageDealtMultiplier;
            Assert.That(player.Melee.LastDamage, Is.GreaterThanOrEqualTo(Mathf.Min(healthBefore, expectedDamage) - 1f),
                "近战命中应至少造成受当前难度倍率修正后的基础伤害");
            Assert.That(!enemy || enemy.Health.Health < healthBefore - 0.1f, "敌人生命应实际下降");
            Assert.That(player.Melee.TryAttack(), Is.False, "冷却期间不能连续挥动平底锅");

            player.Melee.Tick(MeleeController.CooldownDuration + 0.05f, null);
            if (enemy)
                Object.Destroy(enemy.gameObject);
            EnemyController blocked = arena.SpawnEnemy(EnemyKind.Assault, enemyPosition);
            Assert.That(blocked, Is.Not.Null);
            GameObject wall = CreateWall(start + direction * 0.9f, Quaternion.LookRotation(direction, Vector3.up),
                new Vector3(3f, 3f, 0.28f));
            Physics.SyncTransforms();
            player.SetDiagnosticAimPoint(blocked.TargetPoint);
            float blockedBefore = blocked.Health.Health;
            Assert.That(player.Melee.TryAttack(), Is.True, "挥动平底锅的动作仍可执行");
            Assert.That(player.Melee.LastHitCount, Is.Zero, "隔墙挥动平底锅不应命中敌人");
            Assert.That(blocked.Health.Health, Is.EqualTo(blockedBefore).Within(0.01f));
            Object.Destroy(wall);
        }

        [UnityTest]
        public IEnumerator 敌人的普通位移与近战突进都不会越过运行时墙体()
        {
            yield return 进入竞技场并清场();
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            Assert.That(FindOpenLine(player.transform.position, 10f, out Vector3 start, out Vector3 end), Is.True,
                "场地内应找到可布置穿墙测试的无遮挡通道");
            Vector3 direction = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
            Vector3 wallCenter = start + direction * 2.2f;
            wallCenter.y = start.y;
            GameObject wall = CreateWall(wallCenter, Quaternion.LookRotation(direction, Vector3.up),
                new Vector3(6f, 3f, 0.45f));
            Physics.SyncTransforms();

            EnemyController lunger = arena.SpawnEnemy(EnemyKind.FlameRaider, start);
            Assert.That(lunger, Is.Not.Null);
            bool lunged = lunger.Locomotion.TryLunge(direction, 4.6f, out Vector3 lungePosition);
            float lungeSide = Vector3.Dot(lungePosition - wallCenter, direction);
            Assert.That(lunged, Is.True, "墙前仍有可突进距离时应完成安全突进");
            Assert.That(lungeSide, Is.LessThan(-0.32f),
                "近战突进落点应在墙的近侧，不能落到墙背面");
            Assert.That(Vector3.Dot(lungePosition - start, direction), Is.GreaterThan(0.4f));
            Assert.That(Vector3.Dot(lungePosition - start, direction), Is.LessThan(1.75f));
            Object.Destroy(lunger.gameObject);
            yield return null;

            EnemyController runner = arena.SpawnEnemy(EnemyKind.Assault, start);
            Assert.That(runner, Is.Not.Null);
            arena.enabled = false;
            runner.Locomotion.Tick(0.05f, end, true, 1f);
            Assert.That(runner.Locomotion.LastPathComplete, Is.True,
                "运行时墙体未进入导航网格时，原导航路径应仍可计算");
            float elapsed = 0f;
            int guard = 0;
            while (elapsed < 1.5f && guard++ < 1200)
            {
                runner.Locomotion.Tick(0.05f, end, true, 1f);
                yield return null;
                elapsed += Time.deltaTime;
            }
            float runnerSide = Vector3.Dot(runner.transform.position - wallCenter, direction);
            float runnerProgress = Vector3.Dot(runner.transform.position - start, direction);
            arena.enabled = true;
            Assert.That(runnerProgress, Is.GreaterThan(0.15f), "敌人应先沿导航路径向墙前移动");
            Assert.That(runnerSide, Is.LessThan(-0.32f),
                "NavMeshAgent 位移应被身体胶囊扫掠拦在墙的近侧，当前墙面偏移 " + runnerSide.ToString("F2"));
            Object.Destroy(runner.gameObject);
            Object.Destroy(wall);
            yield return null;
        }

        [UnityTest]
        public IEnumerator R7开镜镜片为低不透明度透明材质且保留准星()
        {
            yield return 进入竞技场并清场();
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.Weapons.UnlockAllWeapons();
            Assert.That(player.Weapons.TrySelectWeapon(0), Is.True);
            yield return null;

            Transform r7 = FindDeepChild(player.PlayerCamera.transform, "R-7 视图模型");
            Assert.That(r7, Is.Not.Null, "相机下应存在 R-7 视图模型");
            bool foundClearLens = false;
            bool foundOpaqueLens = false;
            foreach (Renderer renderer in r7.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (!material)
                        continue;
                    if (material.name.StartsWith("MW67_LensGlass",
                            System.StringComparison.OrdinalIgnoreCase))
                        foundOpaqueLens = true;
                    if (!material.name.StartsWith("MW67_R7ClearScopeGlass",
                            System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    foundClearLens = true;
                    Color baseColor = material.HasProperty("_BaseColor")
                        ? material.GetColor("_BaseColor")
                        : material.color;
                    Assert.That(baseColor.a, Is.InRange(0.02f, 0.10f),
                        "R-7 镜片应保留很淡的镀膜，但不能遮住准星前方目标");
                    Assert.That(material.GetFloat("_Surface"), Is.EqualTo(1f), "R-7 镜片必须走透明表面");
                    Assert.That(material.GetFloat("_SrcBlend"), Is.EqualTo((float)BlendMode.SrcAlpha));
                    Assert.That(material.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.OneMinusSrcAlpha));
                    Assert.That(material.GetFloat("_ZWrite"), Is.EqualTo(0f), "透明镜片不能写入深度并挡住后方敌人");
                    Assert.That(material.renderQueue, Is.GreaterThanOrEqualTo((int)RenderQueue.Transparent),
                        "R-7 透明镜片应排在透明队列");
                    Assert.That(material.GetFloat("_SpecularHighlights"), Is.EqualTo(0f),
                        "关闭镜片高光，避免开镜时出现白色亮盘");
                    Assert.That(material.GetFloat("_EnvironmentReflections"), Is.EqualTo(0f),
                        "关闭环境反射，避免镜片被补光冲白");
                    Color emission = material.HasProperty("_EmissionColor")
                        ? material.GetColor("_EmissionColor")
                        : Color.black;
                    Assert.That(Mathf.Max(emission.r, Mathf.Max(emission.g, emission.b)), Is.LessThan(0.001f),
                        "透明镜片不应带自发光");
                }
            }
            Assert.That(foundClearLens, Is.True, "R-7 应使用 MW67_R7ClearScopeGlass 透明镜片");
            Assert.That(foundOpaqueLens, Is.False, "R-7 不应继续使用不透光的 MW67_LensGlass");
        }

        [UnityTest]
        public IEnumerator V4瞄准镜不再覆盖黑色遮光片且镜片材质可读()
        {
            yield return 进入竞技场并清场();
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.Weapons.UnlockAllWeapons();
            Assert.That(player.Weapons.TrySelectWeapon(3), Is.True);
            yield return null;

            Transform v4 = FindDeepChild(player.PlayerCamera.transform, "V-4 视图模型");
            Assert.That(v4, Is.Not.Null, "相机下应存在 V-4 视图模型");
            Assert.That(FindDeepChild(v4, "V-4 后镜片遮光盖"), Is.Null,
                "V-4 新枪模不应再被旧的黑色后镜片遮光盖挡住");
            bool foundLens = false;
            foreach (Renderer renderer in v4.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (!material || !material.name.StartsWith("MW67_LensGlass",
                            System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    foundLens = true;
                    Color baseColor = material.HasProperty("_BaseColor")
                        ? material.GetColor("_BaseColor")
                        : material.color;
                    Assert.That(Mathf.Max(baseColor.r, Mathf.Max(baseColor.g, baseColor.b)), Is.GreaterThan(0.08f),
                        "镜片不能是接近纯黑的颜色");
                    Assert.That(material.GetFloat("_Smoothness"), Is.GreaterThan(0.7f), "镜片应保留高光");
                    Color emission = material.GetColor("_EmissionColor");
                    Assert.That(Mathf.Max(emission.r, Mathf.Max(emission.g, emission.b)), Is.GreaterThan(0.02f),
                        "镜片应带轻微蓝色自发光");
                }
            }
            Assert.That(foundLens, Is.True, "V-4 应使用 MW67_LensGlass 可读镜片材质");
        }

        [UnityTest]
        public IEnumerator 第三关开场会显示先清侧翼和躲避扇形的战术提示()
        {
            yield return 进入竞技场并清场(3);
            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.BriefingVisible, Is.True, "第 3 关开场应显示战术提示卡");
            Assert.That(hud.BriefingBody, Does.Contain("侧翼"));
            Assert.That(hud.BriefingBody, Does.Contain("扇形预警"));
            Assert.That(hud.BriefingBody, Does.Contain("重装"));
        }

        [UnityTest]
        public IEnumerator 战斗预警与命中反馈同时提供文字和不同图标()
        {
            yield return 进入竞技场并清场();
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(FindOpenLine(player.transform.position, 8f, out Vector3 start, out _), Is.True);
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.FlameRaider, start + Vector3.forward * 4f);
            Assert.That(enemy, Is.Not.Null);
            enemy.SetTelegraph(true);
            yield return null;
            yield return null;
            Assert.That(FindActiveTextContaining("危险 · 火焰扇形"), Is.True,
                "近战蓄力应显示不依赖颜色的危险文字和扇形说明");
            enemy.SetTelegraph(false);
            enemy.NotifyAttackReveal(1f);
            yield return null;
            yield return null;
            Assert.That(FindActiveTextContaining("开火来源"), Is.True,
                "敌人开火后应短暂显示射击来源标记");

            hud.NotifyHit(true, false, 42f, true, enemy.TargetPoint);
            Assert.That(hud.LastHitText, Does.Contain("技能命中"));
            Assert.That(hud.HitMarkerSpriteName, Is.EqualTo("ring_ticks"),
                "技能命中应使用与普通命中不同的图形标记");
            Assert.That(hud.ActiveDamageNumberCount, Is.GreaterThan(0),
                "命中后应生成浮动伤害数字");
        }

        [UnityTest]
        public IEnumerator 失败结算可调整配置并保留当前关卡进入终端()
        {
            yield return 进入竞技场并清场(3);
            HudController hud = Object.FindObjectOfType<HudController>();
            Assert.That(hud, Is.Not.Null);
            hud.ShowResult(false, true, 0, false);
            Assert.That(hud.ResultSecondaryLabel, Is.EqualTo("调整配置并重试"));
            Assert.That(hud.ResultSecondaryButton, Is.Not.Null);
            hud.ResultSecondaryButton.onClick.Invoke();
            for (int i = 0; i < 240; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "MainMenu" &&
                    Object.FindObjectOfType<CampaignTerminalPanel>() != null)
                    break;
            }
            CampaignTerminalPanel terminal = Object.FindObjectOfType<CampaignTerminalPanel>();
            Assert.That(terminal, Is.Not.Null);
            Assert.That(terminal.IsOpen, Is.True, "失败后点击调整配置应直接打开作战终端");
            Assert.That(BreachGame.Instance.SelectedStageIndex, Is.EqualTo(3), "返回终端后应保留失败关卡");
        }

        [UnityTest]
        public IEnumerator 呼叫救援会生成助阵队友并自动攻击附近敌人()
        {
            yield return 进入竞技场并清场();
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            Assert.That(FindOpenLine(player.transform.position, 10f, out Vector3 start, out Vector3 end), Is.True,
                "场地内应找到可布置救援测试的无遮挡通道");
            Vector3 direction = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
            PlacePlayer(player, start, direction);
            Vector3 enemyPosition = start + direction * 8f;
            enemyPosition.y = start.y;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, enemyPosition);
            Assert.That(enemy, Is.Not.Null);
            player.SetDiagnosticAimPoint(enemy.TargetPoint);
            Physics.SyncTransforms();
            yield return null;

            RescueController rescue = player.Rescue;
            Assert.That(rescue, Is.Not.Null);
            Assert.That(rescue.IsAvailable, Is.True, "单人模式应允许呼叫救援");
            Assert.That(rescue.IsReady, Is.True);
            Assert.That(rescue.TryCall(), Is.True, "有存活敌人且空间足够时应成功呼叫");
            Assert.That(rescue.CallCount, Is.EqualTo(1));
            RescueAllyController ally = rescue.ActiveAlly;
            Assert.That(ally, Is.Not.Null, "呼叫后应生成临时支援干员");
            Assert.That(Vector3.Distance(ally.transform.position, player.transform.position), Is.LessThan(6f));
            Transform allyVisual = FindDeepChild(ally.transform, "救援队友 MW67 干员");
            if (!allyVisual)
                allyVisual = FindDeepChild(ally.transform, "远端角色外观");
            Assert.That(allyVisual, Is.Not.Null, "救援队友应有可见角色模型");
            GameObject rescueBadge = GameObject.Find("救援状态");
            Assert.That(rescueBadge, Is.Not.Null, "HUD 应显示救援状态");
            Assert.That(rescueBadge.activeSelf, Is.True);
            Assert.That(rescue.TryCall(), Is.False, "已有队友或冷却期间不能重复呼叫");
            Assert.That(rescue.CooldownRemaining, Is.GreaterThan(RescueController.CooldownDuration - 1f));

            float healthBefore = enemy.Health.Health;
            for (int i = 0; i < 70 && ally && ally.DamageDealt <= 0f; i++)
            {
                if (ally)
                    ally.Tick(0.1f);
                yield return null;
            }
            Assert.That(ally, Is.Not.Null);
            Assert.That(ally.ShotsFired, Is.GreaterThan(0), "救援队友应自动开火");
            Assert.That(ally.DamageDealt, Is.GreaterThan(0f), "救援队友射击应造成实际伤害");
            Assert.That(!enemy || enemy.Health.Health < healthBefore - 0.1f, "附近敌人生命应被队友削减");
            ally.SetCommand(RescueAllyCommand.Hold);
            Assert.That(ally.Command, Is.EqualTo(RescueAllyCommand.Hold));
            Vector3 holdPosition = ally.HoldPosition;
            ally.Tick(0.1f);
            Assert.That(ally.Command, Is.EqualTo(RescueAllyCommand.Hold), "驻守指令不应被自动追击覆盖");
            Assert.That(Vector3.Distance(ally.HoldPosition, holdPosition), Is.LessThan(0.05f));
            HudController hud = Object.FindObjectOfType<HudController>();
            if (hud)
            {
                hud.Refresh(0.1f, false);
                Assert.That(FindActiveTextContaining("驻守"), Is.True, "HUD 应显示队友当前指令");
            }
            ally.SetCommand(RescueAllyCommand.Return);
            ally.Tick(0.1f);
            Assert.That(ally.Command, Is.Not.EqualTo(RescueAllyCommand.Hold),
                "撤回指令应结束驻守并返回玩家");
            ally.SetCommand(RescueAllyCommand.Follow);
            Assert.That(ally.Command, Is.EqualTo(RescueAllyCommand.Follow));
            Animation[] allyAnimations = allyVisual.GetComponentsInChildren<Animation>(true);
            Assert.That(allyAnimations.Length, Is.GreaterThan(0), "救援队友应带可播放的动作骨架");
            for (int i = 0; i < allyAnimations.Length; i++)
            {
                Transform hand = FindDeepChild(allyAnimations[i].transform, "LeftHand");
                Transform grip = FindDeepChild(allyAnimations[i].transform, "Weapon_LeftHand_Grip_Joint");
                Assert.That(hand, Is.Not.Null, "救援队友骨架缺少左手骨");
                Assert.That(grip, Is.Not.Null, "救援队友骨架缺少左手握点");
                Assert.That(Vector3.Distance(hand.position, grip.position), Is.LessThan(0.04f),
                    "救援队友的左手应贴到逐枪握点");
            }

            ally.Tick(RescueController.AllyDuration + 0.5f);
            yield return null;
            Assert.That(rescue.AllyActive, Is.False, "助阵时长结束后队友应撤离");
            Assert.That(rescue.ActiveAlly, Is.Null);
        }

        [UnityTest]
        public IEnumerator 救援队友被导航围栏困住后会自动重寻路并回到玩家附近()
        {
            yield return 进入竞技场并清场();
            ArenaController arena = BreachGame.Instance.Arena;
            PlayerController player = arena.Player;
            player.SetDiagnosticInvulnerable(true);
            Assert.That(FindOpenLine(player.transform.position, 10f, out Vector3 start, out Vector3 end), Is.True,
                "场地内应找到可布置救援脱困测试的无遮挡通道");
            Vector3 direction = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
            PlacePlayer(player, start + direction * 4f, direction);
            GameObject[] cage = CreateNavigationCage(start);
            Time.captureDeltaTime = 0.05f;
            RescueAllyController ally = null;
            try
            {
                for (int i = 0; i < 12; i++)
                    yield return null;
                ally = RescueAllyController.Spawn(arena, player, start, RescueController.AllyDuration);
                Assert.That(ally, Is.Not.Null, "导航围栏内应能生成救援队友");
                for (int i = 0; i < 160 && ally && ally.EmergencyRelocations <= 0; i++)
                    yield return null;
                Assert.That(ally, Is.Not.Null);
                Assert.That(ally.EmergencyRelocations, Is.GreaterThan(0),
                    $"队友被动态导航障碍围住后应触发紧急重定位，不能一直停在原地；" +
                    $"位置 {ally.transform.position:F2}，生成点 {start:F2}，" +
                    $"重寻路 {ally.NavigationRecoveries}，可导航 {ally.HasReachableDestination}");
                Assert.That(Vector3.Distance(ally.transform.position, player.transform.position), Is.LessThan(5f),
                    "脱困后队友应回到玩家附近继续助阵");
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                for (int i = 0; i < cage.Length; i++)
                    if (cage[i])
                        Object.Destroy(cage[i]);
                player.SetDiagnosticInvulnerable(false);
            }
            yield return null;
        }

        private static void PlacePlayer(PlayerController player, Vector3 position, Vector3 forward)
        {
            player.Controller.enabled = false;
            player.transform.position = position;
            player.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            player.Controller.enabled = true;
            Physics.SyncTransforms();
        }

        private static GameObject CreateWall(Vector3 position, Quaternion rotation, Vector3 size)
        {
            GameObject wall = new GameObject("测试实体墙");
            wall.layer = Layers.World;
            wall.transform.SetParent(BreachGame.Instance.Arena.DynamicRoot, false);
            wall.transform.position = position + Vector3.up * (size.y * 0.5f);
            wall.transform.rotation = rotation;
            BoxCollider collider = wall.AddComponent<BoxCollider>();
            collider.size = size;
            return wall;
        }

        private static GameObject[] CreateNavigationCage(Vector3 center)
        {
            Vector3[] offsets =
            {
                new Vector3(1.15f, 1f, 0f), new Vector3(-1.15f, 1f, 0f),
                new Vector3(0f, 1f, 1.15f), new Vector3(0f, 1f, -1.15f)
            };
            Vector3[] sizes =
            {
                new Vector3(0.35f, 2f, 2.65f), new Vector3(0.35f, 2f, 2.65f),
                new Vector3(2.65f, 2f, 0.35f), new Vector3(2.65f, 2f, 0.35f)
            };
            GameObject[] cage = new GameObject[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject blocker = new GameObject("救援脱困测试导航围栏" + i);
                blocker.transform.SetParent(BreachGame.Instance.Arena.DynamicRoot, false);
                blocker.transform.position = center + offsets[i];
                NavMeshObstacle obstacle = blocker.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = sizes[i];
                obstacle.carving = true;
                obstacle.carveOnlyStationary = false;
                cage[i] = blocker;
            }
            return cage;
        }

        private static bool FindOpenLine(Vector3 center, float length, out Vector3 start, out Vector3 end)
        {
            start = Vector3.zero;
            end = Vector3.zero;
            Vector3[] directions = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            for (int x = -6; x <= 6; x++)
            {
                for (int z = -6; z <= 6; z++)
                {
                    Vector3 probe = center + new Vector3(x * 3f, 0f, z * 3f);
                    if (!TryGroundAt(probe, out Vector3 groundStart))
                        continue;
                    for (int d = 0; d < directions.Length; d++)
                    {
                        Vector3 direction = directions[d];
                        if (!TryGroundAt(groundStart + direction * length, out Vector3 groundEnd))
                            continue;
                        if (Mathf.Abs(groundEnd.y - groundStart.y) > 0.2f)
                            continue;
                        Vector3 midpoint = (groundStart + groundEnd) * 0.5f + Vector3.up * 1.08f;
                        Vector3 halfExtents = Mathf.Abs(direction.x) > 0.5f
                            ? new Vector3(length * 0.5f - 0.15f, 0.85f, 0.85f)
                            : new Vector3(0.85f, 0.85f, length * 0.5f - 0.15f);
                        if (Physics.CheckBox(midpoint, halfExtents, Quaternion.identity, Layers.GroundMask,
                                QueryTriggerInteraction.Ignore))
                            continue;
                        if (!NavMesh.SamplePosition(groundStart, out NavMeshHit navStart, 0.8f, NavMesh.AllAreas) ||
                            !NavMesh.SamplePosition(groundEnd, out NavMeshHit navEnd, 0.8f, NavMesh.AllAreas))
                            continue;
                        if (Mathf.Abs(navStart.position.y - groundStart.y) > 0.4f ||
                            Mathf.Abs(navEnd.position.y - groundEnd.y) > 0.4f)
                            continue;
                        NavMeshPath path = new NavMeshPath();
                        if (!NavMesh.CalculatePath(navStart.position, navEnd.position, NavMesh.AllAreas, path) ||
                            path.status != NavMeshPathStatus.PathComplete)
                            continue;
                        float pathLength = 0f;
                        for (int c = 1; c < path.corners.Length; c++)
                            pathLength += Vector3.Distance(path.corners[c - 1], path.corners[c]);
                        if (pathLength < length * 0.85f || pathLength > length * 1.35f)
                            continue;
                        start = navStart.position + Vector3.up * 0.06f;
                        end = navEnd.position + Vector3.up * 0.06f;
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool TryGroundAt(Vector3 xz, out Vector3 ground)
        {
            if (Physics.Raycast(new Vector3(xz.x, 30f, xz.z), Vector3.down, out RaycastHit hit, 60f,
                    Layers.GroundMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.92f &&
                hit.point.y < 0.55f)
            {
                ground = hit.point;
                return true;
            }
            ground = Vector3.zero;
            return false;
        }

        private static Transform FindDeepChild(Transform root, string childName)
        {
            if (!root)
                return null;
            if (root.name == childName)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeepChild(root.GetChild(i), childName);
                if (found)
                    return found;
            }
            return null;
        }

        private static bool FindActiveTextContaining(string fragment)
        {
            Text[] texts = Object.FindObjectsOfType<Text>();
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] && texts[i].gameObject.activeInHierarchy &&
                    !string.IsNullOrEmpty(texts[i].text) && texts[i].text.Contains(fragment))
                    return true;
            }
            return false;
        }
    }
}
