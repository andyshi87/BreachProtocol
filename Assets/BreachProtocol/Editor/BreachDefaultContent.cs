using System.Collections.Generic;
using System.IO;
using BreachProtocol.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BreachProtocol.EditorTools
{
    [InitializeOnLoad]
    public static class BreachDefaultContent
    {
        private const string DataRoot = "Assets/BreachProtocolData";
        private const string ConfigPath = "Assets/Resources/GameConfig.asset";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ArenaScenePath = "Assets/Scenes/Arena.unity";
        private const string ProjectWideActionsKey = "com.unity.input.settings.actions";

        static BreachDefaultContent()
        {
            EditorApplication.delayCall += GenerateIfMissing;
        }

        private static void GenerateIfMissing()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (!File.Exists(ConfigPath) || !File.Exists(MainMenuScenePath) || !File.Exists(ArenaScenePath))
                EnsureDefaultAssets();
        }

        [MenuItem("破阵协议/生成默认资产、场景与配置")]
        public static void GenerateAll()
        {
            GenerateAllInternal(false);
        }

        /// <summary>补缺省入口：新建资产写入默认表，已有资产保留手工调表，只补空引用和空数组。</summary>
        public static void EnsureDefaultAssets()
        {
            GenerateAllInternal(false);
        }

        /// <summary>显式重置入口：把 DefaultCatalog 全量写回资产，用于恢复出厂数值。</summary>
        [MenuItem("破阵协议/重置为代码默认数值表")]
        public static void ResetToCatalogDefaults()
        {
            GenerateAllInternal(true);
        }

        private static void GenerateAllInternal(bool overwriteExisting)
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets", "BreachProtocolData");
            EnsureFolder(DataRoot, "Abilities");
            EnsureFolder(DataRoot, "Heroes");
            EnsureFolder(DataRoot, "Weapons");
            EnsureFolder(DataRoot, "Enemies");
            EnsureFolder(DataRoot, "Waves");
            EnsureFolder(DataRoot, "Campaign");
            EnsureFolder(DataRoot + "/Waves", "Campaign");
            EnsureScenes();

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (!inputAsset)
                throw new FileNotFoundException("缺少项目级输入动作资产，请确认 Assets/InputSystem_Actions.inputactions 已导入。", InputActionsPath);

            WeaponSpec[] weaponSpecs = DefaultCatalog.Weapons();
            WeaponData[] weaponAssets = new WeaponData[weaponSpecs.Length];
            for (int i = 0; i < weaponSpecs.Length; i++)
            {
                string fileName = WeaponAssetName(weaponSpecs[i].Id);
                weaponAssets[i] = CreateOrLoad<WeaponData>(DataRoot + "/Weapons/" + fileName, out bool created);
                WriteWeapon(weaponAssets[i], weaponSpecs[i], overwriteExisting || created);
            }

            EnemySpec[] enemySpecs = DefaultCatalog.Enemies();
            EnemyData[] enemyAssets = new EnemyData[enemySpecs.Length];
            Dictionary<EnemyKind, EnemyData> enemyByKind = new Dictionary<EnemyKind, EnemyData>();
            for (int i = 0; i < enemySpecs.Length; i++)
            {
                string fileName = enemySpecs[i].Kind + ".asset";
                enemyAssets[i] = CreateOrLoad<EnemyData>(DataRoot + "/Enemies/" + fileName, out bool created);
                WriteEnemy(enemyAssets[i], enemySpecs[i], overwriteExisting || created);
                enemyByKind[enemySpecs[i].Kind] = enemyAssets[i];
            }

            WaveSpec[] waveSpecs = DefaultCatalog.Waves();
            WaveData[] waveAssets = new WaveData[waveSpecs.Length];
            for (int i = 0; i < waveSpecs.Length; i++)
            {
                waveAssets[i] = CreateOrLoad<WaveData>(DataRoot + "/Waves/Wave" + waveSpecs[i].Index + ".asset", out bool created);
                WriteWave(waveAssets[i], waveSpecs[i], enemyByKind, overwriteExisting || created);
            }

            CampaignSpec campaignSpec = DefaultCatalog.Campaign();
            CampaignData campaignAsset = CreateOrLoad<CampaignData>(DataRoot + "/Campaign/DefaultCampaign.asset", out bool campaignCreated);
            WaveData[][] campaignWaves = new WaveData[campaignSpec.Stages.Length][];
            for (int s = 0; s < campaignSpec.Stages.Length; s++)
            {
                StageSpec stage = campaignSpec.Stages[s];
                campaignWaves[s] = new WaveData[stage.Waves.Length];
                for (int w = 0; w < stage.Waves.Length; w++)
                {
                    string path = DataRoot + "/Waves/Campaign/Stage" + stage.Index + "_Wave" + (w + 1) + ".asset";
                    WaveData waveAsset = CreateOrLoad<WaveData>(path, out bool created);
                    WriteWave(waveAsset, stage.Waves[w], enemyByKind, overwriteExisting || created);
                    campaignWaves[s][w] = waveAsset;
                }
            }
            WriteCampaign(campaignAsset, campaignSpec, campaignWaves, overwriteExisting || campaignCreated);

            HeroSpec[] heroSpecs = DefaultCatalog.Heroes();
            HeroData[] heroAssets = new HeroData[heroSpecs.Length];
            Color[] accents =
            {
                new Color(1f, 0.38f, 0.16f),
                new Color(0.20f, 0.80f, 1f),
                new Color(0.55f, 0.65f, 1f),
                new Color(0.30f, 0.92f, 0.62f)
            };
            for (int i = 0; i < heroSpecs.Length; i++)
            {
                AbilityData q = CreateOrLoad<AbilityData>(DataRoot + "/Abilities/" + heroSpecs[i].Id + "_Q.asset", out bool qCreated);
                AbilityData e = CreateOrLoad<AbilityData>(DataRoot + "/Abilities/" + heroSpecs[i].Id + "_E.asset", out bool eCreated);
                AbilityData x = CreateOrLoad<AbilityData>(DataRoot + "/Abilities/" + heroSpecs[i].Id + "_X.asset", out bool xCreated);
                WriteAbility(q, heroSpecs[i].Q, overwriteExisting || qCreated);
                WriteAbility(e, heroSpecs[i].E, overwriteExisting || eCreated);
                WriteAbility(x, heroSpecs[i].X, overwriteExisting || xCreated);

                heroAssets[i] = CreateOrLoad<HeroData>(DataRoot + "/Heroes/" + heroSpecs[i].Id + ".asset", out bool heroCreated);
                WriteHero(heroAssets[i], heroSpecs[i], q, e, x, accents[i], overwriteExisting || heroCreated);
            }

            GameConfig config = CreateOrLoad<GameConfig>(ConfigPath, out bool configCreated);
            bool forceConfig = overwriteExisting || configCreated;
            SerializedObject configSo = new SerializedObject(config);
            SetObject(configSo, "inputActions", inputAsset, forceConfig);
            SetObjectArray(configSo, "weapons", weaponAssets, forceConfig);
            SetObjectArray(configSo, "heroes", heroAssets, forceConfig);
            SetObjectArray(configSo, "enemies", enemyAssets, forceConfig);
            SetObjectArray(configSo, "waves", waveAssets, forceConfig);
            SetObject(configSo, "campaign", campaignAsset, forceConfig);
            configSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);

            EditorBuildSettings.AddConfigObject(ProjectWideActionsKey, inputAsset, true);
            InputSystem.actions = inputAsset;
            EditorBuildSettings.scenes = ResolveBuildScenes(overwriteExisting);
            if (overwriteExisting)
            {
                PlayerSettings.productName = "破阵协议";
                PlayerSettings.companyName = "BreachProtocol";
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(overwriteExisting
                ? "破阵协议：已按代码默认表重置全部默认数据资产，并刷新场景列表与 Input Actions。"
                : "破阵协议：默认资产补缺省完成（已保留 Inspector 中的现有数值），并检查场景列表与 Input Actions。");
        }

        private static EditorBuildSettingsScene[] ResolveBuildScenes(bool overwriteExisting)
        {
            if (overwriteExisting)
            {
                return new[]
                {
                    new EditorBuildSettingsScene(MainMenuScenePath, true),
                    new EditorBuildSettingsScene(ArenaScenePath, true)
                };
            }

            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (string.IsNullOrEmpty(existing[i].path) || !File.Exists(existing[i].path))
                    continue;
                if (existing[i].path == MainMenuScenePath || existing[i].path == ArenaScenePath)
                    continue;
                scenes.Add(existing[i]);
            }

            List<EditorBuildSettingsScene> result = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true)
            };
            for (int i = 0; i < scenes.Count; i++)
                result.Add(scenes[i]);
            result.Add(new EditorBuildSettingsScene(ArenaScenePath, true));
            return result.ToArray();
        }

        private static void EnsureScenes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!File.Exists(MainMenuScenePath))
                CreateEmptyScene(MainMenuScenePath);
            if (!File.Exists(ArenaScenePath))
                CreateEmptyScene(ArenaScenePath);
        }

        private static void CreateEmptyScene(string path)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static T CreateOrLoad<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = !asset;
            if (asset)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void WriteWeapon(WeaponData asset, WeaponSpec spec, bool force)
        {
            SerializedObject so = new SerializedObject(asset);
            SetString(so, "id", spec.Id, force);
            SetString(so, "displayName", spec.DisplayName, force);
            SetBool(so, "automatic", spec.Automatic, force);
            SetFloat(so, "baseDamage", spec.BaseDamage, force);
            SetInt(so, "pelletCount", spec.PelletCount, force);
            SetFloat(so, "fireRate", spec.FireRate, force);
            SetInt(so, "magazineSize", spec.MagazineSize, force);
            SetInt(so, "reserveAmmo", spec.ReserveAmmo, force);
            SetFloat(so, "reloadDuration", spec.ReloadDuration, force);
            SetFloat(so, "falloffStart", spec.FalloffStart, force);
            SetFloat(so, "falloffEnd", spec.FalloffEnd, force);
            SetFloat(so, "falloffMinimum", spec.FalloffMinimum, force);
            SetFloat(so, "headMultiplier", spec.HeadMultiplier, force);
            SetFloat(so, "limbMultiplier", spec.LimbMultiplier, force);
            SetFloat(so, "firstSpreadDegrees", spec.FirstSpreadDegrees, force);
            SetFloat(so, "maxSpreadDegrees", spec.MaxSpreadDegrees, force);
            SetFloat(so, "movementSpreadDegrees", spec.MovementSpreadDegrees, force);
            SetFloat(so, "adsSpreadMultiplier", spec.AdsSpreadMultiplier, force);
            SetFloat(so, "adsFovScale", spec.AdsFovScale, force);
            SetFloatArray(so, "recoilPitch", spec.RecoilPitch, force);
            SetFloatArray(so, "recoilYaw", spec.RecoilYaw, force);
            Commit(so, asset);
        }

        private static void WriteEnemy(EnemyData asset, EnemySpec spec, bool force)
        {
            SerializedObject so = new SerializedObject(asset);
            SetInt(so, "kind", (int)spec.Kind, force);
            SetString(so, "displayName", spec.DisplayName, force);
            SetFloat(so, "maxHealth", spec.MaxHealth, force);
            SetFloat(so, "moveSpeed", spec.MoveSpeed, force);
            SetInt(so, "burstCount", spec.BurstCount, force);
            SetFloat(so, "damagePerShot", spec.DamagePerShot, force);
            SetFloat(so, "burstSpacing", spec.BurstSpacing, force);
            SetFloat(so, "burstInterval", spec.BurstInterval, force);
            SetFloat(so, "preferredMinRange", spec.PreferredMinRange, force);
            SetFloat(so, "preferredMaxRange", spec.PreferredMaxRange, force);
            SetFloat(so, "windupDuration", spec.WindupDuration, force);
            SetFloat(so, "firstBurstSpreadDegrees", spec.FirstBurstSpreadDegrees, force);
            SetFloat(so, "regularSpreadDegrees", spec.RegularSpreadDegrees, force);
            SetFloat(so, "reactionMin", spec.ReactionMin, force);
            SetFloat(so, "reactionMax", spec.ReactionMax, force);
            SetFloat(so, "visionRange", spec.VisionRange, force);
            SetFloat(so, "visionHalfAngle", spec.VisionHalfAngle, force);
            SetBool(so, "isMelee", spec.IsMelee, force);
            SetInt(so, "element", (int)spec.Element, force);
            SetFloat(so, "meleeRange", spec.MeleeRange, force);
            SetFloat(so, "meleeHalfAngle", spec.MeleeHalfAngle, force);
            SetFloat(so, "elementDps", spec.ElementDps, force);
            SetFloat(so, "elementDuration", spec.ElementDuration, force);
            SetFloat(so, "elementSlowFraction", spec.ElementSlowFraction, force);
            SetFloat(so, "lungeSpeed", spec.LungeSpeed, force);
            SetFloat(so, "lungeDuration", spec.LungeDuration, force);
            Commit(so, asset);
        }

        private static void WriteWave(WaveData asset, WaveSpec spec, Dictionary<EnemyKind, EnemyData> enemyByKind,
            bool force)
        {
            SerializedObject so = new SerializedObject(asset);
            SetInt(so, "index", spec.Index, force);
            SetFloat(so, "preparationSeconds", spec.PreparationSeconds, force);
            SetFloat(so, "warningSeconds", spec.WarningSeconds, force);
            SerializedProperty entries = so.FindProperty("entries");
            if (entries != null && (force || entries.arraySize == 0))
            {
                entries.arraySize = spec.Entries.Length;
                for (int i = 0; i < spec.Entries.Length; i++)
                {
                    SerializedProperty item = entries.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("enemy").objectReferenceValue = enemyByKind[spec.Entries[i].Kind];
                    item.FindPropertyRelative("count").intValue = spec.Entries[i].Count;
                }
            }
            else if (entries != null)
            {
                int limit = Mathf.Min(entries.arraySize, spec.Entries.Length);
                for (int i = 0; i < limit; i++)
                {
                    SerializedProperty item = entries.GetArrayElementAtIndex(i);
                    SerializedProperty enemy = item.FindPropertyRelative("enemy");
                    if (enemy != null && enemy.objectReferenceValue == null)
                        enemy.objectReferenceValue = enemyByKind[spec.Entries[i].Kind];
                }
            }
            Commit(so, asset);
        }

        private static void WriteCampaign(CampaignData asset, CampaignSpec spec, WaveData[][] stageWaves, bool force)
        {
            SerializedObject so = new SerializedObject(asset);
            SetString(so, "id", spec.Id, force);
            SetString(so, "displayName", spec.DisplayName, force);
            SetInt(so, "bossInterval", spec.BossInterval, force);
            SetFloat(so, "repeatClearRewardMultiplier", spec.RepeatClearRewardMultiplier, force);

            SerializedProperty stages = so.FindProperty("stages");
            if (stages != null)
            {
                if (force || stages.arraySize == 0)
                    stages.arraySize = spec.Stages.Length;
                int limit = Mathf.Min(stages.arraySize, spec.Stages.Length);
                for (int i = 0; i < limit; i++)
                {
                    StageSpec stage = spec.Stages[i];
                    SerializedProperty item = stages.GetArrayElementAtIndex(i);
                    SetRelativeInt(item, "index", stage.Index, force);
                    SetRelativeString(item, "displayName", stage.DisplayName, force);
                    SetRelativeString(item, "sectorCode", stage.SectorCode, force);
                    SetRelativeString(item, "description", stage.Description, force);
                    SetRelativeBool(item, "bossStage", stage.BossStage, force);
                    SetRelativeString(item, "bossName", stage.BossName, force);
                    SetRelativeFloat(item, "enemyHealthMultiplier", stage.EnemyHealthMultiplier, force);
                    SetRelativeFloat(item, "enemyDamageMultiplier", stage.EnemyDamageMultiplier, force);
                    SetRelativeFloat(item, "bossHealthMultiplier", stage.BossHealthMultiplier, force);
                    SetRelativeFloat(item, "bossDamageMultiplier", stage.BossDamageMultiplier, force);
                    SetRelativeInt(item, "bossPattern", (int)stage.BossPattern, force);
                    SetRelativeInt(item, "layoutVariant", (int)stage.LayoutVariant, force);
                    SetRelativeInt(item, "skeleton", (int)stage.Skeleton, force);
                    SetRelativeInt(item, "deviceEffect", (int)stage.DeviceEffect, force);
                    SetRelativeInt(item, "rule", (int)stage.Rule, force);
                    SetRelativeFloat(item, "aiDifficulty", stage.AiDifficulty, force);
                    SerializedProperty waves = item.FindPropertyRelative("waves");
                    if (waves != null && (force || waves.arraySize == 0))
                    {
                        waves.arraySize = stageWaves[i].Length;
                        for (int w = 0; w < stageWaves[i].Length; w++)
                            waves.GetArrayElementAtIndex(w).objectReferenceValue = stageWaves[i][w];
                    }
                    else if (waves != null)
                    {
                        int waveLimit = Mathf.Min(waves.arraySize, stageWaves[i].Length);
                        for (int w = 0; w < waveLimit; w++)
                        {
                            SerializedProperty element = waves.GetArrayElementAtIndex(w);
                            if (element.objectReferenceValue == null)
                                element.objectReferenceValue = stageWaves[i][w];
                        }
                    }
                    SerializedProperty reward = item.FindPropertyRelative("clearReward");
                    if (reward != null)
                    {
                        SetChildInt(reward, "credits", stage.ClearReward.Credits, force);
                        SetChildInt(reward, "alloy", stage.ClearReward.Alloy, force);
                        SetChildInt(reward, "dataCores", stage.ClearReward.DataCores, force);
                    }
                }
            }

            SerializedProperty upgrades = so.FindProperty("supplyUpgrades");
            if (upgrades != null && (force || upgrades.arraySize == 0))
            {
                upgrades.arraySize = spec.SupplyUpgrades.Length;
                for (int i = 0; i < spec.SupplyUpgrades.Length; i++)
                {
                    SupplyUpgradeSpec upgrade = spec.SupplyUpgrades[i];
                    SerializedProperty item = upgrades.GetArrayElementAtIndex(i);
                    SetRelativeInt(item, "kind", (int)upgrade.Kind, true);
                    SetRelativeString(item, "displayName", upgrade.DisplayName, true);
                    SetRelativeString(item, "description", upgrade.Description, true);
                    SetRelativeInt(item, "maxLevel", upgrade.MaxLevel, true);
                    SetRelativeInt(item, "baseCostCredits", upgrade.BaseCostCredits, true);
                    SetRelativeInt(item, "costStepCredits", upgrade.CostStepCredits, true);
                    SetRelativeInt(item, "baseCostAlloy", upgrade.BaseCostAlloy, true);
                    SetRelativeInt(item, "costStepAlloy", upgrade.CostStepAlloy, true);
                    SetRelativeInt(item, "baseCostDataCores", upgrade.BaseCostDataCores, true);
                    SetRelativeInt(item, "costStepDataCores", upgrade.CostStepDataCores, true);
                    SetRelativeFloat(item, "bonusPerLevel", upgrade.BonusPerLevel, true);
                }
            }
            WriteHeavyResearch(so, spec.HeavyResearch, force);
            Commit(so, asset);
        }

        private static void WriteHeavyResearch(SerializedObject so, HeavyResearchSpec[] specs, bool force)
        {
            SerializedProperty research = so.FindProperty("heavyResearch");
            if (research == null || specs == null)
                return;
            if (force)
            {
                research.arraySize = specs.Length;
                for (int i = 0; i < specs.Length; i++)
                    WriteHeavyResearchItem(research.GetArrayElementAtIndex(i), specs[i], true);
                return;
            }
            for (int i = 0; i < specs.Length; i++)
            {
                HeavyResearchSpec spec = specs[i];
                int existing = -1;
                for (int j = 0; j < research.arraySize; j++)
                {
                    SerializedProperty weapon = research.GetArrayElementAtIndex(j).FindPropertyRelative("weapon");
                    if (weapon != null && weapon.intValue == (int)spec.Weapon)
                    {
                        existing = j;
                        break;
                    }
                }
                bool created = existing < 0;
                if (created)
                {
                    existing = research.arraySize;
                    research.arraySize = existing + 1;
                }
                WriteHeavyResearchItem(research.GetArrayElementAtIndex(existing), spec, created);
            }
        }

        private static void WriteHeavyResearchItem(SerializedProperty item, HeavyResearchSpec spec, bool overwrite)
        {
            SetRelativeInt(item, "weapon", (int)spec.Weapon, overwrite);
            SetRelativeString(item, "displayName", spec.DisplayName, overwrite);
            SetRelativeString(item, "description", spec.Description, overwrite);
            SetRelativeInt(item, "requiredStage", spec.RequiredStage, overwrite);
            SetRelativeInt(item, "costCredits", spec.CostCredits, overwrite);
            SetRelativeInt(item, "costAlloy", spec.CostAlloy, overwrite);
            SetRelativeInt(item, "costDataCores", spec.CostDataCores, overwrite);
        }

        private static void SetChildInt(SerializedProperty parent, string name, int value, bool force)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null && force)
                property.intValue = value;
        }

        private static string WeaponAssetName(string id)
        {
            if (string.Equals(id, "r7", System.StringComparison.OrdinalIgnoreCase))
                return "R-7.asset";
            if (string.Equals(id, "p9", System.StringComparison.OrdinalIgnoreCase))
                return "P-9.asset";
            if (string.Equals(id, "s12", System.StringComparison.OrdinalIgnoreCase))
                return "S-12.asset";
            if (string.Equals(id, "v4", System.StringComparison.OrdinalIgnoreCase))
                return "V-4.asset";
            return id + ".asset";
        }

        private static void WriteAbility(AbilityData asset, AbilitySpec spec, bool force)
        {
            SerializedObject so = new SerializedObject(asset);
            SetInt(so, "kind", (int)spec.Kind, force);
            SetString(so, "displayName", spec.DisplayName, force);
            SetString(so, "description", spec.Description, force);
            SetFloat(so, "cooldown", spec.Cooldown, force);
            SetFloat(so, "duration", spec.Duration, force);
            SetFloat(so, "radius", spec.Radius, force);
            SetFloat(so, "speed", spec.Speed, force);
            SetFloat(so, "fuseDuration", spec.FuseDuration, force);
            SetFloat(so, "amount", spec.Amount, force);
            SetFloat(so, "secondaryAmount", spec.SecondaryAmount, force);
            SetFloat(so, "tertiaryAmount", spec.TertiaryAmount, force);
            SetFloat(so, "secondaryDuration", spec.SecondaryDuration, force);
            SetFloat(so, "slowFraction", spec.SlowFraction, force);
            SetFloat(so, "reloadMultiplier", spec.ReloadMultiplier, force);
            SetFloat(so, "damageReduction", spec.DamageReduction, force);
            SetFloat(so, "fireRateMultiplier", spec.FireRateMultiplier, force);
            SetFloat(so, "cooldownRecoveryMultiplier", spec.CooldownRecoveryMultiplier, force);
            SetFloat(so, "flatCooldownRefund", spec.FlatCooldownRefund, force);
            SetFloat(so, "headshotBonusMultiplier", spec.HeadshotBonusMultiplier, force);
            SetFloat(so, "adsMoveMultiplier", spec.AdsMoveMultiplier, force);
            SetFloat(so, "shieldDurability", spec.ShieldDurability, force);
            SetFloat(so, "placementDistance", spec.PlacementDistance, force);
            SetFloat(so, "maximumPlacementDistance", spec.MaximumPlacementDistance, force);
            SetFloat(so, "maximumHeightDifference", spec.MaximumHeightDifference, force);
            Commit(so, asset);
        }

        private static void WriteHero(HeroData asset, HeroSpec spec, AbilityData q, AbilityData e, AbilityData x,
            Color accent, bool force)
        {
            SerializedObject so = new SerializedObject(asset);
            SetInt(so, "id", (int)spec.Id, force);
            SetString(so, "displayName", spec.DisplayName, force);
            SetString(so, "role", spec.Role, force);
            SetFloat(so, "maxHealth", spec.MaxHealth, force);
            SetFloat(so, "maxShield", spec.MaxShield, force);
            SetFloat(so, "moveSpeedMultiplier", spec.MoveSpeedMultiplier, force);
            SetString(so, "passiveName", spec.PassiveName, force);
            SetString(so, "passiveDescription", spec.PassiveDescription, force);
            SetFloat(so, "passiveReloadMultiplier", spec.PassiveReloadMultiplier, force);
            SetFloat(so, "passiveFlatCooldownRefund", spec.PassiveFlatCooldownRefund, force);
            SetFloat(so, "passiveKillWindow", spec.PassiveKillWindow, force);
            SetFloat(so, "passiveShieldDelay", spec.PassiveShieldDelay, force);
            SetFloat(so, "passiveShieldRegenPerSecond", spec.PassiveShieldRegenPerSecond, force);
            SetFloat(so, "passiveHealthDelay", spec.PassiveHealthDelay, force);
            SetFloat(so, "passiveHealthRegenPerSecond", spec.PassiveHealthRegenPerSecond, force);
            SerializedProperty color = so.FindProperty("accentColor");
            if (color != null && force)
                color.colorValue = accent;
            SetObject(so, "q", q, force);
            SetObject(so, "e", e, force);
            SetObject(so, "x", x, force);
            Commit(so, asset);
        }

        private static void Commit(SerializedObject so, Object asset)
        {
            if (!so.hasModifiedProperties)
                return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetString(SerializedObject so, string name, string value, bool force)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && (force || string.IsNullOrEmpty(p.stringValue)))
                p.stringValue = value ?? "";
        }

        private static void SetFloat(SerializedObject so, string name, float value, bool force)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && force)
                p.floatValue = value;
        }

        private static void SetInt(SerializedObject so, string name, int value, bool force)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && force)
                p.intValue = value;
        }

        private static void SetBool(SerializedObject so, string name, bool value, bool force)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && force)
                p.boolValue = value;
        }

        private static void SetObject(SerializedObject so, string name, Object value, bool force)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && (force || p.objectReferenceValue == null))
                p.objectReferenceValue = value;
        }

        private static void SetObjectArray(SerializedObject so, string name, Object[] values, bool force)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null || (!force && p.arraySize > 0))
                return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void SetFloatArray(SerializedObject so, string name, float[] values, bool force)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null || (!force && p.arraySize > 0))
                return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).floatValue = values[i];
        }

        private static void SetRelativeString(SerializedProperty parent, string name, string value, bool force)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null && (force || string.IsNullOrEmpty(property.stringValue)))
                property.stringValue = value ?? "";
        }

        private static void SetRelativeFloat(SerializedProperty parent, string name, float value, bool force)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null && force)
                property.floatValue = value;
        }

        private static void SetRelativeInt(SerializedProperty parent, string name, int value, bool force)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null && force)
                property.intValue = value;
        }

        private static void SetRelativeBool(SerializedProperty parent, string name, bool value, bool force)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null && force)
                property.boolValue = value;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = parent.TrimEnd('/') + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
