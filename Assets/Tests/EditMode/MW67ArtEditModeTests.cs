using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class MW67ArtEditModeTests
    {
        [Test]
        public void 全部敌人与首领使用MW67近远景蒙皮模型并保留四段动作()
        {
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_melee_flame.fbx", 18000, 24000,
                "MW67_FlameRaider", "MW67_WaterInkKnife");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_melee_flame_lod1.fbx", 6000, 9000,
                "MW67_FlameRaider", "MW67_WaterInkKnife");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_heavy.fbx", 19000, 33000,
                "MW67_HeavyBody", "MW67_HeavyArmor");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_heavy_lod1.fbx", 3000, 9000,
                "MW67_HeavyBody", "MW67_HeavyArmor");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_breacher.fbx", 22000, 33000,
                "MW67_BreacherFace", "MW67_BreacherLower", "MW67_BreacherUpper", "MW67_BreacherOvercoat");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_breacher_lod1.fbx", 3000, 9000,
                "MW67_BreacherFace", "MW67_BreacherLower", "MW67_BreacherUpper", "MW67_BreacherOvercoat");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_assault.fbx", 18000, 33000,
                "MW67_Assault");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_assault_lod1.fbx", 4500, 9000,
                "MW67_Assault");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_rifleman.fbx", 17000, 33000,
                "MW67_Rifleman");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_rifleman_lod1.fbx", 4000, 9000,
                "MW67_Rifleman");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_melee_frost.fbx", 20000, 33000,
                "MW67_FrostBruiser", "MW67_WaterInkKnife", "MW67_ShieldPlate");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_melee_frost_lod1.fbx", 6000, 9000,
                "MW67_FrostBruiser", "MW67_WaterInkKnife", "MW67_ShieldPlate");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_melee_shock.fbx", 21000, 33000,
                "MW67_ShockStalker", "MW67_WaterInkKnife");
            AssertAdaptedModel("Assets/Resources/Models/mw67_enemy_melee_shock_lod1.fbx", 6000, 9000,
                "MW67_ShockStalker", "MW67_WaterInkKnife");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_standard.fbx", 22000, 33000,
                "MW67_StandardHead", "MW67_StandardBody", "MW67_StandardUpper");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_standard_lod1.fbx", 3000, 9000,
                "MW67_StandardHead", "MW67_StandardBody", "MW67_StandardUpper");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_molten_overlord.fbx", 22000, 33000,
                "MW67_MoltenFace", "MW67_MoltenLower", "MW67_MoltenUpper");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_molten_overlord_lod1.fbx", 4500, 9000,
                "MW67_MoltenFace", "MW67_MoltenLower", "MW67_MoltenUpper");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_storm_marshal.fbx", 22000, 33000,
                "MW67_StormFace", "MW67_StormLower", "MW67_StormTV", "MW67_StormUpper");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_storm_marshal_lod1.fbx", 4000, 9000,
                "MW67_StormFace", "MW67_StormLower", "MW67_StormTV", "MW67_StormUpper");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_eclipse_warden.fbx", 22000, 33000,
                "MW67_EclipseBody", "MW67_EclipseCoat", "MW67_EclipseHead");
            AssertAdaptedModel("Assets/Resources/Models/mw67_boss_eclipse_warden_lod1.fbx", 3500, 9000,
                "MW67_EclipseBody", "MW67_EclipseCoat", "MW67_EclipseHead");
        }

        [Test]
        public void MW67角色与近战刀贴图按材质规格导入()
        {
            string[] prefixes =
            {
                "FlameRaider", "WaterInkKnife", "HeavyBody", "HeavyArmor",
                "BreacherFace", "BreacherLower", "BreacherUpper", "BreacherOvercoat",
                "Assault", "Rifleman", "FrostBruiser", "ShockStalker",
                "StormUpper", "StormFace", "StormTV", "StormLower",
                "MoltenUpper", "MoltenLower", "MoltenFace",
                "EclipseBody", "EclipseHead", "EclipseCoat",
                "StandardHead", "StandardBody", "StandardUpper"
            };
            for (int i = 0; i < prefixes.Length; i++)
            {
                string root = "Assets/Resources/Art/Textures/MW67/" + prefixes[i];
                AssertSurface(root + ".png", TextureImporterType.Default, true);
                AssertSurface(root + "_Mask.png", TextureImporterType.Default, true);
                AssertSurface(root + "_Normal.png", TextureImporterType.NormalMap, false);
            }
        }

        [Test]
        public void 五把第一人称武器使用MW67枪模和独立贴图()
        {
            AssertWeaponModel("Assets/Resources/Models/fp_r7.fbx", 7000, 12000, "MW67_MCX");
            AssertWeaponModel("Assets/Resources/Models/fp_p9.fbx", 2500, 5000, "MW67_Deagle");
            AssertWeaponModel("Assets/Resources/Models/fp_s12.fbx", 7000, 12000, "MW67_Benelli");
            AssertWeaponModel("Assets/Resources/Models/fp_v4.fbx", 8000, 14000, "MW67_Uzi");
            AssertWeaponModel("Assets/Resources/Models/fp_awm.fbx", 10000, 16000, "MW67_MCXRecon");

            string[] textureNames = { "MCX", "Benelli", "Deagle", "Uzi" };
            for (int i = 0; i < textureNames.Length; i++)
            {
                string root = "Assets/Resources/Art/Textures/MW67/Weapons/" + textureNames[i];
                AssertSurface(root + ".png", TextureImporterType.Default, true);
                AssertSurface(root + "_Normal.png", TextureImporterType.NormalMap, false);
            }
            AssertWeaponMra("Assets/Resources/Art/Textures/MW67/Weapons/MCX_MRA.png");
            AssertWeaponMra("Assets/Resources/Art/Textures/MW67/Weapons/Benelli_MRA.png");
        }

        [Test]
        public void 水纹战术刀作为独立近战模型导入且不带角色动画()
        {
            const string path = "Assets/Resources/Models/melee_water_ink_knife.fbx";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path + " 未导入");
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.That(importer, Is.Not.Null, path + " 缺少模型导入器");
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.None),
                path + " 是手持武器，不应按角色动画导入");
            Assert.That(prefab.GetComponentsInChildren<Animation>(true).Length, Is.Zero);
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filters.Length, Is.GreaterThanOrEqualTo(1), path + " 缺少网格");
            int triangles = 0;
            bool foundMaterial = false;
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                Assert.That(mesh, Is.Not.Null, path + " 存在空网格");
                triangles += mesh.triangles.Length / 3;
                MeshRenderer renderer = filters[i].GetComponent<MeshRenderer>();
                if (!renderer)
                    continue;
                Material[] materials = renderer.sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    Assert.That(materials[m], Is.Not.Null, path + " 存在空材质槽");
                    if (materials[m].name.IndexOf("WaterInkKnife", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        foundMaterial = true;
                }
            }
            Assert.That(triangles, Is.InRange(500, 30000), path + " 三角面数");
            Assert.That(foundMaterial, Is.True, path + " 缺少 MW67 水纹战术刀材质槽");
        }

        private static void AssertSurface(string path, TextureImporterType type, bool srgb)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path + " 未导入");
            Assert.That(importer.textureType, Is.EqualTo(type), path);
            Assert.That(importer.sRGBTexture, Is.EqualTo(srgb), path);
            Assert.That(importer.maxTextureSize, Is.EqualTo(1024), path);
        }

        private static void AssertWeaponMra(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path + " 未导入");
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Default), path);
            Assert.That(importer.sRGBTexture, Is.False, path);
            Assert.That(importer.alphaSource, Is.EqualTo(TextureImporterAlphaSource.FromInput), path);
            Assert.That(importer.maxTextureSize, Is.EqualTo(1024), path);
        }

        private static void AssertWeaponModel(string path, int minTriangles, int maxTriangles,
            string mainMaterial)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path + " 未导入");
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filters.Length, Is.EqualTo(1), path + " 应合并成一个枪械网格");
            MeshRenderer renderer = filters[0].GetComponent<MeshRenderer>();
            Assert.That(renderer, Is.Not.Null, path + " 缺少渲染器");
            int triangles = filters[0].sharedMesh.triangles.Length / 3;
            Assert.That(triangles, Is.InRange(minTriangles, maxTriangles), path + " 三角面数");
            Material[] materials = renderer.sharedMaterials;
            Assert.That(materials.Length, Is.GreaterThanOrEqualTo(3), path + " 应有主枪体与功能分件材质");
            bool foundMain = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Assert.That(materials[i], Is.Not.Null, path + " 存在空材质槽");
                if (materials[i].name.StartsWith(mainMaterial, System.StringComparison.OrdinalIgnoreCase))
                    foundMain = true;
            }
            Assert.That(foundMain, Is.True, path + " 缺少主材质 " + mainMaterial);
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.That(importer, Is.Not.Null, path + " 缺少模型导入器");
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.None), path);
        }

        private static void AssertAdaptedModel(string path, int minTriangles, int maxTriangles,
            params string[] expectedMaterials)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path + " 未导入");
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.That(importer, Is.Not.Null, path + " 缺少模型导入器");
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Legacy));
            SkinnedMeshRenderer[] skinned = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.That(skinned.Length, Is.GreaterThanOrEqualTo(1), path + " 缺少蒙皮网格");
            int triangles = 0;
            bool hasWeapon = false;
            bool hasShield = false;
            bool hasLeftGripBone = false;
            string weaponMeshName = path.Contains("melee") ? "MW67_Weapon" : "MW67_Gun";
            bool[] foundMaterials = new bool[expectedMaterials.Length];
            for (int i = 0; i < skinned.Length; i++)
            {
                Mesh mesh = skinned[i].sharedMesh;
                Assert.That(mesh, Is.Not.Null, path + " 存在空网格");
                if (skinned[i].name.StartsWith(weaponMeshName, System.StringComparison.OrdinalIgnoreCase))
                    hasWeapon = true;
                if (skinned[i].name.StartsWith("MW67_Shield", System.StringComparison.OrdinalIgnoreCase))
                    hasShield = true;
                triangles += mesh.triangles.Length / 3;
                Material[] materials = skinned[i].sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    Assert.That(materials[m], Is.Not.Null, path + " 存在空材质槽");
                    string name = materials[m].name;
                    for (int e = 0; e < expectedMaterials.Length; e++)
                        if (name.StartsWith(expectedMaterials[e]))
                            foundMaterials[e] = true;
                }
            }
            Assert.That(triangles, Is.InRange(minTriangles, maxTriangles), path + " 面数超出预算");
            Assert.That(hasWeapon, Is.True, path + " 缺少可见手持武器 " + weaponMeshName);
            if (path.Contains("melee_frost"))
                Assert.That(hasShield, Is.True, path + " 缺少霜甲重卫盾牌 MW67_Shield");
            Transform[] transforms = prefab.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
                if (transforms[i].name == "Weapon_LeftHand_Grip_Joint")
                    hasLeftGripBone = true;
            if (!path.Contains("melee"))
                Assert.That(hasLeftGripBone, Is.True, path + " 缺少逐枪左手握点骨骼");
            for (int e = 0; e < expectedMaterials.Length; e++)
                Assert.That(foundMaterials[e], Is.True, path + " 缺少材质槽 " + expectedMaterials[e]);
            AnimationClip[] clips = prefab.GetComponentsInChildren<Animation>(true).Length > 0
                ? AnimationUtility.GetAnimationClips(prefab)
                : new AnimationClip[0];
            string[] required = { "Idle", "Run", "Fire", "Hit" };
            for (int i = 0; i < required.Length; i++)
            {
                bool found = false;
                for (int c = 0; c < clips.Length; c++)
                {
                    if (clips[c] && clips[c].name.IndexOf(required[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
                        found = true;
                    if (required[i] == "Run" && clips[c] &&
                        clips[c].name.IndexOf("Run", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        Assert.That(clips[c].length, Is.GreaterThanOrEqualTo(0.90f),
                            path + " 的 Run 动作周期过短，步态会显得机械");
                }
                Assert.That(found, Is.True, path + " 缺少动作 " + required[i]);
            }
        }
    }
}
