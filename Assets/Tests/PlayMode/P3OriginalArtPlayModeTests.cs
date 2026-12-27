using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class P3OriginalArtPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator 返回主菜单并隔离进度文件()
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
            BreachGame.Instance.SetCampaignSavePath(
                Path.Combine(Application.temporaryCachePath, "bp_p3_original_art_campaign.json"), true);
        }

        [UnityTearDown]
        public IEnumerator 恢复正常时间缩放()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator 三种近战兵使用原创蒙皮兵器和两级模型()
        {
            yield return EnterStage(1);
            ArenaController arena = BreachGame.Instance.Arena;
            Time.timeScale = 0f;
            EnemyKind[] kinds = { EnemyKind.FlameRaider, EnemyKind.FrostBruiser, EnemyKind.ShockStalker };
            for (int i = 0; i < kinds.Length; i++)
            {
                EnemyController enemy = arena.SpawnEnemy(kinds[i], arena.EnemySpawnPoints[i]);
                yield return null;
                Assert.That(enemy.UsesAuthoredMeleeWeapons, Is.True, kinds[i] + " 仍在使用运行时武器");
                Assert.That(enemy.AuthoredLodLevels, Is.EqualTo(2), kinds[i] + " 缺少近远景两级 LOD");
                Assert.That(enemy.HasSkeletalAnimation, Is.True, kinds[i] + " 缺少近景骨骼动作");
                Assert.That(FindDeepChild(enemy.transform, "Blender 近战兵原创外观"), Is.Not.Null);
                Assert.That(FindDeepChild(enemy.transform, "敌人远景 LOD1"), Is.Not.Null);
                Assert.That(enemy.UsesAuthoredMeleeRecognitionRing, Is.True,
                    kinds[i] + " 仍在使用运行时识别环");
                Assert.That(FindDeepChild(enemy.transform, "Blender 近战兵种识别环"), Is.Not.Null);
                Assert.That(FindDeepChild(enemy.transform, "近战兵种识别环"), Is.Null);
                Assert.That(FindDeepChild(enemy.transform, "MeleeRightMount"), Is.Not.Null,
                    "保留空挂点以兼容姿态和旧模型回退");
                Assert.That(FindDeepChild(enemy.transform, "FlameBladeBody"), Is.Null);
                Assert.That(FindDeepChild(enemy.transform, "FrostHammerHead"), Is.Null);
                Assert.That(FindDeepChild(enemy.transform, "ShockBladeRight"), Is.Null);
                Assert.That(FindDeepChild(enemy.transform, "ShockCrownArc"), Is.Null);
                Object.Destroy(enemy.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator 近战元素预警使用原创低模并随前摇显隐()
        {
            yield return EnterStage(1);
            ArenaController arena = BreachGame.Instance.Arena;
            Time.timeScale = 0f;
            (EnemyKind kind, string warningName, float halfAngle)[] cases =
            {
                (EnemyKind.FlameRaider, "Blender 炽刃扇形预警", 62f),
                (EnemyKind.FrostBruiser, "Blender 霜卫扇形预警", 85f),
                (EnemyKind.ShockStalker, "Blender 雷影扇形预警", 70f)
            };
            for (int i = 0; i < cases.Length; i++)
            {
                EnemyController enemy = arena.SpawnEnemy(cases[i].kind, arena.EnemySpawnPoints[i]);
                Assert.That(enemy.Spec.MeleeHalfAngle, Is.EqualTo(cases[i].halfAngle).Within(0.001f),
                    cases[i].kind + " 实际判定半角错误");
                enemy.transform.rotation = Quaternion.Euler(0f, 123f, 0f);
                enemy.SetTelegraph(true);
                yield return null;
                Assert.That(enemy.UsesAuthoredMeleeWarning, Is.True,
                    cases[i].kind + " 仍在使用运行时扇形刻度");
                Transform warningRoot = FindDeepChild(enemy.transform, "近战元素攻击预警圈");
                Assert.That(warningRoot, Is.Not.Null);
                Assert.That(warningRoot.gameObject.activeSelf, Is.True, "前摇时地面预警应显示");
                Assert.That(FindDeepChild(warningRoot, cases[i].warningName), Is.Not.Null,
                    cases[i].kind + " 未使用专属 Blender 预警模型");
                Assert.That(FindDeepChild(warningRoot, "元素范围刻度"), Is.Null);
                Assert.That(FindDeepChild(warningRoot, "元素范围边线"), Is.Null);
                Assert.That(warningRoot.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThan(0));
                Assert.That(Quaternion.Angle(Quaternion.Euler(0f, 123f, 0f), warningRoot.rotation),
                    Is.LessThan(0.5f), "地面预警没有跟随敌人朝向");
                enemy.SetTelegraph(false);
                yield return null;
                Assert.That(warningRoot.gameObject.activeSelf, Is.False, "前摇结束后地面预警应隐藏");
                Object.Destroy(enemy.gameObject);
                yield return null;
            }
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 五名首领使用专属模型和动画LOD且星蚀环来自低模()
        {
            (int stage, BossPattern pattern, string modelName)[] cases =
            {
                (1, BossPattern.Standard, "Blender 标准首领专属外观"),
                (5, BossPattern.Breacher, "Blender 破城者专属外观"),
                (10, BossPattern.MoltenOverlord, "Blender 熔核主宰专属外观"),
                (15, BossPattern.StormMarshal, "Blender 天穹执政官外观"),
                (20, BossPattern.EclipseWarden, "Blender 星蚀典狱长专属外观")
            };
            foreach (var item in cases)
            {
                yield return EnterStage(item.stage);
                ArenaController arena = BreachGame.Instance.Arena;
                Time.timeScale = 0f;
                EnemyController boss = arena.SpawnEnemy(EnemyKind.Boss, arena.EnemySpawnPoints[3]);
                yield return null;
                Assert.That(boss.Spec.BossPattern, Is.EqualTo(item.pattern));
                Assert.That(FindDeepChild(boss.transform, item.modelName), Is.Not.Null,
                    item.pattern + " 未使用专属 Blender 模型");
                Assert.That(boss.AuthoredLodLevels, Is.EqualTo(2), item.pattern + " 缺少首领 LOD");
                Assert.That(boss.HasSkeletalAnimation, Is.True, item.pattern + " 缺少骨骼动作");
                Assert.That(boss.HasAnimatedFarLod, Is.True, item.pattern + " 的远景 LOD 未保留动作");
                Transform legacyCore = FindDeepChild(boss.transform, "首领胸部核心");
                if (item.pattern == BossPattern.Standard || item.pattern == BossPattern.Breacher ||
                    item.pattern == BossPattern.MoltenOverlord)
                {
                    Assert.That(legacyCore, Is.Not.Null);
                    Assert.That(legacyCore.GetComponent<Renderer>().enabled, Is.False,
                        "专属首领模型接入后应关闭旧的运行时首领叠件");
                }
                if (item.pattern == BossPattern.EclipseWarden)
                {
                    Assert.That(boss.UsesAuthoredEclipseHalo, Is.True, "星蚀环仍在用运行时方块拼装");
                    Assert.That(FindDeepChild(boss.transform, "Blender 星蚀外环"), Is.Not.Null);
                    Assert.That(FindDeepChild(boss.transform, "Blender 星蚀内环"), Is.Not.Null);
                    Assert.That(FindDeepChild(boss.transform, "星蚀环片0_0"), Is.Null);
                }
                Object.Destroy(boss.gameObject);
                Time.timeScale = 1f;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator 步枪兵与重装兵使用原创模型和两级动画LOD()
        {
            yield return EnterStage(1);
            ArenaController arena = BreachGame.Instance.Arena;
            Time.timeScale = 0f;
            (EnemyKind kind, string modelName)[] cases =
            {
                (EnemyKind.Rifleman, "Blender 步枪兵原创外观"),
                (EnemyKind.Heavy, "Blender 重装兵原创外观")
            };
            for (int i = 0; i < cases.Length; i++)
            {
                EnemyController enemy = arena.SpawnEnemy(cases[i].kind, arena.EnemySpawnPoints[i]);
                yield return null;
                Assert.That(FindDeepChild(enemy.transform, cases[i].modelName), Is.Not.Null,
                    cases[i].kind + " 未使用专属 Blender 模型");
                Assert.That(enemy.AuthoredLodLevels, Is.EqualTo(2), cases[i].kind + " 缺少两级模型 LOD");
                Assert.That(enemy.HasSkeletalAnimation, Is.True, cases[i].kind + " 缺少近景骨骼动作");
                Assert.That(enemy.HasAnimatedFarLod, Is.True, cases[i].kind + " 的远景 LOD 未保留动作");
                Assert.That(FindDeepChild(enemy.transform, "敌人远景 LOD1"), Is.Not.Null);
                Object.Destroy(enemy.gameObject);
                yield return null;
            }
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator 远程敌人奔跑与开火时枪身留在胸前且后坐受控()
        {
            yield return EnterStage(1);
            ArenaController arena = BreachGame.Instance.Arena;
            Time.timeScale = 0f;
            EnemyKind[] kinds =
            {
                EnemyKind.Assault,
                EnemyKind.Rifleman,
                EnemyKind.Heavy,
                EnemyKind.Boss
            };
            for (int i = 0; i < kinds.Length; i++)
            {
                EnemyController enemy = arena.SpawnEnemy(kinds[i], arena.EnemySpawnPoints[i]);
                yield return null;
                Transform weapon = FindDeepChild(enemy.transform, "Weapon");
                if (!weapon)
                    weapon = FindDeepChild(enemy.transform, "Weapon_RightHand_Joint");
                Transform head = FindDeepChild(enemy.transform, "Head");
                Animation animation = enemy.GetComponentInChildren<Animation>();
                Assert.That(weapon, Is.Not.Null, kinds[i] + " 缺少独立武器骨");
                Assert.That(head, Is.Not.Null, kinds[i] + " 缺少头骨");
                Assert.That(animation, Is.Not.Null, kinds[i] + " 缺少动作组件");
                Assert.That(FindState(animation, "Run"), Is.Not.Null, kinds[i] + " 缺少奔跑动作");
                Assert.That(FindState(animation, "Fire"), Is.Not.Null, kinds[i] + " 缺少开火动作");

                Vector3 runStart = SampleClip(animation, "Run", 0f, weapon, head);
                Quaternion runRotation = weapon.rotation;
                Vector3 runQuarter = SampleClip(animation, "Run", 0.25f, weapon, head);
                Assert.That(Vector3.Distance(runStart, runQuarter), Is.LessThan(0.18f),
                    kinds[i] + " 奔跑时武器随手臂大幅甩动");
                Assert.That(Quaternion.Angle(runRotation, weapon.rotation), Is.LessThan(18f),
                    kinds[i] + " 奔跑时武器朝向摆动过大");

                SampleClip(animation, "Fire", 0f, weapon, head);
                Quaternion fireStart = weapon.rotation;
                SampleClip(animation, "Fire", 0.08f, weapon, head);
                Assert.That(Quaternion.Angle(fireStart, weapon.rotation), Is.LessThan(15f),
                    kinds[i] + " 开火后坐把枪口甩向头部");
                Object.Destroy(enemy.gameObject);
                yield return null;
            }
            Time.timeScale = 1f;
        }

        private static Vector3 SampleClip(Animation animation, string clipName, float time,
            Transform weapon, Transform head)
        {
            animation.Stop();
            AnimationState state = FindState(animation, clipName);
            Assert.That(state, Is.Not.Null, "缺少动作：" + clipName);
            state.enabled = true;
            state.weight = 1f;
            state.time = time;
            animation.Sample();
            Assert.That(weapon.position.y, Is.LessThan(head.position.y - 0.20f),
                clipName + " 动作中枪身抬到了头部高度");
            return weapon.position;
        }

        private static AnimationState FindState(Animation animation, string requested)
        {
            foreach (AnimationState state in animation)
                if (state.name.IndexOf(requested, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return state;
            return null;
        }

        private IEnumerator EnterStage(int stageIndex)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            BreachGame game = BreachGame.Instance;
            game.Progress.HighestUnlockedStage = 20;
            Assert.That(game.StartCampaign(0, stageIndex), Is.True);
            for (int i = 0; i < 180; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null &&
                    game.Arena.Player != null && game.Arena.Wave != null)
                    break;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena"));
            Assert.That(game.Arena.CurrentStage.Index, Is.EqualTo(stageIndex));
            game.Arena.Wave.Stop();
        }

        private static Transform FindDeepChild(Transform root, string childName)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
                if (children[i].name == childName)
                    return children[i];
            return null;
        }
    }
}
