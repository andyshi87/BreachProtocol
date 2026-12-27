using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public static partial class ArenaBuilder
    {
        private const float SpawnMinWorldDistance = 15.6f;

        private static void BuildSkeletonGeometry(Transform root, StageSpec stage, ArenaLayout layout,
            out Vector3 deviceLocal)
        {
            deviceLocal = new Vector3(-6.4f, 0.2f, -9.8f);
            ArenaSkeletonKind skeleton = CampaignRules.ResolveSkeleton(
                stage != null ? stage.Skeleton : ArenaSkeletonKind.LegacyCenter,
                stage != null ? stage.LayoutVariant : StageLayoutVariant.Standard);
            switch (skeleton)
            {
                case ArenaSkeletonKind.CrossFireLanes:
                    BuildCrossFireSkeleton(root, stage != null ? stage.LayoutVariant : StageLayoutVariant.Crossfire,
                        out deviceLocal);
                    break;
                case ArenaSkeletonKind.FreightAisles:
                    BuildFreightSkeleton(root, stage != null ? stage.LayoutVariant : StageLayoutVariant.FreightYard,
                        out deviceLocal);
                    break;
                case ArenaSkeletonKind.RingPipeGallery:
                    BuildRingPipeSkeleton(root, stage != null ? stage.LayoutVariant : StageLayoutVariant.ReactorRing,
                        out deviceLocal);
                    break;
                case ArenaSkeletonKind.LShapeHub:
                    BuildLShapeSkeleton(root, stage != null ? stage.LayoutVariant : StageLayoutVariant.DockPlatform,
                        out deviceLocal);
                    break;
                case ArenaSkeletonKind.SunkenTrench:
                    BuildSunkenTrenchSkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.HighlandCommand:
                    BuildHighlandSkeleton(root, stage != null ? stage.LayoutVariant : StageLayoutVariant.RadarWell,
                        out deviceLocal);
                    break;
                case ArenaSkeletonKind.GateBastion:
                    BuildGateBastionSkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.FoundryPit:
                    BuildFoundryPitSkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.StormGallery:
                    BuildStormGallerySkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.MoltenAntechamber:
                    BuildMoltenAntechamberSkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.CommandGalleryBridge:
                    BuildCommandGalleryBridgeSkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.PipeTrenchLane:
                    BuildPipeTrenchLaneSkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.BrokenRailDepot:
                    BuildBrokenRailDepotSkeleton(root, out deviceLocal);
                    break;
                case ArenaSkeletonKind.CryoPumpOctagon:
                    BuildCryoPumpOctagonSkeleton(root, out deviceLocal);
                    break;
                default:
                    deviceLocal = new Vector3(-6.8f, 0.2f, -8.8f);
                    break;
            }
            layout.StageDevicePosition = ScalePoint(deviceLocal);
            layout.HasStageDevice = true;
        }

        private static void ApplySkeletonSpawns(ArenaLayout layout, ArenaSkeletonKind skeleton)
        {
            layout.PlayerStart = ScalePoint(SkeletonPlayerStart(skeleton));
            Vector3[] enemies = SkeletonEnemyCandidates(skeleton);
            layout.EnemySpawns.Clear();
            for (int i = 0; i < enemies.Length; i++)
                layout.EnemySpawns.Add(ScalePoint(enemies[i]));
            FillLocalPoints(layout.MedicalPickups, SkeletonMedicalCandidates(skeleton));
            FillLocalPoints(layout.AmmoPickups, SkeletonAmmoCandidates(skeleton));
            FillLocalPoints(layout.WeaponPickups, SkeletonWeaponCandidates(skeleton));
            FillLocalPoints(layout.RailPickups, SkeletonRailCandidates(skeleton));
        }

        private static void FillLocalPoints(List<Vector3> target, Vector3[] localPoints)
        {
            target.Clear();
            for (int i = 0; i < localPoints.Length; i++)
                target.Add(ScalePoint(localPoints[i]));
        }

        private static Vector3 SkeletonPlayerStart(ArenaSkeletonKind skeleton)
        {
            switch (skeleton)
            {
                case ArenaSkeletonKind.CrossFireLanes: return new Vector3(-3.5f, 0.05f, -15.4f);
                case ArenaSkeletonKind.FreightAisles: return new Vector3(0f, 0.05f, -15.4f);
                case ArenaSkeletonKind.RingPipeGallery: return new Vector3(0f, 0.05f, -15.6f);
                case ArenaSkeletonKind.LShapeHub: return new Vector3(4.2f, 0.05f, -15.2f);
                case ArenaSkeletonKind.SunkenTrench: return new Vector3(0f, 0.05f, -15.6f);
                case ArenaSkeletonKind.HighlandCommand: return new Vector3(-2.2f, 0.05f, -15.6f);
                case ArenaSkeletonKind.GateBastion: return new Vector3(0f, 0.05f, -15.6f);
                case ArenaSkeletonKind.FoundryPit: return new Vector3(0f, 0.05f, -15.6f);
                case ArenaSkeletonKind.StormGallery: return new Vector3(0f, 0.05f, -15.8f);
                default: return new Vector3(0f, 0.05f, -15.2f);
            }
        }

        private static Vector3[] SkeletonEnemyCandidates(ArenaSkeletonKind skeleton)
        {
            Vector3 start = SkeletonPlayerStart(skeleton);
            Vector3[] pool =
            {
                new Vector3(-16.5f, 0f, -2.5f), new Vector3(16.5f, 0f, -2.5f),
                new Vector3(-17f, 0f, 3.5f), new Vector3(17f, 0f, 3.5f),
                new Vector3(-15.5f, 0f, 9.5f), new Vector3(15.5f, 0f, 9.5f),
                new Vector3(-11.5f, 0f, 14.8f), new Vector3(-5.5f, 0f, 15.5f),
                new Vector3(0f, 0f, 15.8f), new Vector3(5.5f, 0f, 15.5f),
                new Vector3(11.5f, 0f, 14.8f), new Vector3(0f, 0f, 11.5f),
                new Vector3(-18f, 0f, 13.5f), new Vector3(18f, 0f, 13.5f),
                new Vector3(-13.5f, 0f, 6.5f), new Vector3(13.5f, 0f, 6.5f),
                new Vector3(-7.5f, 0f, 11.5f), new Vector3(7.5f, 0f, 11.5f)
            };
            List<Vector3> result = new List<Vector3>(pool.Length);
            for (int i = 0; i < pool.Length; i++)
            {
                // 按骨架序号轮转候选池，让每种骨架的首选刷怪方位也不同。
                int shifted = (i + (int)skeleton * 3) % pool.Length;
                Vector3 scaled = ScalePoint(pool[shifted]);
                Vector3 scaledStart = ScalePoint(start);
                if (PlanarDistance(scaled, scaledStart) >= SpawnMinWorldDistance + 0.3f)
                    result.Add(pool[shifted]);
            }
            return result.ToArray();
        }

        private static Vector3[] SkeletonMedicalCandidates(ArenaSkeletonKind skeleton)
        {
            switch (skeleton)
            {
                case ArenaSkeletonKind.CrossFireLanes:
                    return GroundCandidates(new Vector2(-11f, -8f), new Vector2(10f, -7f), new Vector2(-5f, 6.5f), new Vector2(13f, 5.5f), new Vector2(-14f, 1f), new Vector2(6f, 12f));
                case ArenaSkeletonKind.FreightAisles:
                    return GroundCandidates(new Vector2(-5.5f, -9f), new Vector2(5.5f, -9f), new Vector2(-15.5f, 1.5f), new Vector2(15.5f, 1.5f), new Vector2(-5.5f, 7.5f), new Vector2(5.5f, 7.5f));
                case ArenaSkeletonKind.RingPipeGallery:
                    return GroundCandidates(new Vector2(-9.5f, -8.5f), new Vector2(9.5f, -8.5f), new Vector2(-9.5f, 8.5f), new Vector2(9.5f, 8.5f), new Vector2(0f, -11.5f), new Vector2(-16f, 0f));
                case ArenaSkeletonKind.LShapeHub:
                    return GroundCandidates(new Vector2(-2f, -9.5f), new Vector2(12f, -8f), new Vector2(-14f, -6.5f), new Vector2(7f, 6.5f), new Vector2(-3f, 4f), new Vector2(15f, 3f));
                case ArenaSkeletonKind.SunkenTrench:
                    return GroundCandidates(new Vector2(-3.5f, -9.5f), new Vector2(3.5f, -9.5f), new Vector2(-3.5f, 9.5f), new Vector2(3.5f, 9.5f), new Vector2(-15f, -11f), new Vector2(15f, -11f));
                case ArenaSkeletonKind.HighlandCommand:
                    return GroundCandidates(new Vector2(-10f, -9f), new Vector2(-10f, 5f), new Vector2(1.5f, -9f), new Vector2(15f, -7.5f), new Vector2(-15f, 11f), new Vector2(3f, 12f));
                case ArenaSkeletonKind.GateBastion:
                    return GroundCandidates(new Vector2(-4f, -10f), new Vector2(4f, -10f), new Vector2(-13f, -6f), new Vector2(13f, -6f), new Vector2(-10f, 12f), new Vector2(10f, 12f));
                case ArenaSkeletonKind.FoundryPit:
                    return GroundCandidates(new Vector2(-6.5f, -9.5f), new Vector2(6.5f, -9.5f), new Vector2(-11f, 6f), new Vector2(11f, 6f), new Vector2(-6f, 12f), new Vector2(6f, 12f));
                case ArenaSkeletonKind.StormGallery:
                    return GroundCandidates(new Vector2(-3.8f, -10f), new Vector2(3.8f, -10f), new Vector2(-11f, -4f), new Vector2(11f, -4f), new Vector2(-4f, 12f), new Vector2(4f, 12f));
                default:
                    return GroundCandidates(new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(-8f, 8f), new Vector2(8f, 8f));
            }
        }

        private static Vector3[] SkeletonAmmoCandidates(ArenaSkeletonKind skeleton)
        {
            switch (skeleton)
            {
                case ArenaSkeletonKind.CrossFireLanes:
                    return GroundCandidates(new Vector2(5f, -11f), new Vector2(-10f, -3f), new Vector2(10.5f, -2f), new Vector2(-4f, 12.5f), new Vector2(9f, 11.5f), new Vector2(-15f, 12f));
                case ArenaSkeletonKind.FreightAisles:
                    return GroundCandidates(new Vector2(5.5f, -12f), new Vector2(-5.5f, -12f), new Vector2(-15.5f, -7f), new Vector2(15.5f, -7f), new Vector2(-5.5f, 3f), new Vector2(5.5f, 3f));
                case ArenaSkeletonKind.RingPipeGallery:
                    return GroundCandidates(new Vector2(0f, -12f), new Vector2(-9.5f, 2f), new Vector2(9.5f, 2f), new Vector2(-14.5f, 11.5f), new Vector2(14.5f, 11.5f), new Vector2(0f, 11.5f));
                case ArenaSkeletonKind.LShapeHub:
                    return GroundCandidates(new Vector2(8f, -11.5f), new Vector2(-6f, -6f), new Vector2(-16f, 3f), new Vector2(12f, 11f), new Vector2(2f, 11.5f), new Vector2(16f, -2f));
                case ArenaSkeletonKind.SunkenTrench:
                    return GroundCandidates(new Vector2(0f, -11.5f), new Vector2(-3.2f, 0f), new Vector2(3.2f, 0f), new Vector2(0f, 11.5f), new Vector2(-15f, 12f), new Vector2(15f, 12f));
                case ArenaSkeletonKind.HighlandCommand:
                    return GroundCandidates(new Vector2(-4f, -11f), new Vector2(-13f, -2.5f), new Vector2(14f, -4.5f), new Vector2(-5f, 12f), new Vector2(4f, 12f), new Vector2(16f, 12f));
                case ArenaSkeletonKind.GateBastion:
                    return GroundCandidates(new Vector2(0f, -11.5f), new Vector2(-10f, -9f), new Vector2(10f, -9f), new Vector2(-12f, 10f), new Vector2(12f, 10f), new Vector2(0f, 13f));
                case ArenaSkeletonKind.FoundryPit:
                    return GroundCandidates(new Vector2(0f, -11.5f), new Vector2(-12f, -3f), new Vector2(12f, -3f), new Vector2(-12f, 10f), new Vector2(12f, 10f), new Vector2(0f, 13f));
                case ArenaSkeletonKind.StormGallery:
                    return GroundCandidates(new Vector2(0f, -11.5f), new Vector2(-11f, -8f), new Vector2(11f, -8f), new Vector2(-11f, 11f), new Vector2(11f, 11f), new Vector2(0f, 13f));
                default:
                    return GroundCandidates(new Vector2(6f, -9f), new Vector2(-6f, -9f), new Vector2(12f, 5f), new Vector2(-12f, 5f));
            }
        }

        private static Vector3[] SkeletonWeaponCandidates(ArenaSkeletonKind skeleton)
        {
            Vector3[] extraA = GroundCandidates(new Vector2(-1.5f, -8.5f), new Vector2(-6.5f, 4.5f), new Vector2(6.5f, 4.5f), new Vector2(-4f, -7f));
            Vector3[] extraB = GroundCandidates(new Vector2(2.5f, -6.5f), new Vector2(0f, 6.2f), new Vector2(-9f, 12.5f), new Vector2(9f, -6.5f));
            return MergeVectors(extraA, extraB);
        }

        private static Vector3[] SkeletonRailCandidates(ArenaSkeletonKind skeleton)
        {
            Vector3[] extraA = GroundCandidates(new Vector2(-4.8f, -8f), new Vector2(4.8f, -8f), new Vector2(-14f, 4f), new Vector2(14f, 4f));
            Vector3[] extraB = GroundCandidates(new Vector2(5.5f, -6.2f), new Vector2(-5.5f, -6.2f), new Vector2(0f, 13.5f), new Vector2(-2f, 7.2f));
            return MergeVectors(extraA, extraB);
        }

        private static Vector3[] GroundCandidates(params Vector2[] points)
        {
            Vector3[] result = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
                result[i] = new Vector3(points[i].x, 0.3f, points[i].y);
            return result;
        }

        private static Vector3[] MergeVectors(Vector3[] a, Vector3[] b)
        {
            Vector3[] result = new Vector3[a.Length + b.Length];
            for (int i = 0; i < a.Length; i++) result[i] = a[i];
            for (int i = 0; i < b.Length; i++) result[a.Length + i] = b[i];
            return result;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>NavMesh 烘焙完成后吸附并筛掉不可达刷点与补给点，保证剩余点全部连通且满足最小刷怪距离。</summary>
        private static void ValidateSkeletonNavPoints(ArenaLayout layout)
        {
            Vector3 playerNav;
            if (!NavMesh.SamplePosition(layout.PlayerStart, out NavMeshHit playerHit, 3f, NavMesh.AllAreas))
            {
                playerNav = layout.PlayerStart;
            }
            else
            {
                playerNav = playerHit.position;
                layout.PlayerStart = new Vector3(playerHit.position.x, 0.05f, playerHit.position.z);
            }

            NavMeshPath path = new NavMeshPath();
            List<Vector3> validSpawns = new List<Vector3>(layout.EnemySpawns.Count);
            for (int i = 0; i < layout.EnemySpawns.Count; i++)
            {
                Vector3 candidate = layout.EnemySpawns[i];
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.8f, NavMesh.AllAreas))
                    continue;
                if (PlanarDistance(hit.position, playerNav) < GameRules.MinimumSpawnDistance + 0.5f)
                    continue;
                if (!NavMesh.CalculatePath(playerNav, hit.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    continue;
                if (!ContainsNear(validSpawns, hit.position, 2.0f))
                    validSpawns.Add(hit.position);
            }
            layout.EnemySpawns.Clear();
            layout.EnemySpawns.AddRange(validSpawns);

            FilterPickupList(layout.MedicalPickups, playerNav, path, 4, 1.8f);
            FilterPickupList(layout.AmmoPickups, playerNav, path, 4, 1.8f);
            FilterPickupList(layout.WeaponPickups, playerNav, path, 2, 2.5f);
            FilterPickupList(layout.RailPickups, playerNav, path, 2, 2.5f);

            if (layout.HasStageDevice &&
                NavMesh.SamplePosition(layout.StageDevicePosition, out NavMeshHit deviceHit, 2.5f, NavMesh.AllAreas))
            {
                layout.StageDevicePosition = new Vector3(deviceHit.position.x, 0.05f, deviceHit.position.z);
            }
        }

        private static void FilterPickupList(List<Vector3> points, Vector3 playerNav, NavMeshPath path,
            int maxCount, float sampleRadius)
        {
            List<Vector3> kept = new List<Vector3>(maxCount);
            for (int i = 0; i < points.Count && kept.Count < maxCount; i++)
            {
                if (!NavMesh.SamplePosition(points[i], out NavMeshHit hit, sampleRadius, NavMesh.AllAreas))
                    continue;
                Vector3 floorPoint = new Vector3(hit.position.x, 0.3f, hit.position.z);
                if (PlanarDistance(floorPoint, playerNav) < 4.5f)
                    continue;
                if (!NavMesh.CalculatePath(playerNav, hit.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    continue;
                if (!ContainsNear(kept, floorPoint, 2.2f))
                    kept.Add(floorPoint);
            }
            points.Clear();
            points.AddRange(kept);
        }

        private static bool ContainsNear(List<Vector3> points, Vector3 candidate, float minDistance)
        {
            for (int i = 0; i < points.Count; i++)
                if (PlanarDistance(points[i], candidate) < minDistance)
                    return true;
            return false;
        }

        private static void AddOrientedCover(Transform root, string name, Vector3 localPosition, Vector3 localSize,
            float yawDegrees, Material body, Material glow = null)
        {
            GameObject block = new GameObject(name);
            block.transform.SetParent(root, false);
            block.transform.localPosition = localPosition;
            block.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            block.layer = Layers.World;
            block.isStatic = true;
            BoxCollider collider = block.AddComponent<BoxCollider>();
            collider.size = localSize;
            WorldFactory.BeveledBox(name + "_箱体", block.transform, Vector3.zero, localSize, body, true, null, Layers.World);
            if (glow != null)
            {
                WorldFactory.VisualCube(name + "_灯条", block.transform,
                    new Vector3(0f, localSize.y * 0.32f, -localSize.z * 0.5f - 0.02f),
                    new Vector3(localSize.x * 0.72f, 0.06f, 0.04f), glow, false, null, Layers.TriggerZone);
            }
        }

        private static void AddContainerStack(Transform root, string name, Vector3 localBase, Vector3 localSize,
            Material body, Material trim, bool doubleStack)
        {
            float height = localSize.y;
            GameObject box = new GameObject(name);
            box.transform.SetParent(root, false);
            box.transform.localPosition = new Vector3(localBase.x, localBase.y + height * 0.5f, localBase.z);
            box.layer = Layers.World;
            box.isStatic = true;
            BoxCollider collider = box.AddComponent<BoxCollider>();
            collider.size = new Vector3(localSize.x + 0.06f, height, localSize.z + 0.06f);
            WorldFactory.BeveledBox(name + "_货箱", box.transform, Vector3.zero, localSize, body, true, null, Layers.World);
            WorldFactory.VisualCube(name + "_顶框", box.transform, new Vector3(0f, localSize.y * 0.5f - 0.05f, 0f),
                new Vector3(localSize.x + 0.04f, 0.08f, localSize.z + 0.04f), trim, false, null, Layers.TriggerZone);
            if (!doubleStack)
                return;
            float upperHeight = 2.15f;
            SolidColliderBox(root, name + "_上层叠箱碰撞",
                new Vector3(localBase.x, localBase.y + height + upperHeight * 0.5f, localBase.z),
                new Vector3(localSize.x, upperHeight, localSize.z));
            WorldFactory.BeveledBox(name + "_上层叠箱外观", root,
                new Vector3(localBase.x, localBase.y + height + upperHeight * 0.5f, localBase.z),
                new Vector3(localSize.x - 0.04f, upperHeight, localSize.z - 0.04f), trim, true, null, Layers.World);
        }

        /// <summary>
        /// 放置带精确碰撞盒的 Blender 工业掩体。父节点不缩放，模型按碰撞盒本地尺寸等比收拢，外观不越出碰撞范围。
        /// </summary>
        private static GameObject AddBlenderCoverProp(Transform root, string name, string resourcePath,
            Vector3 groundLocalPosition, Vector3 localBoxSize, float yawDegrees, ModelTheme theme)
        {
            GameObject prop = new GameObject(name);
            prop.transform.SetParent(root, false);
            prop.transform.localPosition = groundLocalPosition;
            prop.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            prop.transform.localScale = Vector3.one;
            prop.layer = Layers.World;
            prop.isStatic = true;

            GameObject body = new GameObject(name + "碰撞体");
            body.transform.SetParent(prop.transform, false);
            body.transform.localPosition = new Vector3(0f, localBoxSize.y * 0.5f, 0f);
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one;
            body.layer = Layers.World;
            body.isStatic = true;
            BoxCollider box = body.AddComponent<BoxCollider>();
            box.size = localBoxSize;

            if (ModelLibrary.Exists(resourcePath))
            {
                GameObject model = ModelLibrary.Spawn(resourcePath, prop.transform, name + " Blender 外观",
                    Vector3.zero, Quaternion.identity, Vector3.one, Layers.World, theme, true);
                if (model)
                {
                    FitModelWithinLocalBox(model.transform, new Vector3(0f, localBoxSize.y * 0.5f, 0f),
                        localBoxSize);
                    return prop;
                }
            }

            // 模型资源缺失时回退为基础箱体外观，避免出现只有碰撞没有外观的隐形掩体。
            WorldFactory.BeveledBox(name + "备用箱体", prop.transform,
                new Vector3(0f, localBoxSize.y * 0.5f, 0f), localBoxSize * 0.98f,
                CoverArmorMaterial(new Color(0.25f, 0.32f, 0.36f), 0.26f), true, null, Layers.World);
            return prop;
        }

        /// <summary>
        /// 放置跨通道龙门拱架外观，只在左右立柱底座位置生成独立碰撞盒，中央净跨保持开放给玩家与导航网格通行。
        /// 立柱局部坐标与 skeleton_catwalk_arch 建模坐标一致（x = ±2.25m）。
        /// </summary>
        private static GameObject AddBlenderCatwalkArch(Transform root, string name, Vector3 groundLocalPosition,
            float yawDegrees, ModelTheme theme)
        {
            GameObject arch = new GameObject(name);
            arch.transform.SetParent(root, false);
            arch.transform.localPosition = groundLocalPosition;
            arch.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            arch.transform.localScale = Vector3.one;
            arch.layer = Layers.World;
            arch.isStatic = true;

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject pier = new GameObject(name + (side < 0 ? "左立柱碰撞" : "右立柱碰撞"));
                pier.transform.SetParent(arch.transform, false);
                pier.transform.localPosition = new Vector3(side * 2.25f, 1.7f, 0f);
                pier.transform.localRotation = Quaternion.identity;
                pier.transform.localScale = Vector3.one;
                pier.layer = Layers.World;
                pier.isStatic = true;
                BoxCollider box = pier.AddComponent<BoxCollider>();
                box.size = new Vector3(0.58f, 3.4f, 0.68f);
            }

            if (!ModelLibrary.Exists("Models/skeleton_catwalk_arch"))
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    WorldFactory.BeveledBox(name + "备用立柱" + side, arch.transform,
                        new Vector3(side * 2.25f, 1.6f, 0f), new Vector3(0.28f, 3.2f, 0.44f),
                        WallMaterial(SteelTrimColor), true, null, Layers.World);
                }
                WorldFactory.BeveledBox(name + "备用横梁", arch.transform, new Vector3(0f, 3.26f, 0f),
                    new Vector3(4.96f, 0.30f, 0.52f), WallMaterial(SteelTrimColor), true, null, Layers.World);
                return arch;
            }

            GameObject model = ModelLibrary.Spawn("Models/skeleton_catwalk_arch", arch.transform,
                name + " Blender 外观", Vector3.zero, Quaternion.identity, Vector3.one, Layers.World, theme, true);
            if (model)
                FitModelWithinLocalBox(model.transform, new Vector3(0f, 1.7f, 0f), new Vector3(5.08f, 3.4f, 0.68f));
            return arch;
        }

        private static void BuildCrossFireSkeleton(Transform root, StageLayoutVariant variant, out Vector3 device)
        {
            Material deck = DeckTreadMaterial(new Color(0.23f, 0.34f, 0.36f), 0.24f);
            Material rail = WallMaterial(SteelTrimColor);
            Material cool = WorldFactory.Glow(CoolColor, 1.0f);
            Material warm = WorldFactory.Glow(AccentColor, 1.0f);
            Material pumpBody = CoverArmorMaterial(new Color(0.22f, 0.35f, 0.40f), 0.26f);

            ModelTheme pumpTheme = ModelTheme.Structure(new Color(0.22f, 0.35f, 0.40f), CoolColor, AccentColor);
            AddBlenderCoverProp(root, "泵廊西前隔板", "Models/skeleton_pump_valve",
                new Vector3(-6.4f, 0f, -6.8f), new Vector3(2.6f, 1.3f, 1.4f), 180f, pumpTheme);
            AddBlenderCoverProp(root, "泵廊东后隔板", "Models/skeleton_pump_valve",
                new Vector3(6.4f, 0f, 7.2f), new Vector3(2.6f, 1.3f, 1.4f), 160f, pumpTheme);
            AddCover(root, "泵廊西后隔板", new Vector3(-6.4f, 0.65f, 7.6f), new Vector3(1.3f, 1.3f, 3.4f));
            AddCover(root, "泵廊东前隔板", new Vector3(6.4f, 0.65f, -7.2f), new Vector3(1.3f, 1.3f, 3.4f));
            AddOrientedCover(root, "泵廊西北斜压墙", new Vector3(-11.2f, 0.85f, 1.8f), new Vector3(4.4f, 1.7f, 1.0f), 32f, pumpBody, cool);
            AddOrientedCover(root, "泵廊东南斜压墙", new Vector3(11.2f, 0.85f, -1.8f), new Vector3(4.4f, 1.7f, 1.0f), 32f, pumpBody, warm);
            AddOrientedCover(root, "泵廊东北斜压墙", new Vector3(10.4f, 0.85f, 11.4f), new Vector3(4.2f, 1.7f, 1.0f), -28f, pumpBody, cool);
            AddOrientedCover(root, "泵廊西南斜压墙", new Vector3(-10.4f, 0.85f, -11.4f), new Vector3(4.2f, 1.7f, 1.0f), -28f, pumpBody, warm);

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                float x = side * 11.8f * sx;
                AddWalkableDeck(routeRoot, "泵廊高台_" + label + "压台", new Vector2(x, 10.6f * sz), 2.15f,
                    5.6f * sx, 5.2f * sz, 0.28f, deck, rail, side < 0 ? cool : warm,
                    true, false, true, true, true);
                AddWalkableRamp(routeRoot, "泵廊高台_" + label + "坡道",
                    new Vector3(x, 0f, 3.2f * sz), new Vector3(x, 2.15f, 8.02f * sz),
                    3.2f * sx, 0.24f, deck, rail, side < 0 ? cool : warm);
            }
            AddFloorRing(root, "泵廊中心压力环", new Vector3(0f, 0.045f, 0.5f), 3.4f, 28, 0.12f, cool);
            device = new Vector3(-7.8f, 0.2f, -11.8f);
        }

        private static void BuildFreightSkeleton(Transform root, StageLayoutVariant variant, out Vector3 device)
        {
            Material cargoBlue = CargoMaterial(new Color(0.18f, 0.31f, 0.44f));
            Material cargoOrange = CargoMaterial(new Color(0.52f, 0.26f, 0.14f));
            Material trim = WallMaterial(SteelTrimColor);
            Material deck = DeckTreadMaterial(new Color(0.28f, 0.31f, 0.33f), 0.24f);
            Material glow = WorldFactory.Glow(AccentColor, 1.0f);
            Material cool = WorldFactory.Glow(CoolColor, 1.0f);

            bool mirror = variant == StageLayoutVariant.BrokenRailHub || variant == StageLayoutVariant.TwinLaneDepot;
            float mirrorSign = mirror ? -1f : 1f;

            float[] columnX = { -11.2f, 0f, 11.2f };
            float[] rowZ = { -6.5f, -1.5f, 5.2f };
            int index = 0;
            for (int c = 0; c < columnX.Length; c++)
            {
                for (int r = 0; r < rowZ.Length; r++)
                {
                    if (c == 1 && r == 1)
                        continue;
                    if (c == 2 && r == 0)
                        continue;
                    float z = rowZ[r] + (c == 1 ? 1.4f : 0f) + (c == 2 ? 1.2f : 0f);
                    Vector3 size = c == 1 ? new Vector3(2.4f, 2.45f, 3.9f) : new Vector3(2.5f, 2.45f, 3.6f);
                    Material mat = ((index + (mirror ? 1 : 0)) % 2 == 0) ? cargoBlue : cargoOrange;
                    AddContainerStack(root, "货巷集装箱_" + index, new Vector3(columnX[c], 0f, z), size, mat, trim, index % 3 == 0);
                    index++;
                }
            }
            ModelTheme palletTheme = ModelTheme.Structure(new Color(0.20f, 0.31f, 0.42f), CoolColor, AccentColor);
            AddBlenderCoverProp(root, "货巷南西挡箱", "Models/skeleton_cargo_pallet",
                new Vector3(-6.8f, 0f, -11.8f), new Vector3(2.5f, 1.45f, 1.8f), 180f, palletTheme);
            AddBlenderCoverProp(root, "货巷南东挡箱", "Models/skeleton_cargo_pallet",
                new Vector3(7.2f, 0f, -11.8f), new Vector3(2.5f, 1.45f, 1.8f), 195f, palletTheme);
            AddBlenderCatwalkArch(root, "货巷西巷龙门吊架", new Vector3(-5.6f, 0f, -3.6f), 0f, palletTheme);
            AddBlenderCatwalkArch(root, "货巷东巷龙门吊架", new Vector3(5.6f, 0f, 3.2f), 0f, palletTheme);
            AddCover(root, "货巷巷心矮墩", new Vector3(0f, 0.5f, 1.4f), new Vector3(2.2f, 1.0f, 1.1f));

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            AddWalkableDeck(routeRoot, "货巷上层路线_北龙门台", new Vector2(0f, 12.8f * sz), 2.5f,
                21.0f * sx, 3.6f * sz, 0.30f, deck, trim, glow,
                true, true, false, false, true, 4.5f * sx);
            AddWalkableRamp(routeRoot, "货巷上层路线_西坡道",
                new Vector3(-17.4f * sx, 0f, 12.8f * sz), new Vector3(-10.5f * sx, 2.5f, 12.8f * sz),
                3.1f * sz, 0.25f, deck, trim, cool);
            AddWalkableRamp(routeRoot, "货巷上层路线_东坡道",
                new Vector3(17.4f * sx, 0f, 12.8f * sz), new Vector3(10.5f * sx, 2.5f, 12.8f * sz),
                3.1f * sz, 0.25f, deck, trim, glow);
            Deco(root, "货巷西巷导流线", new Vector3(-5.6f * mirrorSign, 0.04f, 0f), new Vector3(0.12f, 0.03f, 22f), CoolColor, true);
            Deco(root, "货巷东巷导流线", new Vector3(5.6f * mirrorSign, 0.04f, 0f), new Vector3(0.12f, 0.03f, 22f), AccentColor, true);
            device = mirror ? new Vector3(-7.4f, 0.2f, -13.8f) : new Vector3(7.4f, 0.2f, -13.8f);
        }

        private static void BuildRingPipeSkeleton(Transform root, StageLayoutVariant variant, out Vector3 device)
        {
            Material pipeBody = PipeJacketMaterial(new Color(0.22f, 0.36f, 0.40f), 0.28f);
            Material deck = TrenchDeckMaterial(new Color(0.20f, 0.30f, 0.34f), 0.24f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.30f);
            Material cyanGlow = WorldFactory.Glow(new Color(0.30f, 0.88f, 1f), 1.05f);
            Material cool = WorldFactory.Glow(CoolColor, 0.95f);

            const float radius = 4.7f;
            for (int i = 0; i < 8; i++)
            {
                if (i == 0 || i == 2 || i == 4 || i == 5)
                    continue;
                float angle = i * 45f + 22.5f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * radius, 0.85f, 1.2f + Mathf.Sin(rad) * radius);
                AddOrientedCover(root, "环廊八角管墙_" + i, pos, new Vector3(3.0f, 1.7f, 0.85f), -angle - 90f, pipeBody, cyanGlow);
            }
            AddFloorRing(root, "环廊冷却井外环", new Vector3(0f, 0.05f, 1.2f), 2.2f, 28, 0.14f, cyanGlow);
            AddFloorRing(root, "环廊冷却井内环", new Vector3(0f, 0.055f, 1.2f), 1.2f, 20, 0.10f, cool);
            AddCover(root, "环廊外西前阀组", new Vector3(-12.6f, 0.7f, -9.8f), new Vector3(2.4f, 1.4f, 2.4f), customBody: pipeBody);
            AddCover(root, "环廊外东前阀组", new Vector3(12.6f, 0.7f, -9.8f), new Vector3(2.4f, 1.4f, 2.4f), customBody: pipeBody);
            ModelTheme tankTheme = ModelTheme.Structure(new Color(0.20f, 0.36f, 0.40f),
                new Color(0.30f, 0.88f, 1f), AccentColor);
            AddBlenderCoverProp(root, "环廊外西北泵箱", "Models/skeleton_coolant_tank",
                new Vector3(-7.8f, 0f, 13.6f), new Vector3(1.6f, 2.9f, 1.6f), 180f, tankTheme);
            AddBlenderCoverProp(root, "环廊外东北泵箱", "Models/skeleton_coolant_tank",
                new Vector3(7.8f, 0f, 13.6f), new Vector3(1.6f, 2.9f, 1.6f), 180f, tankTheme);

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                float x = side * 14.2f * sx;
                AddWalkableDeck(routeRoot, "环廊上层路线_" + label + "管廊", new Vector2(x, 1.2f * sz), 2.4f,
                    3.4f * sx, 12.6f * sz, 0.28f, deck, trim, cyanGlow,
                    false, false, true, true, true);
                AddWalkableRamp(routeRoot, "环廊上层路线_" + label + "南坡",
                    new Vector3(x, 0f, -11.6f * sz), new Vector3(x, 2.4f, -5.15f * sz),
                    2.8f * sx, 0.24f, deck, trim, cyanGlow);
                AddWalkableRamp(routeRoot, "环廊上层路线_" + label + "北坡",
                    new Vector3(x, 0f, 13.8f * sz), new Vector3(x, 2.4f, 7.55f * sz),
                    2.8f * sx, 0.24f, deck, trim, cool);
            }
            device = new Vector3(-8.8f, 0.2f, -10.8f);
        }

        private static void BuildLShapeSkeleton(Transform root, StageLayoutVariant variant, out Vector3 device)
        {
            Material deck = BridgeDeckMaterial(new Color(0.28f, 0.35f, 0.38f), 0.24f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.32f);
            Material cargoBody = CoverArmorMaterial(new Color(0.42f, 0.28f, 0.18f), 0.24f);
            Material cargoBodyB = CoverArmorMaterial(new Color(0.20f, 0.36f, 0.40f), 0.24f);
            Material glow = WorldFactory.Glow(AccentColor, 1.0f);
            Material cool = WorldFactory.Glow(CoolColor, 1.0f);

            bool flip = variant == StageLayoutVariant.OperationsHub;
            float sideSign = flip ? -1f : 1f;
            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;

            string sideName = flip ? "东" : "西";
            float longX = -sideSign * 11.5f * sx;
            float shortCenterX = (-sideSign * 6.2f) * sx;
            AddWalkableDeck(routeRoot, "装卸L台_" + sideName + "长翼", new Vector2(longX, 5.2f * sz), 2.2f,
                4.6f * sx, 15.6f * sz, 0.30f, deck, trim, glow,
                true, false, true, false, true, 3.6f * sx);
            AddWalkableDeck(routeRoot, "装卸L台_" + sideName + "短翼", new Vector2(shortCenterX, 11.2f * sz), 2.2f,
                11.0f * sx, 4.4f * sz, 0.30f, deck, trim, cool,
                true, false, false, false, false);
            AddWalkableRamp(routeRoot, "装卸L台_长翼南坡道",
                new Vector3(longX, 0f, -9.6f * sz), new Vector3(longX, 2.2f, -2.6f * sz),
                3.2f * sx, 0.24f, deck, trim, glow);

            float lowX = sideSign * 9.2f;
            AddCover(root, "装卸L掩体_横臂", new Vector3(lowX, 0.72f, -2.8f), new Vector3(7.6f, 1.44f, 1.2f), customBody: cargoBody);
            AddCover(root, "装卸L掩体_竖臂", new Vector3(lowX + sideSign * 3.2f, 0.72f, 3.2f), new Vector3(1.2f, 1.44f, 9.2f), customBody: cargoBody);
            AddBlenderCoverProp(root, "装卸L掩体_北转角箱", "Models/skeleton_cargo_pallet",
                new Vector3(lowX - sideSign * 4.5f, 0f, 12.8f), new Vector3(2.4f, 1.5f, 1.8f), sideSign * 24f,
                ModelTheme.Structure(new Color(0.20f, 0.36f, 0.40f), CoolColor, AccentColor));
            AddCover(root, "装卸L掩体_南前挡板", new Vector3(-sideSign * 4.6f, 0.65f, -10.8f), new Vector3(3.2f, 1.3f, 1.1f), customBody: cargoBodyB);
            AddOrientedCover(root, "装卸L掩体_斜向导流墩", new Vector3(sideSign * 1.8f, 0.65f, 4.6f), new Vector3(3.4f, 1.3f, 1.0f), sideSign * 35f, cargoBodyB, cool);
            device = new Vector3(-sideSign * 5.8f, 0.2f, -11.6f);
        }

        private static void BuildSunkenTrenchSkeleton(Transform root, out Vector3 device)
        {
            Material deck = TrenchCoverMaterial(new Color(0.24f, 0.34f, 0.33f), 0.24f);
            Material trenchFloor = TrenchLinerMaterial(new Color(0.15f, 0.22f, 0.23f), 0.24f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.32f);
            Material cool = WorldFactory.Glow(CoolColor, 1.0f);
            Material warm = WorldFactory.Glow(AccentColor, 1.0f);

            IndustrialCube("检修低槽深色铺装", root, new Vector3(0f, 0.015f, 0f), new Vector3(13.0f, 0.02f, 29f), trenchFloor, false);
            Deco(root, "检修低槽西灯线", new Vector3(-6.4f, 0.04f, 0f), new Vector3(0.12f, 0.03f, 27f), CoolColor, true);
            Deco(root, "检修低槽东灯线", new Vector3(6.4f, 0.04f, 0f), new Vector3(0.12f, 0.03f, 27f), AccentColor, true);

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                float x = side * 10.4f * sx;
                // 外侧护栏保留，内侧护栏留空方便跳到低槽撤离；南北护栏全开豁口接坡道。
                bool railWest = side < 0;
                bool railEast = side > 0;
                AddWalkableDeck(routeRoot, "低槽台地_" + label + "侧台", new Vector2(x, 1.0f * sz), 2.2f,
                    5.6f * sx, 15.0f * sz, 0.30f, deck, trim, side < 0 ? cool : warm,
                    false, false, railWest, railEast, false);
                AddWalkableRamp(routeRoot, "低槽台地_" + label + "南坡道",
                    new Vector3(x, 0f, -13.5f * sz), new Vector3(x, 2.2f, -6.48f * sz),
                    3.0f * sx, 0.24f, deck, trim, side < 0 ? cool : warm);
                AddWalkableRamp(routeRoot, "低槽台地_" + label + "北坡道",
                    new Vector3(x, 0f, 15.5f * sz), new Vector3(x, 2.2f, 8.52f * sz),
                    3.0f * sx, 0.24f, deck, trim, side < 0 ? cool : warm);
            }

            // 与侧台同高（2.2m）的横向联络桥，两端各嵌入侧台 0.4m，桥下保持 2.2m 净高可通行。
            AddWalkableDeck(routeRoot, "低槽跨桥_北联络桥", new Vector2(0f, 1.0f * sz), 2.2f,
                15.6f * sx, 3.2f * sz, 0.24f, deck, trim, cool,
                true, true, false, false, false);

            AddCover(root, "低槽内南导流墩", new Vector3(-2.8f, 0.45f, -4.2f), new Vector3(1.8f, 0.9f, 1.0f));
            AddCover(root, "低槽内北导流墩", new Vector3(2.8f, 0.45f, 5.2f), new Vector3(1.8f, 0.9f, 1.0f));
            device = new Vector3(-4.8f, 0.2f, -11.6f);
        }

        private static void BuildHighlandSkeleton(Transform root, StageLayoutVariant variant, out Vector3 device)
        {
            Material deck = BridgeDeckMaterial(new Color(0.29f, 0.32f, 0.40f), 0.26f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.34f);
            Material bodyA = CoverArmorMaterial(new Color(0.24f, 0.28f, 0.38f), 0.26f);
            Material cyan = WorldFactory.Glow(new Color(0.32f, 0.88f, 1f), 1.05f);
            Material warm = WorldFactory.Glow(AccentColor, 1.0f);

            bool eastHigh = variant != StageLayoutVariant.RadarWell;
            float mirror = eastHigh ? 1f : -1f;
            float hx = (eastHigh ? 6.8f : -6.8f) * GameRules.ArenaScaleX;
            Transform routeRoot = CreateUpperRouteRoot(root);
            string label = eastHigh ? "东" : "西";
            AddWalkableDeck(routeRoot, "高台阵地_" + label + "指挥台", new Vector2(hx, 2.0f * GameRules.ArenaScaleZ), 2.4f,
                8.4f * GameRules.ArenaScaleX, 13.2f * GameRules.ArenaScaleZ, 0.30f, deck, trim, cyan,
                true, true, false, true, true, 3.8f * GameRules.ArenaScaleX);
            AddWalkableRamp(routeRoot, "高台阵地_" + label + "南坡道",
                new Vector3(hx, 0f, -11.2f * GameRules.ArenaScaleZ), new Vector3(hx, 2.4f, -4.58f * GameRules.ArenaScaleZ),
                3.2f * GameRules.ArenaScaleX, 0.24f, deck, trim, cyan);
            AddWalkableRamp(routeRoot, "高台阵地_" + label + "内坡道",
                new Vector3(mirror * 0.8f, 0f, 2.0f * GameRules.ArenaScaleZ), new Vector3(mirror * 5.58f, 2.4f, 2.0f * GameRules.ArenaScaleZ),
                3.2f * GameRules.ArenaScaleZ, 0.24f, deck, trim, warm);

            float ox = -mirror * 13.2f;
            AddCover(root, "阶梯阵地前掩体", new Vector3(ox * 0.62f, 0.6f, -6.8f), new Vector3(3.4f, 1.2f, 1.2f), customBody: bodyA);
            AddCover(root, "阶梯阵地中掩体", new Vector3(ox * 0.88f, 0.75f, 0.6f), new Vector3(1.4f, 1.5f, 4.2f), customBody: bodyA);
            AddCover(root, "阶梯阵地后掩体", new Vector3(ox * 0.72f, 0.65f, 10.4f), new Vector3(4.2f, 1.3f, 1.3f), customBody: bodyA);
            AddCover(root, "高台下沿掩体", new Vector3(-mirror * 1.8f, 0.6f, -7.2f), new Vector3(3.0f, 1.2f, 1.0f), customBody: bodyA);
            AddFloorRing(root, "高台阵地雷达刻度环", new Vector3(-mirror * 8.4f * GameRules.ArenaScaleX, 0.045f, 3.4f * GameRules.ArenaScaleZ),
                2.6f, 28, 0.10f, cyan);
            device = new Vector3(-mirror * 5.4f, 0.2f, -11.8f);
        }

        private static void BuildGateBastionSkeleton(Transform root, out Vector3 device)
        {
            Material gateBody = CoverArmorMaterial(new Color(0.24f, 0.28f, 0.36f), 0.26f);
            Material deck = PlatformDeckMaterial(new Color(0.26f, 0.30f, 0.36f), 0.22f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.34f);
            Material hazard = HazardMaterial(0.7f, 0.05f);
            Material warm = WorldFactory.Glow(AccentColor, 1.05f);
            Material cool = WorldFactory.Glow(CoolColor, 0.95f);

            AddCover(root, "门闸左门柱", new Vector3(-6.2f, 2.0f, 1.4f), new Vector3(1.6f, 4.0f, 2.0f), customBody: gateBody);
            AddCover(root, "门闸右门柱", new Vector3(6.2f, 2.0f, 1.4f), new Vector3(1.6f, 4.0f, 2.0f), customBody: gateBody);
            IndustrialCube("门闸顶横梁", root, new Vector3(0f, 4.55f, 1.4f), new Vector3(14.8f, 0.85f, 2.1f), trim, true);
            IndustrialCube("门闸横梁警示条", root, new Vector3(0f, 4.15f, 0.32f), new Vector3(12.4f, 0.16f, 0.05f), hazard, false);
            AddCover(root, "门闸西南翼墙", new Vector3(-3.8f, 0.7f, -6.4f), new Vector3(2.8f, 1.4f, 1.1f), customBody: gateBody);
            AddCover(root, "门闸东南翼墙", new Vector3(3.8f, 0.7f, -6.4f), new Vector3(2.8f, 1.4f, 1.1f), customBody: gateBody);
            AddCover(root, "门闸北西掩体", new Vector3(-10.2f, 0.65f, 11.2f), new Vector3(2.6f, 1.3f, 1.2f), customBody: gateBody);
            AddCover(root, "门闸北东掩体", new Vector3(10.2f, 0.65f, 11.2f), new Vector3(2.6f, 1.3f, 1.2f), customBody: gateBody);

            AddBlenderCatwalkArch(root, "门闸南入口龙门拱架", new Vector3(0f, 0f, -9.4f), 0f,
                ModelTheme.Structure(new Color(0.24f, 0.31f, 0.34f), CoolColor, AccentColor));

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                float x = side * 11.8f * sx;
                AddWalkableDeck(routeRoot, "角楼_" + label + "哨台", new Vector2(x, 1.8f * sz), 2.2f,
                    5.2f * sx, 10.4f * sz, 0.30f, deck, trim, side < 0 ? cool : warm,
                    true, true, true, true, true, 3.4f * sx);
                AddWalkableRamp(routeRoot, "角楼_" + label + "南坡道",
                    new Vector3(x, 0f, -11.4f * sz), new Vector3(x, 2.2f, -3.4f * sz),
                    3.0f * sx, 0.24f, deck, trim, side < 0 ? cool : warm);
            }
            device = new Vector3(-3.8f, 0.2f, -11.2f);
        }

        private static void BuildFoundryPitSkeleton(Transform root, out Vector3 device)
        {
            Material basin = FoundryShellMaterial(new Color(0.38f, 0.23f, 0.17f), 0.26f);
            Material deck = FoundryBasinMaterial(new Color(0.32f, 0.23f, 0.19f), 0.26f);
            Material trim = WallMaterial(SteelTrimColor);
            Material warm = WorldFactory.Glow(AccentColor, 1.1f);
            Material cool = WorldFactory.Glow(CoolColor, 0.9f);

            AddFloorRing(root, "熔核外圈热环", new Vector3(0f, 0.045f, 2.0f), 7.2f, 36, 0.18f, warm);
            AddFloorRing(root, "熔核内圈冷却环", new Vector3(0f, 0.05f, 2.0f), 3.2f, 28, 0.12f, cool);
            float[] angles = { 10f, 65f, 125f, 170f, 215f, 325f };
            for (int i = 0; i < angles.Length; i++)
            {
                float rad = angles[i] * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 10.8f, 1.2f, 2.0f + Mathf.Sin(rad) * 10.8f);
                AddCover(root, "熔核散热塔_" + i, pos, new Vector3(2.1f, 2.4f, 2.1f), customBody: basin);
                Deco(root, "熔核散热塔热缝_" + i, new Vector3(pos.x, pos.y + 0.3f, pos.z - 1.08f),
                    new Vector3(1.1f, 0.14f, 0.04f), AccentColor, true);
            }
            AddCover(root, "熔核南西矮挡墙", new Vector3(-5.2f, 0.55f, -9.6f), new Vector3(2.8f, 1.1f, 1.0f), customBody: basin);
            AddCover(root, "熔核南东矮挡墙", new Vector3(5.2f, 0.55f, -9.6f), new Vector3(2.8f, 1.1f, 1.0f), customBody: basin);

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                float x = side * 15.0f * sx;
                AddWalkableDeck(routeRoot, "熔炉栈桥_" + label + "侧桥", new Vector2(x, 2.4f * sz), 2.4f,
                    3.6f * sx, 13.6f * sz, 0.28f, deck, trim, warm,
                    true, false, true, true, true);
                AddWalkableRamp(routeRoot, "熔炉栈桥_" + label + "南坡道",
                    new Vector3(x, 0f, -11.6f * sz), new Vector3(x, 2.4f, -4.4f * sz),
                    2.9f * sx, 0.24f, deck, trim, warm);
            }
            device = new Vector3(-7.6f, 0.2f, -11.4f);
        }

        private static void BuildStormGallerySkeleton(Transform root, out Vector3 device)
        {
            Material purpleBody = EclipseArmorMaterial(new Color(0.20f, 0.15f, 0.32f), 0.28f);
            Material purpleTrim = EclipseArmorMaterial(new Color(0.12f, 0.10f, 0.20f), 0.36f);
            Material deck = BridgeDeckMaterial(new Color(0.24f, 0.20f, 0.36f), 0.26f);
            Material violet = WorldFactory.Glow(new Color(0.66f, 0.38f, 1f), 1.1f);
            Material cyan = WorldFactory.Glow(new Color(0.32f, 0.88f, 1f), 0.95f);

            float[] towerZ = { -4.5f, 3.5f, 11.5f };
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                for (int i = 0; i < towerZ.Length; i++)
                {
                    Vector3 p = new Vector3(side * 7.6f, 1.7f, towerZ[i]);
                    AddCover(root, "天穹阵列塔_" + label + i, p, new Vector3(1.3f, 3.4f, 1.3f), customBody: purpleBody);
                    Deco(root, "天穹阵列塔灯芯_" + label + i, new Vector3(p.x - side * 0.68f, p.y, p.z),
                        new Vector3(0.05f, 2.1f, 0.18f), new Color(0.66f, 0.38f, 1f), true);
                }
                BeveledVisual("天穹高桁架_" + label, root, new Vector3(side * 7.6f, 4.2f, 3.5f),
                    new Vector3(0.44f, 0.30f, 18.2f), purpleTrim, true);
                Deco(root, "天穹地面导流线_" + label, new Vector3(side * 4.7f, 0.045f, 1.0f),
                    new Vector3(0.10f, 0.03f, 23f), new Color(0.56f, 0.34f, 0.95f), true);
            }

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                float x = side * 13.8f * sx;
                AddWalkableDeck(routeRoot, "天穹侧廊_" + label + "高廊", new Vector2(x, 2.4f * sz), 2.3f,
                    4.4f * sx, 18.0f * sz, 0.28f, deck, purpleTrim, side < 0 ? violet : cyan,
                    true, true, true, true, true, 3.4f * sx);
                AddWalkableRamp(routeRoot, "天穹侧廊_" + label + "南坡道",
                    new Vector3(x, 0f, -13.6f * sz), new Vector3(x, 2.3f, -6.6f * sz),
                    3.0f * sx, 0.24f, deck, purpleTrim, side < 0 ? violet : cyan);
            }
            device = new Vector3(-6.4f, 0.2f, -10.4f);
        }

        private static void BuildMoltenAntechamberSkeleton(Transform root, out Vector3 device)
        {
            Material body = ReactorHousingMaterial(new Color(0.32f, 0.24f, 0.22f), 0.28f);
            Material deck = FoundryBasinMaterial(new Color(0.28f, 0.24f, 0.22f), 0.26f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.30f);
            Material warm = WorldFactory.Glow(AccentColor, 1.05f);
            Material cool = WorldFactory.Glow(CoolColor, 0.95f);

            // 四座内外错位井环基座把中线拉成十字穿插通道，北侧高台可俯视前廊。
            AddCover(root, "前廊十字井台_西前座", new Vector3(-6.8f, 0.75f, -5.6f), new Vector3(3.0f, 1.5f, 2.0f), customBody: body);
            AddCover(root, "前廊十字井台_东后座", new Vector3(6.8f, 0.75f, 6.8f), new Vector3(3.0f, 1.5f, 2.0f), customBody: body);
            AddOrientedCover(root, "前廊十字井台_东北斜臂", new Vector3(7.4f, 0.65f, -4.6f), new Vector3(3.6f, 1.3f, 1.1f), -38f, body, warm);
            AddOrientedCover(root, "前廊十字井台_西南斜臂", new Vector3(-7.4f, 0.65f, 4.6f), new Vector3(3.6f, 1.3f, 1.1f), -38f, body, cool);
            AddFloorRing(root, "前廊十字井台_西井环", new Vector3(-6.8f, 0.048f, -5.6f), 2.6f, 24, 0.12f, cool);
            AddFloorRing(root, "前廊十字井台_东井环", new Vector3(6.8f, 0.048f, 6.8f), 2.6f, 24, 0.12f, warm);
            AddCover(root, "前廊十字井台_北西矮墙", new Vector3(-4.2f, 0.55f, 11.8f), new Vector3(2.6f, 1.1f, 1.0f), customBody: body);
            AddCover(root, "前廊十字井台_北东矮墙", new Vector3(4.2f, 0.55f, 11.8f), new Vector3(2.6f, 1.1f, 1.0f), customBody: body);

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            AddWalkableDeck(routeRoot, "前廊北桥_观景天桥", new Vector2(0f, 10.8f * sz), 2.3f,
                16.0f * sx, 3.4f * sz, 0.28f, deck, trim, warm,
                true, true, false, false, true);
            AddWalkableRamp(routeRoot, "前廊北桥_西坡道",
                new Vector3(-15.2f * sx, 0f, 10.8f * sz), new Vector3(-8.0f * sx, 2.3f, 10.8f * sz),
                2.9f * sz, 0.24f, deck, trim, cool);
            AddWalkableRamp(routeRoot, "前廊北桥_东坡道",
                new Vector3(15.2f * sx, 0f, 10.8f * sz), new Vector3(8.0f * sx, 2.3f, 10.8f * sz),
                2.9f * sz, 0.24f, deck, trim, warm);
            device = new Vector3(-6.6f, 0.2f, -11.4f);
        }

        private static void BuildCommandGalleryBridgeSkeleton(Transform root, out Vector3 device)
        {
            Material body = ColumnCladdingMaterial(new Color(0.24f, 0.31f, 0.35f), 0.28f);
            Material deck = BridgeDeckMaterial(new Color(0.25f, 0.34f, 0.39f), 0.26f);
            Material trim = WallMaterial(SteelTrimColor);
            Material cyan = WorldFactory.Glow(new Color(0.32f, 0.88f, 1f), 1.05f);
            Material warm = WorldFactory.Glow(AccentColor, 1.0f);

            // 地面两侧指挥台错位排列，中间留出南北贯通的宽廊道。
            AddCover(root, "双廊指挥台_西前席", new Vector3(-7.8f, 0.7f, -7.8f), new Vector3(2.6f, 1.4f, 3.4f), customBody: body);
            AddCover(root, "双廊指挥台_东前席", new Vector3(7.8f, 0.7f, -5.2f), new Vector3(2.6f, 1.4f, 3.4f), customBody: body);
            AddCover(root, "双廊指挥台_西后席", new Vector3(-7.8f, 0.7f, 5.4f), new Vector3(2.6f, 1.4f, 3.4f), customBody: body);
            AddCover(root, "双廊指挥台_东后席", new Vector3(7.8f, 0.7f, 7.8f), new Vector3(2.6f, 1.4f, 3.4f), customBody: body);
            AddCover(root, "双廊北主控台_西段", new Vector3(-4.2f, 0.75f, 13.4f), new Vector3(3.8f, 1.5f, 1.2f), customBody: body);
            AddCover(root, "双廊北主控台_东段", new Vector3(4.2f, 0.75f, 13.4f), new Vector3(3.8f, 1.5f, 1.2f), customBody: body);

            AddBlenderCatwalkArch(root, "双廊中段龙门拱架", new Vector3(0f, 0f, 2.6f), 0f,
                ModelTheme.Structure(new Color(0.24f, 0.31f, 0.35f), new Color(0.32f, 0.88f, 1f), AccentColor));

            // 两侧平行高架走廊配南北坡道，北端由空中连桥贯通，形成真正的外环指挥廊。
            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                float x = side * 15.2f * sx;
                AddWalkableDeck(routeRoot, "双廊上层_侧廊" + label, new Vector2(x, 0.6f * sz), 2.2f,
                    3.6f * sx, 20.0f * sz, 0.28f, deck, trim, side < 0 ? cyan : warm,
                    false, false, side < 0, side > 0, false);
                AddWalkableRamp(routeRoot, "双廊上层_" + label + "南坡道",
                    new Vector3(x, 0f, -16.0f * sz), new Vector3(x, 2.2f, -9.44f * sz),
                    3.0f * sx, 0.24f, deck, trim, side < 0 ? cyan : warm);
                AddWalkableRamp(routeRoot, "双廊上层_" + label + "北坡道",
                    new Vector3(x, 0f, 16.2f * sz), new Vector3(x, 2.2f, 10.64f * sz),
                    3.0f * sx, 0.24f, deck, trim, side < 0 ? cyan : warm);
            }
            AddWalkableDeck(routeRoot, "双廊上层_北端连桥", new Vector2(0f, 6.4f * sz), 2.2f,
                27.6f * sx, 3.0f * sz, 0.26f, deck, trim, cyan,
                true, true, false, false, false);
            device = new Vector3(6.4f, 0.2f, -11.8f);
        }

        private static void BuildPipeTrenchLaneSkeleton(Transform root, out Vector3 device)
        {
            Material pipe = PipeJacketMaterial(new Color(0.24f, 0.34f, 0.36f), 0.30f);
            Material deck = TrenchCoverMaterial(new Color(0.24f, 0.31f, 0.30f), 0.24f);
            Material trim = WallMaterial(SteelTrimColor);
            Material cool = WorldFactory.Glow(CoolColor, 1.0f);
            Material warm = WorldFactory.Glow(AccentColor, 1.0f);

            // 东西两条纵向管廊由 4 段箱体拼成，留 3 条东西横向通道，南侧走廊不封死出生点。
            float[] segZ = { -5.8f, 1.2f, 8.6f };
            int idx = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                string label = side < 0 ? "西" : "东";
                for (int s = 0; s < segZ.Length; s++)
                {
                    Vector3 p = new Vector3(side * 6.4f, 1.0f, segZ[s]);
                    AddCover(root, "深层管廊_" + label + "纵管" + s, p, new Vector3(2.2f, 2.0f, 4.4f), customBody: pipe);
                    Deco(root, "深层管廊_" + label + "顶灯" + s, new Vector3(p.x, p.y + 1.05f, p.z),
                        new Vector3(0.22f, 0.05f, 3.2f), side < 0 ? CoolColor : AccentColor, true);
                    idx++;
                }
            }
            AddCover(root, "深层管廊南中导流台", new Vector3(0f, 0.55f, -10.8f), new Vector3(3.4f, 1.1f, 1.0f), customBody: pipe);

            // 中线上空两座错开的横向连廊，各自配长坡道上下。
            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            AddWalkableDeck(routeRoot, "深层管廊上层_西横廊", new Vector2(-3.2f * sx, 2.2f * sz), 2.4f,
                10.4f * sx, 3.0f * sz, 0.28f, deck, trim, cool, true, false, false, false, false);
            AddWalkableRamp(routeRoot, "深层管廊上层_西坡道",
                new Vector3(-3.2f * sx, 0f, -4.8f * sz), new Vector3(-3.2f * sx, 2.4f, 0.72f * sz),
                2.8f * sx, 0.24f, deck, trim, cool);
            AddWalkableDeck(routeRoot, "深层管廊上层_东横廊", new Vector2(3.2f * sx, 10.8f * sz), 2.4f,
                10.4f * sx, 3.0f * sz, 0.28f, deck, trim, warm, false, true, false, false, false);
            AddWalkableRamp(routeRoot, "深层管廊上层_东坡道",
                new Vector3(3.2f * sx, 0f, 16.0f * sz), new Vector3(3.2f * sx, 2.4f, 12.28f * sz),
                2.8f * sx, 0.24f, deck, trim, warm);
            device = new Vector3(7.6f, 0.2f, -10.4f);
        }

        private static void BuildBrokenRailDepotSkeleton(Transform root, out Vector3 device)
        {
            Material girder = BridgeGirderMaterial(new Color(0.27f, 0.32f, 0.38f), 0.26f);
            Material deck = BridgeDeckMaterial(new Color(0.27f, 0.33f, 0.38f), 0.24f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.30f);
            Material cool = WorldFactory.Glow(CoolColor, 1.0f);
            Material warm = WorldFactory.Glow(AccentColor, 1.0f);

            // 四段 28 度斜列断轨路基，切断南北直射火线；断口错开形成之字形推进路线。
            Vector3[] railPos =
            {
                new Vector3(-8.6f, 0.65f, -6.8f), new Vector3(7.2f, 0.65f, -4.2f),
                new Vector3(-6.2f, 0.65f, 5.8f), new Vector3(8.8f, 0.65f, 7.6f)
            };
            for (int i = 0; i < railPos.Length; i++)
            {
                float yaw = i % 2 == 0 ? 28f : -28f;
                AddOrientedCover(root, "断轨货场_斜轨基座" + i, railPos[i], new Vector3(6.8f, 1.3f, 1.5f), yaw, girder, i % 2 == 0 ? cool : warm);
            }
            ModelTheme railPalletTheme = ModelTheme.Structure(new Color(0.27f, 0.32f, 0.38f), CoolColor, AccentColor);
            AddBlenderCoverProp(root, "断轨货场_西南枕木堆", "Models/skeleton_cargo_pallet",
                new Vector3(-13.8f, 0f, 11.8f), new Vector3(2.5f, 1.5f, 1.9f), 14f, railPalletTheme);
            AddBlenderCoverProp(root, "断轨货场_东南枕木堆", "Models/skeleton_cargo_pallet",
                new Vector3(13.8f, 0f, -11.6f), new Vector3(2.5f, 1.5f, 1.9f), 162f, railPalletTheme);

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            AddWalkableDeck(routeRoot, "断轨货场_断跨高架桥", new Vector2(-2.0f * sx, 11.8f * sz), 2.5f,
                16.8f * sx, 3.4f * sz, 0.28f, deck, trim, warm, true, true, false, false, true);
            AddWalkableRamp(routeRoot, "断轨货场_高架西坡",
                new Vector3(-17.6f * sx, 0f, 11.8f * sz), new Vector3(-10.4f * sx, 2.5f, 11.8f * sz),
                2.9f * sz, 0.24f, deck, trim, cool);
            AddWalkableRamp(routeRoot, "断轨货场_高架东坡",
                new Vector3(15.2f * sx, 0f, 11.8f * sz), new Vector3(6.4f * sx, 2.5f, 11.8f * sz),
                2.9f * sz, 0.24f, deck, trim, warm);
            device = new Vector3(-6.4f, 0.2f, -12.2f);
        }

        private static void BuildCryoPumpOctagonSkeleton(Transform root, out Vector3 device)
        {
            Material pump = ReactorHousingMaterial(new Color(0.20f, 0.36f, 0.42f), 0.30f);
            Material deck = TrenchDeckMaterial(new Color(0.20f, 0.33f, 0.38f), 0.24f);
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.30f);
            Material cyan = WorldFactory.Glow(new Color(0.30f, 0.88f, 1f), 1.05f);

            // 与第 4 关四缺口外环不同：本关中心是闭合八角低温井，四座外置低温泵塔呈四角对称分布。
            const float radius = 3.35f;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * radius, 0.78f, 2.4f + Mathf.Sin(rad) * radius);
                AddOrientedCover(root, "低温泵井_八角井壁" + i, pos, new Vector3(2.5f, 1.56f, 0.8f), -angle - 90f, pump, cyan);
            }
            AddFloorRing(root, "低温泵井_中央冷却环", new Vector3(0f, 0.05f, 2.4f), 2.0f, 28, 0.12f, cyan);
            Vector2[] pumps = { new Vector2(-10.6f, -5.6f), new Vector2(10.6f, -5.6f), new Vector2(-10.6f, 10.4f), new Vector2(10.6f, 10.4f) };
            for (int i = 0; i < pumps.Length; i++)
            {
                if (i == 1 || i == 3)
                {
                    AddBlenderCoverProp(root, "低温泵井_外置泵塔" + i, "Models/skeleton_coolant_tank",
                        new Vector3(pumps[i].x, 0f, pumps[i].y), new Vector3(1.8f, 2.75f, 1.8f), 180f,
                        ModelTheme.Structure(new Color(0.20f, 0.36f, 0.42f), new Color(0.30f, 0.88f, 1f), AccentColor));
                    continue;
                }
                AddCover(root, "低温泵井_外置泵塔" + i, new Vector3(pumps[i].x, 1.35f, pumps[i].y),
                    new Vector3(2.4f, 2.7f, 2.4f), customBody: pump);
            }

            Transform routeRoot = CreateUpperRouteRoot(root);
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            AddWalkableDeck(routeRoot, "低温泵井_北观景环台", new Vector2(0f, 14.0f * sz), 2.4f,
                22.0f * sx, 3.0f * sz, 0.28f, deck, trim, cyan, true, true, false, false, true);
            AddWalkableRamp(routeRoot, "低温泵井_西登高坡",
                new Vector3(-17.6f * sx, 0f, 14.0f * sz), new Vector3(-11.0f * sx, 2.4f, 14.0f * sz),
                2.7f * sz, 0.24f, deck, trim, cyan);
            AddWalkableRamp(routeRoot, "低温泵井_东登高坡",
                new Vector3(17.6f * sx, 0f, 14.0f * sz), new Vector3(11.0f * sx, 2.4f, 14.0f * sz),
                2.7f * sz, 0.24f, deck, trim, cyan);
            device = new Vector3(6.4f, 0.2f, -10.8f);
        }
    }
}
