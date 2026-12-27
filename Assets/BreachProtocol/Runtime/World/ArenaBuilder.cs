using System.Collections.Generic;
using BreachProtocol.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    public sealed class ArenaLayout
    {
        public Transform GeometryRoot;
        public NavMeshSurface Surface;
        public readonly List<Vector3> EnemySpawns = new List<Vector3>(8);
        public readonly List<Vector3> MedicalPickups = new List<Vector3>(4);
        public readonly List<Vector3> AmmoPickups = new List<Vector3>(4);
        public readonly List<Vector3> WeaponPickups = new List<Vector3>(2);
        public readonly List<Vector3> RailPickups = new List<Vector3>(2);
        public Vector3 PlayerStart;
        public StageLayoutVariant Variant;
        public Vector3 StageDevicePosition;
        public bool HasStageDevice;
        public int StaticBatchCombinedRenderers;
        public int StaticBatchCount;
    }

    public static partial class ArenaBuilder
    {
        private static readonly Color FloorColor = new Color(0.36f, 0.38f, 0.36f);
        private static readonly Color PlatformColor = new Color(0.27f, 0.30f, 0.28f);
        private static readonly Color RampColor = new Color(0.37f, 0.39f, 0.36f);
        private static readonly Color CoverColor = new Color(0.34f, 0.36f, 0.33f);
        private static readonly Color WallColor = new Color(0.25f, 0.27f, 0.24f);
        private static readonly Color AccentColor = new Color(0.95f, 0.42f, 0.12f);
        private static readonly Color CoolColor = new Color(0.40f, 0.64f, 0.57f);
        private static readonly Color SteelTrimColor = new Color(0.18f, 0.20f, 0.18f);
        private static readonly Color WarmDeckColor = new Color(0.44f, 0.34f, 0.22f);
        private static Material s_Skybox;

        public static ArenaLayout Build(Transform parent, StageSpec stage = null)
        {
            StageLayoutVariant variant = stage != null ? stage.LayoutVariant : StageLayoutVariant.Standard;
            bool landmarkLayout = IsLandmarkLayout(variant);
            ArenaSkeletonKind skeleton = CampaignRules.ResolveSkeleton(
                stage != null ? stage.Skeleton : ArenaSkeletonKind.LegacyCenter, variant);
            bool skeletonLayout = !landmarkLayout && skeleton != ArenaSkeletonKind.LegacyCenter;
            string rootTitle = skeletonLayout ? SkeletonLabelFor(skeleton) : VariantLabel(variant);
            GameObject root = new GameObject("54×45米工业场地 · " + rootTitle);
            root.transform.SetParent(parent, false);
            root.transform.localScale = new Vector3(GameRules.ArenaScaleX, 1f, GameRules.ArenaScaleZ);
            ArenaLayout layout = new ArenaLayout { GeometryRoot = root.transform, Variant = variant };

            WorldFactory.Cube("地面", root.transform, new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 36f),
                FloorMaterial());
            if (!landmarkLayout)
            {
                BuildFloorDetails(root.transform);
                BuildFloorArt(root.transform);
                BuildTacticalMarkings(root.transform);
            }
            BuildBoundary(root.transform);
            BuildHallEnvelope(root.transform);
            BuildWallDetails(root.transform);
            BuildWallPanels(root.transform);
            BuildWallScreens(root.transform);
            BuildOverheadStructure(root.transform);
            BuildArchitecturalPolish(root.transform);
            if (landmarkLayout)
            {
                BuildLandmarkFloor(root.transform, variant);
                BuildLandmarkCover(root.transform, variant);
                BuildLandmarkAtmosphere(root.transform, variant);
                BuildStageVariant(root.transform, variant, layout, false);
                BuildLandmarkUpperRoutes(root.transform, variant);
            }
            else if (skeletonLayout)
            {
                Vector3 skeletonDevice;
                BuildSkeletonGeometry(root.transform, stage, layout, out skeletonDevice);
                BuildIndustrialProps(root.transform);
                BuildChannelGates(root.transform);
                BuildSceneDecals(root.transform);
                BuildArtDirectionPass(root.transform);
                BuildAtmospherePass(root.transform);
            }
            else
            {
                BuildCenter(root.transform);
                BuildCover(root.transform);
                BuildIndustrialProps(root.transform);
                BuildChannelGates(root.transform);
                BuildSceneDecals(root.transform);
                BuildArtDirectionPass(root.transform);
                BuildAtmospherePass(root.transform);
                BuildStageVariant(root.transform, variant, layout);
            }
            layout.StaticBatchCombinedRenderers = StaticGeometryBatcher.Batch(root.transform, out int batchCount);
            layout.StaticBatchCount = batchCount;
            BuildLights(root.transform, variant);
            BuildReflectionProbe(root.transform, variant);
            if (!root.GetComponent<ArenaAtmosphere>())
                root.AddComponent<ArenaAtmosphere>();

            layout.PlayerStart = ScalePoint(new Vector3(0f, 0.05f, -15.2f));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(-18f, 0f, 2f)));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(18f, 0f, 2f)));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(-10f, 0f, 15.5f)));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(0f, 0f, 15.8f)));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(10f, 0f, 15.5f)));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(-18f, 0f, 10f)));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(18f, 0f, 10f)));
            layout.EnemySpawns.Add(ScalePoint(new Vector3(0f, 0f, 10f)));

            layout.MedicalPickups.Add(ScalePoint(new Vector3(-8.5f, 0.3f, 1f)));
            layout.MedicalPickups.Add(ScalePoint(new Vector3(8.5f, 0.3f, 7.5f)));
            layout.MedicalPickups.Add(ScalePoint(new Vector3(-15f, 0.3f, -8f)));
            layout.MedicalPickups.Add(ScalePoint(new Vector3(15f, 0.3f, -6.5f)));
            layout.AmmoPickups.Add(ScalePoint(new Vector3(8f, 0.3f, -8f)));
            layout.AmmoPickups.Add(ScalePoint(new Vector3(-8f, 0.3f, -9.5f)));
            layout.AmmoPickups.Add(ScalePoint(new Vector3(15f, 0.3f, 4.5f)));
            layout.AmmoPickups.Add(ScalePoint(new Vector3(-15f, 0.3f, 4.5f)));
            layout.WeaponPickups.Add(ScalePoint(new Vector3(0f, 0.3f, -7.5f)));
            layout.WeaponPickups.Add(ScalePoint(new Vector3(0f, 0.3f, 8.5f)));
            layout.RailPickups.Add(ScalePoint(new Vector3(4.2f, 0.3f, -8.2f)));
            layout.RailPickups.Add(ScalePoint(new Vector3(-4.2f, 0.3f, 8.2f)));
            if (skeletonLayout)
                ApplySkeletonSpawns(layout, skeleton);
            else
                ApplyVariantSpawns(layout, variant);
            if (!skeletonLayout && stage != null && stage.Index == 1 && variant == StageLayoutVariant.Standard)
                ApplyFirstStageSpawns(layout);

            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = Layers.GroundMask;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.12f;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            layout.Surface = surface;
            if (skeletonLayout)
                ValidateSkeletonNavPoints(layout);
            return layout;
        }

        private static string SkeletonLabelFor(ArenaSkeletonKind skeleton)
        {
            switch (skeleton)
            {
                case ArenaSkeletonKind.CrossFireLanes: return "十字泵廊";
                case ArenaSkeletonKind.FreightAisles: return "集装箱货巷";
                case ArenaSkeletonKind.RingPipeGallery: return "外环管廊";
                case ArenaSkeletonKind.LShapeHub: return "L 型装卸台";
                case ArenaSkeletonKind.SunkenTrench: return "下沉检修槽";
                case ArenaSkeletonKind.HighlandCommand: return "高台指挥阵地";
                case ArenaSkeletonKind.GateBastion: return "双角楼门闸";
                case ArenaSkeletonKind.FoundryPit: return "熔核环岛";
                case ArenaSkeletonKind.StormGallery: return "天穹双子廊";
                case ArenaSkeletonKind.MoltenAntechamber: return "熔核十字井廊";
                case ArenaSkeletonKind.CommandGalleryBridge: return "外环双廊连桥";
                case ArenaSkeletonKind.PipeTrenchLane: return "深层双管廊";
                case ArenaSkeletonKind.BrokenRailDepot: return "断轨斜列场";
                case ArenaSkeletonKind.CryoPumpOctagon: return "低温八角井";
                default: return "标准接驳区";
            }
        }

        private static bool IsLandmarkLayout(StageLayoutVariant variant)
        {
            return variant == StageLayoutVariant.SplitBridge ||
                   variant == StageLayoutVariant.CornerFoundry ||
                   variant == StageLayoutVariant.ServiceTrench ||
                   variant == StageLayoutVariant.AegisRing ||
                   variant == StageLayoutVariant.EclipseGate;
        }

        private static string VariantLabel(StageLayoutVariant variant)
        {
            switch (variant)
            {
                case StageLayoutVariant.Crossfire: return "交叉火线";
                case StageLayoutVariant.FreightYard: return "货运堆场";
                case StageLayoutVariant.ReactorRing: return "反应堆环廊";
                case StageLayoutVariant.CommandDeck: return "指挥甲板";
                case StageLayoutVariant.BreacherGate: return "破城门闸";
                case StageLayoutVariant.MoltenCore: return "熔核舱";
                case StageLayoutVariant.StormDeck: return "天穹指挥甲板";
                case StageLayoutVariant.SplitBridge: return "双桥分流";
                case StageLayoutVariant.CornerFoundry: return "四角熔铸";
                case StageLayoutVariant.ServiceTrench: return "检修沟";
                case StageLayoutVariant.AegisRing: return "环形护盾";
                case StageLayoutVariant.EclipseGate: return "星蚀门廊";
                case StageLayoutVariant.TwinLaneDepot: return "双通道货栈";
                case StageLayoutVariant.CoolingTowerYard: return "冷却塔场";
                case StageLayoutVariant.DockPlatform: return "货运站台";
                case StageLayoutVariant.OperationsHub: return "指挥枢纽";
                case StageLayoutVariant.BrokenRailHub: return "断轨枢纽";
                case StageLayoutVariant.CryoPumpRing: return "低温泵环";
                case StageLayoutVariant.RadarWell: return "雷达井";
                case StageLayoutVariant.OuterCommandGallery: return "外环指挥廊";
                case StageLayoutVariant.StormCorridor: return "天穹走廊";
                default: return "标准接驳区";
            }
        }
    }
}
