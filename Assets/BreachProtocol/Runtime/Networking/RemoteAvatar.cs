using UnityEngine;

namespace BreachProtocol
{
    /// <summary>
    /// 局域网远端玩家的纯表现模型。只生成程序化几何体，不携带相机、碰撞体或玩法逻辑。
    /// </summary>
    public static class RemoteAvatar
    {
        public static GameObject Build(Transform parent, int heroIndex, Color accent)
        {
            GameObject root = new GameObject("远端角色外观");
            root.transform.SetParent(parent, false);
            root.layer = Layers.TriggerZone;
            if (ModelLibrary.Exists("Models/enemy_assault"))
            {
                ModelTheme theme = ModelTheme.Enemy(
                    Color.Lerp(new Color(0.36f, 0.43f, 0.55f), accent, 0.28f),
                    accent, new Color(0.10f, 0.14f, 0.21f));
                theme.Lamp = accent;
                ModelLibrary.Spawn("Models/enemy_assault", root.transform, "Blender 干员外观", Vector3.zero,
                    Quaternion.identity, Vector3.one * (heroIndex == 2 ? 1.06f : 1f), Layers.TriggerZone, theme, false);
                return root;
            }

            Material suit = WorldFactory.Textured("Art/Textures/UndersuitWeave",
                new Color(0.30f, 0.36f, 0.47f), 0.10f, 0.32f, 1.35f);
            Material armor = WorldFactory.Textured("Art/Textures/ArmorPlates",
                Color.Lerp(new Color(0.34f, 0.40f, 0.52f), accent, 0.35f), 0.44f, 0.52f, 0.30f);
            Material glow = WorldFactory.Glow(accent, 1.7f);
            Material dark = WorldFactory.Textured("Art/Textures/GunmetalDetail",
                new Color(0.38f, 0.43f, 0.54f), 0.50f, 0.48f, 1.18f);

            AddMesh(root.transform, "躯干", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 1.12f, 0f),
                new Vector3(0.56f, 0.66f, 0.34f), suit);
            AddMesh(root.transform, "胸甲", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 1.22f, 0.155f),
                new Vector3(0.49f, 0.43f, 0.13f), armor);
            Add(root.transform, "胸口灯", new Vector3(0f, 1.29f, 0.208f), new Vector3(0.16f, 0.07f, 0.02f), glow);
            AddMesh(root.transform, "头部", LowPolyMeshLibrary.RoundedShell, new Vector3(0f, 1.67f, 0f),
                new Vector3(0.39f, 0.43f, 0.39f), armor);
            Add(root.transform, "面罩", new Vector3(0f, 1.68f, 0.178f), new Vector3(0.26f, 0.085f, 0.035f), glow);
            Add(root.transform, "头盔顶脊", new Vector3(0f, 1.86f, -0.01f), new Vector3(0.10f, 0.06f, 0.30f), dark);
            AddMesh(root.transform, "左肩甲", LowPolyMeshLibrary.RoundedShell, new Vector3(-0.38f, 1.42f, 0f),
                new Vector3(0.31f, 0.26f, 0.40f), armor, Quaternion.Euler(0f, 0f, -8f));
            AddMesh(root.transform, "右肩甲", LowPolyMeshLibrary.RoundedShell, new Vector3(0.38f, 1.42f, 0f),
                new Vector3(0.31f, 0.26f, 0.40f), armor, Quaternion.Euler(0f, 0f, 8f));
            AddMesh(root.transform, "左臂", LowPolyMeshLibrary.TaperedPrism, new Vector3(-0.38f, 1.03f, 0.04f),
                new Vector3(0.17f, 0.60f, 0.21f), suit, Quaternion.Euler(0f, 0f, -6f));
            AddMesh(root.transform, "右臂", LowPolyMeshLibrary.TaperedPrism, new Vector3(0.38f, 1.03f, 0.10f),
                new Vector3(0.17f, 0.60f, 0.21f), suit, Quaternion.Euler(0f, 0f, 6f));
            AddMesh(root.transform, "左腿", LowPolyMeshLibrary.TaperedPrism, new Vector3(-0.15f, 0.43f, 0f),
                new Vector3(0.22f, 0.88f, 0.26f), suit, Quaternion.Euler(0f, 0f, -2f));
            AddMesh(root.transform, "右腿", LowPolyMeshLibrary.TaperedPrism, new Vector3(0.15f, 0.43f, 0f),
                new Vector3(0.22f, 0.88f, 0.26f), suit, Quaternion.Euler(0f, 0f, 2f));
            Add(root.transform, "左膝甲", new Vector3(-0.15f, 0.52f, 0.13f), new Vector3(0.16f, 0.18f, 0.05f), armor);
            Add(root.transform, "右膝甲", new Vector3(0.15f, 0.52f, 0.13f), new Vector3(0.16f, 0.18f, 0.05f), armor);
            AddMesh(root.transform, "背包", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 1.18f, -0.24f),
                new Vector3(0.40f, 0.50f, 0.22f), dark);
            Add(root.transform, "背包灯", new Vector3(0f, 1.37f, -0.316f), new Vector3(0.22f, 0.05f, 0.02f), glow);

            Transform weapon = new GameObject("手持武器").transform;
            weapon.SetParent(root.transform, false);
            weapon.localPosition = new Vector3(0.27f, 1.08f, 0.22f);
            AddMesh(weapon, "枪身", LowPolyMeshLibrary.TaperedPrism, new Vector3(0f, 0f, 0.20f),
                new Vector3(0.14f, 0.62f, 0.16f), dark, Quaternion.Euler(90f, 0f, 0f));
            AddMesh(weapon, "枪管", LowPolyMeshLibrary.FacetedCylinder, new Vector3(0f, 0.02f, 0.58f),
                new Vector3(0.06f, 0.13f, 0.06f), armor, Quaternion.Euler(90f, 0f, 0f));
            Add(weapon, "枪身灯", new Vector3(0f, 0.072f, 0.24f), new Vector3(0.05f, 0.015f, 0.22f), glow);

            switch (heroIndex)
            {
                case 2:
                    Add(root.transform, "重装胸盾", new Vector3(0f, 1.18f, 0.235f), new Vector3(0.52f, 0.52f, 0.05f),
                        armor);
                    Add(root.transform, "重装背板", new Vector3(0f, 1.16f, -0.33f), new Vector3(0.46f, 0.56f, 0.06f),
                        armor);
                    break;
                case 3:
                    Add(root.transform, "医疗臂环", new Vector3(-0.37f, 1.10f, 0.055f), new Vector3(0.165f, 0.10f, 0.205f),
                        glow);
                    break;
                default:
                    Add(root.transform, "天线", new Vector3(0.12f, 1.99f, -0.05f), new Vector3(0.03f, 0.24f, 0.03f),
                        dark);
                    break;
            }
            return root;
        }

        private static void Add(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            WorldFactory.BeveledBox(name, parent, position, scale, material, false, null, Layers.TriggerZone);
        }

        private static void AddMesh(Transform parent, string name, Mesh mesh, Vector3 position, Vector3 scale,
            Material material, Quaternion? rotation = null)
        {
            WorldFactory.VisualMesh(mesh, name, parent, position, scale, material, false, rotation,
                Layers.TriggerZone);
        }
    }
}
