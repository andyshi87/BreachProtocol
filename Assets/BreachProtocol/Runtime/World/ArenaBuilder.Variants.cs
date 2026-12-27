using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public static partial class ArenaBuilder
    {
        private static void ApplyVariantSpawns(ArenaLayout layout, StageLayoutVariant variant)
        {
            if (variant == StageLayoutVariant.Standard)
                return;
            layout.EnemySpawns.Clear();
            Vector3[] points;
            switch (variant)
            {
                case StageLayoutVariant.Crossfire:
                    points = new[]
                    {
                        new Vector3(-19f, 0f, 3f), new Vector3(19f, 0f, 3f),
                        new Vector3(-13f, 0f, 15.5f), new Vector3(0f, 0f, 16f),
                        new Vector3(13f, 0f, 15.5f), new Vector3(-18f, 0f, 10f),
                        new Vector3(18f, 0f, 10f), new Vector3(0f, 0f, 9f)
                    };
                    break;
                case StageLayoutVariant.FreightYard:
                    points = new[]
                    {
                        new Vector3(-18f, 0f, -3f), new Vector3(18f, 0f, -3f),
                        new Vector3(-11f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(11f, 0f, 15f), new Vector3(-18f, 0f, 11f),
                        new Vector3(18f, 0f, 11f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.ReactorRing:
                    points = new[]
                    {
                        new Vector3(-18f, 0f, 4f), new Vector3(18f, 0f, 4f),
                        new Vector3(-14f, 0f, 15f), new Vector3(0f, 0f, 15.5f),
                        new Vector3(14f, 0f, 15f), new Vector3(-19f, 0f, 12f),
                        new Vector3(19f, 0f, 12f), new Vector3(0f, 0f, 11f)
                    };
                    break;
                case StageLayoutVariant.CommandDeck:
                    points = new[]
                    {
                        new Vector3(-16f, 0f, 4f), new Vector3(16f, 0f, 4f),
                        new Vector3(-10f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(10f, 0f, 15f), new Vector3(-19f, 0f, 10f),
                        new Vector3(19f, 0f, 10f), new Vector3(0f, 0f, 10f)
                    };
                    break;
                case StageLayoutVariant.BreacherGate:
                    points = new[]
                    {
                        new Vector3(-16f, 0f, 5f), new Vector3(16f, 0f, 5f),
                        new Vector3(-9f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(9f, 0f, 15f), new Vector3(-18f, 0f, 11f),
                        new Vector3(18f, 0f, 11f), new Vector3(0f, 0f, 11f)
                    };
                    break;
                case StageLayoutVariant.MoltenCore:
                    points = new[]
                    {
                        new Vector3(-18f, 0f, 1f), new Vector3(18f, 0f, 1f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-19f, 0f, 10f),
                        new Vector3(19f, 0f, 10f), new Vector3(0f, 0f, 9f)
                    };
                    break;
                case StageLayoutVariant.StormDeck:
                    points = new[]
                    {
                        new Vector3(-17f, 0f, 2f), new Vector3(17f, 0f, 2f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-19f, 0f, 9f),
                        new Vector3(19f, 0f, 9f), new Vector3(0f, 0f, 8f)
                    };
                    break;
                case StageLayoutVariant.SplitBridge:
                    points = new[]
                    {
                        new Vector3(-14f, 0f, 2f), new Vector3(14f, 0f, 2f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-15f, 0f, 10f),
                        new Vector3(15f, 0f, 10f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.CornerFoundry:
                    points = new[]
                    {
                        new Vector3(-16f, 0f, -4f), new Vector3(16f, 0f, -4f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-16f, 0f, 9f),
                        new Vector3(16f, 0f, 9f), new Vector3(0f, 0f, 11f)
                    };
                    break;
                case StageLayoutVariant.ServiceTrench:
                    points = new[]
                    {
                        new Vector3(-17.8f, 0f, 1.5f), new Vector3(17.8f, 0f, 1.5f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-14f, 0f, 12f),
                        new Vector3(14f, 0f, 12f), new Vector3(0f, 0f, 13f)
                    };
                    break;
                case StageLayoutVariant.AegisRing:
                    points = new[]
                    {
                        new Vector3(-15f, 0f, 2f), new Vector3(15f, 0f, 2f),
                        new Vector3(-10f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(10f, 0f, 15f), new Vector3(-18f, 0f, 10f),
                        new Vector3(18f, 0f, 10f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.EclipseGate:
                    points = new[]
                    {
                        new Vector3(-17f, 0f, 0f), new Vector3(17f, 0f, 0f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-18f, 0f, 8f),
                        new Vector3(18f, 0f, 8f), new Vector3(0f, 0f, 9f)
                    };
                    break;
                case StageLayoutVariant.TwinLaneDepot:
                    points = new[]
                    {
                        new Vector3(-19f, 0f, 3f), new Vector3(19f, 0f, 3f),
                        new Vector3(-13f, 0f, 15.5f), new Vector3(0f, 0f, 16f),
                        new Vector3(13f, 0f, 15.5f), new Vector3(-18f, 0f, 10f),
                        new Vector3(18f, 0f, 10f), new Vector3(0f, 0f, 9f)
                    };
                    break;
                case StageLayoutVariant.CoolingTowerYard:
                    points = new[]
                    {
                        new Vector3(-17f, 0f, 2f), new Vector3(17f, 0f, 2f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-16f, 0f, 10f),
                        new Vector3(16f, 0f, 10f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.DockPlatform:
                    points = new[]
                    {
                        new Vector3(-18f, 0f, 2f), new Vector3(18f, 0f, 2f),
                        new Vector3(-11f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(11f, 0f, 15f), new Vector3(-17f, 0f, 11f),
                        new Vector3(17f, 0f, 11f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.OperationsHub:
                    points = new[]
                    {
                        new Vector3(-16f, 0f, 3f), new Vector3(16f, 0f, 3f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-15f, 0f, 11f),
                        new Vector3(15f, 0f, 11f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.BrokenRailHub:
                    points = new[]
                    {
                        new Vector3(-18f, 0f, 0f), new Vector3(18f, 0f, 0f),
                        new Vector3(-13f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(13f, 0f, 15f), new Vector3(-18f, 0f, 10f),
                        new Vector3(18f, 0f, 10f), new Vector3(0f, 0f, 10f)
                    };
                    break;
                case StageLayoutVariant.CryoPumpRing:
                    points = new[]
                    {
                        new Vector3(-17f, 0f, 1f), new Vector3(17f, 0f, 1f),
                        new Vector3(-12f, 0f, 15.5f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15.5f), new Vector3(-17f, 0f, 11f),
                        new Vector3(17f, 0f, 11f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.RadarWell:
                    points = new[]
                    {
                        new Vector3(-16f, 0f, 2f), new Vector3(16f, 0f, 2f),
                        new Vector3(-12f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(12f, 0f, 15f), new Vector3(-18f, 0f, 9f),
                        new Vector3(18f, 0f, 9f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                case StageLayoutVariant.OuterCommandGallery:
                    points = new[]
                    {
                        new Vector3(-18f, 0f, 4f), new Vector3(18f, 0f, 4f),
                        new Vector3(-11f, 0f, 15f), new Vector3(0f, 0f, 16f),
                        new Vector3(11f, 0f, 15f), new Vector3(-17f, 0f, 11f),
                        new Vector3(17f, 0f, 11f), new Vector3(0f, 0f, 11f)
                    };
                    break;
                case StageLayoutVariant.StormCorridor:
                    points = new[]
                    {
                        new Vector3(-15f, 0f, 1f), new Vector3(15f, 0f, 1f),
                        new Vector3(-10f, 0f, 15.5f), new Vector3(0f, 0f, 16f),
                        new Vector3(10f, 0f, 15.5f), new Vector3(-18f, 0f, 9f),
                        new Vector3(18f, 0f, 9f), new Vector3(0f, 0f, 12f)
                    };
                    break;
                default:
                    return;
            }
            for (int i = 0; i < points.Length; i++)
                layout.EnemySpawns.Add(ScalePoint(points[i]));
            ApplyLandmarkSpawns(layout, variant);
        }

        private static void ApplyLandmarkSpawns(ArenaLayout layout, StageLayoutVariant variant)
        {
            if (!IsLandmarkLayout(variant))
                return;
            Vector3 start;
            Vector3[] medical;
            Vector3[] ammo;
            Vector3[] weapons;
            Vector3[] rail;
            switch (variant)
            {
                case StageLayoutVariant.SplitBridge:
                    start = new Vector3(0f, 0.05f, -15.2f);
                    medical = new[]
                    {
                        new Vector3(-10.4f, 0.3f, 0.2f), new Vector3(10.4f, 0.3f, 8.0f),
                        new Vector3(-15.2f, 0.3f, -7.5f), new Vector3(15.2f, 0.3f, -6.0f)
                    };
                    ammo = new[]
                    {
                        new Vector3(10.4f, 0.3f, -8.0f), new Vector3(-10.4f, 0.3f, -8.0f),
                        new Vector3(15.2f, 0.3f, 5.5f), new Vector3(-15.2f, 0.3f, 5.5f)
                    };
                    weapons = new[] { new Vector3(-7.2f, 0.3f, -3.8f), new Vector3(7.2f, 0.3f, 4.8f) };
                    rail = new[] { new Vector3(6.6f, 0.3f, -7.0f), new Vector3(-6.6f, 0.3f, 7.0f) };
                    break;
                case StageLayoutVariant.CornerFoundry:
                    start = new Vector3(-12.0f, 0.05f, -15.2f);
                    medical = new[]
                    {
                        new Vector3(-11.0f, 0.3f, -8.0f), new Vector3(11.0f, 0.3f, -8.0f),
                        new Vector3(-9.5f, 0.3f, 10.5f), new Vector3(9.5f, 0.3f, 10.5f)
                    };
                    ammo = new[]
                    {
                        new Vector3(0f, 0.3f, -10.5f), new Vector3(0f, 0.3f, 10.0f),
                        new Vector3(-15.0f, 0.3f, 1.5f), new Vector3(15.0f, 0.3f, 1.5f)
                    };
                    weapons = new[] { new Vector3(-2.0f, 0.3f, -10.0f), new Vector3(2.0f, 0.3f, 10.0f) };
                    rail = new[] { new Vector3(7.5f, 0.3f, -8.5f), new Vector3(-7.5f, 0.3f, 8.5f) };
                    break;
                case StageLayoutVariant.ServiceTrench:
                    start = new Vector3(0f, 0.05f, -15.2f);
                    medical = new[]
                    {
                        new Vector3(-6.2f, 0.3f, -7.5f), new Vector3(6.2f, 0.3f, 8.5f),
                        new Vector3(-17.2f, 0.3f, 0f), new Vector3(17.2f, 0.3f, 0f)
                    };
                    ammo = new[]
                    {
                        new Vector3(0f, 0.3f, -8.8f), new Vector3(0f, 0.3f, 9.0f),
                        new Vector3(-12.0f, 0.3f, -8.0f), new Vector3(12.0f, 0.3f, 8.0f)
                    };
                    weapons = new[] { new Vector3(-2.7f, 0.3f, -1.0f), new Vector3(2.7f, 0.3f, 1.5f) };
                    rail = new[] { new Vector3(-9.5f, 0.3f, 0f), new Vector3(9.5f, 0.3f, 0f) };
                    break;
                case StageLayoutVariant.AegisRing:
                    start = new Vector3(0f, 0.05f, -15.4f);
                    medical = new[]
                    {
                        new Vector3(-3.8f, 0.3f, 3.8f), new Vector3(3.8f, 0.3f, -3.8f),
                        new Vector3(-14.0f, 0.3f, 0f), new Vector3(14.0f, 0.3f, 0f)
                    };
                    ammo = new[]
                    {
                        new Vector3(3.8f, 0.3f, 3.8f), new Vector3(-3.8f, 0.3f, -3.8f),
                        new Vector3(0f, 0.3f, 14.0f), new Vector3(0f, 0.3f, -14.0f)
                    };
                    weapons = new[] { new Vector3(-4.0f, 0.3f, 0.5f), new Vector3(4.0f, 0.3f, -0.5f) };
                    rail = new[] { new Vector3(-12.0f, 0.3f, 8.5f), new Vector3(12.0f, 0.3f, -8.5f) };
                    break;
                case StageLayoutVariant.EclipseGate:
                    start = new Vector3(-3.8f, 0.05f, -15.4f);
                    medical = new[]
                    {
                        new Vector3(-3.0f, 0.3f, -11.5f), new Vector3(3.0f, 0.3f, -3.0f),
                        new Vector3(-12.0f, 0.3f, 5.0f), new Vector3(12.0f, 0.3f, -3.0f)
                    };
                    ammo = new[]
                    {
                        new Vector3(3.0f, 0.3f, -10.5f), new Vector3(-3.0f, 0.3f, 3.8f),
                        new Vector3(14.0f, 0.3f, 5.8f), new Vector3(-14.0f, 0.3f, 0.5f)
                    };
                    weapons = new[] { new Vector3(0f, 0.3f, -3.5f), new Vector3(0f, 0.3f, 4.0f) };
                    rail = new[] { new Vector3(-8.0f, 0.3f, -3.5f), new Vector3(8.0f, 0.3f, 4.0f) };
                    break;
                default:
                    return;
            }
            layout.PlayerStart = ScalePoint(start);
            layout.MedicalPickups.Clear();
            layout.AmmoPickups.Clear();
            layout.WeaponPickups.Clear();
            layout.RailPickups.Clear();
            for (int i = 0; i < medical.Length; i++)
                layout.MedicalPickups.Add(ScalePoint(medical[i]));
            for (int i = 0; i < ammo.Length; i++)
                layout.AmmoPickups.Add(ScalePoint(ammo[i]));
            for (int i = 0; i < weapons.Length; i++)
                layout.WeaponPickups.Add(ScalePoint(weapons[i]));
            for (int i = 0; i < rail.Length; i++)
                layout.RailPickups.Add(ScalePoint(rail[i]));
        }

        private static void ApplyFirstStageSpawns(ArenaLayout layout)
        {
            layout.EnemySpawns.Clear();
            Vector3[] points =
            {
                new Vector3(-7.5f, 0f, 1.5f), new Vector3(7.5f, 0f, 1.5f),
                new Vector3(0f, 0f, 9.5f), new Vector3(-12f, 0f, 12.5f),
                new Vector3(12f, 0f, 12.5f), new Vector3(-18f, 0f, 2f),
                new Vector3(18f, 0f, 2f), new Vector3(0f, 0f, 15.8f)
            };
            for (int i = 0; i < points.Length; i++)
                layout.EnemySpawns.Add(ScalePoint(points[i]));
        }

        private static void BuildStageVariant(Transform root, StageLayoutVariant variant, ArenaLayout layout,
            bool includeCovers = true)
        {
            Material trim = ColumnCladdingMaterial(SteelTrimColor, 0.30f);
            Material armor = CoverArmorMaterial(new Color(0.28f, 0.34f, 0.45f), 0.28f);
            Material hazard = HazardMaterial(0.72f, 0.055f);
            Material bridgeBody = BridgeGirderMaterial(new Color(0.22f, 0.29f, 0.34f), 0.24f);
            Material foundryBody = FoundryShellMaterial(new Color(0.34f, 0.23f, 0.17f), 0.26f);
            Material foundryTrim = FoundryShellMaterial(new Color(0.20f, 0.16f, 0.14f), 0.34f);
            Material trenchBody = TrenchLinerMaterial(new Color(0.20f, 0.30f, 0.29f), 0.26f);
            Material aegisBody = AegisArmorMaterial(new Color(0.20f, 0.31f, 0.38f), 0.30f);
            Material purpleBody = EclipseArmorMaterial(new Color(0.20f, 0.15f, 0.32f), 0.28f);
            Material purpleTrim = EclipseArmorMaterial(new Color(0.12f, 0.10f, 0.20f), 0.36f);
            Material coolGlow = WorldFactory.Glow(CoolColor, 0.95f);
            Material warmGlow = WorldFactory.Glow(AccentColor, 0.95f);
            Material cyanGlow = WorldFactory.Glow(new Color(0.30f, 0.88f, 1f), 1.0f);
            Color violetColor = new Color(0.66f, 0.38f, 1f);
            Material violetGlow = WorldFactory.Glow(violetColor, 1.0f);
            Vector3 device = new Vector3(-6.8f, 0.2f, -8.8f);
            switch (variant)
            {
                case StageLayoutVariant.Crossfire:
                    AddCover(root, "交叉火线西翼", new Vector3(-7.8f, 0.65f, -9.2f), new Vector3(2.6f, 1.3f, 1.1f));
                    AddCover(root, "交叉火线东翼", new Vector3(7.8f, 0.65f, -9.2f), new Vector3(2.6f, 1.3f, 1.1f));
                    AddCover(root, "交叉火线北侧西", new Vector3(-8.2f, 0.70f, 9.4f), new Vector3(2.4f, 1.4f, 1.2f));
                    AddCover(root, "交叉火线北侧东", new Vector3(8.2f, 0.70f, 9.4f), new Vector3(2.4f, 1.4f, 1.2f));
                    Deco(root, "交叉火线地面箭头", new Vector3(0f, 0.03f, -10.5f), new Vector3(1.2f, 0.025f, 4.6f),
                        AccentColor, false);
                    device = new Vector3(-7.8f, 0.2f, -10.9f);
                    break;
                case StageLayoutVariant.FreightYard:
                    AddCover(root, "堆场西箱", new Vector3(-6.3f, 0.8f, 10.2f), new Vector3(2.8f, 1.6f, 2.0f));
                    AddCover(root, "堆场东箱", new Vector3(6.3f, 0.8f, 10.2f), new Vector3(2.8f, 1.6f, 2.0f));
                    AddCover(root, "堆场南箱", new Vector3(-7.4f, 0.7f, -11.0f), new Vector3(2.3f, 1.4f, 2.2f));
                    AddCover(root, "堆场侧箱", new Vector3(7.4f, 0.7f, -11.0f), new Vector3(2.3f, 1.4f, 2.2f));
                    for (int i = -1; i <= 1; i += 2)
                        Deco(root, "堆场轨道灯" + i, new Vector3(i * 10.8f, 0.06f, -5.5f),
                            new Vector3(0.12f, 0.04f, 7.2f), CoolColor, true);
                    device = new Vector3(7.2f, 0.2f, -8.5f);
                    break;
                case StageLayoutVariant.ReactorRing:
                    AddCover(root, "反应堆西立柱", new Vector3(-14.2f, 1.1f, 2.8f), new Vector3(1.5f, 2.2f, 1.5f));
                    AddCover(root, "反应堆东立柱", new Vector3(14.2f, 1.1f, 2.8f), new Vector3(1.5f, 2.2f, 1.5f));
                    AddCover(root, "冷却槽西掩体", new Vector3(-8.2f, 0.65f, 8.5f), new Vector3(2.4f, 1.3f, 1.2f));
                    AddCover(root, "冷却槽东掩体", new Vector3(8.2f, 0.65f, 8.5f), new Vector3(2.4f, 1.3f, 1.2f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Deco(root, "反应堆冷却槽" + side, new Vector3(side * 11.8f, 0.04f, 0f),
                            new Vector3(0.7f, 0.04f, 6.8f), CoolColor, true);
                        Deco(root, "反应堆警示边" + side, new Vector3(side * 12.45f, 0.06f, 0f),
                            new Vector3(0.12f, 0.04f, 6.8f), AccentColor, true);
                    }
                    device = new Vector3(-9.8f, 0.2f, -8.6f);
                    break;
                case StageLayoutVariant.CommandDeck:
                    AddCover(root, "指挥甲板左翼", new Vector3(-8.7f, 0.8f, 3.8f), new Vector3(2.7f, 1.6f, 1.2f));
                    AddCover(root, "指挥甲板右翼", new Vector3(8.7f, 0.8f, 3.8f), new Vector3(2.7f, 1.6f, 1.2f));
                    AddCover(root, "指挥台前掩体", new Vector3(0f, 0.6f, -9.5f), new Vector3(3.6f, 1.2f, 1.0f));
                    Deco(root, "指挥甲板中线", new Vector3(0f, 0.035f, 2f), new Vector3(0.16f, 0.03f, 10f),
                        CoolColor, true);
                    for (int i = -1; i <= 1; i += 2)
                        Deco(root, "指挥甲板侧灯" + i, new Vector3(i * 5.6f, 0.04f, 0f),
                            new Vector3(0.10f, 0.03f, 6.4f), AccentColor, true);
                    device = new Vector3(6.6f, 0.2f, -7.8f);
                    break;
                case StageLayoutVariant.BreacherGate:
                    AddCover(root, "破城门闸左柱", new Vector3(-7.2f, 1.5f, 6.8f), new Vector3(1.5f, 3.0f, 1.5f),
                        new Color(0.26f, 0.29f, 0.34f));
                    AddCover(root, "破城门闸右柱", new Vector3(7.2f, 1.5f, 6.8f), new Vector3(1.5f, 3.0f, 1.5f),
                        new Color(0.26f, 0.29f, 0.34f));
                    AddCover(root, "破城中央护栏", new Vector3(0f, 0.65f, 8.2f), new Vector3(3.8f, 1.3f, 1.0f));
                    BeveledVisual("破城门闸横梁", root, new Vector3(0f, 3.15f, 6.8f), new Vector3(15.8f, 0.34f, 0.52f), trim);
                    Deco(root, "破城门闸灯带", new Vector3(0f, 2.96f, 6.52f), new Vector3(12.8f, 0.07f, 0.05f),
                        AccentColor, true);
                    device = new Vector3(-5.2f, 0.2f, -9.3f);
                    break;
                case StageLayoutVariant.MoltenCore:
                    AddCover(root, "熔核舱西掩体", new Vector3(-8.0f, 0.7f, 9.0f), new Vector3(2.6f, 1.4f, 1.2f));
                    AddCover(root, "熔核舱东掩体", new Vector3(8.0f, 0.7f, 9.0f), new Vector3(2.6f, 1.4f, 1.2f));
                    AddCover(root, "熔核舱南掩体", new Vector3(0f, 0.65f, -10.0f), new Vector3(3.4f, 1.3f, 1.0f));
                    for (int side = -1; side <= 1; side += 2)
                        Deco(root, "熔核热槽" + side, new Vector3(side * 11.4f, 0.045f, -2.2f),
                            new Vector3(0.42f, 0.04f, 8.4f), AccentColor, true);
                    device = new Vector3(7.0f, 0.2f, -8.8f);
                    break;
                case StageLayoutVariant.StormDeck:
                    AddCover(root, "天穹西翼掩体", new Vector3(-10.2f, 0.75f, 7.5f), new Vector3(2.6f, 1.5f, 1.2f));
                    AddCover(root, "天穹东翼掩体", new Vector3(10.2f, 0.75f, 7.5f), new Vector3(2.6f, 1.5f, 1.2f));
                    AddCover(root, "天穹前场左柱", new Vector3(-7.2f, 1.15f, -8.5f), new Vector3(1.2f, 2.3f, 1.2f));
                    AddCover(root, "天穹前场右柱", new Vector3(7.2f, 1.15f, -8.5f), new Vector3(1.2f, 2.3f, 1.2f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Deco(root, "天穹导流线" + side, new Vector3(side * 4.5f, 0.04f, 3.4f),
                            new Vector3(0.12f, 0.035f, 11.0f), CoolColor, true);
                        Deco(root, "天穹警示线" + side, new Vector3(side * 5.2f, 0.04f, 3.4f),
                            new Vector3(0.07f, 0.035f, 11.0f), AccentColor, true);
                    }
                    BeveledVisual("天穹中央低台", root, new Vector3(0f, 0.13f, 10.5f), new Vector3(9f, 0.26f, 4.8f), armor);
                    Deco(root, "天穹中央低台边灯", new Vector3(0f, 0.29f, 8.06f), new Vector3(7.6f, 0.05f, 0.05f),
                        CoolColor, true);
                    device = new Vector3(-6.2f, 0.2f, -9.8f);
                    break;
                case StageLayoutVariant.SplitBridge:
                    if (includeCovers)
                    {
                        AddCover(root, "双桥西侧长掩体", new Vector3(-9.0f, 0.65f, 1.5f), new Vector3(2.6f, 1.3f, 1.2f));
                        AddCover(root, "双桥东侧长掩体", new Vector3(9.0f, 0.65f, 1.5f), new Vector3(2.6f, 1.3f, 1.2f));
                        AddCover(root, "双桥中央南掩体", new Vector3(0f, 0.55f, -7.6f), new Vector3(3.2f, 1.1f, 1.0f));
                        AddCover(root, "双桥中央北掩体", new Vector3(0f, 0.55f, 8.4f), new Vector3(3.2f, 1.1f, 1.0f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Deco(root, "双桥导向线" + side, new Vector3(side * 4.4f, 0.04f, 1.5f),
                            new Vector3(0.14f, 0.04f, 13.5f), CoolColor, true);
                        string bridgeName = side < 0 ? "双桥分流_西桥体" : "双桥分流_东桥体";
                        GameObject bridge = CreateVisualGroup(root, bridgeName);
                        BeveledVisual(bridgeName + "_桥面", bridge.transform,
                            new Vector3(side * 14.0f, 2.96f, 1.2f), new Vector3(4.86f, 0.10f, 21.3f),
                            bridgeBody, false);
                        for (int tower = 0; tower < 2; tower++)
                        {
                            float towerZ = tower == 0 ? -6.4f : 9.2f;
                            BeveledVisual(bridgeName + "_桥塔" + tower, bridge.transform,
                                new Vector3(side * 18.0f, 2.65f, towerZ),
                                new Vector3(0.72f, 5.30f, 0.72f), trim, true);
                            WorldFactory.VisualCube(bridgeName + "_桥塔灯" + tower, bridge.transform,
                                new Vector3(side * 17.58f, 3.94f, towerZ),
                                new Vector3(0.06f, 1.10f, 0.12f), side < 0 ? coolGlow : warmGlow, false);
                        }
                    }
                    device = new Vector3(6.2f, 0.2f, -8.8f);
                    break;
                case StageLayoutVariant.CornerFoundry:
                    if (includeCovers)
                    {
                        AddCover(root, "四角西前箱", new Vector3(-10.5f, 0.75f, -8.8f), new Vector3(2.5f, 1.5f, 1.8f));
                        AddCover(root, "四角东前箱", new Vector3(10.5f, 0.75f, -8.8f), new Vector3(2.5f, 1.5f, 1.8f));
                        AddCover(root, "四角西后箱", new Vector3(-10.5f, 0.75f, 8.8f), new Vector3(2.5f, 1.5f, 1.8f));
                        AddCover(root, "四角东后箱", new Vector3(10.5f, 0.75f, 8.8f), new Vector3(2.5f, 1.5f, 1.8f));
                    }
                    for (int ix = -1; ix <= 1; ix += 2)
                        for (int iz = -1; iz <= 1; iz += 2)
                        {
                            Deco(root, "四角炉口" + ix + iz, new Vector3(ix * 6.4f, 0.045f, iz * 6.4f),
                                new Vector3(1.6f, 0.04f, 1.6f), AccentColor, true);
                            string towerName = "四角熔铸_炉塔" + (ix < 0 ? "西" : "东") + (iz < 0 ? "南" : "北");
                            AddFoundryTower(root, towerName, new Vector3(ix * 17.25f, 0f, iz * 13.2f),
                                foundryBody, foundryTrim, warmGlow);
                        }
                    device = new Vector3(-6.4f, 0.2f, -10.1f);
                    break;
                case StageLayoutVariant.ServiceTrench:
                    if (includeCovers)
                    {
                        AddCover(root, "检修沟西槽盖", new Vector3(-12.2f, 0.55f, 2.2f), new Vector3(2.0f, 1.1f, 5.2f));
                        AddCover(root, "检修沟东槽盖", new Vector3(12.2f, 0.55f, 2.2f), new Vector3(2.0f, 1.1f, 5.2f));
                        AddCover(root, "检修沟南掩体", new Vector3(0f, 0.6f, -8.6f), new Vector3(3.8f, 1.2f, 1.0f));
                        AddCover(root, "检修沟北掩体", new Vector3(0f, 0.6f, 8.8f), new Vector3(3.8f, 1.2f, 1.0f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Deco(root, "检修沟边灯" + side, new Vector3(side * 8.2f, 0.045f, 0f),
                            new Vector3(0.10f, 0.04f, 12.2f), CoolColor, true);
                        Deco(root, "检修沟警示带" + side, new Vector3(side * 8.8f, 0.045f, 0f),
                            new Vector3(0.08f, 0.04f, 12.2f), AccentColor, true);
                        string galleryName = side < 0 ? "检修沟_西检修廊" : "检修沟_东检修廊";
                        GameObject gallery = CreateVisualGroup(root, galleryName);
                        float galleryX = side * 17.25f;
                        for (int post = 0; post < 4; post++)
                        {
                            float postZ = -11.4f + post * 7.6f;
                            BeveledVisual(galleryName + "_立柱" + post, gallery.transform,
                                new Vector3(galleryX, 2.28f, postZ),
                                new Vector3(0.46f, 4.56f, 0.46f), trenchBody, true);
                            WorldFactory.VisualCube(galleryName + "_柱灯" + post, gallery.transform,
                                new Vector3(galleryX - side * 0.25f, 2.65f, postZ),
                                new Vector3(0.06f, 1.25f, 0.12f), coolGlow, false);
                        }
                        BeveledVisual(galleryName + "_上梁", gallery.transform,
                            new Vector3(galleryX, 4.60f, 0f), new Vector3(0.58f, 0.36f, 25.2f), armor, true);
                        BeveledVisual(galleryName + "_中梁", gallery.transform,
                            new Vector3(galleryX, 3.25f, 0f), new Vector3(0.34f, 0.22f, 24.2f), trenchBody, false);
                        WorldFactory.FacetedCylinder(galleryName + "_主管", gallery.transform,
                            new Vector3(galleryX - side * 0.42f, 3.82f, 0f),
                            new Vector3(0.26f, 24f, 0.26f), trenchBody, false,
                            Quaternion.Euler(90f, 0f, 0f));
                        WorldFactory.VisualCube(galleryName + "_灯带", gallery.transform,
                            new Vector3(galleryX - side * 0.31f, 4.44f, 0f),
                            new Vector3(0.06f, 0.08f, 22.8f), coolGlow, false);
                    }
                    BeveledVisual("检修沟_南横廊", root, new Vector3(0f, 4.72f, -4.8f),
                        new Vector3(33.6f, 0.30f, 0.52f), trenchBody, true);
                    BeveledVisual("检修沟_北横廊", root, new Vector3(0f, 4.72f, 5.2f),
                        new Vector3(33.6f, 0.30f, 0.52f), trenchBody, true);
                    WorldFactory.VisualCube("检修沟_横廊灯带", root, new Vector3(0f, 4.54f, 5.2f),
                        new Vector3(24f, 0.06f, 0.08f), coolGlow, false);
                    device = new Vector3(6.6f, 0.2f, -9.2f);
                    break;
                case StageLayoutVariant.AegisRing:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "环形护盾西北柱", new Vector3(-7.2f, 1.15f, 5.2f), new Vector3(1.2f, 2.3f, 1.2f));
                        AddCover(root, "环形护盾东北柱", new Vector3(7.2f, 1.15f, 5.2f), new Vector3(1.2f, 2.3f, 1.2f));
                        AddCover(root, "环形护盾西南柱", new Vector3(-7.2f, 1.15f, -5.8f), new Vector3(1.2f, 2.3f, 1.2f));
                        AddCover(root, "环形护盾东南柱", new Vector3(7.2f, 1.15f, -5.8f), new Vector3(1.2f, 2.3f, 1.2f));
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 45f;
                        Vector3 point = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 4.8f;
                        Deco(root, "环形护盾刻度" + i, new Vector3(point.x, 0.045f, point.z),
                            new Vector3(0.42f, 0.04f, 0.12f), CoolColor, true);
                    }
                    GameObject aegisRing = AddVerticalRing(root, "环形护盾_主能量环", new Vector3(0f, 3.55f, 11.8f),
                        3.25f, 24, 0.34f, aegisBody, cyanGlow);
                    AddVerticalRing(root, "环形护盾_内层环", new Vector3(0f, 3.55f, 11.55f),
                        2.35f, 16, 0.24f, cyanGlow, cyanGlow);
                    if (aegisRing)
                        WorldFactory.Visual(PrimitiveType.Sphere, "环形护盾_护盾核心", aegisRing.transform,
                            Vector3.zero, Vector3.one * 0.72f, WorldFactory.Glow(new Color(0.30f, 0.90f, 1f), 1.1f),
                            false);
                    device = new Vector3(-6.8f, 0.2f, -9.6f);
                    break;
                }
                case StageLayoutVariant.EclipseGate:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "星蚀门廊左柱", new Vector3(-8.0f, 1.5f, 5.4f), new Vector3(1.4f, 3.0f, 1.4f),
                            new Color(0.20f, 0.16f, 0.34f));
                        AddCover(root, "星蚀门廊右柱", new Vector3(8.0f, 1.5f, 5.4f), new Vector3(1.4f, 3.0f, 1.4f),
                            new Color(0.20f, 0.16f, 0.34f));
                        AddCover(root, "星蚀前场低掩体", new Vector3(0f, 0.55f, 8.4f), new Vector3(3.8f, 1.1f, 1.0f));
                    }
                    BeveledVisual("星蚀门廊横梁", root, new Vector3(0f, 3.10f, 5.4f), new Vector3(16.4f, 0.30f, 0.48f), trim);
                    Deco(root, "星蚀门廊紫灯", new Vector3(0f, 2.92f, 5.16f), new Vector3(13.0f, 0.06f, 0.05f),
                        new Color(0.62f, 0.36f, 1f), true);
                    Deco(root, "星蚀中央导流线", new Vector3(0f, 0.045f, 1.2f), new Vector3(0.14f, 0.04f, 8.6f),
                        new Color(0.62f, 0.36f, 1f), true);
                    GameObject eclipseRing = AddVerticalRing(root, "星蚀门廊_主星蚀环", new Vector3(0f, 3.55f, 10.8f),
                        3.25f, 28, 0.38f, purpleBody, violetGlow);
                    AddVerticalRing(root, "星蚀门廊_内环", new Vector3(0f, 3.55f, 10.55f),
                        2.35f, 20, 0.24f, violetGlow, violetGlow);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        string spireName = side < 0 ? "星蚀门廊_西塔" : "星蚀门廊_东塔";
                        BeveledVisual(spireName, root, new Vector3(side * 10.8f, 3.10f, 10.8f),
                            new Vector3(1.15f, 6.20f, 1.15f), purpleBody, true);
                        BeveledVisual(spireName + "_塔帽", root, new Vector3(side * 10.8f, 6.28f, 10.8f),
                            new Vector3(1.55f, 0.26f, 1.55f), purpleTrim, false);
                        WorldFactory.VisualCube(spireName + "_塔灯", root,
                            new Vector3(side * 10.16f, 3.65f, 10.8f),
                            new Vector3(0.06f, 2.8f, 0.14f), violetGlow, false);
                    }
                    BeveledVisual("星蚀门廊_门楣", root, new Vector3(0f, 6.08f, 10.8f),
                        new Vector3(22.4f, 0.34f, 0.62f), purpleTrim, true);
                    WorldFactory.VisualCube("星蚀门廊_门楣灯带", root, new Vector3(0f, 5.86f, 10.45f),
                        new Vector3(18.6f, 0.07f, 0.08f), violetGlow, false);
                    if (eclipseRing)
                        WorldFactory.Visual(PrimitiveType.Sphere, "星蚀门廊_核心", eclipseRing.transform,
                            Vector3.zero, Vector3.one * 0.58f, WorldFactory.Glow(new Color(0.62f, 0.34f, 1f), 1.1f),
                            false);
                    device = new Vector3(6.8f, 0.2f, -9.8f);
                    break;
                }
                case StageLayoutVariant.TwinLaneDepot:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "双通道西侧货柜", new Vector3(-8.6f, 0.7f, 8.6f), new Vector3(2.8f, 1.4f, 1.8f));
                        AddCover(root, "双通道东侧货柜", new Vector3(8.6f, 0.7f, 8.6f), new Vector3(2.8f, 1.4f, 1.8f));
                        AddCover(root, "双通道西南掩体", new Vector3(-8.6f, 0.65f, -8.4f), new Vector3(2.8f, 1.3f, 1.4f));
                        AddCover(root, "双通道东南掩体", new Vector3(8.6f, 0.65f, -8.4f), new Vector3(2.8f, 1.3f, 1.4f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Deco(root, "双通道导向线" + side, new Vector3(side * 4.4f, 0.04f, 0f),
                            new Vector3(0.12f, 0.035f, 12.5f), CoolColor, true);
                        Deco(root, "双通道警示边" + side, new Vector3(side * 10.8f, 0.045f, 0f),
                            new Vector3(0.10f, 0.035f, 9.6f), AccentColor, true);
                    }
                    device = new Vector3(0f, 0.2f, -10.6f);
                    break;
                }
                case StageLayoutVariant.CoolingTowerYard:
                {
                    float[] towerX = { -12.6f, 12.6f, -12.6f, 12.6f };
                    float[] towerZ = { -6.6f, -6.6f, 6.6f, 6.6f };
                    for (int i = 0; i < 4; i++)
                    {
                        AddCover(root, "冷却塔场塔柱" + i, new Vector3(towerX[i], 1.45f, towerZ[i]),
                            new Vector3(1.8f, 2.9f, 1.8f), new Color(0.24f, 0.31f, 0.36f));
                        Deco(root, "冷却塔场塔基灯" + i, new Vector3(towerX[i] * 0.74f, 0.045f, towerZ[i] * 0.74f),
                            new Vector3(1.4f, 0.035f, 0.10f), CoolColor, true);
                    }
                    AddCover(root, "冷却塔场北中掩体", new Vector3(0f, 0.60f, 10.6f), new Vector3(3.6f, 1.2f, 1.0f));
                    AddCover(root, "冷却塔场南中掩体", new Vector3(0f, 0.60f, -10.4f), new Vector3(3.6f, 1.2f, 1.0f));
                    device = new Vector3(-7.2f, 0.2f, -3.6f);
                    break;
                }
                case StageLayoutVariant.DockPlatform:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "货运站台西长台", new Vector3(-8.0f, 0.5f, 5.6f), new Vector3(6.6f, 1.0f, 2.0f));
                        AddCover(root, "货运站台东长台", new Vector3(8.0f, 0.5f, -5.6f), new Vector3(6.6f, 1.0f, 2.0f));
                        AddCover(root, "货运站台南侧护栏", new Vector3(-10.4f, 0.65f, -10.2f), new Vector3(4.4f, 1.3f, 0.8f));
                        AddCover(root, "货运站台北侧护栏", new Vector3(10.4f, 0.65f, 10.2f), new Vector3(4.4f, 1.3f, 0.8f));
                    }
                    Deco(root, "货运站台西台边线", new Vector3(-8.0f, 1.02f, 4.56f), new Vector3(6.2f, 0.04f, 0.08f), AccentColor, true);
                    Deco(root, "货运站台东台边线", new Vector3(8.0f, 1.02f, -6.64f), new Vector3(6.2f, 0.04f, 0.08f), CoolColor, true);
                    Deco(root, "货运站台中央通道线", new Vector3(0f, 0.045f, 0f), new Vector3(0.12f, 0.035f, 8.2f), CoolColor, true);
                    device = new Vector3(0f, 0.2f, -10.4f);
                    break;
                }
                case StageLayoutVariant.OperationsHub:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "指挥枢纽北臂掩体", new Vector3(0f, 0.60f, 9.6f), new Vector3(4.4f, 1.2f, 1.0f));
                        AddCover(root, "指挥枢纽南臂掩体", new Vector3(0f, 0.60f, -9.6f), new Vector3(4.4f, 1.2f, 1.0f));
                        AddCover(root, "指挥枢纽西臂掩体", new Vector3(-10.8f, 0.60f, 0f), new Vector3(1.0f, 1.2f, 4.0f));
                        AddCover(root, "指挥枢纽东臂掩体", new Vector3(10.8f, 0.60f, 0f), new Vector3(1.0f, 1.2f, 4.0f));
                    }
                    Deco(root, "指挥枢纽中轴线", new Vector3(0f, 0.045f, 0f), new Vector3(0.12f, 0.035f, 13.5f), CoolColor, true);
                    Deco(root, "指挥枢纽横轴线", new Vector3(0f, 0.045f, 0f), new Vector3(13.5f, 0.035f, 0.12f), CoolColor, true);
                    Deco(root, "指挥枢纽中心环", new Vector3(0f, 0.05f, 0f), new Vector3(2.6f, 0.035f, 2.6f), AccentColor, true);
                    device = new Vector3(7.2f, 0.2f, -10.2f);
                    break;
                }
                case StageLayoutVariant.BrokenRailHub:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "断轨枢纽西侧断轨掩体", new Vector3(-8.8f, 0.65f, -2.2f),
                            new Vector3(2.8f, 1.3f, 1.3f));
                        AddCover(root, "断轨枢纽东侧断轨掩体", new Vector3(8.8f, 0.65f, 2.2f),
                            new Vector3(2.8f, 1.3f, 1.3f));
                        AddCover(root, "断轨枢纽中央北掩体", new Vector3(0f, 0.58f, 7.8f),
                            new Vector3(3.8f, 1.16f, 1.0f));
                        AddCover(root, "断轨枢纽西桥墩", new Vector3(-13.2f, 1.15f, 7.2f),
                            new Vector3(1.4f, 2.3f, 1.4f), new Color(0.24f, 0.30f, 0.35f));
                        AddCover(root, "断轨枢纽东桥墩", new Vector3(13.2f, 1.15f, 7.2f),
                            new Vector3(1.4f, 2.3f, 1.4f), new Color(0.24f, 0.30f, 0.35f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        BeveledVisual("断轨枢纽_纵向轨梁" + side, root,
                            new Vector3(side * 5.7f, 0.12f, 2.1f),
                            new Vector3(0.38f, 0.22f, 15.0f), bridgeBody);
                        Deco(root, "断轨枢纽_轨梁导光" + side, new Vector3(side * 5.7f, 0.25f, 2.1f),
                            new Vector3(0.10f, 0.03f, 11.8f), side < 0 ? CoolColor : AccentColor, true);
                        BeveledVisual("断轨枢纽_塌落斜梁" + side, root,
                            new Vector3(side * 13.0f, 2.65f, -2.5f),
                            new Vector3(6.2f, 0.22f, 0.44f), trim, true,
                            Quaternion.Euler(side < 0 ? 12f : -9f, 0f, side < 0 ? 18f : -16f));
                        Deco(root, "断轨枢纽_断口警示" + side, new Vector3(side * 3.2f, 0.045f, -9.2f),
                            new Vector3(1.8f, 0.035f, 0.26f), AccentColor, true);
                    }
                    device = new Vector3(6.4f, 0.2f, -9.6f);
                    break;
                }
                case StageLayoutVariant.CryoPumpRing:
                {
                    AddFloorRing(root, "低温泵环_冷媒环", new Vector3(0f, 0.045f, 1.2f),
                        5.8f, 32, 0.14f, cyanGlow);
                    AddFloorRing(root, "低温泵环_回流环", new Vector3(0f, 0.052f, 1.2f),
                        3.9f, 24, 0.08f, coolGlow);
                    if (includeCovers)
                    {
                        AddCover(root, "低温泵环西侧掩体", new Vector3(-8.6f, 0.65f, 8.4f),
                            new Vector3(2.8f, 1.3f, 1.2f));
                        AddCover(root, "低温泵环东侧掩体", new Vector3(8.6f, 0.65f, 8.4f),
                            new Vector3(2.8f, 1.3f, 1.2f));
                        AddCover(root, "低温泵环南侧掩体", new Vector3(0f, 0.58f, -8.8f),
                            new Vector3(3.8f, 1.16f, 1.0f));
                        AddCover(root, "低温泵环北侧掩体", new Vector3(0f, 0.62f, 10.9f),
                            new Vector3(4.2f, 1.24f, 1.0f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int index = 0; index < 2; index++)
                        {
                            float z = index == 0 ? -5.9f : 6.6f;
                            WorldFactory.FacetedCylinder("低温泵环_泵体" + side + index, root,
                                new Vector3(side * 13.1f, 2.1f, z),
                                new Vector3(1.35f, 3.9f, 1.35f), trenchBody, true);
                            WorldFactory.FacetedCylinder("低温泵环_冷媒箍" + side + index, root,
                                new Vector3(side * 13.1f, 1.22f, z),
                                new Vector3(1.45f, 0.16f, 1.45f), cyanGlow, false);
                            WorldFactory.FacetedCylinder("低温泵环_顶盖" + side + index, root,
                                new Vector3(side * 13.1f, 4.16f, z),
                                new Vector3(1.55f, 0.22f, 1.55f), armor, true);
                        }
                        BeveledVisual("低温泵环_侧向主管" + side, root,
                            new Vector3(side * 15.4f, 3.15f, 0.4f),
                            new Vector3(0.42f, 0.42f, 15.6f), trenchBody, true);
                        Deco(root, "低温泵环_冷媒管线" + side, new Vector3(side * 12.0f, 0.045f, 2.1f),
                            new Vector3(0.10f, 0.035f, 12.4f), CoolColor, true);
                    }
                    device = new Vector3(-6.2f, 0.2f, -9.4f);
                    break;
                }
                case StageLayoutVariant.RadarWell:
                {
                    AddFloorRing(root, "雷达井_外环", new Vector3(0f, 0.045f, 0.8f),
                        6.4f, 36, 0.12f, cyanGlow);
                    AddFloorRing(root, "雷达井_内环", new Vector3(0f, 0.052f, 0.8f),
                        3.5f, 24, 0.10f, coolGlow);
                    AddFloorBeam(root, "雷达井_南北刻度", new Vector3(0f, 0.058f, 0.8f),
                        new Vector3(0.10f, 0.03f, 12.2f), CoolColor, true, 0f);
                    AddFloorBeam(root, "雷达井_东西刻度", new Vector3(0f, 0.058f, 0.8f),
                        new Vector3(12.2f, 0.03f, 0.10f), CoolColor, true, 90f);
                    if (includeCovers)
                    {
                        AddCover(root, "雷达井西北掩体", new Vector3(-7.2f, 0.60f, 6.4f),
                            new Vector3(2.4f, 1.2f, 1.0f));
                        AddCover(root, "雷达井东北掩体", new Vector3(7.2f, 0.60f, 6.4f),
                            new Vector3(2.4f, 1.2f, 1.0f));
                        AddCover(root, "雷达井西南掩体", new Vector3(-7.2f, 0.60f, -6.2f),
                            new Vector3(2.4f, 1.2f, 1.0f));
                        AddCover(root, "雷达井东南掩体", new Vector3(7.2f, 0.60f, -6.2f),
                            new Vector3(2.4f, 1.2f, 1.0f));
                        AddCover(root, "雷达井北侧主机柜", new Vector3(0f, 0.80f, 10.6f),
                            new Vector3(3.8f, 1.6f, 1.1f), new Color(0.20f, 0.27f, 0.32f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        BeveledVisual("雷达井_西东塔基" + side, root,
                            new Vector3(side * 13.2f, 0.55f, 8.8f),
                            new Vector3(1.8f, 1.1f, 1.8f), trim, true);
                        SolidColliderBox(root, "雷达井塔基实体碰撞" + side,
                            new Vector3(side * 13.2f, 1.75f, 8.8f), new Vector3(2.0f, 3.5f, 2.0f));
                        BeveledVisual("雷达井_天线桅杆" + side, root,
                            new Vector3(side * 13.2f, 3.85f, 8.8f),
                            new Vector3(0.42f, 5.8f, 0.42f), armor, true);
                        BeveledVisual("雷达井_扫描阵面" + side, root,
                            new Vector3(side * 13.0f, 6.15f, 8.65f),
                            new Vector3(2.1f, 0.12f, 1.25f), bridgeBody, true,
                            Quaternion.Euler(-18f, side * 24f, side * 5f));
                        Deco(root, "雷达井_阵面灯" + side, new Vector3(side * 13.0f, 6.28f, 8.62f),
                            new Vector3(1.35f, 0.045f, 0.08f), side < 0 ? CoolColor : AccentColor, true);
                    }
                    device = new Vector3(6.2f, 0.2f, -9.5f);
                    break;
                }
                case StageLayoutVariant.OuterCommandGallery:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "指挥廊西前指挥台", new Vector3(-10.4f, 0.65f, -3.2f),
                            new Vector3(1.1f, 1.3f, 3.6f));
                        AddCover(root, "指挥廊东前指挥台", new Vector3(10.4f, 0.65f, -3.2f),
                            new Vector3(1.1f, 1.3f, 3.6f));
                        AddCover(root, "指挥廊西后指挥台", new Vector3(-10.4f, 0.65f, 4.8f),
                            new Vector3(1.1f, 1.3f, 3.2f));
                        AddCover(root, "指挥廊东后指挥台", new Vector3(10.4f, 0.65f, 4.8f),
                            new Vector3(1.1f, 1.3f, 3.2f));
                        AddCover(root, "指挥廊北侧主控台", new Vector3(0f, 0.72f, 10.8f),
                            new Vector3(4.6f, 1.44f, 1.1f), new Color(0.22f, 0.30f, 0.34f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float galleryX = side * 16.5f;
                        BeveledVisual("外环指挥廊_侧廊甲板" + side, root,
                            new Vector3(galleryX, 3.72f, 0.4f),
                            new Vector3(2.5f, 0.22f, 23.4f), armor, true);
                        BeveledVisual("外环指挥廊_侧廊边梁" + side, root,
                            new Vector3(side * 15.2f, 4.02f, 0.4f),
                            new Vector3(0.22f, 0.42f, 23.0f), bridgeBody, true);
                        for (int post = 0; post < 4; post++)
                        {
                            float z = -8.8f + post * 6.1f;
                            BeveledVisual("外环指挥廊_支柱" + side + post, root,
                                new Vector3(galleryX, 1.80f, z),
                                new Vector3(0.50f, 3.60f, 0.50f), trim, true);
                            Deco(root, "外环指挥廊_柱灯" + side + post,
                                new Vector3(side * 15.16f, 2.42f, z),
                                new Vector3(0.055f, 1.24f, 0.12f), side < 0 ? CoolColor : AccentColor, true);
                        }
                        Deco(root, "外环指挥廊_中轴灯" + side, new Vector3(side * 5.0f, 0.045f, 2.2f),
                            new Vector3(0.10f, 0.035f, 11.6f), CoolColor, true);
                    }
                    BeveledVisual("外环指挥廊_北侧横梁", root, new Vector3(0f, 4.32f, 9.3f),
                        new Vector3(30.2f, 0.28f, 0.42f), bridgeBody, true);
                    Deco(root, "外环指挥廊_横梁灯带", new Vector3(0f, 4.12f, 9.08f),
                        new Vector3(24.0f, 0.06f, 0.07f), CoolColor, true);
                    device = new Vector3(-6.4f, 0.2f, -9.8f);
                    break;
                }
                case StageLayoutVariant.StormCorridor:
                {
                    if (includeCovers)
                    {
                        AddCover(root, "天穹走廊西前掩体", new Vector3(-9.4f, 0.66f, -5.2f),
                            new Vector3(2.8f, 1.32f, 1.2f));
                        AddCover(root, "天穹走廊东前掩体", new Vector3(9.4f, 0.66f, -5.2f),
                            new Vector3(2.8f, 1.32f, 1.2f));
                        AddCover(root, "天穹走廊西后掩体", new Vector3(-9.4f, 0.66f, 7.8f),
                            new Vector3(2.8f, 1.32f, 1.2f));
                        AddCover(root, "天穹走廊东后掩体", new Vector3(9.4f, 0.66f, 7.8f),
                            new Vector3(2.8f, 1.32f, 1.2f));
                        AddCover(root, "天穹走廊首领前掩体", new Vector3(0f, 0.56f, 10.7f),
                            new Vector3(4.2f, 1.12f, 1.0f));
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int index = 0; index < 3; index++)
                        {
                            float z = -8.4f + index * 7.6f;
                            BeveledVisual("天穹走廊_阵列塔" + side + index, root,
                                new Vector3(side * 5.18f, 2.30f, z),
                                new Vector3(1.20f, 4.6f, 1.20f), purpleBody, true);
                            Deco(root, "天穹走廊_塔芯" + side + index,
                                new Vector3(side * 4.54f, 2.45f, z),
                                new Vector3(0.06f, 2.3f, 0.16f), violetColor, true);
                        }
                        Deco(root, "天穹走廊_侧向导流" + side, new Vector3(side * 7.5f, 0.045f, 2.0f),
                            new Vector3(0.10f, 0.035f, 12.5f), side < 0 ? CoolColor : AccentColor, true);
                        BeveledVisual("天穹走廊_侧向桁梁" + side, root,
                            new Vector3(side * 15.8f, 4.55f, 1.8f),
                            new Vector3(0.34f, 0.38f, 20.0f), purpleTrim, true);
                    }
                    for (int index = 0; index < 3; index++)
                    {
                        float z = -8.4f + index * 7.6f;
                        BeveledVisual("天穹走廊_横桁" + index, root,
                            new Vector3(0f, 4.72f, z),
                            new Vector3(11.0f, 0.22f, 0.34f), purpleTrim, true);
                        Deco(root, "天穹走廊_横桁灯" + index, new Vector3(0f, 4.52f, z - 0.22f),
                            new Vector3(7.2f, 0.05f, 0.06f), violetColor, true);
                    }
                    Deco(root, "天穹走廊_中央通道线", new Vector3(0f, 0.05f, 1.2f),
                        new Vector3(0.16f, 0.04f, 11.0f), new Color(0.46f, 0.30f, 0.92f), true);
                    // 首领关终端放在西侧，避免出生点正前方被终端背面挡住中央坡道。
                    device = new Vector3(-6.4f, 0.2f, -9.8f);
                    break;
                }
                default:
                    break;
            }
            layout.StageDevicePosition = ScalePoint(device);
            layout.HasStageDevice = true;
        }
    }
}
