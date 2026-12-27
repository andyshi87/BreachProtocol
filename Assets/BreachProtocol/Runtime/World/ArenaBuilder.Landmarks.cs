using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public static partial class ArenaBuilder
    {
        private static void BuildLandmarkFloor(Transform root, StageLayoutVariant variant)
        {
            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                {
                    Material westDeck = BridgeDeckMaterial(new Color(0.29f, 0.39f, 0.45f), 0.22f);
                    Material eastDeck = BridgeDeckMaterial(new Color(0.43f, 0.35f, 0.27f), 0.22f);
                    IndustrialCube("双桥西桥面铺装", root, new Vector3(-10.2f, 0.045f, -1.2f),
                        new Vector3(8.8f, 0.04f, 28.6f), westDeck, false);
                    IndustrialCube("双桥东桥面铺装", root, new Vector3(10.2f, 0.045f, -1.2f),
                        new Vector3(8.8f, 0.04f, 28.6f), eastDeck, false);
                    Deco(root, "双桥中央分隔带", new Vector3(0f, 0.04f, -1.0f),
                        new Vector3(2.2f, 0.03f, 27.2f), new Color(0.065f, 0.08f, 0.10f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * 5.65f;
                        Deco(root, "双桥侧缘导光" + side, new Vector3(x, 0.075f, -1.2f),
                            new Vector3(0.10f, 0.03f, 26.0f), side < 0 ? CoolColor : AccentColor, true);
                        AddFloorChevron(root, "双桥入口分流箭头" + side,
                            new Vector3(side * 5.65f, 0.08f, -12.2f),
                            WorldFactory.Material(side < 0 ? CoolColor : AccentColor, 0.2f, 0.34f), 1.15f, true);
                    }
                    break;
                }
                case StageLayoutVariant.CornerFoundry:
                {
                    Material basin = FoundryBasinMaterial(new Color(0.30f, 0.22f, 0.17f), 0.24f);
                    Material cornerPlate = FoundryBasinMaterial(new Color(0.23f, 0.20f, 0.18f), 0.20f);
                    IndustrialCube("四角熔铸中央熔池铺装", root, new Vector3(0f, 0.045f, 0f),
                        new Vector3(8.4f, 0.04f, 8.4f), basin, false);
                    for (int ix = -1; ix <= 1; ix += 2)
                    {
                        for (int iz = -1; iz <= 1; iz += 2)
                        {
                            IndustrialCube("四角熔铸角区铺装" + ix + "_" + iz, root,
                                new Vector3(ix * 12.2f, 0.04f, iz * 10.2f),
                                new Vector3(6.8f, 0.035f, 6.8f), cornerPlate, false);
                            float yaw = ix == iz ? -45f : 45f;
                            AddFloorBeam(root, "四角熔铸热槽" + ix + "_" + iz,
                                new Vector3(ix * 4.9f, 0.075f, iz * 4.9f),
                                new Vector3(4.2f, 0.025f, 0.18f), new Color(0.95f, 0.36f, 0.10f), true, yaw);
                        }
                    }
                    break;
                }
                case StageLayoutVariant.ServiceTrench:
                {
                    Material trenchDeck = TrenchDeckMaterial(new Color(0.20f, 0.31f, 0.30f), 0.24f);
                    Material sideDeck = TrenchDeckMaterial(new Color(0.16f, 0.24f, 0.24f), 0.22f);
                    IndustrialCube("检修沟主槽铺装", root, new Vector3(0f, 0.045f, -0.2f),
                        new Vector3(34.0f, 0.04f, 5.0f), trenchDeck, false);
                    IndustrialCube("检修沟南引道铺装", root, new Vector3(0f, 0.04f, -11.4f),
                        new Vector3(3.2f, 0.035f, 7.4f), sideDeck, false);
                    IndustrialCube("检修沟北引道铺装", root, new Vector3(0f, 0.04f, 11.0f),
                        new Vector3(3.2f, 0.035f, 7.0f), sideDeck, false);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        IndustrialCube("检修沟侧廊铺装" + side, root,
                            new Vector3(side * 17.2f, 0.04f, 0f),
                            new Vector3(2.8f, 0.035f, 28.5f), sideDeck, false);
                        Deco(root, "检修沟主槽边灯" + side,
                            new Vector3(0f, 0.078f, -0.2f + side * 2.72f),
                            new Vector3(31.5f, 0.03f, 0.10f), CoolColor, true);
                        Deco(root, "检修沟侧廊导向线" + side,
                            new Vector3(side * 15.8f, 0.075f, 0f),
                            new Vector3(0.09f, 0.03f, 26.5f), side < 0 ? CoolColor : AccentColor, true);
                    }
                    break;
                }
                case StageLayoutVariant.AegisRing:
                {
                    Material inlay = AegisInlayMaterial(new Color(0.27f, 0.38f, 0.44f), 0.26f);
                    Material core = AegisInlayMaterial(new Color(0.20f, 0.30f, 0.36f), 0.22f);
                    IndustrialCube("环形护盾中心铺装", root, new Vector3(0f, 0.04f, 0f),
                        new Vector3(5.4f, 0.035f, 5.4f), core, false);
                    AddFloorRing(root, "环形护盾内圈铺装", new Vector3(0f, 0.055f, 0f),
                        5.6f, 24, 1.15f, inlay);
                    AddFloorRing(root, "环形护盾外圈铺装", new Vector3(0f, 0.055f, 0f),
                        10.8f, 32, 1.10f, inlay);
                    AddFloorRing(root, "环形护盾外沿导光", new Vector3(0f, 0.082f, 0f),
                        10.8f, 32, 0.10f, WorldFactory.Glow(CoolColor, 1.05f));
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 45f;
                        float radians = angle * Mathf.Deg2Rad;
                        Vector3 point = new Vector3(Mathf.Sin(radians) * 7.8f, 0.078f,
                            Mathf.Cos(radians) * 7.8f);
                        AddFloorBeam(root, "环形护盾径向刻度" + i, point,
                            new Vector3(1.15f, 0.025f, 0.16f), CoolColor, true, angle);
                    }
                    break;
                }
                case StageLayoutVariant.EclipseGate:
                {
                    Material axisTile = EclipseTileMaterial(new Color(0.23f, 0.18f, 0.34f), 0.24f);
                    Material wingTile = EclipseTileMaterial(new Color(0.16f, 0.14f, 0.22f), 0.22f);
                    IndustrialCube("星蚀门廊中轴铺装", root, new Vector3(0f, 0.045f, -1.5f),
                        new Vector3(4.8f, 0.04f, 27.0f), axisTile, false);
                    IndustrialCube("星蚀门廊西翼铺装", root, new Vector3(-12.5f, 0.04f, -2.0f),
                        new Vector3(9.2f, 0.035f, 10.0f), wingTile, false);
                    IndustrialCube("星蚀门廊东翼铺装", root, new Vector3(12.5f, 0.04f, 3.5f),
                        new Vector3(9.2f, 0.035f, 10.0f), wingTile, false);
                    AddFloorRing(root, "星蚀门廊中心环", new Vector3(0f, 0.072f, 0f),
                        4.1f, 24, 0.62f, WorldFactory.Glow(new Color(0.58f, 0.32f, 0.95f), 0.88f));
                    AddFloorRing(root, "星蚀门廊外环", new Vector3(0f, 0.072f, 0f),
                        5.0f, 28, 0.12f, WorldFactory.Glow(new Color(0.34f, 0.72f, 0.96f), 0.76f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Deco(root, "星蚀门廊轴向导光" + side,
                            new Vector3(side * 2.15f, 0.08f, -1.5f),
                            new Vector3(0.09f, 0.03f, 25.0f),
                            new Color(0.62f, 0.36f, 1f), true);
                    }
                    break;
                }
            }
        }

        private static void BuildLandmarkCover(Transform root, StageLayoutVariant variant)
        {
            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                {
                    Material body = BridgeDeckMaterial(new Color(0.25f, 0.33f, 0.38f), 0.26f);
                    Material top = BridgeDeckMaterial(new Color(0.16f, 0.21f, 0.25f), 0.30f);
                    AddCover(root, "双桥中央隔离墩南", new Vector3(0f, 0.45f, -7.2f),
                        new Vector3(1.0f, 0.9f, 5.4f), null, body, top);
                    AddCover(root, "双桥中央隔离墩北", new Vector3(0f, 0.45f, 5.4f),
                        new Vector3(1.0f, 0.9f, 6.4f), null, body, top);
                    AddCover(root, "双桥西桥中段掩体", new Vector3(-10.8f, 0.55f, -7.0f),
                        new Vector3(2.6f, 1.1f, 1.3f), null, body, top);
                    AddCover(root, "双桥西桥北段掩体", new Vector3(-11.6f, 0.65f, 4.6f),
                        new Vector3(2.2f, 1.3f, 2.4f), null, body, top);
                    AddCover(root, "双桥东桥中段掩体", new Vector3(10.8f, 0.55f, -5.2f),
                        new Vector3(2.6f, 1.1f, 1.3f), null, body, top);
                    AddCover(root, "双桥东桥北段掩体", new Vector3(11.6f, 0.65f, 6.0f),
                        new Vector3(2.2f, 1.3f, 2.4f), null, body, top);
                    AddCover(root, "双桥西南外沿掩体", new Vector3(-16.6f, 0.55f, -8.0f),
                        new Vector3(2.4f, 1.1f, 1.2f), null, body, top);
                    AddCover(root, "双桥东北外沿掩体", new Vector3(16.6f, 0.55f, 8.2f),
                        new Vector3(2.4f, 1.1f, 1.2f), null, body, top);
                    break;
                }
                case StageLayoutVariant.CornerFoundry:
                {
                    Material body = FoundryBasinMaterial(new Color(0.30f, 0.22f, 0.18f), 0.28f);
                    Material top = FoundryBasinMaterial(new Color(0.18f, 0.15f, 0.14f), 0.34f);
                    AddAngledCover(root, "熔铸西南内斜掩体", new Vector3(-4.7f, 0.65f, -4.7f),
                        new Vector3(3.4f, 1.3f, 0.8f), 45f, body, top);
                    AddAngledCover(root, "熔铸东南内斜掩体", new Vector3(4.7f, 0.65f, -4.7f),
                        new Vector3(3.4f, 1.3f, 0.8f), -45f, body, top);
                    AddAngledCover(root, "熔铸西北内斜掩体", new Vector3(-4.7f, 0.65f, 4.7f),
                        new Vector3(3.4f, 1.3f, 0.8f), -45f, body, top);
                    AddAngledCover(root, "熔铸东北内斜掩体", new Vector3(4.7f, 0.65f, 4.7f),
                        new Vector3(3.4f, 1.3f, 0.8f), 45f, body, top);
                    AddAngledCover(root, "熔铸西南外斜掩体", new Vector3(-12.0f, 0.6f, -7.8f),
                        new Vector3(4.0f, 1.2f, 0.9f), 35f, body, top);
                    AddAngledCover(root, "熔铸东南外斜掩体", new Vector3(12.0f, 0.6f, -7.8f),
                        new Vector3(4.0f, 1.2f, 0.9f), -35f, body, top);
                    AddAngledCover(root, "熔铸西北外斜掩体", new Vector3(-12.0f, 0.6f, 7.8f),
                        new Vector3(4.0f, 1.2f, 0.9f), -35f, body, top);
                    AddAngledCover(root, "熔铸东北外斜掩体", new Vector3(12.0f, 0.6f, 7.8f),
                        new Vector3(4.0f, 1.2f, 0.9f), 35f, body, top);
                    AddCover(root, "熔铸西侧炉料箱", new Vector3(-16.6f, 0.7f, 0f),
                        new Vector3(1.6f, 1.4f, 2.8f), null, body, top);
                    AddCover(root, "熔铸东侧炉料箱", new Vector3(16.6f, 0.7f, 0f),
                        new Vector3(1.6f, 1.4f, 2.8f), null, body, top);
                    break;
                }
                case StageLayoutVariant.ServiceTrench:
                {
                    Material body = TrenchDeckMaterial(new Color(0.22f, 0.32f, 0.31f), 0.26f);
                    Material top = TrenchDeckMaterial(new Color(0.13f, 0.20f, 0.20f), 0.32f);
                    AddCover(root, "检修沟南侧西墙", new Vector3(-10.25f, 0.60f, -4.2f),
                        new Vector3(12.5f, 1.2f, 0.8f), null, body, top);
                    AddCover(root, "检修沟南侧东墙", new Vector3(10.25f, 0.60f, -4.2f),
                        new Vector3(12.5f, 1.2f, 0.8f), null, body, top);
                    AddCover(root, "检修沟北侧西墙", new Vector3(-10.25f, 0.60f, 3.8f),
                        new Vector3(12.5f, 1.2f, 0.8f), null, body, top);
                    AddCover(root, "检修沟北侧东墙", new Vector3(10.25f, 0.60f, 3.8f),
                        new Vector3(12.5f, 1.2f, 0.8f), null, body, top);
                    AddCover(root, "检修沟西槽内掩体", new Vector3(-6.2f, 0.50f, -0.2f),
                        new Vector3(2.4f, 1.0f, 1.4f), null, body, top);
                    AddCover(root, "检修沟东槽内掩体", new Vector3(6.2f, 0.50f, -0.2f),
                        new Vector3(2.4f, 1.0f, 1.4f), null, body, top);
                    AddCover(root, "检修沟中央泵组", new Vector3(0f, 0.65f, -0.6f),
                        new Vector3(2.6f, 1.3f, 1.6f), null, body, top);
                    AddCover(root, "检修沟西南侧廊掩体", new Vector3(-17.0f, 0.70f, -9.0f),
                        new Vector3(2.2f, 1.4f, 2.8f), null, body, top);
                    AddCover(root, "检修沟东北侧廊掩体", new Vector3(17.0f, 0.70f, 9.0f),
                        new Vector3(2.2f, 1.4f, 2.8f), null, body, top);
                    break;
                }
                case StageLayoutVariant.AegisRing:
                {
                    Material body = AegisInlayMaterial(new Color(0.22f, 0.33f, 0.40f), 0.28f);
                    Material top = AegisInlayMaterial(new Color(0.16f, 0.25f, 0.31f), 0.32f);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 45f;
                        float radians = angle * Mathf.Deg2Rad;
                        Vector3 point = new Vector3(Mathf.Sin(radians) * 9.5f, 0.62f,
                            Mathf.Cos(radians) * 9.5f);
                        AddAngledCover(root, "环形护盾弧形掩体" + i, point,
                            new Vector3(4.2f, 1.25f, 0.85f), angle, body, top);
                    }
                    float[] anchorAngles = { 45f, 135f, 225f, 315f };
                    for (int i = 0; i < anchorAngles.Length; i++)
                    {
                        float radians = anchorAngles[i] * Mathf.Deg2Rad;
                        Vector3 point = new Vector3(Mathf.Sin(radians) * 11.6f, 1.1f,
                            Mathf.Cos(radians) * 11.6f);
                        AddAngledCover(root, "环形护盾外圈锚柱" + i, point,
                            new Vector3(1.3f, 2.2f, 1.3f), anchorAngles[i], body, top);
                    }
                    break;
                }
                case StageLayoutVariant.EclipseGate:
                {
                    Material body = EclipseTileMaterial(new Color(0.22f, 0.17f, 0.34f), 0.26f);
                    Material top = EclipseTileMaterial(new Color(0.13f, 0.11f, 0.21f), 0.32f);
                    AddCover(root, "星蚀南门西墙", new Vector3(-7.2f, 0.80f, -7.0f),
                        new Vector3(9.6f, 1.5f, 0.85f), null, body, top);
                    AddCover(root, "星蚀南门东墙", new Vector3(7.2f, 0.80f, -7.0f),
                        new Vector3(9.6f, 1.5f, 0.85f), null, body, top);
                    AddCover(root, "星蚀中门西墙", new Vector3(-8.0f, 0.75f, 0.5f),
                        new Vector3(8.0f, 1.4f, 0.85f), null, body, top);
                    AddCover(root, "星蚀中门东墙", new Vector3(6.5f, 0.75f, 0.5f),
                        new Vector3(8.0f, 1.4f, 0.85f), null, body, top);
                    AddCover(root, "星蚀北门西墙", new Vector3(-7.2f, 0.80f, 7.5f),
                        new Vector3(9.6f, 1.5f, 0.85f), null, body, top);
                    AddCover(root, "星蚀北门东墙", new Vector3(7.2f, 0.80f, 7.5f),
                        new Vector3(9.6f, 1.5f, 0.85f), null, body, top);
                    AddCover(root, "星蚀西门廊侧翼", new Vector3(-14.5f, 0.70f, -3.2f),
                        new Vector3(2.4f, 1.4f, 3.0f), null, body, top);
                    AddCover(root, "星蚀东门廊侧翼", new Vector3(14.5f, 0.70f, 4.2f),
                        new Vector3(2.4f, 1.4f, 3.0f), null, body, top);
                    break;
                }
            }
        }

        private static void BuildLandmarkAtmosphere(Transform root, StageLayoutVariant variant)
        {
            Material puddle = WorldFactory.WetSurface("Art/Fx/PuddleMask",
                new Color(0.20f, 0.25f, 0.28f), 0.34f, 0.94f);
            Material coolShaft = WorldFactory.LightShaft("Art/Fx/LightShaft",
                new Color(0.60f, 0.82f, 1f), 0.13f);
            Material warmShaft = WorldFactory.LightShaft("Art/Fx/LightShaft",
                new Color(1f, 0.68f, 0.38f), 0.12f);
            Material violetShaft = WorldFactory.LightShaft("Art/Fx/LightShaft",
                new Color(0.68f, 0.42f, 1f), 0.11f);
            Quaternion floorRotation = Quaternion.Euler(90f, 0f, 0f);
            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                    AddLandmarkPuddle(root, "双桥西侧积水", new Vector3(-10.4f, 0.052f, -8.6f),
                        new Vector2(5.0f, 2.2f), puddle, floorRotation);
                    AddLandmarkPuddle(root, "双桥东侧积水", new Vector3(10.6f, 0.052f, 3.0f),
                        new Vector2(5.2f, 2.4f), puddle, floorRotation);
                    AddLandmarkShaft(root, "双桥西侧光束", new Vector3(-10.4f, 4.35f, -4.0f),
                        new Vector2(3.0f, 5.8f), coolShaft);
                    AddLandmarkShaft(root, "双桥东侧光束", new Vector3(10.4f, 4.35f, 4.0f),
                        new Vector2(3.0f, 5.8f), warmShaft);
                    break;
                case StageLayoutVariant.CornerFoundry:
                    AddLandmarkPuddle(root, "熔铸西南积水", new Vector3(-12.0f, 0.052f, -9.0f),
                        new Vector2(4.4f, 2.0f), puddle, floorRotation);
                    AddLandmarkPuddle(root, "熔铸东北积水", new Vector3(12.0f, 0.052f, 9.0f),
                        new Vector2(4.6f, 2.1f), puddle, floorRotation);
                    AddLandmarkShaft(root, "熔铸西南热光", new Vector3(-12.0f, 4.35f, -8.0f),
                        new Vector2(3.0f, 5.8f), warmShaft);
                    AddLandmarkShaft(root, "熔铸东北热光", new Vector3(12.0f, 4.35f, 8.0f),
                        new Vector2(3.0f, 5.8f), warmShaft);
                    AddLandmarkShaft(root, "熔铸中央热光", new Vector3(0f, 4.35f, 0f),
                        new Vector2(3.3f, 5.8f), warmShaft);
                    break;
                case StageLayoutVariant.ServiceTrench:
                    AddLandmarkPuddle(root, "检修沟西段积水", new Vector3(-8.0f, 0.052f, -0.6f),
                        new Vector2(5.2f, 2.0f), puddle, floorRotation);
                    AddLandmarkPuddle(root, "检修沟东段积水", new Vector3(7.8f, 0.052f, 0.2f),
                        new Vector2(5.0f, 2.0f), puddle, floorRotation);
                    AddLandmarkShaft(root, "检修沟西廊光束", new Vector3(-15.8f, 4.35f, 0f),
                        new Vector2(2.6f, 5.8f), coolShaft);
                    AddLandmarkShaft(root, "检修沟东廊光束", new Vector3(15.8f, 4.35f, 0f),
                        new Vector2(2.6f, 5.8f), coolShaft);
                    AddLandmarkShaft(root, "检修沟中央光束", new Vector3(0f, 4.35f, -0.4f),
                        new Vector2(3.0f, 5.8f), coolShaft);
                    break;
                case StageLayoutVariant.AegisRing:
                    AddLandmarkPuddle(root, "护盾环西南积水", new Vector3(-8.0f, 0.052f, -8.0f),
                        new Vector2(4.2f, 2.0f), puddle, floorRotation);
                    AddLandmarkPuddle(root, "护盾环东北积水", new Vector3(8.0f, 0.052f, 8.0f),
                        new Vector2(4.2f, 2.0f), puddle, floorRotation);
                    AddLandmarkShaft(root, "护盾环西侧光束", new Vector3(-10.8f, 4.35f, 0f),
                        new Vector2(2.8f, 5.8f), coolShaft);
                    AddLandmarkShaft(root, "护盾环东侧光束", new Vector3(10.8f, 4.35f, 0f),
                        new Vector2(2.8f, 5.8f), coolShaft);
                    AddLandmarkShaft(root, "护盾环核心光束", new Vector3(0f, 4.35f, 7.5f),
                        new Vector2(3.0f, 5.8f), coolShaft);
                    break;
                case StageLayoutVariant.EclipseGate:
                    AddLandmarkPuddle(root, "星蚀门廊南段积水", new Vector3(-2.4f, 0.052f, -10.8f),
                        new Vector2(3.4f, 1.8f), puddle, floorRotation);
                    AddLandmarkPuddle(root, "星蚀门廊中段积水", new Vector3(2.8f, 0.052f, 3.8f),
                        new Vector2(3.6f, 1.8f), puddle, floorRotation);
                    AddLandmarkShaft(root, "星蚀门廊南门光", new Vector3(0f, 4.35f, -6.2f),
                        new Vector2(2.8f, 5.8f), violetShaft);
                    AddLandmarkShaft(root, "星蚀门廊中门光", new Vector3(0f, 4.35f, 1.5f),
                        new Vector2(3.0f, 5.8f), violetShaft);
                    AddLandmarkShaft(root, "星蚀门廊北门光", new Vector3(0f, 4.35f, 8.4f),
                        new Vector2(3.0f, 5.8f), violetShaft);
                    break;
            }
        }

        private static void AddLandmarkPuddle(Transform root, string name, Vector3 position, Vector2 size,
            Material material, Quaternion rotation)
        {
            WorldFactory.Visual(PrimitiveType.Quad, name, root, position,
                new Vector3(size.x, size.y, 1f), material, false, rotation);
        }

        private static void AddLandmarkShaft(Transform root, string name, Vector3 position, Vector2 size,
            Material material)
        {
            WorldFactory.Visual(PrimitiveType.Quad, name + "_A", root, position,
                new Vector3(size.x, size.y, 1f), material, false);
            WorldFactory.Visual(PrimitiveType.Quad, name + "_B", root, position,
                new Vector3(size.x, size.y, 1f), material, false, Quaternion.Euler(0f, 90f, 0f));
        }

        private static void BuildLandmarkUpperRoutes(Transform root, StageLayoutVariant variant)
        {
            float sx = root.lossyScale.x;
            float sz = root.lossyScale.z;
            Transform routeRoot = CreateUpperRouteRoot(root);
            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                {
                    Material deck = BridgeDeckMaterial(new Color(0.29f, 0.39f, 0.45f), 0.26f);
                    Material rail = BridgeDeckMaterial(new Color(0.14f, 0.20f, 0.24f), 0.34f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        string label = side < 0 ? "西" : "东";
                        string pathName = "双桥上层路线_" + label + "桥";
                        float x = side * 14.0f * sx;
                        Material glow = WorldFactory.Glow(side < 0 ? CoolColor : AccentColor, 1.0f);
                        AddWalkableDeck(routeRoot, pathName, new Vector2(x, 1.2f * sz), 4.8f,
                            3.35f * sx, 21.2f * sz, 0.34f, deck, rail, glow,
                            true, false, true, true, true);
                        AddWalkableRamp(routeRoot, "双桥上层路线_" + label + "坡道",
                            new Vector3(x, 0f, -16.6f * sz), new Vector3(x, 4.8f, -9.44f * sz),
                            3.15f * sx, 0.26f, deck, rail, glow);
                    }
                    break;
                }
                case StageLayoutVariant.CornerFoundry:
                {
                    Material deck = FoundryBasinMaterial(new Color(0.31f, 0.23f, 0.18f), 0.28f);
                    Material rail = FoundryBasinMaterial(new Color(0.17f, 0.14f, 0.13f), 0.36f);
                    Material glow = WorldFactory.Glow(AccentColor, 1.0f);
                    AddWalkableDeck(routeRoot, "熔炉上层路线_北天桥", new Vector2(0f, 10.5f * sz), 3.0f,
                        24.4f * sx, 3.0f * sz, 0.30f, deck, rail, glow,
                        true, true, false, false, true);
                    AddWalkableRamp(routeRoot, "熔炉上层路线_西坡道",
                        new Vector3(-18.2f * sx, 0f, 10.5f * sz),
                        new Vector3(-12.14f * sx, 3.0f, 10.5f * sz),
                        3.0f * sz, 0.26f, deck, rail, glow);
                    AddWalkableRamp(routeRoot, "熔炉上层路线_东坡道",
                        new Vector3(18.2f * sx, 0f, 10.5f * sz),
                        new Vector3(12.14f * sx, 3.0f, 10.5f * sz),
                        3.0f * sz, 0.26f, deck, rail, glow);
                    break;
                }
                case StageLayoutVariant.ServiceTrench:
                {
                    Material deck = TrenchDeckMaterial(new Color(0.20f, 0.32f, 0.31f), 0.27f);
                    Material rail = TrenchDeckMaterial(new Color(0.11f, 0.19f, 0.19f), 0.35f);
                    Material glow = WorldFactory.Glow(CoolColor, 1.0f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        string label = side < 0 ? "西" : "东";
                        string pathName = "沟槽上层路线_" + label + "跨桥";
                        float x = side * 7.2f * sx;
                        AddWalkableDeck(routeRoot, pathName, new Vector2(x, 0f), 2.45f,
                            3.8f * sx, 10.8f * sz, 0.28f, deck, rail, glow,
                            false, false, true, true, true);
                        AddWalkableRamp(routeRoot, pathName + "_南坡道",
                            new Vector3(x, 0f, -11.2f * sz), new Vector3(x, 2.45f, -5.42f * sz),
                            2.15f * sx, 0.24f, deck, rail, glow);
                        AddWalkableRamp(routeRoot, pathName + "_北坡道",
                            new Vector3(x, 0f, 11.2f * sz), new Vector3(x, 2.45f, 5.42f * sz),
                            2.15f * sx, 0.24f, deck, rail, glow);
                    }
                    break;
                }
                case StageLayoutVariant.AegisRing:
                {
                    Material deck = AegisInlayMaterial(new Color(0.25f, 0.37f, 0.43f), 0.28f);
                    Material rail = AegisInlayMaterial(new Color(0.13f, 0.23f, 0.29f), 0.36f);
                    Material glow = WorldFactory.Glow(new Color(0.32f, 0.88f, 1f), 1.0f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        string label = side < 0 ? "西" : "东";
                        string pathName = "护盾上层路线_" + label + "翼桥";
                        float x = side * 11.0f * sx;
                        AddWalkableDeck(routeRoot, pathName, new Vector2(x, 0f), 2.8f,
                            3.6f * sx, 11.2f * sz, 0.28f, deck, rail, glow,
                            false, false, true, true, true);
                        AddWalkableRamp(routeRoot, pathName + "_南坡道",
                            new Vector3(x, 0f, -11.4f * sz), new Vector3(x, 2.8f, -5.62f * sz),
                            2.5f * sx, 0.24f, deck, rail, glow);
                        AddWalkableRamp(routeRoot, pathName + "_北坡道",
                            new Vector3(x, 0f, 11.4f * sz), new Vector3(x, 2.8f, 5.62f * sz),
                            2.5f * sx, 0.24f, deck, rail, glow);
                    }
                    break;
                }
                case StageLayoutVariant.EclipseGate:
                {
                    Material deck = EclipseTileMaterial(new Color(0.23f, 0.18f, 0.36f), 0.28f);
                    Material rail = EclipseTileMaterial(new Color(0.12f, 0.10f, 0.21f), 0.38f);
                    Material glow = WorldFactory.Glow(new Color(0.64f, 0.38f, 1f), 1.0f);
                    AddWalkableDeck(routeRoot, "门廊上层路线_星蚀桥", new Vector2(0f, 5.4f * sz), 3.45f,
                        16.4f * sx, 4.0f * sz, 0.30f, deck, rail, glow,
                        true, true, true, true, false, 3.7f * sx);
                    AddWalkableRamp(routeRoot, "门廊上层路线_中央坡道",
                        new Vector3(0f, 0f, -2.6f * sz), new Vector3(0f, 3.45f, 3.42f * sz),
                        3.3f * sx, 0.26f, deck, rail, glow);
                    ModelLibrary.Spawn("Models/portal_support_frame", routeRoot, "门廊入口 Blender 门架",
                        new Vector3(0f, 0f, -2.55f * sz), Quaternion.identity,
                        new Vector3(sx, 1f, sz), Layers.World,
                        ModelTheme.Structure(rail.color, glow.color, glow.color), true);
                    // 门架两根立柱在局部 x = ±1.92*sx，给每根立柱补实体碰撞（避开中央坡道通道）。
                    for (int post = -1; post <= 1; post += 2)
                    {
                        SolidColliderBox(routeRoot, "门廊入口门架实体立柱" + post,
                            new Vector3(post * 1.92f * sx, 1.47f, -2.55f * sz),
                            new Vector3(0.44f * sx, 2.94f, 0.62f * sz));
                    }
                    break;
                }
            }
        }

        private static Transform CreateUpperRouteRoot(Transform root)
        {
            GameObject routeRoot = new GameObject("上层路线真实尺度组");
            routeRoot.transform.SetParent(root, false);
            Vector3 scale = root.lossyScale;
            routeRoot.transform.localScale = new Vector3(
                1f / Mathf.Max(0.01f, scale.x),
                1f / Mathf.Max(0.01f, scale.y),
                1f / Mathf.Max(0.01f, scale.z));
            return routeRoot.transform;
        }

        private static GameObject AddWalkableDeck(Transform root, string name, Vector2 center, float topY,
            float width, float depth, float thickness, Material deck, Material rail, Material glow,
            bool railNorth, bool railSouth, bool railWest, bool railEast, bool supports,
            float southRailGap = 0f)
        {
            GameObject platform = new GameObject(name);
            platform.transform.SetParent(root, false);
            platform.transform.localPosition = new Vector3(center.x, topY - thickness * 0.5f, center.y);
            platform.layer = Layers.World;
            platform.isStatic = true;
            BoxCollider collider = platform.AddComponent<BoxCollider>();
            collider.size = new Vector3(width, thickness, depth);
            WorldFactory.BeveledBox(name + "_甲板", platform.transform, Vector3.zero,
                new Vector3(width, thickness, depth), deck, true, null, Layers.World);

            float surface = thickness * 0.5f;
            if (railNorth)
                AddDeckRailX(platform.transform, name + "_北护栏", 0f, depth * 0.5f - 0.05f, width,
                    surface, rail, glow);
            if (railSouth)
            {
                if (southRailGap > 0f)
                {
                    float segment = Mathf.Max(0.2f, (width - southRailGap) * 0.5f);
                    float offset = southRailGap * 0.5f + segment * 0.5f;
                    AddDeckRailX(platform.transform, name + "_南护栏西", -offset, -depth * 0.5f + 0.05f,
                        segment, surface, rail, glow);
                    AddDeckRailX(platform.transform, name + "_南护栏东", offset, -depth * 0.5f + 0.05f,
                        segment, surface, rail, glow);
                }
                else
                {
                    AddDeckRailX(platform.transform, name + "_南护栏", 0f, -depth * 0.5f + 0.05f, width,
                        surface, rail, glow);
                }
            }
            if (railWest)
                AddDeckRailZ(platform.transform, name + "_西护栏", -width * 0.5f + 0.05f, depth,
                    surface, rail, glow);
            if (railEast)
                AddDeckRailZ(platform.transform, name + "_东护栏", width * 0.5f - 0.05f, depth,
                    surface, rail, glow);

            if (supports && topY > thickness + 0.35f)
            {
                float supportHeight = topY - thickness;
                bool supportsAlongX = width >= depth;
                int count = supportsAlongX ? 3 : 3;
                for (int i = 0; i < count; i++)
                {
                    float t = count == 1 ? 0f : -1f + i * 2f / (count - 1);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 position = supportsAlongX
                            ? new Vector3(center.x + t * (width * 0.5f - 0.30f),
                                supportHeight * 0.5f, center.y + side * (depth * 0.5f - 0.24f))
                            : new Vector3(center.x + side * (width * 0.5f - 0.24f),
                                supportHeight * 0.5f, center.y + t * (depth * 0.5f - 0.30f));
                        string pierName = name + "_支撑柱" + i + "_" + side;
                        Vector3 groundPosition = new Vector3(position.x, 0f, position.z);
                        // 支撑塔模型在局部 x = ±0.29 处有两根 0.16×0.62 的主腿，用两条细碰撞柱精确贴合，不堵死桥下通行空间。
                        Quaternion pierRotation = Quaternion.Euler(0f, supportsAlongX ? 90f : 0f, 0f);
                        GameObject pier = ModelLibrary.Spawn("Models/upper_route_pier", root, pierName,
                            groundPosition, pierRotation,
                            new Vector3(1f, supportHeight / 3f, 1f), Layers.World,
                            ModelTheme.Structure(rail.color, glow.color, glow.color), true);
                        if (!pier)
                        {
                            BeveledVisual(pierName, root, position,
                                new Vector3(0.20f, supportHeight, 0.20f), rail, false);
                        }
                        for (int leg = -1; leg <= 1; leg += 2)
                        {
                            Vector3 legOffset = pierRotation * new Vector3(leg * 0.29f, supportHeight * 0.5f, 0f);
                            SolidColliderBox(root, pierName + "_实体腿" + leg,
                                groundPosition + legOffset,
                                new Vector3(0.20f, supportHeight, 0.62f), pierRotation);
                        }
                    }
                }
            }

            GameObject marker = new GameObject(name + "_上层落点");
            marker.transform.SetParent(platform.transform, false);
            marker.transform.localPosition = new Vector3(0f, surface + 0.05f, 0f);
            return platform;
        }

        private static GameObject AddWalkableRamp(Transform root, string name, Vector3 bottom, Vector3 top,
            float width, float thickness, Material deck, Material rail, Material glow)
        {
            Vector3 geometryBottom = bottom + Vector3.down * 0.25f;
            Vector3 horizontal = new Vector3(top.x - geometryBottom.x, 0f, top.z - geometryBottom.z);
            float run = horizontal.magnitude;
            if (run < 0.01f)
                throw new System.ArgumentException("坡道的水平投影不能为零：" + name);
            float rise = top.y - geometryBottom.y;
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.LookRotation(horizontal / run, Vector3.up) *
                                  Quaternion.Euler(-angle, 0f, 0f);
            float length = Mathf.Sqrt(run * run + rise * rise) + 0.12f;
            Vector3 center = (geometryBottom + top) * 0.5f - rotation * Vector3.up * (thickness * 0.5f);

            GameObject ramp = new GameObject(name);
            ramp.transform.SetParent(root, false);
            ramp.transform.localPosition = center;
            ramp.transform.localRotation = rotation;
            ramp.layer = Layers.World;
            ramp.isStatic = true;
            BoxCollider collider = ramp.AddComponent<BoxCollider>();
            collider.size = new Vector3(width, thickness, length);
            WorldFactory.BeveledBox(name + "_坡面", ramp.transform, Vector3.zero,
                new Vector3(width, thickness, length), deck, true, null, Layers.World);

            float surface = thickness * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 localPosition = new Vector3(side * (width * 0.5f - 0.05f),
                    surface + 0.45f, 0f);
                WorldFactory.Cube(name + "_侧护栏" + side, ramp.transform, localPosition,
                    new Vector3(0.09f, 0.90f, length - 0.18f), rail, Layers.World);
                WorldFactory.VisualCube(name + "_侧护栏灯" + side, ramp.transform,
                    new Vector3(localPosition.x, surface + 0.91f, 0f),
                    new Vector3(0.045f, 0.035f, length - 0.34f), glow, false);
            }

            GameObject bottomMarker = new GameObject(name + "_下端点");
            bottomMarker.transform.SetParent(ramp.transform, false);
            bottomMarker.transform.position = bottom + Vector3.up * 0.05f;
            GameObject topMarker = new GameObject(name + "_上端点");
            topMarker.transform.SetParent(ramp.transform, false);
            topMarker.transform.position = top + Vector3.up * 0.05f;
            return ramp;
        }

        private static void AddDeckRailX(Transform platform, string name, float x, float z, float length,
            float surface, Material rail, Material glow)
        {
            float safeLength = Mathf.Max(0.2f, length);
            GameObject blocker = WorldFactory.Cube(name, platform, new Vector3(x, surface + 0.45f, z),
                new Vector3(safeLength, 0.90f, 0.10f), rail, Layers.World);
            AddAuthoredRailVisual(name, platform, new Vector3(x, surface, z), safeLength, false, rail, glow);
            Renderer blockerRenderer = blocker.GetComponent<Renderer>();
            if (blockerRenderer)
                blockerRenderer.enabled = false;
        }

        private static void AddDeckRailZ(Transform platform, string name, float x, float length,
            float surface, Material rail, Material glow)
        {
            float safeLength = Mathf.Max(0.2f, length);
            GameObject blocker = WorldFactory.Cube(name, platform, new Vector3(x, surface + 0.45f, 0f),
                new Vector3(0.10f, 0.90f, safeLength), rail, Layers.World);
            AddAuthoredRailVisual(name, platform, new Vector3(x, surface, 0f), safeLength, true, rail, glow);
            Renderer blockerRenderer = blocker.GetComponent<Renderer>();
            if (blockerRenderer)
                blockerRenderer.enabled = false;
        }

        private static void AddAuthoredRailVisual(string name, Transform parent, Vector3 center,
            float length, bool alongZ, Material rail, Material glow)
        {
            const float moduleLength = 4f;
            int count = Mathf.Max(1, Mathf.CeilToInt(length / moduleLength));
            float segmentLength = length / count;
            ModelTheme theme = ModelTheme.Structure(rail.color, glow.color, glow.color);
            for (int i = 0; i < count; i++)
            {
                float offset = -length * 0.5f + segmentLength * (i + 0.5f);
                Vector3 localPosition = alongZ
                    ? new Vector3(center.x, center.y, center.z + offset)
                    : new Vector3(center.x + offset, center.y, center.z);
                Quaternion rotation = alongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                GameObject segment = ModelLibrary.Spawn("Models/upper_route_rail", parent,
                    name + "_Blender段" + i, localPosition, rotation,
                    new Vector3(segmentLength / moduleLength, 1f, 1f), Layers.World, theme, true);
                if (!segment)
                {
                    WorldFactory.VisualCube(name + "灯带", parent, localPosition + Vector3.up * 0.91f,
                        alongZ
                            ? new Vector3(0.045f, 0.035f, safeLengthForVisual(segmentLength))
                            : new Vector3(safeLengthForVisual(segmentLength), 0.035f, 0.045f),
                        glow, false);
                }
            }
        }

        private static float safeLengthForVisual(float length)
        {
            return Mathf.Max(0.12f, length - 0.18f);
        }

        private static void AddFloorBeam(Transform root, string name, Vector3 center, Vector3 scale,
            Color color, bool glow, float yaw)
        {
            Material material = glow
                ? WorldFactory.Glow(color, 1.05f)
                : WorldFactory.Material(color, 0.24f, 0.30f);
            WorldFactory.VisualCube(name, root, center, scale, material, false,
                Quaternion.Euler(0f, yaw, 0f));
        }

        private static void AddFloorRing(Transform root, string name, Vector3 center, float radius,
            int segments, float bandWidth, Material material)
        {
            int count = Mathf.Clamp(segments, 12, 64);
            float segmentLength = 2f * Mathf.PI * radius / count * 0.94f;
            for (int i = 0; i < count; i++)
            {
                float angle = i * (360f / count);
                float radians = angle * Mathf.Deg2Rad;
                Vector3 point = center + new Vector3(Mathf.Sin(radians) * radius, 0f,
                    Mathf.Cos(radians) * radius);
                WorldFactory.VisualCube(name + "_" + i.ToString("00"), root, point,
                    new Vector3(segmentLength, 0.025f, bandWidth), material, false,
                    Quaternion.Euler(0f, angle, 0f));
            }
        }

        private static void AddAngledCover(Transform root, string name, Vector3 position, Vector3 scale,
            float yaw, Material body, Material top)
        {
            GameObject cover = new GameObject(name);
            cover.transform.SetParent(root, false);
            cover.transform.localPosition = position;
            cover.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            cover.transform.localScale = scale;
            cover.layer = Layers.World;
            cover.isStatic = true;
            BoxCollider collider = cover.AddComponent<BoxCollider>();
            // 压顶和角钢向外各扩约 0.03~0.06，碰撞盒按外轮廓尺寸包住，避免擦边穿墙。
            collider.size = new Vector3(1.06f, 1.02f, 1.06f);
            collider.center = new Vector3(0f, 0.04f, 0f);
            WorldFactory.BeveledBox(name + "倒角箱体", cover.transform, Vector3.zero, Vector3.one,
                body, true, null, Layers.World);
            WorldFactory.BeveledBox(name + "压顶", cover.transform, new Vector3(0f, 0.53f, 0f),
                new Vector3(1.06f, 0.10f, 1.06f), top, true, null, Layers.World);
            WorldFactory.VisualCube(name + "识别灯", cover.transform,
                new Vector3(0f, 0.61f, -0.54f), new Vector3(0.32f, 0.06f, 0.05f),
                WorldFactory.Glow(CoolColor, 1.15f), false);
            WorldFactory.VisualCube(name + "识别灯后", cover.transform,
                new Vector3(0f, 0.61f, 0.54f), new Vector3(0.32f, 0.06f, 0.05f),
                WorldFactory.Glow(CoolColor, 1.15f), false);
        }

        private static GameObject CreateVisualGroup(Transform root, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(root, false);
            group.layer = Layers.TriggerZone;
            return group;
        }

        private static void AddFoundryTower(Transform root, string name, Vector3 position, Material body,
            Material trim, Material hotGlow)
        {
            GameObject tower = CreateVisualGroup(root, name);
            tower.transform.localPosition = position;
            BeveledVisual(name + "_炉体", tower.transform, new Vector3(0f, 2.05f, 0f),
                new Vector3(2.35f, 4.10f, 2.35f), body, true);
            BeveledVisual(name + "_顶盖", tower.transform, new Vector3(0f, 4.22f, 0f),
                new Vector3(2.65f, 0.28f, 2.65f), trim, false);
            BeveledVisual(name + "_底座", tower.transform, new Vector3(0f, 0.30f, 0f),
                new Vector3(2.62f, 0.40f, 2.62f), trim, false);
            for (int side = -1; side <= 1; side += 2)
            {
                BeveledVisual(name + "_前炉栅" + side, tower.transform,
                    new Vector3(side * 0.58f, 1.92f, -1.20f),
                    new Vector3(0.48f, 1.36f, 0.035f), hotGlow, false);
                BeveledVisual(name + "_侧炉栅" + side, tower.transform,
                    new Vector3(-side * 1.20f, 1.92f, side * 0.58f),
                    new Vector3(0.035f, 1.36f, 0.48f), hotGlow, false);
            }
            WorldFactory.FacetedCylinder(name + "_烟道", tower.transform, new Vector3(0f, 4.92f, 0f),
                new Vector3(0.58f, 1.50f, 0.58f), trim, true);
            WorldFactory.FacetedCylinder(name + "_烟道热环", tower.transform, new Vector3(0f, 4.58f, 0f),
                new Vector3(0.64f, 0.10f, 0.64f), hotGlow, false);
            for (int band = 0; band < 2; band++)
            {
                BeveledVisual(name + "_箍带" + band, tower.transform,
                    new Vector3(0f, 0.92f + band * 2.10f, 0f),
                    new Vector3(2.48f, 0.12f, 2.48f), trim, false);
            }
        }

        private static GameObject AddVerticalRing(Transform root, string name, Vector3 center, float radius,
            int segments, float depth, Material body, Material glow)
        {
            GameObject ring = CreateVisualGroup(root, name);
            ring.transform.localPosition = center;
            int count = Mathf.Clamp(segments, 8, 48);
            float segmentLength = (2f * Mathf.PI * radius / count) * 0.88f;
            float thickness = Mathf.Max(0.16f, radius * 0.075f);
            for (int i = 0; i < count; i++)
            {
                float angle = i * (360f / count);
                float radians = angle * Mathf.Deg2Rad;
                Vector3 point = new Vector3(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius, 0f);
                Quaternion rotation = Quaternion.Euler(0f, 0f, angle + 90f);
                Material material = i % 4 == 0 ? glow : body;
                BeveledVisual(name + "_环段" + i.ToString("00"), ring.transform, point,
                    new Vector3(segmentLength, thickness, depth), material, false, rotation);
            }
            return ring;
        }
    }
}
