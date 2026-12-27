using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BreachProtocol;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class ProjectAssetsEditModeTests
    {
        [Test]
        public void 正式发行元数据使用统一版本号()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("破阵协议"));
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo("4.0.1"));
            Assert.That(Application.version, Is.EqualTo("4.0.1"));
        }

        private static readonly string[] RequiredPlayerActions =
        {
            "Move", "Look", "Fire", "Aim", "Reload", "Sprint", "Jump", "Crouch", "Weapon1", "Weapon2", "Weapon3",
            "Weapon4",
            "AbilityQ", "AbilityE", "Ultimate", "Scoreboard", "Pause"
        };

        [Test]
        public void 项目级输入动作包含全部动作和固定键位()
        {
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            Assert.That(asset, Is.Not.Null);
            foreach (string actionName in RequiredPlayerActions)
                Assert.That(asset.FindAction("Player/" + actionName), Is.Not.Null, actionName);
            Assert.That(asset.FindActionMap("UI"), Is.Not.Null);

            AssertBinding(asset, "Player/Move", "<Keyboard>/w");
            AssertBinding(asset, "Player/Move", "<Keyboard>/a");
            AssertBinding(asset, "Player/Move", "<Keyboard>/s");
            AssertBinding(asset, "Player/Move", "<Keyboard>/d");
            AssertBinding(asset, "Player/Look", "<Mouse>/delta");
            AssertBinding(asset, "Player/Fire", "<Mouse>/leftButton");
            AssertBinding(asset, "Player/Aim", "<Mouse>/rightButton");
            AssertBinding(asset, "Player/Reload", "<Keyboard>/r");
            AssertBinding(asset, "Player/Sprint", "<Keyboard>/leftCtrl");
            AssertBinding(asset, "Player/Jump", "<Keyboard>/space");
            AssertBinding(asset, "Player/Crouch", "<Keyboard>/leftShift");
            AssertBinding(asset, "Player/Weapon1", "<Keyboard>/1");
            AssertBinding(asset, "Player/Weapon2", "<Keyboard>/2");
            AssertBinding(asset, "Player/Weapon3", "<Keyboard>/3");
            AssertBinding(asset, "Player/Weapon4", "<Keyboard>/4");
            AssertBinding(asset, "Player/AbilityQ", "<Keyboard>/q");
            AssertBinding(asset, "Player/AbilityE", "<Keyboard>/e");
            AssertBinding(asset, "Player/Ultimate", "<Keyboard>/x");
            AssertBinding(asset, "Player/Scoreboard", "<Keyboard>/tab");
            AssertBinding(asset, "Player/Pause", "<Keyboard>/escape");

            Assert.That(File.ReadAllText("Assets/InputSystem_Actions.inputactions"), Does.Contain("\"name\": \"UI\""));
        }

        private static void AssertBinding(InputActionAsset asset, string actionPath, string expectedPath)
        {
            InputAction action = asset.FindAction(actionPath, true);
            bool found = false;
            foreach (InputBinding binding in action.bindings)
                if (binding.path == expectedPath)
                    found = true;
            Assert.That(found, Is.True, actionPath + " 缺少 " + expectedPath);
        }

        [Test]
        public void 默认配置资产完整且数值与代码目录一致()
        {
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Resources/GameConfig.asset");
            Assert.That(config, Is.Not.Null);
            Assert.That(config.InputActions, Is.Not.Null);
            Assert.That(config.Weapons, Has.Length.EqualTo(5));
            Assert.That(config.Heroes, Has.Length.EqualTo(4));
            Assert.That(config.Enemies, Has.Length.EqualTo(7));
            Assert.That(config.Waves, Has.Length.EqualTo(5));

            WeaponSpec[] expectedWeapons = DefaultCatalog.Weapons();
            WeaponSpec[] actualWeapons = config.GetWeaponSpecs();
            for (int i = 0; i < expectedWeapons.Length; i++)
            {
                Assert.That(actualWeapons[i].BaseDamage, Is.EqualTo(expectedWeapons[i].BaseDamage));
                Assert.That(actualWeapons[i].PelletCount, Is.EqualTo(expectedWeapons[i].PelletCount));
                Assert.That(actualWeapons[i].FireRate, Is.EqualTo(expectedWeapons[i].FireRate));
                Assert.That(actualWeapons[i].MagazineSize, Is.EqualTo(expectedWeapons[i].MagazineSize));
                Assert.That(actualWeapons[i].FalloffMinimum, Is.EqualTo(expectedWeapons[i].FalloffMinimum));
                Assert.That(actualWeapons[i].AdsFovScale, Is.EqualTo(expectedWeapons[i].AdsFovScale));
            }

            HeroSpec[] actualHeroes = config.GetHeroSpecs();
            HeroSpec[] expectedHeroes = DefaultCatalog.Heroes();
            for (int i = 0; i < expectedHeroes.Length; i++)
            {
                Assert.That(actualHeroes[i].DisplayName, Is.EqualTo(expectedHeroes[i].DisplayName));
                Assert.That(actualHeroes[i].MaxHealth, Is.EqualTo(expectedHeroes[i].MaxHealth));
                Assert.That(actualHeroes[i].MaxShield, Is.EqualTo(expectedHeroes[i].MaxShield));
                Assert.That(actualHeroes[i].PassiveHealthRegenPerSecond, Is.EqualTo(expectedHeroes[i].PassiveHealthRegenPerSecond));
                Assert.That(actualHeroes[i].PassiveShieldRegenPerSecond, Is.EqualTo(expectedHeroes[i].PassiveShieldRegenPerSecond));
                Assert.That(actualHeroes[i].Q.Cooldown, Is.EqualTo(expectedHeroes[i].Q.Cooldown));
                Assert.That(actualHeroes[i].E.Cooldown, Is.EqualTo(expectedHeroes[i].E.Cooldown));
                Assert.That(actualHeroes[i].X.Duration, Is.EqualTo(expectedHeroes[i].X.Duration));
            }

            Assert.That(config.Campaign, Is.Not.Null);
            CampaignSpec campaign = config.GetCampaignSpec();
            Assert.That(campaign.TotalStages, Is.EqualTo(20));
            Assert.That(campaign.BossInterval, Is.EqualTo(5));
            Assert.That(campaign.GetStage(5).IsBossStage, Is.True);
            Assert.That(campaign.GetStage(10).IsBossStage, Is.True);
            Assert.That(campaign.GetStage(15).IsBossStage, Is.True);
            Assert.That(campaign.GetStage(20).IsBossStage, Is.True);
            Assert.That(campaign.GetStage(20).BossPattern, Is.EqualTo(BossPattern.EclipseWarden));
            Assert.That(campaign.Stages[0].TotalWaves, Is.EqualTo(2));
            Assert.That(campaign.Stages[19].TotalWaves, Is.EqualTo(2));
            Assert.That(campaign.Stages[15].Rule, Is.EqualTo(StageRule.SupplyHunt));
            Assert.That(campaign.Stages[19].Rule, Is.EqualTo(StageRule.FinalStand));
            SupplyUpgradeKind[] supplyKinds =
            {
                SupplyUpgradeKind.Armor, SupplyUpgradeKind.Ammo, SupplyUpgradeKind.Salvage
            };
            for (int i = 0; i < supplyKinds.Length; i++)
                Assert.That(campaign.GetUpgrade(supplyKinds[i]).MaxLevel, Is.EqualTo(5),
                    supplyKinds[i] + " 补给强化上限应为五级");
            Assert.That(campaign.HeavyResearch, Has.Length.EqualTo(3));
            HeavyResearchSpec s12Research = campaign.GetHeavyResearch(InitialHeavyWeapon.S12);
            HeavyResearchSpec v4Research = campaign.GetHeavyResearch(InitialHeavyWeapon.V4);
            HeavyResearchSpec awmResearch = campaign.GetHeavyResearch(InitialHeavyWeapon.AWM);
            Assert.That(s12Research, Is.Not.Null);
            Assert.That(s12Research.RequiredStage, Is.EqualTo(5));
            Assert.That(s12Research.CostCredits, Is.EqualTo(360));
            Assert.That(s12Research.CostAlloy, Is.EqualTo(12));
            Assert.That(s12Research.CostDataCores, Is.EqualTo(1));
            Assert.That(v4Research, Is.Not.Null);
            Assert.That(v4Research.RequiredStage, Is.EqualTo(10));
            Assert.That(v4Research.CostCredits, Is.EqualTo(720));
            Assert.That(v4Research.CostAlloy, Is.EqualTo(28));
            Assert.That(v4Research.CostDataCores, Is.EqualTo(4));
            Assert.That(awmResearch, Is.Not.Null);
            Assert.That(awmResearch.RequiredStage, Is.EqualTo(15));
            Assert.That(awmResearch.CostCredits, Is.EqualTo(1200));
            Assert.That(awmResearch.CostAlloy, Is.EqualTo(48));
            Assert.That(awmResearch.CostDataCores, Is.EqualTo(8));

            EnemyData bossAsset = AssetDatabase.LoadAssetAtPath<EnemyData>(
                "Assets/BreachProtocolData/Enemies/Boss.asset");
            Assert.That(bossAsset, Is.Not.Null);
            Assert.That(config.GetEnemySpecs()[3].IsBoss, Is.True);
            Assert.That(config.GetEnemySpecs()[3].MaxHealth, Is.EqualTo(1100f));
            EnemySpec[] actualEnemies = config.GetEnemySpecs();
            EnemySpec[] expectedEnemies = DefaultCatalog.Enemies();
            for (int i = 0; i < expectedEnemies.Length; i++)
            {
                Assert.That(actualEnemies[i].Kind, Is.EqualTo(expectedEnemies[i].Kind));
                Assert.That(actualEnemies[i].MaxHealth, Is.EqualTo(expectedEnemies[i].MaxHealth));
                Assert.That(actualEnemies[i].IsMelee, Is.EqualTo(expectedEnemies[i].IsMelee));
                Assert.That(actualEnemies[i].Element, Is.EqualTo(expectedEnemies[i].Element));
                Assert.That(actualEnemies[i].MeleeRange, Is.EqualTo(expectedEnemies[i].MeleeRange));
                Assert.That(actualEnemies[i].ElementDps, Is.EqualTo(expectedEnemies[i].ElementDps));
            }
        }

        [Test]
        public void 十六个Blender显示模型可导入且网格材质完整()
        {
            string[] paths =
            {
                "Assets/Resources/Models/fp_p9.fbx",
                "Assets/Resources/Models/fp_r7.fbx",
                "Assets/Resources/Models/fp_s12.fbx",
                "Assets/Resources/Models/fp_v4.fbx",
                "Assets/Resources/Models/fp_awm.fbx",
                "Assets/Resources/Models/enemy_assault.fbx",
                "Assets/Resources/Models/enemy_assault_lod1.fbx",
                "Assets/Resources/Models/boss_storm_marshal.fbx",
                "Assets/Resources/Models/boss_eclipse_warden.fbx",
                "Assets/Resources/Models/cover_barricade.fbx",
                "Assets/Resources/Models/door_frame.fbx",
                "Assets/Resources/Models/reactor_pylon.fbx",
                "Assets/Resources/Models/service_console.fbx",
                "Assets/Resources/Models/wall_ventilation_fan.fbx",
                "Assets/Resources/Models/gantry_light.fbx",
                "Assets/Resources/Models/cargo_locker.fbx"
            };
            foreach (string path in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path);
                MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                SkinnedMeshRenderer[] skinnedRenderers =
                    prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.That(filters.Length + skinnedRenderers.Length, Is.GreaterThan(0), path + " 缺少网格");
                int triangles = 0;
                int materialSlots = 0;
                bool hasBounds = false;
                Bounds bounds = new Bounds();
                void CheckMesh(Mesh mesh, Renderer renderer)
                {
                    Assert.That(mesh, Is.Not.Null, path + " 网格为空");
                    triangles += mesh.triangles.Length / 3;
                    Assert.That(renderer, Is.Not.Null, path + " 缺少渲染器");
                    Material[] materials = renderer.sharedMaterials;
                    materialSlots += materials.Length;
                    foreach (Material material in materials)
                    {
                        Assert.That(material, Is.Not.Null, path + " 存在空材质槽");
                        Assert.That(material.name, Is.Not.Empty, path + " 材质槽缺少名称");
                    }
                    if (!hasBounds)
                    {
                        bounds = renderer.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }
                foreach (MeshFilter filter in filters)
                    CheckMesh(filter.sharedMesh, filter.GetComponent<Renderer>());
                foreach (SkinnedMeshRenderer skinned in skinnedRenderers)
                    CheckMesh(skinned.sharedMesh, skinned);
                bool weaponModel = path.IndexOf("/fp_", System.StringComparison.OrdinalIgnoreCase) >= 0;
                Assert.That(triangles, Is.InRange(2500, weaponModel ? 16000 : 22000), path + " 三角面预算");
                Assert.That(materialSlots, Is.GreaterThanOrEqualTo(weaponModel ? 3 : 5), path + " 材质分件");
                Assert.That(hasBounds, Is.True, path + " 缺少包围盒");
                float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                Assert.That(largest, Is.InRange(weaponModel ? 0.25f : 0.5f, weaponModel ? 2f : 12f),
                    path + " 模型尺寸");

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                bool animated = path.EndsWith("/enemy_assault.fbx", System.StringComparison.Ordinal) ||
                                path.EndsWith("/enemy_assault_lod1.fbx", System.StringComparison.Ordinal) ||
                                path.EndsWith("/boss_storm_marshal.fbx", System.StringComparison.Ordinal) ||
                                path.EndsWith("/boss_eclipse_warden.fbx", System.StringComparison.Ordinal);
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(importer.importAnimation, Is.EqualTo(animated), path);
                Assert.That(importer.animationType,
                    Is.EqualTo(animated ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None), path);
                Assert.That(importer.importCameras, Is.False, path);
                Assert.That(importer.importLights, Is.False, path);
                Assert.That(importer.addCollider, Is.False, path);
                Assert.That(importer.isReadable, Is.False, path);
                Assert.That(importer.importTangents, Is.EqualTo(ModelImporterTangents.CalculateMikk), path);

                if (animated)
                {
                    Animation animation = prefab.GetComponentInChildren<Animation>(true);
                    Assert.That(animation, Is.Not.Null, path + " 缺少旧版动画组件");
                    int clipCount = 0;
                    foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    {
                        if (asset is AnimationClip)
                            clipCount++;
                    }
                    Assert.That(clipCount, Is.GreaterThanOrEqualTo(4), path + " 应包含待机、奔跑、开火与受击动作");
                }
            }
        }

        [Test]
        public void 五张原创场景贴片以透明贴图规格导入()
        {
            string[] names =
            {
                "decal_maintenance",
                "decal_reactor_warning",
                "decal_route_arrow",
                "decal_cargo_mark",
                "decal_access_chevrons"
            };
            foreach (string name in names)
            {
                string path = "Assets/Resources/Art/Decals/" + name + ".png";
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.That(texture, Is.Not.Null, path);
                Assert.That(texture.width, Is.GreaterThanOrEqualTo(1024), path);
                Assert.That(texture.height, Is.GreaterThanOrEqualTo(256), path);
                Assert.That(texture.format, Is.EqualTo(TextureFormat.RGBA32)
                    .Or.EqualTo(TextureFormat.DXT5).Or.EqualTo(TextureFormat.BC7),
                    path + " 应保留透明通道");
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(importer.sRGBTexture, Is.True, path);
                Assert.That(importer.mipmapEnabled, Is.True, path);
                Assert.That(importer.alphaIsTransparency, Is.True, path);
            }
        }

        [Test]
        public void 新增武器与破片手榴弹图标以界面精灵规格导入()
        {
            AssertUiIcon("Assets/Resources/UI/icon_shotgun.png");
            AssertUiIcon("Assets/Resources/UI/icon_rail.png");
            AssertUiIcon("Assets/Resources/UI/icon_sniper.png");
            AssertUiIcon("Assets/Resources/UI/icon_frag.png");
            AssertUiIcon("Assets/Resources/UI/scope_mask.png");
        }

        private static void AssertUiIcon(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(sprite, Is.Not.Null, path);
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
            Assert.That(importer.mipmapEnabled, Is.False, path);
        }

        [Test]
        public void 两个场景存在且主菜单排在构建列表首位()
        {
            Assert.That(File.Exists("Assets/Scenes/MainMenu.unity"), Is.True);
            Assert.That(File.Exists("Assets/Scenes/Arena.unity"), Is.True);
            Assert.That(EditorBuildSettings.scenes, Has.Length.GreaterThanOrEqualTo(2));
            Assert.That(EditorBuildSettings.scenes[0].enabled, Is.True);
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo("Assets/Scenes/MainMenu.unity"));
            Assert.That(EditorBuildSettings.scenes[1].enabled, Is.True);
            Assert.That(EditorBuildSettings.scenes[1].path, Is.EqualTo("Assets/Scenes/Arena.unity"));
        }

        [Test]
        public void 十八张美术资源以界面精灵规格导入且路径可加载()
        {
            AssertUiSprite("Assets/Resources/Art/Heroes/Pozhen.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Heroes/Hunter.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Heroes/Fortress.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Heroes/Medic.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Scenes/ArenaKeyart.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Scenes/ArenaCombatLanes.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Scenes/ArenaPass3Reference.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Bosses/Breacher.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Bosses/MoltenOverlord.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Bosses/BossStormMarshal.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Bosses/EclipseWarden.png", 3f / 4f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/FoundryArena.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/RailDepotArena.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/CryoPumpStation.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage02CoolantPump.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage03FreightAisles.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage04ReactorRing.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage05BreacherGate.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage06DeepPipeLanes.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage07ReactorOuterWall.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage08MagneticDock.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage09MoltenAntechamber.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage10MoltenCore.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage11BrokenRailHub.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage12CryoPumpRing.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage13RadarWell.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage14OuterCommandGallery.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage15StormCorridor.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage16SplitBridge.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage17CornerFoundry.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage18ServiceTrench.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage19AegisRing.png", 16f / 9f);
            AssertUiSprite("Assets/Resources/Art/Spare/Scenes/Stage20EclipseGate.png", 16f / 9f);
        }

        private static void AssertUiSprite(string path, float expectedAspect)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(sprite, Is.Not.Null, path);
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
            Assert.That(importer.mipmapEnabled, Is.False, path);
            Assert.That(importer.maxTextureSize, Is.EqualTo(2048), path);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.CompressedHQ), path);
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None), path);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), path);
            Assert.That(sprite.rect.width / sprite.rect.height, Is.EqualTo(expectedAspect).Within(0.02f), path);
        }

        [Test]
        public void 三十二张表面贴图以可平铺表面采样规格导入()
        {
            string[] paths =
            {
                "Assets/Resources/Art/Textures/WallDetail.png",
                "Assets/Resources/Art/Textures/CargoDetail.png",
                "Assets/Resources/Art/Textures/HazardStripes.png",
                "Assets/Resources/Art/Textures/GrateDetail.png",
                "Assets/Resources/Art/Textures/ArmorPlates.png",
                "Assets/Resources/Art/Textures/GunmetalDetail.png",
                "Assets/Resources/Art/Textures/BulkheadDetail.png",
                "Assets/Resources/Art/Textures/DeckTread.png",
                "Assets/Resources/Art/Textures/UndersuitWeave.png",
                "Assets/Resources/Art/Spare/Textures/ReactorHousing.png",
                "Assets/Resources/Art/Spare/Textures/CeilingTruss.png",
                "Assets/Resources/Art/Spare/Textures/BunkerConcrete.png",
                "Assets/Resources/Art/Spare/Textures/RoofPanel.png",
                "Assets/Resources/Art/Spare/Textures/PipeJacket.png",
                "Assets/Resources/Art/Spare/Textures/TrenchCover.png",
                "Assets/Resources/Art/Spare/Textures/WallLouver.png",
                "Assets/Resources/Art/Spare/Textures/SupportPier.png",
                "Assets/Resources/Art/Spare/Textures/FloorSlab.png",
                "Assets/Resources/Art/Spare/Textures/CoverArmor.png",
                "Assets/Resources/Art/Spare/Textures/PlatformDeck.png",
                "Assets/Resources/Art/Spare/Textures/ColumnCladding.png",
                "Assets/Resources/Art/Spare/Textures/LowerWallPanel.png",
                "Assets/Resources/Art/Spare/Textures/BridgeGirder.png",
                "Assets/Resources/Art/Spare/Textures/FoundryShell.png",
                "Assets/Resources/Art/Spare/Textures/TrenchLiner.png",
                "Assets/Resources/Art/Spare/Textures/AegisArmor.png",
                "Assets/Resources/Art/Spare/Textures/EclipseArmor.png",
                "Assets/Resources/Art/Spare/Textures/BridgeDeckGrip.png",
                "Assets/Resources/Art/Spare/Textures/FoundryBasinTile.png",
                "Assets/Resources/Art/Spare/Textures/TrenchGrateDeck.png",
                "Assets/Resources/Art/Spare/Textures/AegisRingInlay.png",
                "Assets/Resources/Art/Spare/Textures/EclipseObsidianTile.png"
            };
            foreach (string path in paths)
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(texture, Is.Not.Null, path);
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Default), path);
                Assert.That(importer.mipmapEnabled, Is.True, path);
                Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Repeat), path);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Trilinear), path);
                Assert.That(importer.anisoLevel, Is.EqualTo(4), path);
                Assert.That(importer.maxTextureSize, Is.EqualTo(1024), path);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.CompressedHQ), path);
                Assert.That(texture.width, Is.EqualTo(1024), path);
                Assert.That(texture.height, Is.EqualTo(1024), path);
            }
        }

        [Test]
        public void 三十二张法线贴图以线性法线规格导入()
        {
            string[] paths =
            {
                "Assets/Resources/Art/Textures/WallDetail_Normal.png",
                "Assets/Resources/Art/Textures/CargoDetail_Normal.png",
                "Assets/Resources/Art/Textures/HazardStripes_Normal.png",
                "Assets/Resources/Art/Textures/GrateDetail_Normal.png",
                "Assets/Resources/Art/Textures/ArmorPlates_Normal.png",
                "Assets/Resources/Art/Textures/GunmetalDetail_Normal.png",
                "Assets/Resources/Art/Textures/BulkheadDetail_Normal.png",
                "Assets/Resources/Art/Textures/DeckTread_Normal.png",
                "Assets/Resources/Art/Textures/UndersuitWeave_Normal.png",
                "Assets/Resources/Art/Spare/Textures/ReactorHousing_Normal.png",
                "Assets/Resources/Art/Spare/Textures/CeilingTruss_Normal.png",
                "Assets/Resources/Art/Spare/Textures/BunkerConcrete_Normal.png",
                "Assets/Resources/Art/Spare/Textures/RoofPanel_Normal.png",
                "Assets/Resources/Art/Spare/Textures/PipeJacket_Normal.png",
                "Assets/Resources/Art/Spare/Textures/TrenchCover_Normal.png",
                "Assets/Resources/Art/Spare/Textures/WallLouver_Normal.png",
                "Assets/Resources/Art/Spare/Textures/SupportPier_Normal.png",
                "Assets/Resources/Art/Spare/Textures/FloorSlab_Normal.png",
                "Assets/Resources/Art/Spare/Textures/CoverArmor_Normal.png",
                "Assets/Resources/Art/Spare/Textures/PlatformDeck_Normal.png",
                "Assets/Resources/Art/Spare/Textures/ColumnCladding_Normal.png",
                "Assets/Resources/Art/Spare/Textures/LowerWallPanel_Normal.png",
                "Assets/Resources/Art/Spare/Textures/BridgeGirder_Normal.png",
                "Assets/Resources/Art/Spare/Textures/FoundryShell_Normal.png",
                "Assets/Resources/Art/Spare/Textures/TrenchLiner_Normal.png",
                "Assets/Resources/Art/Spare/Textures/AegisArmor_Normal.png",
                "Assets/Resources/Art/Spare/Textures/EclipseArmor_Normal.png",
                "Assets/Resources/Art/Spare/Textures/BridgeDeckGrip_Normal.png",
                "Assets/Resources/Art/Spare/Textures/FoundryBasinTile_Normal.png",
                "Assets/Resources/Art/Spare/Textures/TrenchGrateDeck_Normal.png",
                "Assets/Resources/Art/Spare/Textures/AegisRingInlay_Normal.png",
                "Assets/Resources/Art/Spare/Textures/EclipseObsidianTile_Normal.png"
            };
            foreach (string path in paths)
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(texture, Is.Not.Null, path);
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.NormalMap), path);
                Assert.That(importer.sRGBTexture, Is.False, path);
                Assert.That(importer.mipmapEnabled, Is.True, path);
                Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Repeat), path);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Trilinear), path);
                Assert.That(importer.anisoLevel, Is.EqualTo(4), path);
                Assert.That(importer.maxTextureSize, Is.EqualTo(1024), path);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.CompressedHQ), path);
                Assert.That(texture.width, Is.EqualTo(1024), path);
                Assert.That(texture.height, Is.EqualTo(1024), path);
            }
        }

        [Test]
        public void 场景概念图统一为可块压缩的2048乘1152规格()
        {
            string[] paths =
            {
                "Assets/Resources/Art/Scenes/ArenaKeyart.png",
                "Assets/Resources/Art/Scenes/ArenaCombatLanes.png",
                "Assets/Resources/Art/Scenes/ArenaPass3Reference.png",
                "Assets/Resources/Art/Spare/Scenes/FoundryArena.png",
                "Assets/Resources/Art/Spare/Scenes/RailDepotArena.png",
                "Assets/Resources/Art/Spare/Scenes/CryoPumpStation.png",
                "Assets/Resources/Art/Spare/Scenes/Stage02CoolantPump.png",
                "Assets/Resources/Art/Spare/Scenes/Stage03FreightAisles.png",
                "Assets/Resources/Art/Spare/Scenes/Stage04ReactorRing.png",
                "Assets/Resources/Art/Spare/Scenes/Stage05BreacherGate.png",
                "Assets/Resources/Art/Spare/Scenes/Stage06DeepPipeLanes.png",
                "Assets/Resources/Art/Spare/Scenes/Stage07ReactorOuterWall.png",
                "Assets/Resources/Art/Spare/Scenes/Stage08MagneticDock.png",
                "Assets/Resources/Art/Spare/Scenes/Stage09MoltenAntechamber.png",
                "Assets/Resources/Art/Spare/Scenes/Stage10MoltenCore.png",
                "Assets/Resources/Art/Spare/Scenes/Stage11BrokenRailHub.png",
                "Assets/Resources/Art/Spare/Scenes/Stage12CryoPumpRing.png",
                "Assets/Resources/Art/Spare/Scenes/Stage13RadarWell.png",
                "Assets/Resources/Art/Spare/Scenes/Stage14OuterCommandGallery.png",
                "Assets/Resources/Art/Spare/Scenes/Stage15StormCorridor.png",
                "Assets/Resources/Art/Spare/Scenes/Stage16SplitBridge.png",
                "Assets/Resources/Art/Spare/Scenes/Stage17CornerFoundry.png",
                "Assets/Resources/Art/Spare/Scenes/Stage18ServiceTrench.png",
                "Assets/Resources/Art/Spare/Scenes/Stage19AegisRing.png",
                "Assets/Resources/Art/Spare/Scenes/Stage20EclipseGate.png"
            };
            foreach (string path in paths)
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(texture, Is.Not.Null, path);
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(texture.width, Is.EqualTo(2048), path);
                Assert.That(texture.height, Is.EqualTo(1152), path);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.CompressedHQ), path);
                TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
                Assert.That(standalone.overridden, Is.True, path);
                Assert.That(standalone.textureCompression,
                    Is.EqualTo(TextureImporterCompression.CompressedHQ), path);
                Assert.That(texture.format == TextureFormat.BC7 ||
                            texture.format == TextureFormat.DXT1 ||
                            texture.format == TextureFormat.DXT5, Is.True,
                    path + " 实际导入格式为 " + texture.format + "，未应用块压缩");
            }
        }

        [Test]
        public void 三张墙面态势屏使用一千零二十四乘五百一十二压缩贴图()
        {
            string[] paths =
            {
                "Assets/Resources/Art/Textures/RailDepotArena_Screen.png",
                "Assets/Resources/Art/Textures/CryoPumpStation_Screen.png",
                "Assets/Resources/Art/Textures/FoundryArena_Screen.png"
            };
            foreach (string path in paths)
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(texture, Is.Not.Null, path);
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(texture.width, Is.EqualTo(1024), path);
                Assert.That(texture.height, Is.EqualTo(512), path);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Default), path);
                Assert.That(importer.mipmapEnabled, Is.True, path);
                Assert.That(importer.maxTextureSize, Is.EqualTo(1024), path);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.CompressedHQ), path);
            }
        }

        [Test]
        public void 项目使用URP管线并启用屏幕空间环境遮蔽()
        {
            UniversalRenderPipelineAsset pipeline =
                GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            Assert.That(pipeline, Is.Not.Null, "项目尚未绑定 URP 管线");
            Assert.That(pipeline.supportsHDR, Is.True);
            Assert.That(pipeline.supportsCameraDepthTexture, Is.True);

            UniversalRendererData rendererData =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/BreachURP_Renderer.asset");
            Assert.That(rendererData, Is.Not.Null);
            Assert.That(rendererData.rendererFeatures.Any(feature =>
                feature && feature.GetType().Name == "ScreenSpaceAmbientOcclusion"), Is.True);
            Assert.That(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Rendering/UrpLit.mat"),
                Is.Not.Null);
        }


        [Test]
        public void 二十个战役关卡各有独立选关背景图且均为已导入Sprite()
        {
            string[] methodPaths =
            {
                "Art/Scenes/ArenaPass3Reference",
                "Art/Spare/Scenes/Stage02CoolantPump",
                "Art/Spare/Scenes/Stage03FreightAisles",
                "Art/Spare/Scenes/Stage04ReactorRing",
                "Art/Spare/Scenes/Stage05BreacherGate",
                "Art/Spare/Scenes/Stage06DeepPipeLanes",
                "Art/Spare/Scenes/Stage07ReactorOuterWall",
                "Art/Spare/Scenes/Stage08MagneticDock",
                "Art/Spare/Scenes/Stage09MoltenAntechamber",
                "Art/Spare/Scenes/Stage10MoltenCore",
                "Art/Spare/Scenes/Stage11BrokenRailHub",
                "Art/Spare/Scenes/Stage12CryoPumpRing",
                "Art/Spare/Scenes/Stage13RadarWell",
                "Art/Spare/Scenes/Stage14OuterCommandGallery",
                "Art/Spare/Scenes/Stage15StormCorridor",
                "Art/Spare/Scenes/Stage16SplitBridge",
                "Art/Spare/Scenes/Stage17CornerFoundry",
                "Art/Spare/Scenes/Stage18ServiceTrench",
                "Art/Spare/Scenes/Stage19AegisRing",
                "Art/Spare/Scenes/Stage20EclipseGate"
            };
            MethodInfo method = typeof(CampaignTerminalPanel).GetMethod("StageBackdropPath",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            HashSet<string> unique = new HashSet<string>();
            for (int i = 1; i <= 20; i++)
            {
                string path = (string)method.Invoke(null, new object[] { i });
                Assert.That(path, Is.EqualTo(methodPaths[i - 1]), "第 " + i + " 关背景路径");
                Assert.That(unique.Add(path), Is.True, "第 " + i + " 关背景与其他关卡重复");
                AssertUiSprite("Assets/Resources/" + path + ".png", 16f / 9f);
            }
        }
    }
}
