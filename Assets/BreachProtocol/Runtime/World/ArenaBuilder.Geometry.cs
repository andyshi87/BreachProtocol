using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    public static partial class ArenaBuilder
    {
        private static Vector3 ScalePoint(Vector3 point)
        {
            return new Vector3(point.x * GameRules.ArenaScaleX, point.y, point.z * GameRules.ArenaScaleZ);
        }

        /// <summary>
        /// 测量模型渲染包围盒，在父节点本地空间内等比缩放并居中，使其严格落入以原点为中心的 targetLocalSize 内。
        /// </summary>
        private static void FitModelWithinLocalBox(Transform model, Vector3 targetCenterInParent, Vector3 targetLocalSize)
        {
            if (!model)
                return;
            Transform parent = model.parent;
            if (!parent)
                return;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return;
            Bounds parentSpaceBounds = new Bounds();
            bool initialized = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!r)
                    continue;
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh)
                    continue;
                Bounds meshBounds = filter.sharedMesh.bounds;
                Matrix4x4 toParent = parent.worldToLocalMatrix * r.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 p = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                            (corner & 4) == 0 ? -1f : 1f));
                    Vector3 point = toParent.MultiplyPoint3x4(p);
                    if (!initialized)
                    {
                        parentSpaceBounds = new Bounds(point, Vector3.zero);
                        initialized = true;
                    }
                    else
                        parentSpaceBounds.Encapsulate(point);
                }
            }
            if (!initialized || parentSpaceBounds.size.x < 0.001f || parentSpaceBounds.size.y < 0.001f ||
                parentSpaceBounds.size.z < 0.001f)
                return;
            float scaleFactor = Mathf.Min(targetLocalSize.x / parentSpaceBounds.size.x,
                targetLocalSize.y / parentSpaceBounds.size.y, targetLocalSize.z / parentSpaceBounds.size.z);
            Vector3 pivotInParent = model.localPosition;
            Vector3 offsetFromPivot = parentSpaceBounds.center - pivotInParent;
            model.localScale *= scaleFactor;
            model.localPosition = targetCenterInParent - offsetFromPivot * scaleFactor;
        }

        private static void AttachModelBoxCollider(GameObject model, string colliderName, float sizeShrink = 0.94f)
        {
            if (!model || !model.transform.parent)
                return;
            Bounds localBounds;
            if (!TryComputeModelLocalBounds(model, out localBounds) || localBounds.size.magnitude < 0.05f)
                return;
            GameObject body = new GameObject(colliderName);
            // 碰撞盒放在模型的父节点下，继承与模型相同的旋转，避免非均匀缩放叠加扭曲子盒。
            body.transform.SetParent(model.transform.parent, false);
            body.transform.localPosition = model.transform.localPosition + model.transform.localRotation *
                Vector3.Scale(localBounds.center, model.transform.localScale);
            body.transform.localRotation = model.transform.localRotation;
            body.transform.localScale = Vector3.Scale(localBounds.size * sizeShrink, model.transform.localScale);
            body.layer = Layers.World;
            body.isStatic = true;
            BoxCollider box = body.AddComponent<BoxCollider>();
            box.size = Vector3.one;
        }

        private static bool TryComputeModelLocalBounds(GameObject model, out Bounds result)
        {
            result = new Bounds();
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Matrix4x4 toModel = model.transform.worldToLocalMatrix;
            bool initialized = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshFilter filter = renderers[i] ? renderers[i].GetComponent<MeshFilter>() : null;
                if (!filter || !filter.sharedMesh)
                    continue;
                Bounds meshBounds = filter.sharedMesh.bounds;
                Matrix4x4 matrix = toModel * renderers[i].localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 p = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                            (corner & 4) == 0 ? -1f : 1f));
                    Vector3 point = matrix.MultiplyPoint3x4(p);
                    if (!initialized)
                    {
                        result = new Bounds(point, Vector3.zero);
                        initialized = true;
                    }
                    else
                        result.Encapsulate(point);
                }
            }
            return initialized;
        }

        /// <summary>在指定根节点下创建不可见的 World 层实体碰撞盒（用于门框立柱等局部遮挡物）。</summary>
        private static GameObject SolidColliderBox(Transform parent, string name, Vector3 localPosition,
            Vector3 localSize, Quaternion? localRotation = null)
        {
            GameObject body = new GameObject(name);
            body.transform.SetParent(parent, false);
            body.transform.localPosition = localPosition;
            body.transform.localRotation = localRotation ?? Quaternion.identity;
            body.transform.localScale = localSize;
            body.layer = Layers.World;
            body.isStatic = true;
            BoxCollider box = body.AddComponent<BoxCollider>();
            box.size = Vector3.one;
            return body;
        }

        private static Material FloorMaterial()
        {
            return FloorSlabMaterial(FloorColor, 0.10f);
        }

        private static Material WallMaterial(Color color)
        {
            return WorldFactory.Industrial("Art/Textures/WallDetail", color, 0.125f, 0.30f, 0.46f, 1.0f);
        }

        private static Material BulkheadMaterial(Color color, float tiling = 0.18f)
        {
            return WorldFactory.Industrial("Art/Textures/BulkheadDetail", color, tiling, 0.36f, 0.46f, 1.0f);
        }

        private static Material DeckTreadMaterial(Color color, float tiling = 0.18f)
        {
            return WorldFactory.Industrial("Art/Textures/DeckTread", color, tiling, 0.56f, 0.44f, 1.0f);
        }

        private static Material CargoMaterial(Color color)
        {
            return WorldFactory.Industrial("Art/Textures/CargoDetail", color, 0.21f, 0.34f, 0.45f, 1.0f);
        }

        private static Material GrateMaterial(Color color, float tiling = 0.34f)
        {
            return WorldFactory.Industrial("Art/Textures/GrateDetail", color, tiling, 0.70f, 0.34f, 0.96f);
        }

        private static Material HazardMaterial(float tiling = 0.65f, float glow = 0.08f)
        {
            return WorldFactory.Industrial("Art/Textures/HazardStripes", new Color(1f, 1f, 1f), tiling, 0.28f, 0.40f,
                1f, new Color(1f, 0.42f, 0.08f) * glow, 0.85f);
        }

        private static Material BunkerConcreteMaterial(Color color, float tiling = 0.14f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/BunkerConcrete", color, tiling, 0.26f, 0.36f, 1.0f);
        }

        private static Material RoofPanelMaterial(Color color, float tiling = 0.13f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/RoofPanel", color, tiling, 0.52f, 0.42f, 1.0f);
        }

        private static Material CeilingTrussMaterial(Color color, float tiling = 0.12f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/CeilingTruss", color, tiling, 0.46f, 0.40f, 1.0f);
        }

        private static Material ReactorHousingMaterial(Color color, float tiling = 0.34f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/ReactorHousing", color, tiling, 0.48f, 0.43f, 1.0f);
        }

        private static Material PipeJacketMaterial(Color color, float tiling = 0.32f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/PipeJacket", color, tiling, 0.62f, 0.46f, 1.0f);
        }

        private static Material TrenchCoverMaterial(Color color, float tiling = 0.26f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/TrenchCover", color, tiling, 0.66f, 0.43f, 1.0f);
        }

        private static Material WallLouverMaterial(Color color, float tiling = 0.30f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/WallLouver", color, tiling, 0.42f, 0.38f, 1.0f);
        }

        private static Material SupportPierMaterial(Color color, float tiling = 0.24f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/SupportPier", color, tiling, 0.20f, 0.31f, 1.0f);
        }

        private static Material FloorSlabMaterial(Color color, float tiling = 0.10f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/FloorSlab", color, tiling, 0.10f, 0.18f, 1.0f);
        }

        private static Material CoverArmorMaterial(Color color, float tiling = 0.24f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/CoverArmor", color, tiling, 0.46f, 0.42f, 1.0f);
        }

        private static Material PlatformDeckMaterial(Color color, float tiling = 0.22f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/PlatformDeck", color, tiling, 0.24f, 0.28f, 1.0f);
        }

        private static Material ColumnCladdingMaterial(Color color, float tiling = 0.28f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/ColumnCladding", color, tiling, 0.48f, 0.42f, 1.0f);
        }

        private static Material LowerWallPanelMaterial(Color color, float tiling = 0.14f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/LowerWallPanel", color, tiling, 0.34f, 0.39f, 1.0f);
        }

        private static Material BridgeGirderMaterial(Color color, float tiling = 0.26f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/BridgeGirder", color, tiling, 0.52f, 0.43f, 1.0f);
        }

        private static Material FoundryShellMaterial(Color color, float tiling = 0.28f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/FoundryShell", color, tiling, 0.42f, 0.36f, 1.0f);
        }

        private static Material TrenchLinerMaterial(Color color, float tiling = 0.26f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/TrenchLiner", color, tiling, 0.44f, 0.42f, 1.0f);
        }

        private static Material AegisArmorMaterial(Color color, float tiling = 0.30f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/AegisArmor", color, tiling, 0.30f, 0.50f, 1.0f);
        }

        private static Material EclipseArmorMaterial(Color color, float tiling = 0.28f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/EclipseArmor", color, tiling, 0.56f, 0.46f, 1.0f);
        }

        private static Material BridgeDeckMaterial(Color color, float tiling = 0.24f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/BridgeDeckGrip", color, tiling, 0.34f, 0.30f, 1.0f);
        }

        private static Material FoundryBasinMaterial(Color color, float tiling = 0.24f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/FoundryBasinTile", color, tiling, 0.30f, 0.26f, 1.0f);
        }

        private static Material TrenchDeckMaterial(Color color, float tiling = 0.24f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/TrenchGrateDeck", color, tiling, 0.36f, 0.30f, 1.0f);
        }

        private static Material AegisInlayMaterial(Color color, float tiling = 0.26f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/AegisRingInlay", color, tiling, 0.26f, 0.32f, 1.0f);
        }

        private static Material EclipseTileMaterial(Color color, float tiling = 0.24f)
        {
            return WorldFactory.Industrial("Art/Spare/Textures/EclipseObsidianTile", color, tiling, 0.30f, 0.26f, 1.0f);
        }

        private static GameObject IndustrialCube(string name, Transform root, Vector3 position, Vector3 scale,
            Material material, bool shadows = true)
        {
            return WorldFactory.VisualCube(name, root, position, scale, material, shadows);
        }

        private static GameObject BeveledVisual(string name, Transform root, Vector3 position, Vector3 scale,
            Material material, bool shadows = false, Quaternion? rotation = null)
        {
            return WorldFactory.BeveledBox(name, root, position, scale, material, shadows, rotation);
        }

        private static GameObject Deco(Transform root, string name, Vector3 position, Vector3 scale, Color color,
            bool glow = false, bool shadows = false)
        {
            Material material = glow
                ? WorldFactory.Glow(color, 1.15f)
                : WorldFactory.Material(color, 0.35f, 0.42f);
            return WorldFactory.VisualCube(name, root, position, scale, material, shadows);
        }

        private static void BuildFloorDetails(Transform root)
        {
            Color seam = new Color(0.075f, 0.095f, 0.125f);
            for (int i = 0; i < 5; i++)
            {
                float z = -12f + i * 6f;
                Deco(root, "地面接缝横" + i, new Vector3(0f, 0.015f, z), new Vector3(39.4f, 0.02f, 0.055f), seam);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -15f + i * 7.5f;
                Deco(root, "地面接缝纵" + i, new Vector3(x, 0.015f, 0f), new Vector3(0.055f, 0.02f, 35.4f), seam);
            }
            Deco(root, "南侧导引左", new Vector3(-1.35f, 0.018f, -10.6f), new Vector3(0.075f, 0.02f, 5.2f),
                AccentColor, true);
            Deco(root, "南侧导引右", new Vector3(1.35f, 0.018f, -10.6f), new Vector3(0.075f, 0.02f, 5.2f),
                AccentColor, true);
            Deco(root, "西南角警示条", new Vector3(-16.5f, 0.017f, -16.4f), new Vector3(5.2f, 0.02f, 0.22f),
                AccentColor, true);
            Deco(root, "东南角警示条", new Vector3(16.5f, 0.017f, -16.4f), new Vector3(5.2f, 0.02f, 0.22f),
                CoolColor, true);
            Deco(root, "西北角警示条", new Vector3(-16.5f, 0.017f, 16.4f), new Vector3(5.2f, 0.02f, 0.22f),
                CoolColor, true);
            Deco(root, "东北角警示条", new Vector3(16.5f, 0.017f, 16.4f), new Vector3(5.2f, 0.02f, 0.22f),
                AccentColor, true);
        }

        private static void BuildFloorArt(Transform root)
        {
            Material spawnDeck = TrenchCoverMaterial(new Color(0.34f, 0.38f, 0.36f), 0.22f);
            IndustrialCube("南侧出生甲板", root, new Vector3(0f, 0.032f, -14.8f), new Vector3(9.2f, 0.035f, 4.5f),
                spawnDeck, false);

            Material grate = GrateMaterial(new Color(0.40f, 0.43f, 0.40f), 0.38f);
            IndustrialCube("西侧通道钢格栅南", root, new Vector3(-17.2f, 0.035f, -8.5f), new Vector3(2.8f, 0.035f, 6.4f),
                grate, false);
            IndustrialCube("西侧通道钢格栅北", root, new Vector3(-17.2f, 0.035f, 9.0f), new Vector3(2.8f, 0.035f, 6.4f),
                grate, false);
            IndustrialCube("东侧通道钢格栅南", root, new Vector3(17.2f, 0.035f, -8.5f), new Vector3(2.8f, 0.035f, 6.4f),
                grate, false);
            IndustrialCube("东侧通道钢格栅北", root, new Vector3(17.2f, 0.035f, 9.0f), new Vector3(2.8f, 0.035f, 6.4f),
                grate, false);
            IndustrialCube("中轴钢格栅南", root, new Vector3(0f, 0.035f, -10.7f), new Vector3(1.35f, 0.035f, 5.6f),
                grate, false);
            IndustrialCube("中轴钢格栅北", root, new Vector3(0f, 0.035f, 11.2f), new Vector3(2.2f, 0.035f, 3.8f),
                grate, false);

            Material hazard = HazardMaterial(0.82f, 0.05f);
            IndustrialCube("出生区西警示带", root, new Vector3(-4.4f, 0.058f, -14.8f),
                new Vector3(0.34f, 0.018f, 4.25f), hazard, false);
            IndustrialCube("出生区东警示带", root, new Vector3(4.4f, 0.058f, -14.8f),
                new Vector3(0.34f, 0.018f, 4.25f), hazard, false);
            IndustrialCube("西侧路中警示带", root, new Vector3(-17.2f, 0.058f, -4.95f),
                new Vector3(2.8f, 0.018f, 0.34f), hazard, false);
            IndustrialCube("东侧路中警示带", root, new Vector3(17.2f, 0.058f, -4.95f),
                new Vector3(2.8f, 0.018f, 0.34f), hazard, false);
        }

        private static void BuildBoundary(Transform root)
        {
            Material lowerWall = LowerWallPanelMaterial(WallColor, 0.12f);
            WorldFactory.Cube("北墙", root, new Vector3(0f, 2f, 18.5f), new Vector3(42f, 4f, 1f), lowerWall);
            WorldFactory.Cube("南墙", root, new Vector3(0f, 2f, -18.5f), new Vector3(42f, 4f, 1f), lowerWall);
            WorldFactory.Cube("东墙", root, new Vector3(20.5f, 2f, 0f), new Vector3(1f, 4f, 38f), lowerWall);
            WorldFactory.Cube("西墙", root, new Vector3(-20.5f, 2f, 0f), new Vector3(1f, 4f, 38f), lowerWall);
            BuildFallGuard(root);
            WorldFactory.CreatePrimitive(PrimitiveType.Cube, "北侧入口标记", root, new Vector3(0f, 0.02f, 17.4f),
                new Vector3(7f, 0.04f, 0.5f), WorldFactory.Glow(AccentColor, 1.05f), Layers.World, true);
            WorldFactory.CreatePrimitive(PrimitiveType.Cube, "西侧通道标记", root, new Vector3(-19.4f, 0.02f, 2f),
                new Vector3(0.5f, 0.04f, 6f), WorldFactory.Glow(CoolColor, 1.05f), Layers.World, true);
            WorldFactory.CreatePrimitive(PrimitiveType.Cube, "东侧通道标记", root, new Vector3(19.4f, 0.02f, 2f),
                new Vector3(0.5f, 0.04f, 6f), WorldFactory.Glow(AccentColor, 1.05f), Layers.World, true);
        }

        private static void BuildFallGuard(Transform root)
        {
            // 视觉墙体只有四米高，高层路线开放后需要一套同位置的隐形高墙兜住玩家和弹道。
            GameObject guardRoot = new GameObject("边界防坠碰撞");
            guardRoot.transform.SetParent(root, false);
            guardRoot.layer = Layers.World;
            BuildFallGuardBox(guardRoot.transform, new Vector3(0f, 8f, 18.5f), new Vector3(42f, 16f, 1f));
            BuildFallGuardBox(guardRoot.transform, new Vector3(0f, 8f, -18.5f), new Vector3(42f, 16f, 1f));
            BuildFallGuardBox(guardRoot.transform, new Vector3(20.5f, 8f, 0f), new Vector3(1f, 16f, 38f));
            BuildFallGuardBox(guardRoot.transform, new Vector3(-20.5f, 8f, 0f), new Vector3(1f, 16f, 38f));
        }

        private static void BuildFallGuardBox(Transform parent, Vector3 localPosition, Vector3 localSize)
        {
            GameObject wall = new GameObject("防坠碰撞体");
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPosition;
            wall.layer = Layers.World;
            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.size = localSize;
        }

        private static void BuildHallEnvelope(Transform root)
        {
            Material upperWall = BunkerConcreteMaterial(new Color(0.22f, 0.27f, 0.29f), 0.10f);
            Material upperPanelA = BunkerConcreteMaterial(new Color(0.27f, 0.32f, 0.34f), 0.14f);
            Material upperPanelB = BunkerConcreteMaterial(new Color(0.23f, 0.28f, 0.30f), 0.13f);
            Material roof = RoofPanelMaterial(new Color(0.15f, 0.19f, 0.21f), 0.12f);
            Material steel = ReactorHousingMaterial(new Color(0.27f, 0.31f, 0.31f), 0.18f);
            Material trussLiner = CeilingTrussMaterial(new Color(0.18f, 0.22f, 0.23f), 0.10f);
            Material darkSteel = WallMaterial(new Color(0.065f, 0.085f, 0.095f));
            Material hazard = HazardMaterial(0.45f, 0.02f);
            Material coolGlow = WorldFactory.Glow(new Color(0.40f, 0.72f, 0.86f), 1.18f);
            Material warmGlow = WorldFactory.Glow(AccentColor, 1.10f);

            // 上半部墙体把开放天空收成高挑厂房，仍不参与碰撞、寻路和射击判定。
            IndustrialCube("北墙上半部", root, new Vector3(0f, 6.25f, 18.5f), new Vector3(42f, 4.5f, 0.90f),
                upperWall, false);
            IndustrialCube("南墙上半部", root, new Vector3(0f, 6.25f, -18.5f), new Vector3(42f, 4.5f, 0.90f),
                upperWall, false);
            IndustrialCube("东墙上半部", root, new Vector3(20.5f, 6.25f, 0f), new Vector3(0.90f, 4.5f, 38f),
                upperWall, false);
            IndustrialCube("西墙上半部", root, new Vector3(-20.5f, 6.25f, 0f), new Vector3(0.90f, 4.5f, 38f),
                upperWall, false);

            float[] longCenters = { -16f, -8f, 0f, 8f, 16f };
            for (int i = 0; i < longCenters.Length; i++)
            {
                float x = longCenters[i];
                Material panel = i % 2 == 0 ? upperPanelA : upperPanelB;
                IndustrialCube("北墙上层嵌板" + i, root, new Vector3(x, 6.20f, 18.01f),
                    new Vector3(7.2f, 3.15f, 0.10f), panel, false);
                IndustrialCube("南墙上层嵌板" + i, root, new Vector3(x, 6.20f, -18.01f),
                    new Vector3(7.2f, 3.15f, 0.10f), panel, false);
            }

            float[] sideCenters = { -12f, -4f, 4f, 12f };
            for (int i = 0; i < sideCenters.Length; i++)
            {
                float z = sideCenters[i];
                Material panel = i % 2 == 0 ? upperPanelB : upperPanelA;
                IndustrialCube("东墙上层嵌板" + i, root, new Vector3(20.01f, 6.20f, z),
                    new Vector3(0.10f, 3.15f, 7.2f), panel, false);
                IndustrialCube("西墙上层嵌板" + i, root, new Vector3(-20.01f, 6.20f, z),
                    new Vector3(0.10f, 3.15f, 7.2f), panel, false);
            }

            IndustrialCube("北墙高位压条", root, new Vector3(0f, 4.34f, 17.94f),
                new Vector3(40.8f, 0.20f, 0.18f), steel, false);
            IndustrialCube("南墙高位压条", root, new Vector3(0f, 4.34f, -17.94f),
                new Vector3(40.8f, 0.20f, 0.18f), steel, false);
            IndustrialCube("东墙高位压条", root, new Vector3(19.94f, 4.34f, 0f),
                new Vector3(0.18f, 0.20f, 36.8f), steel, false);
            IndustrialCube("西墙高位压条", root, new Vector3(-19.94f, 4.34f, 0f),
                new Vector3(0.18f, 0.20f, 36.8f), steel, false);

            IndustrialCube("北墙高位警示带", root, new Vector3(0f, 4.48f, 17.88f),
                new Vector3(39.6f, 0.18f, 0.12f), hazard, false);
            IndustrialCube("南墙高位警示带", root, new Vector3(0f, 4.48f, -17.88f),
                new Vector3(39.6f, 0.18f, 0.12f), hazard, false);
            IndustrialCube("东墙高位警示带", root, new Vector3(19.88f, 4.48f, 0f),
                new Vector3(0.12f, 0.18f, 35.6f), hazard, false);
            IndustrialCube("西墙高位警示带", root, new Vector3(-19.88f, 4.48f, 0f),
                new Vector3(0.12f, 0.18f, 35.6f), hazard, false);

            float[] pillarX = { -19.35f, -9.6f, 0f, 9.6f, 19.35f };
            for (int i = 0; i < pillarX.Length; i++)
            {
                IndustrialCube("北墙高位壁柱" + i, root, new Vector3(pillarX[i], 6.28f, 17.88f),
                    new Vector3(0.36f, 4.40f, 0.28f), steel, false);
                IndustrialCube("南墙高位壁柱" + i, root, new Vector3(pillarX[i], 6.28f, -17.88f),
                    new Vector3(0.36f, 4.40f, 0.28f), steel, false);
            }
            float[] pillarZ = { -17.3f, -8.8f, 0f, 8.8f, 17.3f };
            for (int i = 0; i < pillarZ.Length; i++)
            {
                IndustrialCube("东墙高位壁柱" + i, root, new Vector3(19.88f, 6.28f, pillarZ[i]),
                    new Vector3(0.28f, 4.40f, 0.36f), steel, false);
                IndustrialCube("西墙高位壁柱" + i, root, new Vector3(-19.88f, 6.28f, pillarZ[i]),
                    new Vector3(0.28f, 4.40f, 0.36f), steel, false);
            }

            IndustrialCube("北墙顶部冷光灯槽", root, new Vector3(0f, 8.28f, 17.86f),
                new Vector3(31.5f, 0.07f, 0.10f), coolGlow, false);
            IndustrialCube("南墙顶部暖光灯槽", root, new Vector3(0f, 8.28f, -17.86f),
                new Vector3(31.5f, 0.07f, 0.10f), warmGlow, false);
            IndustrialCube("东墙顶部冷光灯槽", root, new Vector3(19.86f, 8.28f, 0f),
                new Vector3(0.10f, 0.07f, 28.5f), coolGlow, false);
            IndustrialCube("西墙顶部暖光灯槽", root, new Vector3(-19.86f, 8.28f, 0f),
                new Vector3(0.10f, 0.07f, 28.5f), warmGlow, false);

            // 两侧屋面压住空旷天空，中央保留一条天窗，让场地仍有足够的亮度和方向感。
            for (int side = -1; side <= 1; side += 2)
            {
                IndustrialCube("侧翼屋面板" + side, root, new Vector3(side * 13.25f, 8.76f, 0f),
                    new Vector3(13.2f, 0.22f, 37.4f), roof, false);
                for (int i = 0; i < 4; i++)
                {
                    IndustrialCube("屋面桁架衬板" + side + "_" + i, root,
                        new Vector3(side * 13.25f, 8.62f, -13.5f + i * 9f),
                        new Vector3(11.8f, 0.035f, 7.6f), trussLiner, false);
                }
                float[] ribX = { 7.0f, 13.0f, 19.0f };
                for (int i = 0; i < ribX.Length; i++)
                {
                    IndustrialCube("屋面纵肋" + side + "_" + i, root,
                        new Vector3(side * ribX[i], 8.56f, 0f),
                        new Vector3(0.15f, 0.16f, 36.8f), steel, false);
                }
                float[] crossZ = { -12f, 0f, 12f };
                for (int i = 0; i < crossZ.Length; i++)
                {
                    IndustrialCube("屋面横肋" + side + "_" + i, root,
                        new Vector3(side * 13.25f, 8.55f, crossZ[i]),
                        new Vector3(13.2f, 0.14f, 0.16f), darkSteel, false);
                }
                IndustrialCube("天窗边梁" + side, root, new Vector3(side * 6.35f, 8.47f, 0f),
                    new Vector3(0.20f, 0.20f, 37.0f), steel, false);
                IndustrialCube("天窗灯槽" + side, root, new Vector3(side * 6.08f, 8.32f, 0f),
                    new Vector3(0.08f, 0.06f, 35.8f), coolGlow, false);
            }
            float[] skylightBars = { -12f, 0f, 12f };
            for (int i = 0; i < skylightBars.Length; i++)
            {
                IndustrialCube("天窗横梁" + i, root, new Vector3(0f, 8.47f, skylightBars[i]),
                    new Vector3(12.7f, 0.14f, 0.18f), steel, false);
            }
            WorldFactory.VisualCube("天窗冷色玻璃", root, new Vector3(0f, 8.46f, 0f),
                new Vector3(12.2f, 0.04f, 36.2f),
                WorldFactory.Transparent(new Color(0.34f, 0.58f, 0.72f), 0.075f, 0f), false);

            // 高位管线和电缆把墙顶与屋架连起来，增加工业设施的纵深层次。
            Material pipe = PipeJacketMaterial(new Color(0.24f, 0.31f, 0.31f), 0.30f);
            Material pipeDark = PipeJacketMaterial(new Color(0.075f, 0.095f, 0.10f), 0.38f);
            Material flange = ReactorHousingMaterial(new Color(0.29f, 0.32f, 0.30f), 0.34f);
            float[] pipeHeights = { 5.22f, 5.78f };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < pipeHeights.Length; i++)
                {
                    float radius = i == 0 ? 0.15f : 0.12f;
                    WorldFactory.Visual(PrimitiveType.Cylinder, "南北高位主管" + side + "_" + i, root,
                        new Vector3(0f, pipeHeights[i], side * 17.70f),
                        new Vector3(radius, 19.2f, radius), pipe, false,
                        Quaternion.Euler(0f, 0f, 90f));
                    WorldFactory.Visual(PrimitiveType.Cylinder, "东西高位主管" + side + "_" + i, root,
                        new Vector3(side * 19.70f, pipeHeights[i], 0f),
                        new Vector3(radius, 17.0f, radius), pipe, false,
                        Quaternion.Euler(90f, 0f, 0f));
                }
                WorldFactory.Visual(PrimitiveType.Cylinder, "南北高位细管" + side, root,
                    new Vector3(0f, 6.48f, side * 17.66f),
                    new Vector3(0.075f, 19.0f, 0.075f), pipeDark, false,
                    Quaternion.Euler(0f, 0f, 90f));
                WorldFactory.Visual(PrimitiveType.Cylinder, "东西高位细管" + side, root,
                    new Vector3(side * 19.66f, 6.48f, 0f),
                    new Vector3(0.075f, 16.8f, 0.075f), pipeDark, false,
                    Quaternion.Euler(90f, 0f, 0f));

                float[] flangeX = { -15f, -5f, 5f, 15f };
                for (int i = 0; i < flangeX.Length; i++)
                {
                    WorldFactory.Visual(PrimitiveType.Cylinder, "南北管法兰" + side + "_" + i, root,
                        new Vector3(flangeX[i], 5.50f, side * 17.70f),
                        new Vector3(0.20f, 0.10f, 0.20f), flange, false,
                        Quaternion.Euler(0f, 0f, 90f));
                }
                float[] flangeZ = { -12f, -4f, 4f, 12f };
                for (int i = 0; i < flangeZ.Length; i++)
                {
                    WorldFactory.Visual(PrimitiveType.Cylinder, "东西管法兰" + side + "_" + i, root,
                        new Vector3(side * 19.70f, 5.50f, flangeZ[i]),
                        new Vector3(0.20f, 0.10f, 0.20f), flange, false,
                        Quaternion.Euler(90f, 0f, 0f));
                }

                float dropZ = side * 14.6f;
                WorldFactory.Visual(PrimitiveType.Cylinder, "高位垂直落管" + side, root,
                    new Vector3(side * 19.35f, 6.25f, dropZ),
                    new Vector3(0.13f, 1.95f, 0.13f), pipe, false);
                WorldFactory.Visual(PrimitiveType.Sphere, "高位落管弯头" + side, root,
                    new Vector3(side * 19.35f, 4.36f, dropZ),
                    Vector3.one * 0.32f, flange, false);

                for (int i = 0; i < 3; i++)
                {
                    IndustrialCube("南北高位电缆" + side + "_" + i, root,
                        new Vector3(0f, 7.16f + i * 0.07f, side * 17.42f),
                        new Vector3(39.2f, 0.035f, 0.035f), pipeDark, false);
                    IndustrialCube("东西高位电缆" + side + "_" + i, root,
                        new Vector3(side * 19.42f, 7.16f + i * 0.07f, 0f),
                        new Vector3(0.035f, 0.035f, 35.2f), pipeDark, false);
                }
            }
        }

        private static void BuildWallScreens(Transform root)
        {
            AddWallScreen(root, "北墙战术沙盘屏", "Art/Textures/RailDepotArena_Screen",
                new Vector3(0f, 6.15f, 17.90f), new Vector2(7.4f, 3.55f), Quaternion.identity,
                new Color(0.42f, 0.78f, 0.92f));
            AddWallScreen(root, "东墙冷却站态势屏", "Art/Textures/CryoPumpStation_Screen",
                new Vector3(19.90f, 6.05f, 0f), new Vector2(6.0f, 3.1f), Quaternion.Euler(0f, 90f, 0f),
                new Color(0.38f, 0.76f, 0.90f));
            AddWallScreen(root, "西墙熔铸区态势屏", "Art/Textures/FoundryArena_Screen",
                new Vector3(-19.90f, 6.05f, 0f), new Vector2(6.0f, 3.1f), Quaternion.Euler(0f, -90f, 0f),
                new Color(0.95f, 0.58f, 0.30f));
        }

        private static void AddWallScreen(Transform root, string name, string resourcePath, Vector3 center,
            Vector2 size, Quaternion rotation, Color accent)
        {
            Material frame = WallMaterial(new Color(0.055f, 0.075f, 0.085f));
            Material glow = WorldFactory.Glow(accent, 1.18f);
            Material screen = WorldFactory.Screen(resourcePath, 0.46f);
            GameObject group = new GameObject(name);
            group.transform.SetParent(root, false);
            group.transform.localPosition = center;
            group.transform.localRotation = rotation;
            WorldFactory.Visual(PrimitiveType.Quad, name + "画面", group.transform, Vector3.zero,
                new Vector3(size.x, size.y, 1f), screen, false);

            float front = -0.055f;
            WorldFactory.VisualCube(name + "上框", group.transform,
                new Vector3(0f, size.y * 0.5f + 0.13f, front),
                new Vector3(size.x + 0.56f, 0.20f, 0.16f), frame, false);
            WorldFactory.VisualCube(name + "下框", group.transform,
                new Vector3(0f, -size.y * 0.5f - 0.13f, front),
                new Vector3(size.x + 0.56f, 0.20f, 0.16f), frame, false);
            WorldFactory.VisualCube(name + "左框", group.transform,
                new Vector3(-size.x * 0.5f - 0.13f, 0f, front),
                new Vector3(0.20f, size.y + 0.46f, 0.16f), frame, false);
            WorldFactory.VisualCube(name + "右框", group.transform,
                new Vector3(size.x * 0.5f + 0.13f, 0f, front),
                new Vector3(0.20f, size.y + 0.46f, 0.16f), frame, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    WorldFactory.VisualCube(name + "角灯" + sx + "_" + sy, group.transform,
                        new Vector3(sx * (size.x * 0.5f + 0.02f), sy * (size.y * 0.5f + 0.02f), front - 0.03f),
                        new Vector3(0.36f, 0.07f, 0.06f), glow, false);
                }
            }
            WorldFactory.VisualCube(name + "状态条左", group.transform,
                new Vector3(-size.x * 0.5f + 0.85f, -size.y * 0.5f - 0.31f, front - 0.02f),
                new Vector3(0.90f, 0.055f, 0.06f), glow, false);
            WorldFactory.VisualCube(name + "状态条右", group.transform,
                new Vector3(size.x * 0.5f - 0.55f, -size.y * 0.5f - 0.31f, front - 0.02f),
                new Vector3(0.35f, 0.055f, 0.06f), glow, false);
        }

        private static void BuildAtmospherePass(Transform root)
        {
            Material puddle = WorldFactory.WetSurface("Art/Fx/PuddleMask",
                new Color(0.20f, 0.25f, 0.28f), 0.34f, 0.94f);
            Vector3[] puddlePositions =
            {
                new Vector3(-13.2f, 0.052f, -10.8f),
                new Vector3(13.4f, 0.052f, -9.0f),
                new Vector3(-14.2f, 0.052f, 3.6f),
                new Vector3(14.8f, 0.052f, 6.8f),
                new Vector3(-10.4f, 0.052f, 12.0f),
                new Vector3(10.6f, 0.052f, -12.6f),
                new Vector3(-17.2f, 0.052f, -2.5f),
                new Vector3(17.2f, 0.052f, 1.0f)
            };
            Vector2[] puddleSizes =
            {
                new Vector2(5.4f, 2.6f),
                new Vector2(5.0f, 2.4f),
                new Vector2(4.8f, 2.2f),
                new Vector2(5.6f, 2.6f),
                new Vector2(4.2f, 2.0f),
                new Vector2(4.6f, 2.0f),
                new Vector2(3.4f, 1.8f),
                new Vector2(3.4f, 1.8f)
            };
            Quaternion floorRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < puddlePositions.Length; i++)
            {
                WorldFactory.Visual(PrimitiveType.Quad, "地面积水" + i, root, puddlePositions[i],
                    new Vector3(puddleSizes[i].x, puddleSizes[i].y, 1f), puddle, false, floorRotation);
            }

            Material coolShaft = WorldFactory.LightShaft("Art/Fx/LightShaft",
                new Color(0.60f, 0.82f, 1f), 0.135f);
            Material warmShaft = WorldFactory.LightShaft("Art/Fx/LightShaft",
                new Color(1f, 0.68f, 0.38f), 0.11f);
            Vector3[] shaftPositions =
            {
                new Vector3(0f, 4.35f, -5.5f),
                new Vector3(0f, 4.35f, 6.5f),
                new Vector3(-10.8f, 4.35f, -7.2f),
                new Vector3(10.8f, 4.35f, -7.2f),
                new Vector3(-10.8f, 4.35f, 7.2f),
                new Vector3(10.8f, 4.35f, 7.2f)
            };
            bool[] warmShaftFlags = { false, true, false, false, true, false };
            for (int i = 0; i < shaftPositions.Length; i++)
            {
                Material material = warmShaftFlags[i] ? warmShaft : coolShaft;
                WorldFactory.Visual(PrimitiveType.Quad, "体积光束" + i + "_A", root, shaftPositions[i],
                    new Vector3(3.15f, 5.8f, 1f), material, false);
                WorldFactory.Visual(PrimitiveType.Quad, "体积光束" + i + "_B", root, shaftPositions[i],
                    new Vector3(3.15f, 5.8f, 1f), material, false, Quaternion.Euler(0f, 90f, 0f));
            }
        }

        private static void BuildTacticalMarkings(Transform root)
        {
            Color seam = new Color(0.065f, 0.072f, 0.066f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    float z = -15.4f + i * 4.25f;
                    Deco(root, "分流虚线" + side + "_" + i, new Vector3(side * 4.9f, 0.024f, z),
                        new Vector3(0.08f, 0.018f, 1.65f), seam);
                }
            }

            Material warmPaint = WorldFactory.Material(new Color(0.86f, 0.31f, 0.08f), 0.18f, 0.36f);
            Material coolPaint = WorldFactory.Material(new Color(0.18f, 0.44f, 0.38f), 0.18f, 0.36f);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -8.6f : 8.6f;
                AddFloorChevron(root, "主通道推进箭头南" + i, new Vector3(x, 0.035f, -9.1f), warmPaint,
                    1.45f, true);
                AddFloorChevron(root, "主通道推进箭头北" + i, new Vector3(x, 0.035f, 7.7f), warmPaint,
                    1.45f, true);
            }
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -16.4f : 16.4f;
                AddFloorChevron(root, "侧翼推进箭头南" + i, new Vector3(x, 0.035f, -10.3f), coolPaint,
                    1.15f, true);
                AddFloorChevron(root, "侧翼推进箭头北" + i, new Vector3(x, 0.035f, 8.1f), coolPaint,
                    1.15f, true);
            }
        }

        private static void AddFloorChevron(Transform root, string name, Vector3 center, Material material,
            float size, bool north)
        {
            float direction = north ? 1f : -1f;
            float angle = 37f * direction;
            float offset = size * 0.40f;
            float thickness = Mathf.Max(0.085f, size * 0.075f);
            WorldFactory.VisualCube(name + "左", root, center + new Vector3(-offset, 0f, 0f),
                new Vector3(size, 0.022f, thickness), material, false, Quaternion.Euler(0f, -angle, 0f));
            WorldFactory.VisualCube(name + "右", root, center + new Vector3(offset, 0f, 0f),
                new Vector3(size, 0.022f, thickness), material, false, Quaternion.Euler(0f, angle, 0f));
        }

        private static void BuildWallDetails(Transform root)
        {
            Color trim = new Color(0.10f, 0.11f, 0.10f);
            Color pillar = new Color(0.19f, 0.21f, 0.19f);
            Deco(root, "北墙踢脚", new Vector3(0f, 0.22f, 17.92f), new Vector3(40f, 0.44f, 0.10f), trim);
            Deco(root, "南墙踢脚", new Vector3(0f, 0.22f, -17.92f), new Vector3(40f, 0.44f, 0.10f), trim);
            Deco(root, "东墙踢脚", new Vector3(19.92f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 36f), trim);
            Deco(root, "西墙踢脚", new Vector3(-19.92f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 36f), trim);

            float[] xColumns = { -16f, -8f, 0f, 8f, 16f };
            for (int i = 0; i < xColumns.Length; i++)
            {
                float x = xColumns[i];
                Deco(root, "北墙壁柱" + i, new Vector3(x, 2f, 17.86f), new Vector3(0.42f, 4f, 0.26f), pillar);
                Deco(root, "南墙壁柱" + i, new Vector3(x, 2f, -17.86f), new Vector3(0.42f, 4f, 0.26f), pillar);
            }
            float[] zColumns = { -12f, -4f, 4f, 12f };
            for (int i = 0; i < zColumns.Length; i++)
            {
                float z = zColumns[i];
                Deco(root, "东墙壁柱" + i, new Vector3(19.86f, 2f, z), new Vector3(0.26f, 4f, 0.42f), pillar);
                Deco(root, "西墙壁柱" + i, new Vector3(-19.86f, 2f, z), new Vector3(0.26f, 4f, 0.42f), pillar);
            }

            Deco(root, "北墙标牌横条上", new Vector3(0f, 3.0f, 17.84f), new Vector3(5.2f, 0.16f, 0.08f), AccentColor, true);
            Deco(root, "北墙标牌横条下", new Vector3(0f, 2.56f, 17.84f), new Vector3(3.4f, 0.12f, 0.08f), CoolColor, true);
            Deco(root, "北墙标牌竖条", new Vector3(0f, 1.6f, 17.84f), new Vector3(0.16f, 1.3f, 0.08f), AccentColor, true);

            for (int i = 0; i < 4; i++)
            {
                float x = -12f + i * 8f;
                Deco(root, "北墙灯带" + i, new Vector3(x, 3.72f, 17.82f), new Vector3(4.6f, 0.08f, 0.10f), AccentColor, true);
                Deco(root, "南墙灯带" + i, new Vector3(-x, 3.72f, -17.82f), new Vector3(4.6f, 0.08f, 0.10f), CoolColor, true);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = -9f + i * 9f;
                Deco(root, "西墙灯带" + i, new Vector3(-19.82f, 3.72f, z), new Vector3(0.10f, 0.08f, 5.6f), CoolColor, true);
                Deco(root, "东墙灯带" + i, new Vector3(19.82f, 3.72f, -z), new Vector3(0.10f, 0.08f, 5.6f), AccentColor, true);
            }
        }

        private static void BuildWallPanels(Transform root)
        {
            Material panelA = BulkheadMaterial(new Color(0.31f, 0.34f, 0.32f), 0.22f);
            Material panelB = BulkheadMaterial(new Color(0.23f, 0.25f, 0.23f), 0.20f);
            Material frame = WallMaterial(SteelTrimColor);
            Material grate = GrateMaterial(new Color(0.30f, 0.34f, 0.32f), 0.52f);
            Material hazard = HazardMaterial(0.52f, 0.035f);

            float[] longCenters = { -12f, -4f, 4f, 12f };
            for (int i = 0; i < longCenters.Length; i++)
            {
                float x = longCenters[i];
                Material panel = i % 2 == 0 ? panelA : panelB;
                IndustrialCube("北墙嵌板" + i, root, new Vector3(x, 2.13f, 17.94f), new Vector3(5.8f, 1.62f, 0.08f),
                    panel);
                IndustrialCube("南墙嵌板" + i, root, new Vector3(x, 2.13f, -17.94f), new Vector3(5.8f, 1.62f, 0.08f),
                    panel);
                IndustrialCube("北墙嵌板上框" + i, root, new Vector3(x, 2.96f, 17.86f), new Vector3(5.96f, 0.10f, 0.10f),
                    frame, false);
                IndustrialCube("北墙嵌板下框" + i, root, new Vector3(x, 1.30f, 17.86f), new Vector3(5.96f, 0.10f, 0.10f),
                    frame, false);
                IndustrialCube("南墙嵌板上框" + i, root, new Vector3(x, 2.96f, -17.86f), new Vector3(5.96f, 0.10f, 0.10f),
                    frame, false);
                IndustrialCube("南墙嵌板下框" + i, root, new Vector3(x, 1.30f, -17.86f), new Vector3(5.96f, 0.10f, 0.10f),
                    frame, false);
            }

            float[] ventX = { -12f, 12f };
            for (int i = 0; i < ventX.Length; i++)
            {
                IndustrialCube("北墙通风格栅" + i, root, new Vector3(ventX[i], 2.55f, 17.86f),
                    new Vector3(2.7f, 0.46f, 0.07f), grate, false);
                IndustrialCube("南墙通风格栅" + i, root, new Vector3(-ventX[i], 2.55f, -17.86f),
                    new Vector3(2.7f, 0.46f, 0.07f), grate, false);
            }

            float[] sideCenters = { -8.2f, 8.2f };
            for (int i = 0; i < sideCenters.Length; i++)
            {
                float z = sideCenters[i];
                Material panel = i == 0 ? panelB : panelA;
                IndustrialCube("西墙嵌板" + i, root, new Vector3(-19.94f, 2.13f, z), new Vector3(0.08f, 1.62f, 5.9f),
                    panel);
                IndustrialCube("东墙嵌板" + i, root, new Vector3(19.94f, 2.13f, z), new Vector3(0.08f, 1.62f, 5.9f),
                    panel);
                IndustrialCube("西墙嵌板上框" + i, root, new Vector3(-19.86f, 2.96f, z), new Vector3(0.10f, 0.10f, 6.06f),
                    frame, false);
                IndustrialCube("东墙嵌板上框" + i, root, new Vector3(19.86f, 2.96f, z), new Vector3(0.10f, 0.10f, 6.06f),
                    frame, false);
                IndustrialCube("西墙嵌板下框" + i, root, new Vector3(-19.86f, 1.30f, z), new Vector3(0.10f, 0.10f, 6.06f),
                    frame, false);
                IndustrialCube("东墙嵌板下框" + i, root, new Vector3(19.86f, 1.30f, z), new Vector3(0.10f, 0.10f, 6.06f),
                    frame, false);
            }

            IndustrialCube("西墙中央通风格栅", root, new Vector3(-19.86f, 2.55f, 0.2f),
                new Vector3(0.07f, 0.46f, 3.0f), grate, false);
            IndustrialCube("东墙中央通风格栅", root, new Vector3(19.86f, 2.55f, 0.2f),
                new Vector3(0.07f, 0.46f, 3.0f), grate, false);

            IndustrialCube("北墙底部警示带", root, new Vector3(0f, 0.60f, 17.84f),
                new Vector3(39.2f, 0.20f, 0.07f), hazard, false);
            IndustrialCube("南墙底部警示带", root, new Vector3(0f, 0.60f, -17.84f),
                new Vector3(39.2f, 0.20f, 0.07f), hazard, false);
            IndustrialCube("西墙底部警示带", root, new Vector3(-19.84f, 0.60f, 0f),
                new Vector3(0.07f, 0.20f, 34.8f), hazard, false);
            IndustrialCube("东墙底部警示带", root, new Vector3(19.84f, 0.60f, 0f),
                new Vector3(0.07f, 0.20f, 34.8f), hazard, false);

            WorldFactory.VisualCube("北墙西斜撑", root, new Vector3(-19.25f, 2.30f, 17.80f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(0f, 0f, -31f));
            WorldFactory.VisualCube("北墙东斜撑", root, new Vector3(19.25f, 2.30f, 17.80f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(0f, 0f, 31f));
            WorldFactory.VisualCube("南墙西斜撑", root, new Vector3(-19.25f, 2.30f, -17.80f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(0f, 0f, 31f));
            WorldFactory.VisualCube("南墙东斜撑", root, new Vector3(19.25f, 2.30f, -17.80f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(0f, 0f, -31f));
            WorldFactory.VisualCube("西墙南斜撑", root, new Vector3(-19.80f, 2.30f, -17.25f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(31f, 0f, 0f));
            WorldFactory.VisualCube("东墙南斜撑", root, new Vector3(19.80f, 2.30f, -17.25f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(-31f, 0f, 0f));
            WorldFactory.VisualCube("西墙北斜撑", root, new Vector3(-19.80f, 2.30f, 17.25f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(-31f, 0f, 0f));
            WorldFactory.VisualCube("东墙北斜撑", root, new Vector3(19.80f, 2.30f, 17.25f),
                new Vector3(0.18f, 2.9f, 0.18f), frame, false, Quaternion.Euler(31f, 0f, 0f));
        }

        private static void BuildCenter(Transform root)
        {
            Material platformMaterial = PlatformDeckMaterial(PlatformColor, 0.18f);
            Material trim = WallMaterial(SteelTrimColor);
            Material hazard = HazardMaterial(0.72f, 0.055f);
            Material deck = PlatformDeckMaterial(new Color(0.25f, 0.29f, 0.27f), 0.26f);

            WorldFactory.Cube("中央平台", root, new Vector3(0f, 0.75f, 0f), new Vector3(10f, 1.5f, 7f),
                platformMaterial);
            IndustrialCube("平台顶甲板", root, new Vector3(0f, 1.535f, 0f), new Vector3(7.5f, 0.03f, 4.55f),
                deck, false);
            AddSceneDecal(root, "平台中央识别章", "decal_cargo_mark",
                new Vector3(0f, 1.562f, -0.9f), new Vector2(1.55f, 1.55f),
                Quaternion.Euler(90f, 0f, 0f), new Color(0.78f, 0.58f, 0.34f), 0.08f);
            IndustrialCube("平台南缘警示带", root, new Vector3(0f, 1.55f, -3.34f),
                new Vector3(7.5f, 0.025f, 0.26f), hazard, false);
            IndustrialCube("平台北缘警示带", root, new Vector3(0f, 1.55f, 3.34f),
                new Vector3(7.5f, 0.025f, 0.26f), hazard, false);
            WorldFactory.CreatePrimitive(PrimitiveType.Cube, "平台顶部边线", root, new Vector3(0f, 1.52f, -3.35f),
                new Vector3(9.8f, 0.04f, 0.18f), WorldFactory.Glow(AccentColor, 1.1f), Layers.World, true);
            WorldFactory.CreatePrimitive(PrimitiveType.Cube, "平台顶部边线2", root, new Vector3(0f, 1.52f, 3.35f),
                new Vector3(9.8f, 0.04f, 0.18f), WorldFactory.Glow(AccentColor, 1.1f), Layers.World, true);

            float angle = Mathf.Atan2(1.5f, 4.5f) * Mathf.Rad2Deg;
            Material rampMaterial = DeckTreadMaterial(RampColor, 0.25f);
            GameObject southRamp = WorldFactory.Cube("南侧斜坡", root, new Vector3(0f, 0.75f, -5.55f),
                new Vector3(3.4f, 0.34f, 4.75f), rampMaterial);
            southRamp.transform.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            GameObject northRamp = WorldFactory.Cube("北侧斜坡", root, new Vector3(0f, 0.75f, 5.55f),
                new Vector3(3.4f, 0.34f, 4.75f), rampMaterial);
            northRamp.transform.localRotation = Quaternion.Euler(angle, 0f, 0f);

            // 斜坡两侧的防滑边条，位于斜坡表面，不带碰撞体。
            WorldFactory.VisualCube("南斜坡左边条", root, new Vector3(-1.45f, 0.94f, -5.60f),
                new Vector3(0.14f, 0.08f, 4.45f), trim, false, Quaternion.Euler(-angle, 0f, 0f));
            WorldFactory.VisualCube("南斜坡右边条", root, new Vector3(1.45f, 0.94f, -5.60f),
                new Vector3(0.14f, 0.08f, 4.45f), trim, false, Quaternion.Euler(-angle, 0f, 0f));
            WorldFactory.VisualCube("北斜坡左边条", root, new Vector3(-1.45f, 0.94f, 5.60f),
                new Vector3(0.14f, 0.08f, 4.45f), trim, false, Quaternion.Euler(angle, 0f, 0f));
            WorldFactory.VisualCube("北斜坡右边条", root, new Vector3(1.45f, 0.94f, 5.60f),
                new Vector3(0.14f, 0.08f, 4.45f), trim, false, Quaternion.Euler(angle, 0f, 0f));
            IndustrialCube("南斜坡顶部防滑条", root, new Vector3(0f, 0.86f, -5.22f),
                new Vector3(3.0f, 0.035f, 0.22f), hazard, false).transform.localRotation =
                Quaternion.Euler(-angle, 0f, 0f);
            IndustrialCube("北斜坡顶部防滑条", root, new Vector3(0f, 0.86f, 5.22f),
                new Vector3(3.0f, 0.035f, 0.22f), hazard, false).transform.localRotation =
                Quaternion.Euler(angle, 0f, 0f);

            Material armor = CoverArmorMaterial(new Color(0.28f, 0.31f, 0.29f), 0.26f);
            Material armorLight = CoverArmorMaterial(new Color(0.42f, 0.45f, 0.42f), 0.28f);
            BeveledVisual("平台南侧装甲左", root, new Vector3(-3.45f, 0.75f, -3.53f),
                new Vector3(2.2f, 0.95f, 0.07f), armor);
            BeveledVisual("平台南侧装甲右", root, new Vector3(3.45f, 0.75f, -3.53f),
                new Vector3(2.2f, 0.95f, 0.07f), armor);
            BeveledVisual("平台北侧装甲左", root, new Vector3(-3.45f, 0.75f, 3.53f),
                new Vector3(2.2f, 0.95f, 0.07f), armor);
            BeveledVisual("平台北侧装甲右", root, new Vector3(3.45f, 0.75f, 3.53f),
                new Vector3(2.2f, 0.95f, 0.07f), armor);
            BeveledVisual("平台西侧装甲", root, new Vector3(-5.03f, 0.75f, 0f),
                new Vector3(0.07f, 0.95f, 3.8f), armor);
            BeveledVisual("平台东侧装甲", root, new Vector3(5.03f, 0.75f, 0f),
                new Vector3(0.07f, 0.95f, 3.8f), armor);
            BeveledVisual("平台南面左警示块", root, new Vector3(-4.35f, 0.56f, -3.59f),
                new Vector3(0.55f, 0.20f, 0.04f), hazard, false);
            BeveledVisual("平台南面右警示块", root, new Vector3(4.35f, 0.56f, -3.59f),
                new Vector3(0.55f, 0.20f, 0.04f), hazard, false);
            BeveledVisual("平台北面左警示块", root, new Vector3(-4.35f, 0.56f, 3.59f),
                new Vector3(0.55f, 0.20f, 0.04f), hazard, false);
            BeveledVisual("平台北面右警示块", root, new Vector3(4.35f, 0.56f, 3.59f),
                new Vector3(0.55f, 0.20f, 0.04f), hazard, false);
            Deco(root, "平台南面灯条", new Vector3(0f, 1.2f, -3.56f), new Vector3(2.4f, 0.08f, 0.05f), CoolColor, true);
            Deco(root, "平台北面灯条", new Vector3(0f, 1.2f, 3.56f), new Vector3(2.4f, 0.08f, 0.05f), CoolColor, true);
            Deco(root, "平台西面灯条", new Vector3(-5.06f, 1.2f, 0f), new Vector3(0.05f, 0.08f, 2.4f), AccentColor, true);
            Deco(root, "平台东面灯条", new Vector3(5.06f, 1.2f, 0f), new Vector3(0.05f, 0.08f, 2.4f), AccentColor, true);

            float[] cornerX = { -4.55f, 4.55f };
            float[] cornerZ = { -3.05f, 3.05f };
            for (int i = 0; i < cornerX.Length; i++)
            {
                for (int j = 0; j < cornerZ.Length; j++)
                {
                    BeveledVisual("平台护柱", root, new Vector3(cornerX[i], 1.95f, cornerZ[j]),
                        new Vector3(0.30f, 0.90f, 0.30f), armorLight, true);
                    Deco(root, "护柱顶灯", new Vector3(cornerX[i], 2.44f, cornerZ[j]),
                        new Vector3(0.16f, 0.08f, 0.16f), CoolColor, true);
                }
            }
        }

        private static void BuildCover(Transform root)
        {
            AddCover(root, "西侧掩体A", new Vector3(-11.5f, 0.55f, -10.5f), new Vector3(3.4f, 1.1f, 1.4f));
            AddCover(root, "西侧掩体B", new Vector3(-12.5f, 0.70f, -2.5f), new Vector3(2.2f, 1.4f, 3.2f));
            AddCover(root, "西侧掩体C", new Vector3(-11.0f, 0.80f, 8.8f), new Vector3(3.6f, 1.6f, 1.5f));
            AddCover(root, "西侧通道箱", new Vector3(-18.2f, 0.65f, -8.5f), new Vector3(2.0f, 1.3f, 2.6f));
            AddCover(root, "西侧高箱", new Vector3(-17.2f, 0.75f, 12.5f), new Vector3(2.4f, 1.5f, 2.0f));

            AddCover(root, "东侧掩体A", new Vector3(11.5f, 0.55f, -10.5f), new Vector3(3.4f, 1.1f, 1.4f));
            AddCover(root, "东侧掩体B", new Vector3(12.5f, 0.70f, -2.5f), new Vector3(2.2f, 1.4f, 3.2f));
            AddCover(root, "东侧掩体C", new Vector3(11.0f, 0.80f, 8.8f), new Vector3(3.6f, 1.6f, 1.5f));
            AddCover(root, "东侧通道箱", new Vector3(18.2f, 0.65f, -8.5f), new Vector3(2.0f, 1.3f, 2.6f));
            AddCover(root, "东侧高箱", new Vector3(17.2f, 0.75f, 12.5f), new Vector3(2.4f, 1.5f, 2.0f));

            AddCover(root, "南侧低掩体", new Vector3(-5.8f, 0.55f, -12.5f), new Vector3(2.8f, 1.1f, 1.2f));
            AddCover(root, "南侧低掩体2", new Vector3(5.8f, 0.65f, -12.5f), new Vector3(2.8f, 1.3f, 1.2f));
            AddCover(root, "北侧横梁", new Vector3(0f, 0.75f, 12.5f), new Vector3(4.5f, 1.5f, 1.1f));
            AddCover(root, "平台立柱西", new Vector3(-6.8f, 1.1f, 2.8f), new Vector3(1.2f, 2.2f, 1.2f),
                new Color(0.30f, 0.32f, 0.30f));
            AddCover(root, "平台立柱东", new Vector3(6.8f, 1.1f, 2.8f), new Vector3(1.2f, 2.2f, 1.2f),
                new Color(0.30f, 0.32f, 0.30f));
        }

        private static void AddCover(Transform root, string name, Vector3 position, Vector3 scale, Color? color = null,
            Material customBody = null, Material customTop = null)
        {
            bool structural = color.HasValue;
            bool authoredCover = !structural && name.EndsWith("掩体A") &&
                                 ModelLibrary.Exists("Models/cover_barricade");
            Material body = customBody ?? (structural
                ? ColumnCladdingMaterial(new Color(0.36f, 0.40f, 0.37f), 0.30f)
                : CoverArmorMaterial(color ?? CoverColor, 0.24f));
            Material top = customTop ?? WallMaterial(new Color(0.24f, 0.27f, 0.25f));
            Material frame = WallMaterial(SteelTrimColor);
            Material inset = CoverArmorMaterial(new Color(0.30f, 0.34f, 0.32f), 0.30f);
            Material hazard = HazardMaterial(0.74f, 0.04f);

            // 碰撞盒覆盖倒角箱体、外扩压顶和角钢的外轮廓，外观严格约束在碰撞盒内。
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(root, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.layer = Layers.World;
            cube.isStatic = true;
            BoxCollider boxCollider = cube.AddComponent<BoxCollider>();
            boxCollider.size = new Vector3(1.035f, 1.0f, 1.08f);
            if (!authoredCover)
            {
                WorldFactory.BeveledBox(name + "倒角箱体", cube.transform, Vector3.zero, Vector3.one, body, true, null,
                    Layers.World);
            }
            cube.transform.localRotation = Quaternion.identity;
            if (authoredCover)
            {
                ModelTheme theme = ModelTheme.Structure(CoverColor,
                    name.StartsWith("西") ? CoolColor : AccentColor, AccentColor);
                GameObject model = ModelLibrary.Spawn("Models/cover_barricade", root, name + " Blender 外观",
                    new Vector3(position.x, position.y - scale.y * 0.5f, position.z), Quaternion.identity,
                    Vector3.one, Layers.World, theme, true);
                // 把 Blender 模型按碰撞盒本地尺寸等比收拢：外观宽/深不超过碰撞体，高度贴合顶面。
                if (model)
                    FitModelWithinLocalBox(model.transform, position,
                        new Vector3(scale.x * 1.03f, scale.y, scale.z * 1.05f));
                return;
            }

            float topY = position.y + scale.y * 0.5f;
            BeveledVisual(name + "压顶", root, new Vector3(position.x, topY + 0.055f, position.z),
                new Vector3(scale.x + 0.12f, 0.10f, scale.z + 0.12f), top, true);
            BeveledVisual(name + "底框", root,
                new Vector3(position.x, position.y - scale.y * 0.34f, position.z),
                new Vector3(scale.x + 0.07f, 0.11f, scale.z + 0.07f), frame, false);
            for (int vent = -1; vent <= 1; vent += 2)
            {
                BeveledVisual(name + "顶面压条", root,
                    new Vector3(position.x, topY + 0.128f, position.z + vent * scale.z * 0.21f),
                    new Vector3(scale.x * 0.54f, 0.035f, Mathf.Max(0.07f, scale.z * 0.055f)), frame, false);
            }
            for (int bx = -1; bx <= 1; bx += 2)
            {
                for (int bz = -1; bz <= 1; bz += 2)
                {
                    WorldFactory.FacetedCylinder(name + "顶面铆钉", root,
                        new Vector3(position.x + bx * scale.x * 0.36f, topY + 0.135f,
                            position.z + bz * scale.z * 0.32f),
                        new Vector3(0.095f, 0.024f, 0.095f), frame, false);
                }
            }

            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    BeveledVisual(name + "角钢", root,
                        new Vector3(position.x + ix * (scale.x * 0.5f + 0.015f), position.y + 0.03f,
                            position.z + iz * (scale.z * 0.5f + 0.015f)),
                        new Vector3(0.10f, scale.y * 0.86f, 0.10f), frame, false);
                }
                BeveledVisual(name + "侧嵌板", root,
                    new Vector3(position.x + ix * (scale.x * 0.5f + 0.012f), position.y + 0.05f, position.z),
                    new Vector3(0.035f, scale.y * 0.43f, scale.z * 0.58f), inset, false);
                BeveledVisual(name + "端警示带", root,
                    new Vector3(position.x, position.y + 0.02f, position.z + ix * (scale.z * 0.5f + 0.014f)),
                    new Vector3(Mathf.Min(scale.x * 0.46f, 1.55f), 0.16f, 0.035f), hazard, false);
            }

            bool cool = Mathf.Abs(position.x) > 15f;
            Color strip = cool ? CoolColor : AccentColor;
            WorldFactory.VisualCube(name + "识别灯", root,
                new Vector3(position.x - scale.x * 0.34f, topY + 0.125f, position.z - scale.z * 0.5f - 0.025f),
                new Vector3(0.28f, 0.045f, 0.045f), WorldFactory.Glow(strip, 1.35f), false);
            WorldFactory.VisualCube(name + "识别灯后", root,
                new Vector3(position.x - scale.x * 0.34f, topY + 0.125f, position.z + scale.z * 0.5f + 0.025f),
                new Vector3(0.28f, 0.045f, 0.045f), WorldFactory.Glow(strip, 1.35f), false);
        }

        private static void BuildIndustrialProps(Transform root)
        {
            Color safetyOrange = new Color(0.86f, 0.38f, 0.10f);
            Color safetyTeal = new Color(0.18f, 0.42f, 0.36f);
            Color wornSteel = new Color(0.38f, 0.42f, 0.39f);

            AddBarrel(root, "西墙油桶A", new Vector3(-19.05f, 0.73f, -5.9f), safetyOrange, AccentColor);
            AddBarrel(root, "西墙油桶B", new Vector3(-18.18f, 0.73f, -5.55f), safetyTeal, CoolColor);
            AddBarrel(root, "东墙油桶A", new Vector3(19.02f, 0.73f, 6.25f), safetyOrange, AccentColor);
            AddBarrel(root, "东墙油桶B", new Vector3(18.18f, 0.73f, 6.65f), wornSteel, CoolColor);
            AddBarrel(root, "西北角油桶", new Vector3(-18.95f, 0.73f, 16.85f), safetyTeal, CoolColor);
            AddBarrel(root, "东北角油桶", new Vector3(18.90f, 0.73f, 16.75f), safetyOrange, AccentColor);
            AddBarrel(root, "西南角油桶", new Vector3(-18.95f, 0.73f, -15.95f), wornSteel, AccentColor);
            AddBarrel(root, "东南角油桶", new Vector3(18.85f, 0.73f, -16.05f), safetyTeal, CoolColor);
        }

        private static void AddBarrel(Transform root, string name, Vector3 position, Color bodyColor, Color bandColor)
        {
            Material body = WorldFactory.Industrial("Art/Textures/CargoDetail", bodyColor, 0.75f, 0.52f, 0.48f, 0.95f);
            Material band = WorldFactory.Glow(bandColor, 0.72f);
            Material rim = WorldFactory.Industrial("Art/Textures/WallDetail", SteelTrimColor, 1.15f, 0.68f, 0.52f,
                0.9f);
            GameObject barrel = new GameObject(name);
            barrel.transform.SetParent(root, false);
            barrel.transform.localPosition = position;
            barrel.layer = Layers.World;
            barrel.isStatic = true;
            // 油桶离地约 0.73m 半径 0.39m，给实心血桶碰撞（含金属箍外沿），层设为 World 以挡子弹与寻路。
            CapsuleCollider barrelCollider = barrel.AddComponent<CapsuleCollider>();
            barrelCollider.direction = 1;
            barrelCollider.radius = 0.41f;
            barrelCollider.height = 1.48f;
            barrelCollider.center = Vector3.zero;
            WorldFactory.FacetedCylinder("桶身", barrel.transform, Vector3.zero, new Vector3(0.78f, 0.72f, 0.78f),
                body, true);
            WorldFactory.FacetedCylinder("上箍", barrel.transform, new Vector3(0f, 0.30f, 0f),
                new Vector3(0.83f, 0.035f, 0.83f), rim, false);
            WorldFactory.FacetedCylinder("下箍", barrel.transform, new Vector3(0f, -0.30f, 0f),
                new Vector3(0.83f, 0.035f, 0.83f), rim, false);
            WorldFactory.FacetedCylinder("识别环", barrel.transform, new Vector3(0f, 0.10f, 0f),
                new Vector3(0.80f, 0.025f, 0.80f), band, false);
            WorldFactory.BeveledBox("桶盖压块", barrel.transform, new Vector3(0f, 0.735f, 0f),
                new Vector3(0.24f, 0.035f, 0.16f), rim, false);
        }

        private static void BuildChannelGates(Transform root)
        {
            Material frame = ColumnCladdingMaterial(SteelTrimColor, 0.32f);
            Material hazard = HazardMaterial(0.62f, 0.045f);
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西通道" : "东通道";
                Color light = side < 0 ? CoolColor : AccentColor;
                float x = side * 19.22f;
                float innerX = side * 19.02f;
                if (ModelLibrary.Exists("Models/door_frame"))
                {
                    ModelTheme theme = ModelTheme.Structure(SteelTrimColor, light, AccentColor);
                    ModelLibrary.Spawn("Models/door_frame", root, label + " Blender 门框",
                        new Vector3(x, 0f, 2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, Layers.World, theme, true);
                    // Blender 门框立柱在模型局部 ±2.58 处（旋转 90° 后落在世界 z = 2∓2.58），逐根补实体碰撞柱。
                    for (int post = -1; post <= 1; post += 2)
                    {
                        float postZ = 2f + post * 2.58f;
                        SolidColliderBox(root, label + "门框实体立柱" + post,
                            new Vector3(x, 1.62f, postZ), new Vector3(0.78f, 3.24f, 0.82f));
                        // 立柱内侧还有约 0.11m 的外接线盒/斜撑，一并包住防擦边穿射。
                        SolidColliderBox(root, label + "门框底座碰撞" + post,
                            new Vector3(x, 0.16f, postZ), new Vector3(0.76f, 0.32f, 0.96f));
                    }
                    continue;
                }
                IndustrialCube(label + "门柱前", root, new Vector3(x, 1.62f, -0.68f),
                    new Vector3(0.38f, 3.24f, 0.44f), frame, true);
                IndustrialCube(label + "门柱后", root, new Vector3(x, 1.62f, 4.68f),
                    new Vector3(0.38f, 3.24f, 0.44f), frame, true);
                IndustrialCube(label + "门梁", root, new Vector3(x, 3.20f, 2f),
                    new Vector3(0.38f, 0.38f, 5.80f), frame, true);
                IndustrialCube(label + "门梁警示带", root, new Vector3(innerX, 3.20f, 2f),
                    new Vector3(0.04f, 0.26f, 4.85f), hazard, false);
                IndustrialCube(label + "门柱警示带前", root, new Vector3(innerX, 0.68f, -0.68f),
                    new Vector3(0.04f, 0.24f, 0.40f), hazard, false);
                IndustrialCube(label + "门柱警示带后", root, new Vector3(innerX, 0.68f, 4.68f),
                    new Vector3(0.04f, 0.24f, 0.40f), hazard, false);
                WorldFactory.VisualCube(label + "灯带前", root, new Vector3(innerX - side * 0.025f, 1.62f, -0.44f),
                    new Vector3(0.04f, 2.64f, 0.08f), WorldFactory.Glow(light, 1.3f), false);
                WorldFactory.VisualCube(label + "灯带后", root, new Vector3(innerX - side * 0.025f, 1.62f, 4.44f),
                    new Vector3(0.04f, 2.64f, 0.08f), WorldFactory.Glow(light, 1.3f), false);
                WorldFactory.VisualCube(label + "门梁灯带", root, new Vector3(innerX - side * 0.025f, 3.12f, 2f),
                    new Vector3(0.04f, 0.07f, 4.9f), WorldFactory.Glow(light, 1.3f), false);
                WorldFactory.VisualCube(label + "斜撑上", root, new Vector3(innerX, 2.76f, -0.15f),
                    new Vector3(0.16f, 1.15f, 0.16f), frame, false, Quaternion.Euler(38f, 0f, 0f));
                WorldFactory.VisualCube(label + "斜撑下", root, new Vector3(innerX, 2.76f, 4.15f),
                    new Vector3(0.16f, 1.15f, 0.16f), frame, false, Quaternion.Euler(-38f, 0f, 0f));
            }
        }

        private static void BuildArchitecturalPolish(Transform root)
        {
            Material rib = ColumnCladdingMaterial(new Color(0.27f, 0.30f, 0.28f), 0.30f);
            Material darkRib = WallMaterial(new Color(0.16f, 0.18f, 0.16f));
            Material pipe = PipeJacketMaterial(new Color(0.33f, 0.38f, 0.36f), 0.30f);
            Material pipeWarm = PipeJacketMaterial(new Color(0.55f, 0.31f, 0.18f), 0.28f);
            Material flange = ReactorHousingMaterial(new Color(0.32f, 0.35f, 0.33f), 0.36f);
            Material louver = WallLouverMaterial(new Color(0.27f, 0.32f, 0.33f), 0.32f);
            Material plinth = SupportPierMaterial(new Color(0.31f, 0.33f, 0.31f), 0.26f);
            Material coolGlow = WorldFactory.Glow(CoolColor, 0.85f);
            Material warmGlow = WorldFactory.Glow(AccentColor, 0.78f);

            // 两侧墙面用收腰立柱、双层管线和环形法兰打破平直墙板。
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -13.5f + i * 6.75f;
                    WorldFactory.TaperedPrism("墙体雕塑肋" + side + "_" + i, root,
                        new Vector3(side * 19.64f, 2.35f, z), new Vector3(0.62f, 4.30f, 0.42f),
                        rib, false, null, Layers.TriggerZone);
                    WorldFactory.VisualCube("墙肋导光槽", root, new Vector3(side * 19.30f, 2.46f, z),
                        new Vector3(0.045f, 1.72f, 0.10f), side < 0 ? coolGlow : warmGlow, false);
                }
                for (int i = 0; i < 2; i++)
                {
                    float z = -8.4f + i * 16.8f;
                    IndustrialCube("高位侧墙百叶" + side + "_" + i, root,
                        new Vector3(side * 19.74f, 7.15f, z), new Vector3(0.10f, 1.45f, 3.0f), louver, false);
                }
                for (int i = 0; i < 5; i++)
                {
                    float z = -13.5f + i * 6.75f;
                    IndustrialCube("墙基承重墩" + side + "_" + i, root,
                        new Vector3(side * 19.56f, 0.22f, z), new Vector3(0.52f, 0.44f, 0.92f), plinth, false);
                }
                WorldFactory.FacetedCylinder("上层循环管", root, new Vector3(side * 19.26f, 3.68f, 0f),
                    new Vector3(0.20f, 17.0f, 0.20f), pipe, false, Quaternion.Euler(90f, 0f, 0f));
                WorldFactory.FacetedCylinder("下层回流管", root, new Vector3(side * 19.36f, 4.12f, 0f),
                    new Vector3(0.14f, 16.5f, 0.14f), side < 0 ? pipeWarm : pipe, false,
                    Quaternion.Euler(90f, 0f, 0f));
                for (int j = -2; j <= 2; j++)
                {
                    WorldFactory.RoundedShell("管线法兰", root, new Vector3(side * 19.12f, 3.68f, j * 6.3f),
                        new Vector3(0.44f, 0.44f, 0.30f), flange, false, null, Layers.TriggerZone);
                }
                for (int brace = -1; brace <= 1; brace += 2)
                {
                    WorldFactory.TaperedPrism("墙根斜撑" + side + "_" + brace, root,
                        new Vector3(side * 19.12f, 1.72f, brace * 12.8f), new Vector3(0.54f, 3.25f, 0.54f),
                        darkRib, false, Quaternion.Euler(0f, 0f, side * 16f), Layers.TriggerZone);
                    SolidColliderBox(root, "墙根斜撑实体碰撞" + side + "_" + brace,
                        new Vector3(side * 19.22f, 1.65f, brace * 12.8f), new Vector3(0.76f, 3.3f, 0.66f),
                        Quaternion.Euler(0f, 0f, side * 16f));
                }
            }

            // 南北墙布置三组圆形通风涡轮，给远景提供可识别的机械轮廓。
            for (int wall = -1; wall <= 1; wall += 2)
            {
                float z = wall * 17.60f;
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * 10.8f;
                    WorldFactory.FacetedCylinder("通风涡轮外环", root, new Vector3(x, 3.16f, z),
                        new Vector3(2.36f, 0.075f, 2.36f), darkRib, false, Quaternion.Euler(90f, 0f, 0f));
                    WorldFactory.FacetedCylinder("通风涡轮内环", root, new Vector3(x, 3.16f, z - wall * 0.07f),
                        new Vector3(1.70f, 0.060f, 1.70f), flange, false, Quaternion.Euler(90f, 0f, 0f));
                    WorldFactory.RoundedShell("通风涡轮轮毂", root, new Vector3(x, 3.16f, z - wall * 0.12f),
                        new Vector3(0.46f, 0.46f, 0.18f), (i & 1) == 0 ? pipeWarm : pipe, false,
                        null, Layers.TriggerZone);
                    for (int blade = 0; blade < 4; blade++)
                    {
                        float angle = blade * 90f + 25f;
                        float rad = angle * Mathf.Deg2Rad;
                        Vector3 offset = new Vector3(Mathf.Cos(rad) * 0.46f, Mathf.Sin(rad) * 0.46f, 0f);
                        WorldFactory.BeveledBox("通风涡轮叶片", root,
                            new Vector3(x + offset.x, 3.16f + offset.y, z - wall * 0.16f),
                            new Vector3(0.18f, 0.86f, 0.06f), rib, false,
                            Quaternion.Euler(0f, 0f, angle - 90f), Layers.TriggerZone);
                    }
                }
            }

            // 顶部导流梁和横向管线只放在通行净空上方，不参与碰撞和寻路。
            for (int i = 0; i < 4; i++)
            {
                float z = -11.5f + i * 7.4f;
                WorldFactory.BeveledBox("顶部导流梁", root, new Vector3(0f, 5.62f, z),
                    new Vector3(15.6f, 0.24f, 0.46f), darkRib, false, null, Layers.TriggerZone);
                for (int side = -1; side <= 1; side += 2)
                {
                    WorldFactory.TaperedPrism("导流梁吊杆", root, new Vector3(side * 5.4f, 6.04f, z),
                        new Vector3(0.14f, 0.92f, 0.14f), pipe, false, null, Layers.TriggerZone);
                }
                WorldFactory.VisualCube("导流梁灯槽", root, new Vector3(0f, 5.47f, z),
                    new Vector3(8.4f, 0.035f, 0.10f), i % 2 == 0 ? coolGlow : warmGlow, false);
            }
            WorldFactory.FacetedCylinder("顶部主缆A", root, new Vector3(0f, 6.02f, -5.8f),
                new Vector3(0.12f, 15.2f, 0.12f), pipe, false, Quaternion.Euler(0f, 0f, 90f));
            WorldFactory.FacetedCylinder("顶部主缆B", root, new Vector3(0f, 5.92f, 5.8f),
                new Vector3(0.10f, 14.8f, 0.10f), pipeWarm, false, Quaternion.Euler(0f, 0f, 90f));
        }

        private static void BuildOverheadStructure(Transform root)
        {
            Material steel = ColumnCladdingMaterial(new Color(0.31f, 0.33f, 0.31f), 0.24f);
            Material darkSteel = WallMaterial(new Color(0.18f, 0.20f, 0.18f));
            Material hazard = HazardMaterial(0.48f, 0.03f);

            // 屋架整体抬高并减为三榀，让视线越过掩体时仍能看到天光。
            float[] trussZ = { -11.5f, 0.5f, 12.5f };
            for (int i = 0; i < trussZ.Length; i++)
            {
                float z = trussZ[i];
                IndustrialCube("屋面横梁" + i, root, new Vector3(0f, 7.15f, z),
                    new Vector3(41.4f, 0.18f, 0.28f), steel, true);
                IndustrialCube("屋面横梁下弦" + i, root, new Vector3(0f, 6.68f, z),
                    new Vector3(38.8f, 0.11f, 0.18f), darkSteel, false);
                for (int b = -3; b <= 3; b++)
                {
                    float x = b * 5.4f;
                    float sign = (b + i) % 2 == 0 ? 1f : -1f;
                    WorldFactory.VisualCube("屋面斜腹杆" + i + "_" + b, root,
                        new Vector3(x, 6.92f, z), new Vector3(0.11f, 1.0f, 0.18f), darkSteel, false,
                        Quaternion.Euler(0f, 0f, sign * 37f));
                }
                IndustrialCube("横梁警示带" + i, root, new Vector3(0f, 7.15f, z - 0.165f),
                    new Vector3(3.6f, 0.11f, 0.03f), hazard, false);

                for (int side = -1; side <= 1; side += 2)
                {
                    IndustrialCube("屋架立柱" + i + "_" + side, root,
                        new Vector3(side * 19.15f, 3.6f, z), new Vector3(0.24f, 7.2f, 0.24f), steel, false);
                    WorldFactory.VisualCube("屋架柱撑" + i + "_" + side, root,
                        new Vector3(side * 18.72f, 6.43f, z), new Vector3(0.12f, 1.12f, 0.16f), darkSteel, false,
                        Quaternion.Euler(0f, 0f, side * 37f));
                }
            }

            float[] joistX = { -13.2f, -4.4f, 4.4f, 13.2f };
            for (int i = 0; i < joistX.Length; i++)
            {
                IndustrialCube("屋面纵梁" + i, root, new Vector3(joistX[i], 7.30f, 0f),
                    new Vector3(0.18f, 0.15f, 37.2f), darkSteel, true);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 15.9f;
                WorldFactory.Visual(PrimitiveType.Cylinder, side < 0 ? "西侧风管" : "东侧风管", root,
                    new Vector3(x, 5.88f, 0f), new Vector3(0.42f, 18.6f, 0.42f),
                    PipeJacketMaterial(new Color(0.40f, 0.43f, 0.40f), 0.26f),
                    true, Quaternion.Euler(90f, 0f, 0f));
                WorldFactory.Visual(PrimitiveType.Cylinder, side < 0 ? "西侧细管" : "东侧细管", root,
                    new Vector3(side * 18.2f, 5.74f, 0f), new Vector3(0.20f, 18.4f, 0.20f),
                    PipeJacketMaterial(new Color(0.26f, 0.28f, 0.26f), 0.32f), false,
                    Quaternion.Euler(90f, 0f, 0f));
                for (int j = 0; j < 4; j++)
                {
                    float z = -12f + j * 8f;
                    IndustrialCube("风管吊架" + side + "_" + j, root, new Vector3(side * 17.05f, 6.18f, z),
                        new Vector3(2.45f, 0.10f, 0.14f), darkSteel, false);
                    WorldFactory.VisualCube("风管吊杆" + side + "_" + j, root, new Vector3(side * 17.05f, 6.58f, z),
                        new Vector3(0.07f, 0.72f, 0.07f), darkSteel, false);
                }
            }

            IndustrialCube("中央吊装滑轨", root, new Vector3(0f, 5.92f, 2f),
                new Vector3(0.22f, 0.20f, 21f), steel, true);
            for (int i = 0; i < 2; i++)
            {
                float z = -7f + i * 18f;
                WorldFactory.VisualCube("滑轨吊杆" + i, root, new Vector3(0f, 6.55f, z),
                    new Vector3(0.08f, 1.18f, 0.08f), darkSteel, false);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = -5f + i * 7f;
                IndustrialCube("吊装滑车" + i, root, new Vector3(0f, 5.64f, z),
                    new Vector3(0.54f, 0.38f, 0.68f), darkSteel, false);
                BeveledVisual("吊装灯罩" + i, root, new Vector3(0f, 5.47f, z),
                    new Vector3(0.56f, 0.12f, 0.62f), darkSteel, true);
                WorldFactory.Visual(PrimitiveType.Cylinder, "吊装警示灯" + i, root,
                    new Vector3(0f, 5.35f, z), new Vector3(0.15f, 0.11f, 0.15f),
                    WorldFactory.Glow(AccentColor, 1.6f), false);
            }
        }

        private static void BuildArtDirectionPass(Transform root)
        {
            Material channel = WallMaterial(new Color(0.075f, 0.085f, 0.075f));
            Material bracket = WallMaterial(new Color(0.29f, 0.32f, 0.30f));
            Material coolGlow = WorldFactory.Glow(CoolColor, 0.95f);
            Material warmGlow = WorldFactory.Glow(AccentColor, 0.88f);

            // 地面检修槽沿两条纵向通道延伸，用连续暗线把起点、中央平台和北侧出口串起来。
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 7.65f;
                WorldFactory.VisualCube("纵向检修槽", root, new Vector3(x, 0.018f, 0f),
                    new Vector3(0.46f, 0.025f, 31.5f), channel, false);
                WorldFactory.VisualCube("检修槽内轨", root, new Vector3(x, 0.035f, 0f),
                    new Vector3(0.075f, 0.018f, 30.2f), side < 0 ? coolGlow : warmGlow, false);
                for (int i = -5; i <= 5; i++)
                {
                    WorldFactory.VisualCube("检修槽分段扣", root,
                        new Vector3(x, 0.050f, i * 2.75f),
                        new Vector3(0.72f, 0.030f, 0.12f), bracket, false);
                }
            }

            // 新模型只作为墙边景观件，放在玩家活动边界之外，不参与碰撞和寻路。
            if (ModelLibrary.Exists("Models/reactor_pylon"))
            {
                float[] pylonZ = { -10.6f, 10.6f };
                Color pylonCover = new Color(0.17f, 0.20f, 0.24f);
                Color pylonLamp = new Color(0.76f, 0.63f, 0.34f);
                Color pylonAccent = new Color(0.42f, 0.29f, 0.12f);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < pylonZ.Length; i++)
                    {
                        ModelTheme theme = ModelTheme.Structure(pylonCover, pylonLamp, pylonAccent);
                        GameObject pylonInstance = ModelLibrary.Spawn("Models/reactor_pylon", root,
                            (side < 0 ? "西侧能源塔" : "东侧能源塔") + i,
                            new Vector3(side * 19.72f, 0f, pylonZ[i]),
                            Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f),
                            Vector3.one * 0.68f, Layers.TriggerZone, theme, true);
                        AttachModelBoxCollider(pylonInstance, "能源塔实体碰撞", 0.82f);
                    }
                }
            }

            if (ModelLibrary.Exists("Models/service_console"))
            {
                float[] consoleZ = { -4.2f, 4.2f, 14.8f };
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < consoleZ.Length; i++)
                    {
                        ModelTheme theme = ModelTheme.Structure(
                            new Color(0.24f, 0.28f, 0.26f),
                            side < 0 ? CoolColor : AccentColor,
                            AccentColor);
                        GameObject consoleInstance = ModelLibrary.Spawn("Models/service_console", root,
                            (side < 0 ? "西侧维护控制台" : "东侧维护控制台") + i,
                            new Vector3(side * 19.70f, 0f, consoleZ[i]),
                            Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f),
                            Vector3.one * 0.72f, Layers.TriggerZone, theme, true);
                        AttachModelBoxCollider(consoleInstance, "控制台实体碰撞", 0.86f);
                    }
                }
            }

            if (ModelLibrary.Exists("Models/wall_ventilation_fan"))
            {
                float[] fanZ = { -8.2f, 8.2f };
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < fanZ.Length; i++)
                    {
                        ModelTheme theme = ModelTheme.Structure(
                            new Color(0.20f, 0.24f, 0.25f), CoolColor, AccentColor);
                        ModelLibrary.Spawn("Models/wall_ventilation_fan", root,
                            (side < 0 ? "西墙排风机" : "东墙排风机") + i,
                            new Vector3(side * 19.70f, 2.66f, fanZ[i]),
                            Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f),
                            Vector3.one * 0.56f, Layers.TriggerZone, theme, false);
                    }
                }
            }

            if (ModelLibrary.Exists("Models/gantry_light"))
            {
                float[] lightX = { -10.8f, 10.8f };
                float[] lightZ = { -7.2f, 7.2f };
                for (int ix = 0; ix < lightX.Length; ix++)
                {
                    for (int iz = 0; iz < lightZ.Length; iz++)
                    {
                        bool northSide = lightZ[iz] > 0f;
                        ModelTheme theme = ModelTheme.Structure(
                            new Color(0.16f, 0.19f, 0.18f),
                            northSide ? new Color(0.90f, 0.72f, 0.42f) : new Color(0.62f, 0.82f, 0.78f),
                            AccentColor);
                        ModelLibrary.Spawn("Models/gantry_light", root,
                            (northSide ? "北侧" : "南侧") + "吊装检修灯" + ix,
                            new Vector3(lightX[ix], 6.46f, lightZ[iz]),
                            Quaternion.Euler(0f, northSide ? 180f : 0f, 0f),
                            Vector3.one * 0.74f, Layers.TriggerZone, theme, false);
                    }
                }
            }

            if (ModelLibrary.Exists("Models/cargo_locker"))
            {
                float[] lockerX = { -16.2f, 16.2f };
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < lockerX.Length; i++)
                    {
                        ModelTheme theme = ModelTheme.Structure(
                            new Color(0.24f, 0.27f, 0.25f),
                            side < 0 ? CoolColor : AccentColor, AccentColor);
                        GameObject lockerInstance = ModelLibrary.Spawn("Models/cargo_locker", root,
                            (side < 0 ? "南墙补给储物柜" : "北墙补给储物柜") + i,
                            new Vector3(lockerX[i], 0f, side * 17.78f),
                            Quaternion.Euler(0f, side < 0 ? 0f : 180f, 0f),
                            Vector3.one * 0.62f, Layers.TriggerZone, theme, false);
                        AttachModelBoxCollider(lockerInstance, "储物柜实体碰撞", 0.86f);
                    }
                }
            }
        }

        private static void BuildSceneDecals(Transform root)
        {
            Color wallTint = new Color(0.88f, 0.90f, 0.86f);
            Color floorTint = new Color(0.80f, 0.84f, 0.80f);
            Quaternion faceSouth = Quaternion.identity;
            Quaternion faceNorth = Quaternion.Euler(0f, 180f, 0f);
            Quaternion faceWest = Quaternion.Euler(0f, 90f, 0f);
            Quaternion faceEast = Quaternion.Euler(0f, -90f, 0f);
            Quaternion floorNorth = Quaternion.Euler(90f, 0f, 0f);

            // 南北墙主嵌板上的检修与危险设备贴片，避免遮住中央通道和通风涡轮。
            AddSceneDecal(root, "北墙检修贴片", "decal_maintenance",
                new Vector3(-4f, 1.83f, 17.885f), new Vector2(3.25f, 1.625f), faceSouth, wallTint, 0.18f);
            AddSceneDecal(root, "北墙反应堆警示贴片", "decal_reactor_warning",
                new Vector3(4f, 1.83f, 17.885f), new Vector2(2.70f, 1.35f), faceSouth, wallTint, 0.22f);
            AddSceneDecal(root, "南墙检修贴片", "decal_maintenance",
                new Vector3(-4f, 1.83f, -17.885f), new Vector2(3.25f, 1.625f), faceNorth, wallTint, 0.18f);
            AddSceneDecal(root, "南墙反应堆警示贴片", "decal_reactor_warning",
                new Vector3(4f, 1.83f, -17.885f), new Vector2(2.70f, 1.35f), faceNorth, wallTint, 0.22f);

            // 东西墙的嵌板贴片位于排风机下方，朝场内阅读。
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 19.885f;
                Quaternion facing = side > 0 ? faceWest : faceEast;
                AddSceneDecal(root, (side < 0 ? "西墙检修贴片" : "东墙检修贴片"), "decal_maintenance",
                    new Vector3(x, 1.83f, -8.2f), new Vector2(3.00f, 1.50f), facing, wallTint, 0.18f);
                AddSceneDecal(root, (side < 0 ? "西墙警示贴片" : "东墙警示贴片"), "decal_reactor_warning",
                    new Vector3(x, 1.83f, 8.2f), new Vector2(2.60f, 1.30f), facing, wallTint, 0.22f);
            }

            // 墙面连续导向条，放在原有灯带下方，不压住文字或通风口。
            float[] chevronX = { -4f, 4f };
            for (int i = 0; i < chevronX.Length; i++)
            {
                AddSceneDecal(root, "北墙导向条" + i, "decal_access_chevrons",
                    new Vector3(chevronX[i], 3.26f, 17.885f), new Vector2(2.60f, 0.65f),
                    faceSouth, wallTint, 0.20f);
                AddSceneDecal(root, "南墙导向条" + i, "decal_access_chevrons",
                    new Vector3(chevronX[i], 3.26f, -17.885f), new Vector2(2.60f, 0.65f),
                    faceNorth, wallTint, 0.20f);
            }

            // 地面箭头沿中央平台两侧引导推进，不进入掩体或补给点。
            float[] routeX = { -8.35f, 8.35f };
            float[] routeZ = { -4.6f, 4.6f };
            for (int ix = 0; ix < routeX.Length; ix++)
            {
                for (int iz = 0; iz < routeZ.Length; iz++)
                {
                    AddSceneDecal(root, "地面推进箭头" + ix + "_" + iz, "decal_route_arrow",
                        new Vector3(routeX[ix], 0.074f, routeZ[iz]), new Vector2(1.55f, 1.55f),
                        floorNorth, floorTint, 0.12f);
                }
            }

            // 两侧货运位置用方形识别章，补足空白地坪。
            AddSceneDecal(root, "西侧货运识别章", "decal_cargo_mark",
                new Vector3(-16.4f, 0.074f, -1.2f), new Vector2(2.00f, 2.00f),
                floorNorth, floorTint, 0.10f);
            AddSceneDecal(root, "东侧货运识别章", "decal_cargo_mark",
                new Vector3(16.4f, 0.074f, 1.2f), new Vector2(2.00f, 2.00f),
                floorNorth, floorTint, 0.10f);

            // 南北端头的横向导向条像登机口或跑道入口标记，提供清晰的场地端点。
            AddSceneDecal(root, "南端入口导向条", "decal_access_chevrons",
                new Vector3(0f, 0.074f, -16.25f), new Vector2(4.40f, 1.10f),
                floorNorth, floorTint, 0.12f);
            AddSceneDecal(root, "北端出口导向条", "decal_access_chevrons",
                new Vector3(0f, 0.074f, 16.25f), new Vector2(4.40f, 1.10f),
                floorNorth, floorTint, 0.12f);
        }

        private static void AddSceneDecal(Transform root, string name, string resourceName, Vector3 position,
            Vector2 size, Quaternion rotation, Color tint, float emission)
        {
            Material material = WorldFactory.Decal("Art/Decals/" + resourceName, tint, emission);
            WorldFactory.Visual(PrimitiveType.Quad, name, root, position,
                new Vector3(size.x, size.y, 1f), material, false, rotation, Layers.TriggerZone);
        }

        private static Light AddPointLight(Transform root, string name, Vector3 position, Color color, float intensity,
            float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        private static Material CreateSkybox()
        {
            if (s_Skybox)
                return s_Skybox;
            Shader shader = Shader.Find("Skybox/Procedural");
            if (!shader)
                return null;
            s_Skybox = new Material(shader);
            s_Skybox.SetFloat("_SunSize", 0.028f);
            s_Skybox.SetFloat("_SunSizeConvergence", 5f);
            s_Skybox.SetFloat("_AtmosphereThickness", 0.78f);
            s_Skybox.SetColor("_SkyTint", new Color(0.30f, 0.37f, 0.42f));
            s_Skybox.SetColor("_GroundColor", new Color(0.10f, 0.12f, 0.13f));
            s_Skybox.SetFloat("_Exposure", 0.92f);
            return s_Skybox;
        }

        private static void ApplyLandmarkLighting(StageLayoutVariant variant, Light sun, Light fill)
        {
            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                    sun.transform.localRotation = Quaternion.Euler(38f, -32f, 0f);
                    sun.intensity = 1.42f;
                    sun.color = new Color(0.92f, 0.96f, 1f);
                    fill.intensity = 0.36f;
                    fill.color = new Color(0.50f, 0.72f, 1f);
                    RenderSettings.ambientSkyColor = new Color(0.48f, 0.53f, 0.58f);
                    RenderSettings.ambientEquatorColor = new Color(0.36f, 0.41f, 0.44f);
                    RenderSettings.ambientGroundColor = new Color(0.20f, 0.24f, 0.27f);
                    RenderSettings.fogColor = new Color(0.18f, 0.25f, 0.31f);
                    RenderSettings.fogStartDistance = 23f;
                    RenderSettings.fogEndDistance = 92f;
                    break;
                case StageLayoutVariant.CornerFoundry:
                    sun.transform.localRotation = Quaternion.Euler(46f, -20f, 0f);
                    sun.intensity = 1.38f;
                    sun.color = new Color(1f, 0.90f, 0.78f);
                    fill.intensity = 0.27f;
                    fill.color = new Color(0.62f, 0.70f, 0.86f);
                    RenderSettings.ambientSkyColor = new Color(0.52f, 0.47f, 0.43f);
                    RenderSettings.ambientEquatorColor = new Color(0.39f, 0.34f, 0.31f);
                    RenderSettings.ambientGroundColor = new Color(0.23f, 0.19f, 0.17f);
                    RenderSettings.fogColor = new Color(0.27f, 0.20f, 0.16f);
                    RenderSettings.fogStartDistance = 20f;
                    RenderSettings.fogEndDistance = 84f;
                    break;
                case StageLayoutVariant.ServiceTrench:
                    sun.transform.localRotation = Quaternion.Euler(44f, 26f, 0f);
                    sun.intensity = 1.40f;
                    sun.color = new Color(0.90f, 0.98f, 0.96f);
                    fill.intensity = 0.34f;
                    fill.color = new Color(0.44f, 0.78f, 0.74f);
                    RenderSettings.ambientSkyColor = new Color(0.44f, 0.53f, 0.53f);
                    RenderSettings.ambientEquatorColor = new Color(0.33f, 0.41f, 0.41f);
                    RenderSettings.ambientGroundColor = new Color(0.18f, 0.24f, 0.24f);
                    RenderSettings.fogColor = new Color(0.17f, 0.25f, 0.25f);
                    RenderSettings.fogStartDistance = 22f;
                    RenderSettings.fogEndDistance = 90f;
                    break;
                case StageLayoutVariant.AegisRing:
                    sun.transform.localRotation = Quaternion.Euler(40f, -14f, 0f);
                    sun.intensity = 1.43f;
                    sun.color = new Color(0.94f, 0.97f, 1f);
                    fill.intensity = 0.38f;
                    fill.color = new Color(0.42f, 0.68f, 0.96f);
                    RenderSettings.ambientSkyColor = new Color(0.45f, 0.52f, 0.60f);
                    RenderSettings.ambientEquatorColor = new Color(0.34f, 0.40f, 0.46f);
                    RenderSettings.ambientGroundColor = new Color(0.19f, 0.23f, 0.28f);
                    RenderSettings.fogColor = new Color(0.17f, 0.23f, 0.30f);
                    RenderSettings.fogStartDistance = 23f;
                    RenderSettings.fogEndDistance = 93f;
                    break;
                case StageLayoutVariant.EclipseGate:
                    sun.transform.localRotation = Quaternion.Euler(41f, 18f, 0f);
                    sun.intensity = 1.39f;
                    sun.color = new Color(0.95f, 0.92f, 1f);
                    fill.intensity = 0.35f;
                    fill.color = new Color(0.52f, 0.42f, 0.94f);
                    RenderSettings.ambientSkyColor = new Color(0.43f, 0.42f, 0.54f);
                    RenderSettings.ambientEquatorColor = new Color(0.32f, 0.31f, 0.41f);
                    RenderSettings.ambientGroundColor = new Color(0.18f, 0.18f, 0.25f);
                    RenderSettings.fogColor = new Color(0.20f, 0.16f, 0.28f);
                    RenderSettings.fogStartDistance = 21f;
                    RenderSettings.fogEndDistance = 88f;
                    break;
            }
        }

        private static void RaiseAmbientFloor(Light sun, Light fill)
        {
            // 地标关卡（16 至 20 关）会覆盖环境光和雾，统一兜底避免暗部压黑。
            RenderSettings.ambientSkyColor = LiftColor(RenderSettings.ambientSkyColor, new Color(0.60f, 0.62f, 0.64f));
            RenderSettings.ambientEquatorColor = LiftColor(RenderSettings.ambientEquatorColor, new Color(0.46f, 0.48f, 0.50f));
            RenderSettings.ambientGroundColor = LiftColor(RenderSettings.ambientGroundColor, new Color(0.34f, 0.35f, 0.36f));
            RenderSettings.fogColor = LiftColor(RenderSettings.fogColor, new Color(0.25f, 0.27f, 0.30f));
            RenderSettings.fogStartDistance = Mathf.Max(32f, RenderSettings.fogStartDistance);
            RenderSettings.fogEndDistance = Mathf.Max(110f, RenderSettings.fogEndDistance);
            if (sun != null)
            {
                sun.intensity = Mathf.Max(1.60f, sun.intensity);
                sun.shadowStrength = Mathf.Min(0.70f, sun.shadowStrength);
            }
            if (fill != null)
                fill.intensity = Mathf.Max(0.50f, fill.intensity);
        }

        private static Color LiftColor(Color color, Color floor)
        {
            return new Color(Mathf.Max(color.r, floor.r), Mathf.Max(color.g, floor.g), Mathf.Max(color.b, floor.b), 1f);
        }

        private static void BuildLights(Transform root, StageLayoutVariant variant)
        {
            GraphicsQualityProfile quality = GraphicsQualityProfile.For(GraphicsQualityProfile.ResolveCurrent());
            QualitySettings.pixelLightCount = quality.PixelLightCount;
            GameObject lightObject = new GameObject("主方向光");
            lightObject.transform.SetParent(root, false);
            lightObject.transform.localRotation = Quaternion.Euler(42f, -28f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.72f;
            light.color = new Color(1f, 0.96f, 0.90f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.68f;
            // 高画质单独提高主光阴影采样，保留建筑梁柱的轮廓层次。
            if (quality.Preset == GraphicsPreset.High)
                light.shadowCustomResolution = 3072;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.35f;
            QualitySettings.shadowDistance = quality.ShadowDistance;

            GameObject fillObject = new GameObject("背向柔和补光");
            fillObject.transform.SetParent(root, false);
            fillObject.transform.localRotation = Quaternion.Euler(32f, 152f, 0f);
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.55f;
            fill.color = new Color(0.86f, 0.90f, 1f);
            fill.shadows = LightShadows.None;

            RenderSettings.skybox = CreateSkybox();
            RenderSettings.sun = light;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.64f, 0.66f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.38f, 0.39f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.28f, 0.31f, 0.35f);
            RenderSettings.fogStartDistance = 34f;
            RenderSettings.fogEndDistance = 118f;
            if (IsLandmarkLayout(variant))
                ApplyLandmarkLighting(variant, light, fill);
            RaiseAmbientFloor(light, fill);

            AddPointLight(root, "南侧起点暖光", new Vector3(-7f, 3.5f, -12.5f),
                new Color(1f, 0.80f, 0.62f), 1.90f, 19f);
            AddPointLight(root, "南侧起点冷光", new Vector3(7f, 3.5f, -12.5f),
                new Color(0.72f, 0.83f, 0.82f), 1.82f, 19f);
            AddPointLight(root, "中央平台暖光", new Vector3(0f, 4.0f, 0f),
                new Color(1f, 0.84f, 0.66f), 1.82f, 18f);
            AddPointLight(root, "西侧通道冷光", new Vector3(-14f, 3.5f, 2f),
                new Color(0.70f, 0.82f, 0.80f), 1.80f, 18f);
            AddPointLight(root, "东侧通道暖光", new Vector3(14f, 3.5f, 2f),
                new Color(1f, 0.76f, 0.56f), 1.80f, 18f);
            AddPointLight(root, "北侧冷白光", new Vector3(0f, 3.8f, 12.5f),
                new Color(0.85f, 0.90f, 0.88f), 1.25f, 19f);
            AddPointLight(root, "西南角暖光", new Vector3(-15f, 3.3f, -10f),
                new Color(1f, 0.78f, 0.58f), 1.55f, 16f);
            AddPointLight(root, "东北角冷光", new Vector3(15f, 3.3f, 11f),
                new Color(0.72f, 0.83f, 0.81f), 1.55f, 16f);
            AddPointLight(root, "屋架中段冷光", new Vector3(0f, 4.6f, -5.5f),
                new Color(0.84f, 0.89f, 0.87f), 1.15f, 20f);
            AddPointLight(root, "屋架北段暖光", new Vector3(0f, 4.6f, 6.5f),
                new Color(1f, 0.86f, 0.70f), 0.85f, 19f);

            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                    RenderSettings.fogColor = new Color(0.22f, 0.27f, 0.30f);
                    AddStageAccentLight(root, "双桥西侧冷光", new Vector3(-13.4f, 4.35f, -1.0f),
                        new Color(0.34f, 0.76f, 1f), 1.22f, 16f, false, 0f);
                    AddStageAccentLight(root, "双桥东侧暖光", new Vector3(13.4f, 4.35f, -1.0f),
                        new Color(1f, 0.58f, 0.24f), 1.22f, 16f, false, 0f);
                    AddStageAccentLight(root, "双桥中央低位冷光", new Vector3(0f, 2.0f, 1.2f),
                        new Color(0.44f, 0.70f, 0.90f), 0.72f, 14f, false, 0f);
                    AddStageAccentLight(root, "双桥南端分流冷光", new Vector3(-8.6f, 3.2f, -11.2f),
                        new Color(0.42f, 0.72f, 0.94f), 0.86f, 15f, false, 0f);
                    AddStageAccentLight(root, "双桥北端出口暖光", new Vector3(8.8f, 3.4f, 11.4f),
                        new Color(1f, 0.66f, 0.34f), 0.82f, 15f, false, 0f);
                    break;
                case StageLayoutVariant.CornerFoundry:
                    RenderSettings.fogColor = new Color(0.29f, 0.22f, 0.17f);
                    AddStageAccentLight(root, "熔铸西南炉光", new Vector3(-17.2f, 3.0f, -13.2f),
                        new Color(1f, 0.38f, 0.12f), 1.36f, 17f, true, 0.4f);
                    AddStageAccentLight(root, "熔铸东北炉光", new Vector3(17.2f, 3.0f, 13.2f),
                        new Color(1f, 0.38f, 0.12f), 1.36f, 17f, true, 2.1f);
                    AddStageAccentLight(root, "熔铸中央低位暖光", new Vector3(0f, 1.2f, 0f),
                        new Color(1f, 0.42f, 0.16f), 0.68f, 18f, false, 0f);
                    AddStageAccentLight(root, "熔铸东南炉光", new Vector3(17.2f, 3.0f, -13.2f),
                        new Color(1f, 0.38f, 0.12f), 1.08f, 15f, true, 1.2f);
                    AddStageAccentLight(root, "熔铸西北炉光", new Vector3(-17.2f, 3.0f, 13.2f),
                        new Color(1f, 0.38f, 0.12f), 1.08f, 15f, true, 2.8f);
                    break;
                case StageLayoutVariant.ServiceTrench:
                    RenderSettings.fogColor = new Color(0.20f, 0.27f, 0.27f);
                    AddStageAccentLight(root, "检修沟西侧冷光", new Vector3(-16.8f, 3.6f, 0f),
                        new Color(0.28f, 0.82f, 0.78f), 1.24f, 17f, false, 0f);
                    AddStageAccentLight(root, "检修沟东侧冷光", new Vector3(16.8f, 3.6f, 0f),
                        new Color(0.28f, 0.82f, 0.78f), 1.24f, 17f, false, 0f);
                    AddStageAccentLight(root, "检修沟中央低位冷光", new Vector3(0f, 1.4f, 0f),
                        new Color(0.30f, 0.78f, 0.74f), 0.72f, 16f, false, 0f);
                    AddStageAccentLight(root, "检修沟西入口冷光", new Vector3(-7.2f, 2.6f, -7.8f),
                        new Color(0.36f, 0.82f, 0.80f), 0.82f, 14f, false, 0f);
                    AddStageAccentLight(root, "检修沟东出口冷光", new Vector3(7.2f, 2.6f, 7.6f),
                        new Color(0.36f, 0.82f, 0.80f), 0.82f, 14f, false, 0f);
                    break;
                case StageLayoutVariant.AegisRing:
                    RenderSettings.fogColor = new Color(0.20f, 0.26f, 0.32f);
                    AddStageAccentLight(root, "环形护盾核心光", new Vector3(0f, 4.2f, 10.0f),
                        new Color(0.30f, 0.86f, 1f), 0.28f, 11f, true, 0.2f);
                    AddStageAccentLight(root, "环形护盾侧翼光", new Vector3(-7.2f, 3.2f, 5.2f),
                        new Color(0.30f, 0.70f, 0.90f), 0.72f, 14f, false, 0f);
                    AddStageAccentLight(root, "环形护盾西弧光", new Vector3(-9.5f, 2.8f, 0f),
                        new Color(0.34f, 0.78f, 1f), 0.80f, 13f, false, 0f);
                    AddStageAccentLight(root, "环形护盾东弧光", new Vector3(9.5f, 2.8f, 0f),
                        new Color(0.34f, 0.78f, 1f), 0.80f, 13f, false, 0f);
                    break;
                case StageLayoutVariant.EclipseGate:
                    RenderSettings.fogColor = new Color(0.23f, 0.18f, 0.30f);
                    AddStageAccentLight(root, "星蚀门廊核心光", new Vector3(0f, 4.2f, 9.8f),
                        new Color(0.64f, 0.36f, 1f), 0.30f, 11f, true, 1.1f);
                    AddStageAccentLight(root, "星蚀门廊高塔光", new Vector3(0f, 5.45f, 10.1f),
                        new Color(0.46f, 0.28f, 0.90f), 0.76f, 14f, false, 0f);
                    AddStageAccentLight(root, "星蚀南门紫光", new Vector3(0f, 2.8f, -6.2f),
                        new Color(0.62f, 0.36f, 1f), 0.78f, 14f, false, 0f);
                    AddStageAccentLight(root, "星蚀中门青光", new Vector3(0f, 2.8f, 1.6f),
                        new Color(0.34f, 0.74f, 0.96f), 0.70f, 14f, false, 0f);
                    break;
                case StageLayoutVariant.BrokenRailHub:
                    RenderSettings.fogColor = new Color(0.22f, 0.25f, 0.27f);
                    AddStageAccentLight(root, "断轨西轨灯", new Vector3(-5.7f, 2.4f, 0.5f),
                        new Color(0.34f, 0.72f, 0.92f), 0.86f, 15f, false, 0f);
                    AddStageAccentLight(root, "断轨东轨灯", new Vector3(5.7f, 2.4f, 0.5f),
                        new Color(1f, 0.50f, 0.22f), 0.86f, 15f, false, 0f);
                    AddStageAccentLight(root, "断轨北口警示", new Vector3(0f, 2.8f, 8.2f),
                        new Color(1f, 0.46f, 0.18f), 0.72f, 14f, true, 0.8f);
                    break;
                case StageLayoutVariant.CryoPumpRing:
                    RenderSettings.fogColor = new Color(0.18f, 0.25f, 0.29f);
                    AddStageAccentLight(root, "低温泵环中央冷光", new Vector3(0f, 2.8f, 1.4f),
                        new Color(0.28f, 0.78f, 0.90f), 1.02f, 15f, false, 0f);
                    AddStageAccentLight(root, "低温泵环西泵光", new Vector3(-13.1f, 3.6f, 0f),
                        new Color(0.34f, 0.74f, 1f), 0.74f, 15f, true, 0.4f);
                    AddStageAccentLight(root, "低温泵环东泵光", new Vector3(13.1f, 3.6f, 0f),
                        new Color(0.34f, 0.86f, 0.82f), 0.74f, 15f, true, 1.9f);
                    break;
                case StageLayoutVariant.RadarWell:
                    RenderSettings.fogColor = new Color(0.19f, 0.24f, 0.25f);
                    AddStageAccentLight(root, "雷达井扫描冷光", new Vector3(0f, 3.0f, 1.0f),
                        new Color(0.30f, 0.76f, 0.84f), 0.92f, 15f, false, 0f);
                    AddStageAccentLight(root, "雷达井西阵面光", new Vector3(-13.2f, 5.8f, 8.8f),
                        new Color(0.34f, 0.72f, 1f), 0.70f, 14f, true, 0.2f);
                    AddStageAccentLight(root, "雷达井东阵面光", new Vector3(13.2f, 5.8f, 8.8f),
                        new Color(1f, 0.50f, 0.22f), 0.70f, 14f, true, 2.2f);
                    break;
                case StageLayoutVariant.OuterCommandGallery:
                    RenderSettings.fogColor = new Color(0.18f, 0.23f, 0.29f);
                    AddStageAccentLight(root, "外环指挥廊侧廊冷光", new Vector3(0f, 3.0f, 0f),
                        new Color(0.30f, 0.74f, 0.94f), 0.96f, 16f, false, 0f);
                    AddStageAccentLight(root, "外环指挥廊西湖蓝光", new Vector3(-16.2f, 3.4f, 0f),
                        new Color(0.34f, 0.68f, 1f), 0.72f, 14f, true, 0.5f);
                    AddStageAccentLight(root, "外环指挥廊东琥珀光", new Vector3(16.2f, 3.4f, 0f),
                        new Color(1f, 0.48f, 0.20f), 0.72f, 14f, true, 2.0f);
                    break;
                case StageLayoutVariant.StormCorridor:
                    RenderSettings.fogColor = new Color(0.22f, 0.18f, 0.30f);
                    AddStageAccentLight(root, "天穹走廊紫光", new Vector3(0f, 3.0f, 1.0f),
                        new Color(0.62f, 0.36f, 1f), 0.94f, 15f, false, 0f);
                    AddStageAccentLight(root, "天穹走廊西塔光", new Vector3(-5.0f, 4.0f, 3.5f),
                        new Color(0.46f, 0.32f, 0.90f), 0.70f, 14f, true, 0.5f);
                    AddStageAccentLight(root, "天穹走廊东塔光", new Vector3(5.0f, 4.0f, 3.5f),
                        new Color(0.58f, 0.38f, 1f), 0.70f, 14f, true, 1.8f);
                    break;
            }
        }

        private static Light AddStageAccentLight(Transform root, string name, Vector3 position, Color color,
            float intensity, float range, bool pulse, float phase)
        {
            Light light = AddPointLight(root, name, position, color, intensity, range);
            if (pulse)
            {
                StageLightPulse pulseLight = light.gameObject.AddComponent<StageLightPulse>();
                pulseLight.Initialize(light, intensity, 0.12f, 0.85f, phase);
            }
            return light;
        }

        private static void BuildReflectionProbe(Transform root, StageLayoutVariant variant)
        {
            GameObject probeObject = new GameObject("场景反射探针");
            probeObject.transform.SetParent(root, false);
            Vector3 probePosition = new Vector3(0f, 2.65f, 0f);
            Vector3 probeSize = new Vector3(40f, 9f, 36f);
            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                    probePosition = new Vector3(0f, 3.0f, -1.0f);
                    probeSize = new Vector3(40f, 10f, 36f);
                    break;
                case StageLayoutVariant.CornerFoundry:
                    probePosition = new Vector3(0f, 2.8f, 0f);
                    probeSize = new Vector3(40f, 9f, 36f);
                    break;
                case StageLayoutVariant.ServiceTrench:
                    probePosition = new Vector3(0f, 2.4f, 0f);
                    probeSize = new Vector3(40f, 8f, 36f);
                    break;
                case StageLayoutVariant.AegisRing:
                    probePosition = new Vector3(0f, 2.9f, 2.0f);
                    probeSize = new Vector3(40f, 10f, 38f);
                    break;
                case StageLayoutVariant.EclipseGate:
                    probePosition = new Vector3(0f, 3.0f, 4.0f);
                    probeSize = new Vector3(40f, 10f, 38f);
                    break;
            }
            probeObject.transform.localPosition = probePosition;
            ReflectionProbe probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 128;
            probe.hdr = true;
            probe.boxProjection = true;
            probe.size = probeSize;
            probe.center = Vector3.zero;
            probe.intensity = 0.85f;
            probe.blendDistance = 2f;
            probe.importance = 1;
            probe.cullingMask = ~0;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.nearClipPlane = 0.1f;
            probe.farClipPlane = 80f;
            probe.shadowDistance = 50f;
        }
    }
}
