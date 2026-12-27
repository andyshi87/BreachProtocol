using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BreachProtocol.EditorTools
{
    public sealed class BreachArtPostprocessor : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/Resources/Art/";
        private const string TextureRoot = ArtRoot + "Textures/";
        private const string SpareTextureRoot = ArtRoot + "Spare/Textures/";
        private const string DecalRoot = ArtRoot + "Decals/";
        private const string FxRoot = ArtRoot + "Fx/";
        private const string Mw67WeaponTextureRoot = TextureRoot + "MW67/Weapons/";
        private const string UiRoot = "Assets/Resources/UI/";
        private const string ModelsRoot = "Assets/Resources/Models/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsRoot, StringComparison.OrdinalIgnoreCase))
                return;
            ModelImporter importer = assetImporter as ModelImporter;
            if (!importer)
                return;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            bool animated = IsAnimatedModel(assetPath);
            importer.importAnimation = animated;
            importer.animationType = animated ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.weldVertices = true;
        }

        private static bool IsAnimatedModel(string path)
        {
            string file = Path.GetFileName(path);
            if (file.StartsWith("mw67_enemy_", StringComparison.OrdinalIgnoreCase) ||
                file.StartsWith("mw67_boss_", StringComparison.OrdinalIgnoreCase))
                return true;
            return string.Equals(file, "enemy_assault.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_assault_lod1.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_melee.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_melee_flame.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_melee_frost.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_melee_shock.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_rifleman.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_rifleman_lod1.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_heavy.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "enemy_heavy_lod1.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_breacher.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_breacher_lod1.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_molten_overlord.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_molten_overlord_lod1.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_standard.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_standard_lod1.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_storm_marshal.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_storm_marshal_lod1.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_eclipse_warden.fbx", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "boss_eclipse_warden_lod1.fbx", StringComparison.OrdinalIgnoreCase);
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) && !assetPath.StartsWith(UiRoot))
                return;
            TextureImporter importer = assetImporter as TextureImporter;
            if (!importer)
                return;
            if (assetPath.StartsWith(UiRoot))
            {
                ConfigureUiSprite(importer, assetPath);
                return;
            }
            if (assetPath.StartsWith(FxRoot, StringComparison.OrdinalIgnoreCase))
                ConfigureFxTexture(importer);
            else if (IsDecalPath(assetPath))
                ConfigureDecal(importer);
            else if (IsMw67WeaponMraPath(assetPath))
                ConfigureMw67WeaponMra(importer);
            else if (IsNormalMapPath(assetPath))
                ConfigureNormalMap(importer);
            else if (IsSurfaceTexturePath(assetPath))
                ConfigureSurface(importer);
            else
                ConfigureSprite(importer);
        }

        private void OnPreprocessAudio()
        {
            const string audioRoot = "Assets/Resources/Audio/Generated/";
            if (!assetPath.StartsWith(audioRoot, StringComparison.OrdinalIgnoreCase))
                return;
            AudioImporter importer = assetImporter as AudioImporter;
            if (!importer)
                return;
            bool loop = assetPath.IndexOf("_loop", StringComparison.OrdinalIgnoreCase) >= 0;
            importer.forceToMono = false;
            importer.loadInBackground = loop;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            // 短促音效保留 PCM 保证瞬态；长循环环境音和战斗音乐改用 Vorbis 压缩驻留，降低常驻内存。
            settings.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.preloadAudioData = !loop;
            settings.quality = loop ? 0.7f : 1f;
            importer.defaultSampleSettings = settings;
        }

        internal static void ConfigureUiSprite(TextureImporter importer, string assetPath)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = Path.GetFileName(assetPath).Equals("grid_tile.png", StringComparison.OrdinalIgnoreCase)
                ? TextureWrapMode.Repeat
                : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 1;

            TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = 1024;
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            standalone.format = TextureImporterFormat.Automatic;
            importer.SetPlatformTextureSettings(standalone);

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePixelsPerUnit = 100f;
            settings.spriteBorder = BreachArtImporter.GetUiBorder(assetPath);
            importer.SetTextureSettings(settings);
        }

        internal static bool IsDecalPath(string path)
        {
            return path.StartsWith(DecalRoot, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsNormalMapPath(string path)
        {
            return IsSurfaceTexturePath(path) &&
                   path.EndsWith("_Normal.png", System.StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsMw67WeaponMraPath(string path)
        {
            return path.StartsWith(Mw67WeaponTextureRoot, StringComparison.OrdinalIgnoreCase) &&
                   path.EndsWith("_MRA.png", System.StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsSurfaceTexturePath(string path)
        {
            return path.StartsWith(TextureRoot, StringComparison.OrdinalIgnoreCase) ||
                   path.StartsWith(SpareTextureRoot, StringComparison.OrdinalIgnoreCase);
        }

        internal static void ConfigureSprite(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 1;
            // 明确覆盖桌面平台设置，确保 2048x1152 场景图按 BC7 导入而不是沿用旧的 DXT 覆盖。
            ApplyStandaloneTextureSettings(importer, 2048, TextureImporterCompression.CompressedHQ);

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePixelsPerUnit = 100f;
            importer.SetTextureSettings(settings);
        }

        internal static void ConfigureSurface(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            ApplyStandaloneTextureSettings(importer, 1024, TextureImporterCompression.CompressedHQ);
        }

        internal static void ConfigureNormalMap(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            ApplyStandaloneTextureSettings(importer, 1024, TextureImporterCompression.CompressedHQ);
        }

        internal static void ConfigureMw67WeaponMra(TextureImporter importer)
        {
            // 枪械金属度与光滑度是数据贴图，不能按颜色空间采样；Alpha 里存的是光滑度。
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            ApplyStandaloneTextureSettings(importer, 1024, TextureImporterCompression.CompressedHQ);
        }

        internal static void ConfigureDecal(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            ApplyStandaloneTextureSettings(importer, 1024, TextureImporterCompression.CompressedHQ);
        }

        internal static void ConfigureFxTexture(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 1;
            ApplyStandaloneTextureSettings(importer, 512, TextureImporterCompression.Uncompressed);
        }

        private static void ApplyStandaloneTextureSettings(TextureImporter importer, int maxSize,
            TextureImporterCompression compression)
        {
            importer.maxTextureSize = maxSize;
            importer.textureCompression = compression;
            TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = maxSize;
            standalone.textureCompression = compression;
            standalone.format = TextureImporterFormat.Automatic;
            standalone.compressionQuality = 50;
            importer.SetPlatformTextureSettings(standalone);
        }
    }

    public static class BreachArtImporter
    {
        private const string ArtRoot = "Assets/Resources/Art/";
        private const string UiRoot = "Assets/Resources/UI/";
        private static readonly Dictionary<string, Vector4> UiBorders =
            new Dictionary<string, Vector4>(StringComparer.OrdinalIgnoreCase)
            {
                { "panel_fill", new Vector4(44f, 44f, 44f, 44f) },
                { "panel_outline", new Vector4(44f, 44f, 44f, 44f) },
                { "card_fill", new Vector4(32f, 32f, 32f, 32f) },
                { "card_outline", new Vector4(32f, 32f, 32f, 32f) },
                { "bracket_frame", new Vector4(44f, 44f, 44f, 44f) },
                { "button_fill", new Vector4(24f, 20f, 24f, 20f) },
                { "pill_fill", new Vector4(18f, 18f, 18f, 18f) },
                { "pill_outline", new Vector4(18f, 18f, 18f, 18f) },
                { "bar_track", new Vector4(8f, 8f, 8f, 8f) },
                { "bar_fill", new Vector4(8f, 8f, 8f, 8f) }
            };
        private static readonly string[] PortraitPaths =
        {
            ArtRoot + "Heroes/Pozhen.png",
            ArtRoot + "Heroes/Hunter.png",
            ArtRoot + "Heroes/Fortress.png",
            ArtRoot + "Heroes/Medic.png"
        };
        private static readonly string[] ScenePaths =
        {
            ArtRoot + "Scenes/ArenaKeyart.png",
            ArtRoot + "Scenes/ArenaCombatLanes.png",
            ArtRoot + "Scenes/ArenaPass3Reference.png"
        };
        private static readonly string[] BossPaths =
        {
            ArtRoot + "Bosses/Breacher.png",
            ArtRoot + "Bosses/MoltenOverlord.png",
            ArtRoot + "Bosses/BossStormMarshal.png",
            ArtRoot + "Bosses/EclipseWarden.png"
        };
        private static readonly string[] SpareSpritePaths =
        {
            ArtRoot + "Spare/Scenes/FoundryArena.png",
            ArtRoot + "Spare/Scenes/RailDepotArena.png",
            ArtRoot + "Spare/Scenes/CryoPumpStation.png",
            ArtRoot + "Spare/Scenes/Stage02CoolantPump.png",
            ArtRoot + "Spare/Scenes/Stage03FreightAisles.png",
            ArtRoot + "Spare/Scenes/Stage04ReactorRing.png",
            ArtRoot + "Spare/Scenes/Stage05BreacherGate.png",
            ArtRoot + "Spare/Scenes/Stage06DeepPipeLanes.png",
            ArtRoot + "Spare/Scenes/Stage07ReactorOuterWall.png",
            ArtRoot + "Spare/Scenes/Stage08MagneticDock.png",
            ArtRoot + "Spare/Scenes/Stage09MoltenAntechamber.png",
            ArtRoot + "Spare/Scenes/Stage10MoltenCore.png",
            ArtRoot + "Spare/Scenes/Stage11BrokenRailHub.png",
            ArtRoot + "Spare/Scenes/Stage12CryoPumpRing.png",
            ArtRoot + "Spare/Scenes/Stage13RadarWell.png",
            ArtRoot + "Spare/Scenes/Stage14OuterCommandGallery.png",
            ArtRoot + "Spare/Scenes/Stage15StormCorridor.png",
            ArtRoot + "Spare/Scenes/Stage16SplitBridge.png",
            ArtRoot + "Spare/Scenes/Stage17CornerFoundry.png",
            ArtRoot + "Spare/Scenes/Stage18ServiceTrench.png",
            ArtRoot + "Spare/Scenes/Stage19AegisRing.png",
            ArtRoot + "Spare/Scenes/Stage20EclipseGate.png"
        };
        private static readonly string[] TexturePaths =
        {
            ArtRoot + "Textures/WallDetail.png",
            ArtRoot + "Textures/CargoDetail.png",
            ArtRoot + "Textures/HazardStripes.png",
            ArtRoot + "Textures/GrateDetail.png",
            ArtRoot + "Textures/ArmorPlates.png",
            ArtRoot + "Textures/GunmetalDetail.png",
            ArtRoot + "Textures/BulkheadDetail.png",
            ArtRoot + "Textures/DeckTread.png",
            ArtRoot + "Textures/UndersuitWeave.png",
            ArtRoot + "Textures/RailDepotArena_Screen.png",
            ArtRoot + "Textures/CryoPumpStation_Screen.png",
            ArtRoot + "Textures/FoundryArena_Screen.png"
        };
        private static readonly string[] SpareTexturePaths =
        {
            ArtRoot + "Spare/Textures/ReactorHousing.png",
            ArtRoot + "Spare/Textures/CeilingTruss.png",
            ArtRoot + "Spare/Textures/BunkerConcrete.png",
            ArtRoot + "Spare/Textures/RoofPanel.png",
            ArtRoot + "Spare/Textures/PipeJacket.png",
            ArtRoot + "Spare/Textures/TrenchCover.png",
            ArtRoot + "Spare/Textures/WallLouver.png",
            ArtRoot + "Spare/Textures/SupportPier.png",
            ArtRoot + "Spare/Textures/FloorSlab.png",
            ArtRoot + "Spare/Textures/CoverArmor.png",
            ArtRoot + "Spare/Textures/PlatformDeck.png",
            ArtRoot + "Spare/Textures/ColumnCladding.png",
            ArtRoot + "Spare/Textures/LowerWallPanel.png",
            ArtRoot + "Spare/Textures/BridgeGirder.png",
            ArtRoot + "Spare/Textures/FoundryShell.png",
            ArtRoot + "Spare/Textures/TrenchLiner.png",
            ArtRoot + "Spare/Textures/AegisArmor.png",
            ArtRoot + "Spare/Textures/EclipseArmor.png",
            ArtRoot + "Spare/Textures/BridgeDeckGrip.png",
            ArtRoot + "Spare/Textures/FoundryBasinTile.png",
            ArtRoot + "Spare/Textures/TrenchGrateDeck.png",
            ArtRoot + "Spare/Textures/AegisRingInlay.png",
            ArtRoot + "Spare/Textures/EclipseObsidianTile.png"
        };
        private static readonly string[] NormalTexturePaths =
        {
            ArtRoot + "Textures/WallDetail_Normal.png",
            ArtRoot + "Textures/CargoDetail_Normal.png",
            ArtRoot + "Textures/HazardStripes_Normal.png",
            ArtRoot + "Textures/GrateDetail_Normal.png",
            ArtRoot + "Textures/ArmorPlates_Normal.png",
            ArtRoot + "Textures/GunmetalDetail_Normal.png",
            ArtRoot + "Textures/BulkheadDetail_Normal.png",
            ArtRoot + "Textures/DeckTread_Normal.png",
            ArtRoot + "Textures/UndersuitWeave_Normal.png",
            ArtRoot + "Spare/Textures/ReactorHousing_Normal.png",
            ArtRoot + "Spare/Textures/CeilingTruss_Normal.png",
            ArtRoot + "Spare/Textures/BunkerConcrete_Normal.png",
            ArtRoot + "Spare/Textures/RoofPanel_Normal.png",
            ArtRoot + "Spare/Textures/PipeJacket_Normal.png",
            ArtRoot + "Spare/Textures/TrenchCover_Normal.png",
            ArtRoot + "Spare/Textures/WallLouver_Normal.png",
            ArtRoot + "Spare/Textures/SupportPier_Normal.png",
            ArtRoot + "Spare/Textures/FloorSlab_Normal.png",
            ArtRoot + "Spare/Textures/CoverArmor_Normal.png",
            ArtRoot + "Spare/Textures/PlatformDeck_Normal.png",
            ArtRoot + "Spare/Textures/ColumnCladding_Normal.png",
            ArtRoot + "Spare/Textures/LowerWallPanel_Normal.png",
            ArtRoot + "Spare/Textures/BridgeGirder_Normal.png",
            ArtRoot + "Spare/Textures/FoundryShell_Normal.png",
            ArtRoot + "Spare/Textures/TrenchLiner_Normal.png",
            ArtRoot + "Spare/Textures/AegisArmor_Normal.png",
            ArtRoot + "Spare/Textures/EclipseArmor_Normal.png",
            ArtRoot + "Spare/Textures/BridgeDeckGrip_Normal.png",
            ArtRoot + "Spare/Textures/FoundryBasinTile_Normal.png",
            ArtRoot + "Spare/Textures/TrenchGrateDeck_Normal.png",
            ArtRoot + "Spare/Textures/AegisRingInlay_Normal.png",
            ArtRoot + "Spare/Textures/EclipseObsidianTile_Normal.png"
        };
        private static readonly string[] DecalPaths =
        {
            ArtRoot + "Decals/decal_maintenance.png",
            ArtRoot + "Decals/decal_reactor_warning.png",
            ArtRoot + "Decals/decal_route_arrow.png",
            ArtRoot + "Decals/decal_cargo_mark.png",
            ArtRoot + "Decals/decal_access_chevrons.png"
        };
        private static readonly string[] FxPaths =
        {
            ArtRoot + "Fx/SoftParticle.png",
            ArtRoot + "Fx/LightShaft.png",
            ArtRoot + "Fx/PuddleMask.png"
        };

        public static IReadOnlyList<string> AllPaths
        {
            get
            {
                List<string> paths = new List<string>(PortraitPaths.Length + ScenePaths.Length + BossPaths.Length +
                                                       SpareSpritePaths.Length + TexturePaths.Length +
                                                       SpareTexturePaths.Length + NormalTexturePaths.Length + 64);
                paths.AddRange(PortraitPaths);
                paths.AddRange(ScenePaths);
                paths.AddRange(BossPaths);
                paths.AddRange(SpareSpritePaths);
                paths.AddRange(TexturePaths);
                paths.AddRange(SpareTexturePaths);
                paths.AddRange(NormalTexturePaths);
                paths.AddRange(DecalPaths);
                paths.AddRange(FxPaths);
                if (Directory.Exists(UiRoot))
                {
                    string[] uiFiles = Directory.GetFiles(UiRoot, "*.png", SearchOption.TopDirectoryOnly);
                    Array.Sort(uiFiles, StringComparer.Ordinal);
                    for (int i = 0; i < uiFiles.Length; i++)
                        paths.Add(uiFiles[i].Replace('\\', '/'));
                }
                return paths;
            }
        }

        internal static Vector4 GetUiBorder(string path)
        {
            string key = Path.GetFileNameWithoutExtension(path);
            return UiBorders.TryGetValue(key, out Vector4 border) ? border : Vector4.zero;
        }

        [MenuItem("破阵协议/重新导入美术资源设置")]
        public static void ApplyAll()
        {
            int imported = 0;
            foreach (string path in AllPaths)
            {
                if (!File.Exists(path))
                {
                    Debug.LogWarning("破阵协议：缺少美术资源 " + path);
                    continue;
                }
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;
                if (path.StartsWith(UiRoot))
                    BreachArtPostprocessor.ConfigureUiSprite(importer, path);
                else if (BreachArtPostprocessor.IsDecalPath(path))
                    BreachArtPostprocessor.ConfigureDecal(importer);
                else if (BreachArtPostprocessor.IsNormalMapPath(path))
                    BreachArtPostprocessor.ConfigureNormalMap(importer);
                else if (IsSurfaceTexturePath(path))
                    BreachArtPostprocessor.ConfigureSurface(importer);
                else
                    BreachArtPostprocessor.ConfigureSprite(importer);
                importer.SaveAndReimport();
                imported++;
            }
            const string audioRoot = "Assets/Resources/Audio/Generated";
            if (Directory.Exists(audioRoot))
            {
                string[] audioFiles = Directory.GetFiles(audioRoot, "*.wav");
                Array.Sort(audioFiles, StringComparer.Ordinal);
                for (int i = 0; i < audioFiles.Length; i++)
                    AssetDatabase.ImportAsset(audioFiles[i].Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("破阵协议：已应用 " + imported + " 张美术与界面资源的 Sprite、九宫格与表面贴图导入设置。");
        }

        internal static bool NeedsApply()
        {
            foreach (string path in AllPaths)
            {
                if (!File.Exists(path))
                    continue;
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (path.StartsWith(UiRoot))
                {
                    if (importer == null ||
                        importer.textureType != TextureImporterType.Sprite ||
                        importer.mipmapEnabled ||
                        importer.textureCompression != TextureImporterCompression.Uncompressed ||
                        !importer.alphaIsTransparency)
                        return true;
                    continue;
                }
                bool normal = BreachArtPostprocessor.IsNormalMapPath(path);
                bool decal = BreachArtPostprocessor.IsDecalPath(path);
                bool surface = IsSurfaceTexturePath(path) && !normal;
                if (importer == null)
                    return true;
                if (decal)
                {
                    TextureImporterPlatformSettings defaults = importer.GetDefaultPlatformTextureSettings();
                    TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
                    if (importer.textureType != TextureImporterType.Default ||
                        !importer.sRGBTexture ||
                        !importer.alphaIsTransparency ||
                        importer.alphaSource != TextureImporterAlphaSource.FromInput ||
                        !importer.mipmapEnabled ||
                        importer.wrapMode != TextureWrapMode.Clamp ||
                        defaults.maxTextureSize != 1024 ||
                        defaults.textureCompression != TextureImporterCompression.CompressedHQ ||
                        !standalone.overridden ||
                        standalone.maxTextureSize != 1024 ||
                        standalone.textureCompression != TextureImporterCompression.CompressedHQ)
                        return true;
                }
                else if (normal)
                {
                    TextureImporterPlatformSettings defaults = importer.GetDefaultPlatformTextureSettings();
                    TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
                    if (importer.textureType != TextureImporterType.NormalMap ||
                        importer.sRGBTexture ||
                        defaults.maxTextureSize != 1024 ||
                        defaults.textureCompression != TextureImporterCompression.CompressedHQ ||
                        !standalone.overridden ||
                        standalone.maxTextureSize != 1024 ||
                        standalone.textureCompression != TextureImporterCompression.CompressedHQ ||
                        !importer.mipmapEnabled ||
                        importer.wrapMode != TextureWrapMode.Repeat ||
                        importer.anisoLevel != 4)
                        return true;
                }
                else if (surface)
                {
                    TextureImporterPlatformSettings defaults = importer.GetDefaultPlatformTextureSettings();
                    TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
                    if (importer.textureType != TextureImporterType.Default ||
                        defaults.maxTextureSize != 1024 ||
                        defaults.textureCompression != TextureImporterCompression.CompressedHQ ||
                        !standalone.overridden ||
                        standalone.maxTextureSize != 1024 ||
                        standalone.textureCompression != TextureImporterCompression.CompressedHQ ||
                        !importer.mipmapEnabled ||
                        importer.wrapMode != TextureWrapMode.Repeat ||
                        importer.anisoLevel != 4)
                        return true;
                }
                else if (importer.textureType != TextureImporterType.Sprite ||
                         importer.spriteImportMode != SpriteImportMode.Single ||
                         importer.maxTextureSize != 2048 ||
                         importer.textureCompression != TextureImporterCompression.CompressedHQ ||
                         importer.mipmapEnabled ||
                         importer.npotScale != TextureImporterNPOTScale.None ||
                         !IsStandaloneCompressedHq(importer, 2048))
                {
                    return true;
                }
            }
            if (AudioNeedsApply())
                return true;
            return false;
        }

        private static bool AudioNeedsApply()
        {
            const string audioRoot = "Assets/Resources/Audio/Generated";
            if (!Directory.Exists(audioRoot))
                return false;
            string[] files = Directory.GetFiles(audioRoot, "*.wav");
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (!importer)
                    return true;
                bool loop = path.IndexOf("_loop", StringComparison.OrdinalIgnoreCase) >= 0;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (loop)
                {
                    if (settings.loadType != AudioClipLoadType.CompressedInMemory ||
                        settings.compressionFormat != AudioCompressionFormat.Vorbis ||
                        settings.preloadAudioData)
                        return true;
                }
                else if (settings.loadType != AudioClipLoadType.DecompressOnLoad ||
                         settings.compressionFormat != AudioCompressionFormat.PCM)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsStandaloneCompressedHq(TextureImporter importer, int maxSize)
        {
            TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
            return standalone.overridden &&
                   standalone.maxTextureSize == maxSize &&
                   standalone.textureCompression == TextureImporterCompression.CompressedHQ;
        }

        internal static bool IsSurfaceTexturePath(string path)
        {
            return BreachArtPostprocessor.IsSurfaceTexturePath(path);
        }

        internal static bool IsDecalPath(string path)
        {
            return BreachArtPostprocessor.IsDecalPath(path);
        }
    }

    [InitializeOnLoad]
    public static class BreachArtImportBootstrap
    {
        static BreachArtImportBootstrap()
        {
            EditorApplication.delayCall += ApplyIfNeeded;
        }

        private static void ApplyIfNeeded()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (BreachArtImporter.NeedsApply())
                BreachArtImporter.ApplyAll();
        }
    }
}
