using System.Collections;
using System.IO;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class MW67ArtPlayModeTests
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
                Path.Combine(Application.temporaryCachePath, "bp_mw67_art_campaign.json"), true);
        }

        [UnityTearDown]
        public IEnumerator 恢复正常时间缩放()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator 六种普通敌人运行时使用MW67材质与可见武器()
        {
            yield return EnterStage(1);
            ArenaController arena = BreachGame.Instance.Arena;
            Time.timeScale = 0f;
            (EnemyKind kind, string modelName, bool melee, string weaponName, string[] materials)[] cases =
            {
                (EnemyKind.Assault, "Blender 敌人外观", false, "MW67_Gun",
                    new[] { "MW67_Assault" }),
                (EnemyKind.Rifleman, "Blender 步枪兵原创外观", false, "MW67_Gun",
                    new[] { "MW67_Rifleman" }),
                (EnemyKind.Heavy, "Blender 重装兵原创外观", false, "MW67_Gun",
                    new[] { "MW67_HeavyBody", "MW67_HeavyArmor" }),
                (EnemyKind.FlameRaider, "Blender 近战兵原创外观", true, "MW67_Weapon",
                    new[] { "MW67_FlameRaider", "MW67_WaterInkKnife" }),
                (EnemyKind.FrostBruiser, "Blender 近战兵原创外观", true, "MW67_Weapon",
                    new[] { "MW67_FrostBruiser", "MW67_WaterInkKnife", "MW67_ShieldPlate" }),
                (EnemyKind.ShockStalker, "Blender 近战兵原创外观", true, "MW67_Weapon",
                    new[] { "MW67_ShockStalker", "MW67_WaterInkKnife" })
            };
            for (int i = 0; i < cases.Length; i++)
            {
                EnemyController enemy = arena.SpawnEnemy(cases[i].kind,
                    arena.EnemySpawnPoints[i % arena.EnemySpawnPoints.Count]);
                yield return null;
                yield return null;
                AssertMw67Runtime(enemy, cases[i].modelName, cases[i].melee, cases[i].weaponName,
                    cases[i].materials);
                Object.Destroy(enemy.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator 远程兵近远景骨架均建立左手握持IK()
        {
            yield return EnterStage(1);
            ArenaController arena = BreachGame.Instance.Arena;
            Time.timeScale = 0f;
            EnemyController enemy = arena.SpawnEnemy(EnemyKind.Assault, arena.EnemySpawnPoints[0]);
            yield return null;
            yield return null;
            Assert.That(enemy.UsesLeftHandGripIk, Is.True);
            Assert.That(enemy.LeftHandGripRigCount, Is.EqualTo(2),
                "突击兵的近景与远景骨架都应建立左手握持 IK");
            AssertLeftHandGrip(FindDeepChild(enemy.transform, "敌人模型"), "突击兵");
        }

        [UnityTest]
        public IEnumerator 五名首领运行时使用MW67材质与专属动作()
        {
            (int stage, BossPattern pattern, string modelName, string[] materials)[] cases =
            {
                (1, BossPattern.Standard, "Blender 标准首领专属外观",
                    new[] { "MW67_StandardHead", "MW67_StandardBody", "MW67_StandardUpper" }),
                (5, BossPattern.Breacher, "Blender 破城者专属外观",
                    new[] { "MW67_BreacherFace", "MW67_BreacherLower", "MW67_BreacherUpper",
                        "MW67_BreacherOvercoat" }),
                (10, BossPattern.MoltenOverlord, "Blender 熔核主宰专属外观",
                    new[] { "MW67_MoltenFace", "MW67_MoltenLower", "MW67_MoltenUpper" }),
                (15, BossPattern.StormMarshal, "Blender 天穹执政官外观",
                    new[] { "MW67_StormFace", "MW67_StormLower", "MW67_StormTV", "MW67_StormUpper" }),
                (20, BossPattern.EclipseWarden, "Blender 星蚀典狱长专属外观",
                    new[] { "MW67_EclipseBody", "MW67_EclipseCoat", "MW67_EclipseHead" })
            };
            for (int i = 0; i < cases.Length; i++)
            {
                yield return EnterStage(cases[i].stage);
                ArenaController arena = BreachGame.Instance.Arena;
                Time.timeScale = 0f;
                EnemyController boss = arena.SpawnEnemy(EnemyKind.Boss, arena.EnemySpawnPoints[3]);
                yield return null;
                yield return null;
                Assert.That(boss.Spec.BossPattern, Is.EqualTo(cases[i].pattern));
                AssertMw67Runtime(boss, cases[i].modelName, false, "MW67_Gun", cases[i].materials);
                Object.Destroy(boss.gameObject);
                yield return null;
            }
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

        private static void AssertMw67Runtime(EnemyController enemy, string modelName, bool expectsMelee,
            string weaponName, params string[] materialTokens)
        {
            Transform model = FindDeepChild(enemy.transform, modelName);
            Assert.That(model, Is.Not.Null, modelName + " 未生成");
            Assert.That(enemy.AuthoredLodLevels, Is.EqualTo(2));
            Assert.That(enemy.HasSkeletalAnimation, Is.True);
            Assert.That(enemy.HasAnimatedFarLod, Is.True);
            Assert.That(enemy.UsesSkeletonMeleeAnimation, Is.EqualTo(expectsMelee),
                modelName + " 的近战骨架动作标记不正确");
            Transform weapon = FindDeepChild(model, weaponName);
            Assert.That(weapon, Is.Not.Null, modelName + " 缺少可见武器 " + weaponName);
            Assert.That(weapon.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThan(0),
                modelName + " 的武器没有渲染器");
            if (System.Array.IndexOf(materialTokens, "MW67_ShieldPlate") >= 0)
            {
                Transform shield = FindDeepChild(model, "MW67_Shield");
                Assert.That(shield, Is.Not.Null, modelName + " 缺少 MW67 盾牌网格");
                Assert.That(shield.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThan(0));
            }
            if (!expectsMelee)
                AssertLeftHandGrip(FindDeepChild(enemy.transform, "敌人模型"), modelName);
            bool[] foundMaterials = new bool[materialTokens.Length];
            string actualMaterials = string.Empty;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material material = materials[m];
                    if (!material)
                        continue;
                    actualMaterials += material.name + "|";
                    if (material.name.IndexOf("MW67_", System.StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    Texture baseMap = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                    Texture bumpMap = material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null;
                    bool authoredMapsOptional =
                        material.name.IndexOf("ShieldPlate", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        material.name.IndexOf("LensGlass", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!authoredMapsOptional)
                    {
                        Assert.That(baseMap, Is.Not.Null, material.name + " 未加载底色贴图");
                        Assert.That(bumpMap, Is.Not.Null, material.name + " 未加载法线贴图");
                    }
                    for (int t = 0; t < materialTokens.Length; t++)
                        if (material.name.IndexOf(materialTokens[t], System.StringComparison.OrdinalIgnoreCase) >= 0)
                            foundMaterials[t] = true;
                }
            }
            for (int t = 0; t < materialTokens.Length; t++)
                Assert.That(foundMaterials[t], Is.True,
                    modelName + " 缺少 MW67 材质 " + materialTokens[t] + "，实际为 " + actualMaterials);
            Animation[] animations = model.GetComponentsInChildren<Animation>(true);
            Assert.That(animations.Length, Is.GreaterThan(0));
            string[] required = { "Idle", "Run", "Fire", "Hit" };
            for (int i = 0; i < required.Length; i++)
            {
                bool found = false;
                for (int a = 0; a < animations.Length; a++)
                    foreach (AnimationState state in animations[a])
                        if (state.name.IndexOf(required[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
                            found = true;
                Assert.That(found, Is.True, modelName + " 缺少动作 " + required[i]);
            }
            if (expectsMelee)
            {
                enemy.SetTelegraph(true);
                float expectedSpeed = 0f;
                for (int a = 0; a < animations.Length; a++)
                    foreach (AnimationState state in animations[a])
                        if (state.name.IndexOf("Fire", System.StringComparison.OrdinalIgnoreCase) >= 0)
                            expectedSpeed = state.length / Mathf.Max(0.2f, enemy.Spec.WindupDuration);
                Assert.That(expectedSpeed, Is.GreaterThan(0.5f));
                bool synchronized = false;
                for (int a = 0; a < animations.Length; a++)
                    foreach (AnimationState state in animations[a])
                        if (state.name.IndexOf("Fire", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                            Mathf.Abs(state.speed - expectedSpeed) < 0.05f)
                            synchronized = true;
                Assert.That(synchronized, Is.True, modelName + " 的近战 Fire 动作没有按蓄力时长同步");
                enemy.SetTelegraph(false);
            }
        }

        private static void AssertLeftHandGrip(Transform model, string modelName)
        {
            Animation[] animations = model.GetComponentsInChildren<Animation>(true);
            int verified = 0;
            for (int i = 0; i < animations.Length; i++)
            {
                Transform hand = FindDeepChild(animations[i].transform, "LeftHand");
                Transform grip = FindDeepChild(animations[i].transform, "Weapon_LeftHand_Grip_Joint");
                if (!hand || !grip)
                    continue;
                verified++;
                Assert.That(Vector3.Distance(hand.position, grip.position), Is.LessThan(0.04f),
                    modelName + " 的左手没有贴到逐枪握点");
            }
            Assert.That(verified, Is.GreaterThanOrEqualTo(2),
                modelName + " 的近远景骨架都应带左手握持 IK");
        }
    }
}
