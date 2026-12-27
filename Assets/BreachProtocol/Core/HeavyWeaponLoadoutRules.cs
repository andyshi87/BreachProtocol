using System;

namespace BreachProtocol.Core
{
    public enum InitialHeavyWeapon
    {
        None = 0,
        S12 = 1,
        V4 = 2,
        AWM = 3
    }

    /// <summary>单人战役的初始重武器槽规则。武器身份始终按 ID 对应，槽位顺序可以随选择变化。</summary>
    public static class HeavyWeaponLoadoutRules
    {
        public const int WeaponCount = 5;
        public const int InitialHeavySlotIndex = 2;
        public const byte DefaultUnlockedMask = 0b011;
        public const byte InitialHeavyUnlockedMask = 0b111;

        private static readonly string[] CanonicalIds = { "r7", "p9", "s12", "v4", "awm" };

        public static InitialHeavyWeapon NormalizeSelection(InitialHeavyWeapon selection)
        {
            int value = (int)selection;
            return value >= (int)InitialHeavyWeapon.None && value <= (int)InitialHeavyWeapon.AWM
                ? selection
                : InitialHeavyWeapon.None;
        }

        public static InitialHeavyWeapon NormalizeSelection(InitialHeavyWeapon selection,
            int s12Level, int v4Level, int awmLevel)
        {
            selection = NormalizeSelection(selection);
            switch (selection)
            {
                case InitialHeavyWeapon.S12:
                    return s12Level > 0 ? selection : InitialHeavyWeapon.None;
                case InitialHeavyWeapon.V4:
                    return v4Level > 0 ? selection : InitialHeavyWeapon.None;
                case InitialHeavyWeapon.AWM:
                    return awmLevel > 0 ? selection : InitialHeavyWeapon.None;
                default:
                    return InitialHeavyWeapon.None;
            }
        }

        public static string SelectedWeaponId(InitialHeavyWeapon selection)
        {
            switch (NormalizeSelection(selection))
            {
                case InitialHeavyWeapon.S12: return "s12";
                case InitialHeavyWeapon.V4: return "v4";
                case InitialHeavyWeapon.AWM: return "awm";
                default: return string.Empty;
            }
        }

        public static bool IsHeavyWeaponId(string weaponId)
        {
            return string.Equals(weaponId, "s12", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(weaponId, "v4", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(weaponId, "awm", StringComparison.OrdinalIgnoreCase);
        }

        public static byte InitialUnlockedMask(InitialHeavyWeapon selection)
        {
            return NormalizeSelection(selection) == InitialHeavyWeapon.None
                ? DefaultUnlockedMask
                : InitialHeavyUnlockedMask;
        }

        public static byte CanonicalUnlockedMask(InitialHeavyWeapon selection)
        {
            selection = NormalizeSelection(selection);
            int unlockedSlots = selection == InitialHeavyWeapon.None ? 2 : 3;
            byte mask = 0;
            for (int slot = 0; slot < unlockedSlots; slot++)
            {
                int index = CanonicalIndexForSlot(selection, slot);
                if (index >= 0)
                    mask |= (byte)(1 << index);
            }
            return mask;
        }

        public static string[] OrderedWeaponIds(InitialHeavyWeapon selection)
        {
            selection = NormalizeSelection(selection);
            if (selection == InitialHeavyWeapon.None || selection == InitialHeavyWeapon.S12)
                return (string[])CanonicalIds.Clone();

            string selectedId = SelectedWeaponId(selection);
            string[] ordered = new string[WeaponCount];
            ordered[0] = CanonicalIds[0];
            ordered[1] = CanonicalIds[1];
            ordered[InitialHeavySlotIndex] = selectedId;
            int write = InitialHeavySlotIndex + 1;
            for (int i = InitialHeavySlotIndex; i < CanonicalIds.Length; i++)
            {
                if (string.Equals(CanonicalIds[i], selectedId, StringComparison.OrdinalIgnoreCase))
                    continue;
                ordered[write++] = CanonicalIds[i];
            }
            return ordered;
        }

        public static int CanonicalIndex(string weaponId)
        {
            for (int i = 0; i < CanonicalIds.Length; i++)
                if (string.Equals(CanonicalIds[i], weaponId, StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        public static int CanonicalIndexForSlot(InitialHeavyWeapon selection, int slot)
        {
            if (slot < 0 || slot >= WeaponCount)
                return -1;
            string[] ordered = OrderedWeaponIds(selection);
            return CanonicalIndex(ordered[slot]);
        }
    }
}
