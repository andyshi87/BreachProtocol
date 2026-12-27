using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public enum PickupKind
    {
        Medical,
        Ammo,
        WeaponShotgun,
        WeaponRailgun,
        WeaponSniper,
        MiniMedical,
        MiniAmmo,
        CreditChip
    }

    public sealed class Pickup : MonoBehaviour
    {
        private ArenaController _arena;
        private float _spinSpeed = 34f;
        private bool _collected;
        private Vector3 _basePosition;
        private float _floatTime;

        public PickupKind Kind { get; private set; }
        public int NetId { get; set; }
        public bool IsCollected => _collected;
        public bool IsEnemyDrop { get; private set; }

        public int CreditValue
        {
            get
            {
                if (Kind != PickupKind.CreditChip)
                    return 0;
                int credits = _arena && _arena.CurrentStage != null ? 4 + _arena.CurrentStage.Index / 5 : 4;
                if (_arena && _arena.CurrentStage != null && _arena.CurrentStage.Rule == StageRule.SupplyHunt)
                    credits *= 2;
                return credits;
            }
        }

        public static Pickup Create(ArenaController arena, PickupKind kind, Vector3 position, bool enemyDrop = false)
        {
            string objectName = kind == PickupKind.Medical ? "医疗包" :
                kind == PickupKind.Ammo ? "弹药箱" :
                kind == PickupKind.WeaponShotgun ? "S-12 破门霰弹枪拾取物" :
                kind == PickupKind.WeaponRailgun ? "V-4 轨道步枪拾取物" :
                kind == PickupKind.WeaponSniper ? "AWM 反器材狙击枪拾取物" :
                kind == PickupKind.MiniMedical ? "应急医疗包" :
                kind == PickupKind.MiniAmmo ? "应急弹药包" : "信用芯片";
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(arena.DynamicRoot, false);
            root.transform.position = position;
            root.layer = Layers.Pickup;
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.radius = 0.75f;
            trigger.isTrigger = true;

            Color color = kind == PickupKind.Medical
                ? new Color(0.18f, 0.92f, 0.52f)
                : kind == PickupKind.Ammo
                    ? new Color(1f, 0.72f, 0.18f)
                    : kind == PickupKind.WeaponShotgun
                        ? new Color(1f, 0.38f, 0.12f)
                        : kind == PickupKind.WeaponRailgun
                            ? new Color(0.24f, 0.78f, 1f)
                            : kind == PickupKind.WeaponSniper
                                ? new Color(0.72f, 0.42f, 1f)
                            : kind == PickupKind.MiniMedical
                                ? new Color(0.28f, 0.95f, 0.62f)
                                : kind == PickupKind.MiniAmmo
                                    ? new Color(1f, 0.66f, 0.22f)
                                    : new Color(0.30f, 0.86f, 0.98f);
            GameObject visual = new GameObject(IsWeaponPickup(kind) ? "武器真模挂点" : "补给箱挂点");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            if (kind == PickupKind.WeaponRailgun)
            {
                SpawnWeaponModel(visual.transform, "Models/fp_v4", "V-4 轨道步枪真模", Vector3.one * 0.84f,
                    new Color(0.28f, 0.72f, 0.92f));
            }
            else if (kind == PickupKind.WeaponSniper)
            {
                SpawnWeaponModel(visual.transform, "Models/fp_awm", "AWM 反器材狙击枪真模", Vector3.one * 0.84f,
                    new Color(0.56f, 0.42f, 0.85f));
            }
            else if (kind == PickupKind.WeaponShotgun)
            {
                SpawnWeaponModel(visual.transform, "Models/fp_s12", "S-12 霰弹枪真模", Vector3.one * 0.92f,
                    new Color(0.86f, 0.42f, 0.18f));
            }
            else
            {
                BuildSupplyCase(visual.transform, kind, color);
            }
            bool miniDrop = kind == PickupKind.MiniMedical || kind == PickupKind.MiniAmmo || kind == PickupKind.CreditChip;
            float ringOffset = IsWeaponPickup(kind) ? -0.30f : miniDrop ? -0.26f : -0.32f;
            WorldFactory.Visual(PrimitiveType.Cylinder, "拾取底座暗盘", root.transform, new Vector3(0f, ringOffset - 0.01f, 0f),
                new Vector3(miniDrop ? 0.62f : 0.94f, 0.008f, miniDrop ? 0.62f : 0.94f),
                WorldFactory.Material(new Color(0.07f, 0.08f, 0.10f), 0.55f, 0.30f),
                false, null, Layers.Pickup);
            WorldFactory.Visual(PrimitiveType.Cylinder, "拾取识别环", root.transform, new Vector3(0f, ringOffset, 0f),
                new Vector3(miniDrop ? 0.58f : 0.88f, 0.006f, miniDrop ? 0.58f : 0.88f),
                WorldFactory.Glow(color, 0.85f),
                false, null, Layers.Pickup);
            WorldFactory.Visual(PrimitiveType.Cylinder, "拾取底座内盘", root.transform, new Vector3(0f, ringOffset + 0.004f, 0f),
                new Vector3(miniDrop ? 0.50f : 0.76f, 0.006f, miniDrop ? 0.50f : 0.76f),
                WorldFactory.Material(new Color(0.10f, 0.11f, 0.13f), 0.45f, 0.28f),
                false, null, Layers.Pickup);
            Light light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = miniDrop ? 1.8f : 2.4f;
            light.intensity = miniDrop ? 0.40f : 0.55f;
            light.color = color;
            light.shadows = LightShadows.None;

            Pickup pickup = root.AddComponent<Pickup>();
            pickup._arena = arena;
            pickup.Kind = kind;
            pickup.IsEnemyDrop = enemyDrop;
            pickup._basePosition = position;
            return pickup;
        }

        private static bool IsWeaponPickup(PickupKind kind)
        {
            return kind == PickupKind.WeaponShotgun || kind == PickupKind.WeaponRailgun || kind == PickupKind.WeaponSniper;
        }

        private static void SpawnWeaponModel(Transform parent, string path, string name, Vector3 scale, Color accent)
        {
            GameObject model = ModelLibrary.Spawn(path, parent, name, Vector3.zero,
                Quaternion.Euler(0f, 72f, 0f), scale, Layers.Pickup, ModelTheme.WorldWeapon(accent), true);
            if (!model)
            {
                Material fallback = WorldFactory.Material(new Color(0.26f, 0.29f, 0.33f), 0.8f, 0.45f);
                WorldFactory.BeveledBox(name + "备用机匣", parent, new Vector3(0f, 0.03f, 0f),
                    new Vector3(0.06f, 0.07f, 0.42f), fallback, true, null, Layers.Pickup);
                WorldFactory.FacetedCylinder(name + "备用枪管", parent, new Vector3(0f, 0.045f, 0.32f),
                    new Vector3(0.026f, 0.14f, 0.026f), fallback, true, Quaternion.Euler(90f, 0f, 0f), Layers.Pickup);
            }
        }

        private static void BuildSupplyCase(Transform parent, PickupKind kind, Color accent)
        {
            Vector3 size = kind == PickupKind.Medical
                ? new Vector3(0.48f, 0.28f, 0.36f)
                : kind == PickupKind.MiniMedical
                    ? new Vector3(0.34f, 0.20f, 0.26f)
                    : kind == PickupKind.MiniAmmo
                        ? new Vector3(0.38f, 0.22f, 0.28f)
                        : kind == PickupKind.CreditChip
                            ? new Vector3(0.26f, 0.09f, 0.18f)
                            : new Vector3(0.54f, 0.28f, 0.38f);

            bool medicalKind = kind == PickupKind.Medical || kind == PickupKind.MiniMedical;
            bool ammoKind = kind == PickupKind.Ammo || kind == PickupKind.MiniAmmo;
            Material bodyMat = kind == PickupKind.CreditChip
                ? WorldFactory.Material(new Color(0.34f, 0.38f, 0.42f), 0.82f, 0.48f)
                : medicalKind
                    ? WorldFactory.Material(new Color(0.78f, 0.80f, 0.77f), 0.12f, 0.36f)
                    : ammoKind
                        ? WorldFactory.Material(new Color(0.22f, 0.27f, 0.19f), 0.25f, 0.34f)
                        : WorldFactory.Material(new Color(0.15f, 0.17f, 0.18f), 0.45f, 0.32f);
            Material lidMat = WorldFactory.Material(kind == PickupKind.CreditChip
                ? new Color(0.52f, 0.56f, 0.60f)
                : medicalKind ? new Color(0.90f, 0.92f, 0.89f) : ammoKind ? new Color(0.16f, 0.19f, 0.14f) : new Color(0.22f, 0.25f, 0.26f), 0.42f, 0.38f);
            Material darkMetal = WorldFactory.Material(new Color(0.07f, 0.08f, 0.09f), 0.70f, 0.36f);
            Material markMat = WorldFactory.Material(medicalKind
                ? new Color(0.08f, 0.72f, 0.32f)
                : ammoKind ? new Color(0.95f, 0.66f, 0.12f) : Color.Lerp(accent, Color.white, 0.08f), 0.25f, 0.40f);

            WorldFactory.BeveledBox("补给箱主箱体", parent, Vector3.zero, size, bodyMat, true, null, Layers.Pickup);
            float lidY = size.y * 0.5f - 0.018f;
            WorldFactory.BeveledBox("补给箱上盖", parent, new Vector3(0f, lidY, 0f),
                new Vector3(size.x + 0.012f, 0.045f, size.z + 0.012f), lidMat, true, null, Layers.Pickup);
            WorldFactory.BeveledBox("上盖色带", parent, new Vector3(0f, lidY + 0.023f, 0f),
                new Vector3(size.x * 0.72f, 0.006f, size.z * 0.16f), markMat, false, null, Layers.Pickup);
            for (int side = -1; side <= 1; side += 2)
            {
                WorldFactory.BeveledBox("前卡扣" + side, parent,
                    new Vector3(side * size.x * 0.30f, size.y * 0.24f, size.z * 0.5f + 0.008f),
                    new Vector3(0.042f, 0.062f, 0.018f), darkMetal, false, null, Layers.Pickup);
                WorldFactory.BeveledBox("侧护角" + side, parent,
                    new Vector3(side * size.x * 0.5f, 0f, 0f),
                    new Vector3(0.022f, size.y * 0.88f, size.z * 0.90f), lidMat, false, null, Layers.Pickup);
            }
            WorldFactory.BeveledBox("顶部提手横杆", parent, new Vector3(0f, lidY + 0.040f, 0f),
                new Vector3(size.x * 0.30f, 0.014f, 0.024f), darkMetal, false, null, Layers.Pickup);

            bool medical = kind == PickupKind.Medical || kind == PickupKind.MiniMedical;
            if (medical)
            {
                float topY = lidY + 0.026f;
                    WorldFactory.VisualCube("顶面十字纵条", parent, new Vector3(0f, topY + 0.004f, 0f),
                        new Vector3(size.x * 0.16f, 0.008f, size.z * 0.62f), markMat, false, null, Layers.Pickup);
                    WorldFactory.VisualCube("顶面十字横条", parent, new Vector3(0f, topY + 0.005f, 0f),
                        new Vector3(size.x * 0.48f, 0.008f, size.z * 0.20f), markMat, false, null, Layers.Pickup);
                    WorldFactory.VisualCube("正面十字纵条", parent, new Vector3(0f, -size.y * 0.08f, size.z * 0.5f + 0.004f),
                        new Vector3(size.x * 0.13f, size.y * 0.48f, 0.008f), markMat, false, null, Layers.Pickup);
                    WorldFactory.VisualCube("正面十字横条", parent, new Vector3(0f, -size.y * 0.08f, size.z * 0.5f + 0.005f),
                        new Vector3(size.x * 0.32f, size.y * 0.17f, 0.008f), markMat, false, null, Layers.Pickup);
            }
            else if (kind == PickupKind.Ammo || kind == PickupKind.MiniAmmo)
            {
                Material brass = WorldFactory.Material(new Color(0.68f, 0.50f, 0.20f), 0.85f, 0.55f);
                for (int i = -2; i <= 2; i++)
                {
                    WorldFactory.FacetedCylinder("面板弹壳示意" + i, parent,
                        new Vector3(i * size.x * 0.12f, -size.y * 0.06f, size.z * 0.5f + 0.010f),
                        new Vector3(size.x * 0.055f, size.y * 0.32f, size.x * 0.055f),
                        brass, false, Quaternion.Euler(90f, 0f, 0f), Layers.Pickup);
                }
            }
        }

        public void Tick(float deltaTime)
        {
            if (_collected || deltaTime <= 0f)
                return;
            _floatTime += deltaTime;
            transform.Rotate(0f, _spinSpeed * deltaTime, 0f, Space.World);
            Vector3 position = _basePosition;
            position.y += Mathf.Sin(_floatTime * 2.2f) * (IsWeaponPickup(Kind) ? 0.035f : 0.022f);
            transform.position = position;
        }

        public bool TryCollect(PlayerController player)
        {
            if (_collected || !player || !player.IsAlive)
                return false;
            Vector3 delta = player.transform.position - transform.position;
            delta.y *= 0.5f;
            if (delta.sqrMagnitude > 1.6f * 1.6f)
                return false;

            if (Kind == PickupKind.Medical)
            {
                player.ReceiveHealing(SurvivalBalanceRules.StandardMedicalHeal);
                if (_arena)
                    _arena.ShowToast("已拾取医疗包  +" + (int)SurvivalBalanceRules.StandardMedicalHeal + " 生命");
            }
            else if (Kind == PickupKind.Ammo)
            {
                player.Weapons.RefillReserve();
                if (_arena)
                    _arena.ShowToast("已拾取弹药箱  备弹补满");
            }
            else if (Kind == PickupKind.MiniMedical)
            {
                player.ReceiveHealing(SurvivalBalanceRules.MiniMedicalHeal);
                if (_arena)
                    _arena.ShowToast("已拾取应急医疗包  +" + (int)SurvivalBalanceRules.MiniMedicalHeal + " 生命");
            }
            else if (Kind == PickupKind.MiniAmmo)
            {
                player.Weapons.AddReserveFraction(0.25f);
                if (_arena)
                    _arena.ShowToast("已拾取应急弹药包  备弹 +25%");
            }
            else if (Kind == PickupKind.CreditChip)
            {
                int credits = CreditValue;
                if (_arena && _arena.IsBossRushMode)
                {
                    _arena.ShowToast("首领连战使用独立记录，信用芯片不计入战役存档");
                }
                else
                {
                    int awarded = _arena && _arena.Game ? _arena.Game.AwardFieldLoot(credits) : 0;
                    if (_arena)
                        _arena.ShowToast("已拾取信用芯片  +" + awarded + " 信用点");
                }
            }
            else if (Kind == PickupKind.WeaponShotgun || Kind == PickupKind.WeaponRailgun ||
                     Kind == PickupKind.WeaponSniper)
            {
                int weaponSlot = Kind == PickupKind.WeaponShotgun ? 2 :
                    Kind == PickupKind.WeaponRailgun ? 3 : 4;
                if (!player.Weapons.TryUnlockWeapon(weaponSlot))
                    return false;
                if (_arena)
                    _arena.ShowToast("已解锁并装备 " + player.Weapons.CurrentWeapon.Spec.DisplayName);
            }
            else
            {
                return false;
            }

            _collected = true;
            if (_arena)
            {
                _arena.Game.Audio.Play(Sfx.Pickup, 0.72f);
                _arena.UnregisterPickup(this);
            }
            Destroy(gameObject);
            return true;
        }
    }
}
