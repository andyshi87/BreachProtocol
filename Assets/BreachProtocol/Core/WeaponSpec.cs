using System;

namespace BreachProtocol.Core
{
    [Serializable]
    public sealed class WeaponSpec
    {
        public string Id;
        public string DisplayName;
        public bool Automatic;
        public float BaseDamage;
        public int PelletCount = 1;
        public float FireRate;
        public int MagazineSize;
        public int ReserveAmmo;
        public float ReloadDuration;
        public float FalloffStart;
        public float FalloffEnd;
        public float FalloffMinimum;
        public float HeadMultiplier;
        public float LimbMultiplier;
        public float FirstSpreadDegrees;
        public float MaxSpreadDegrees;
        public float MovementSpreadDegrees;
        public float AdsSpreadMultiplier;
        public float AdsFovScale = 0.65f;
        public float[] RecoilPitch;
        public float[] RecoilYaw;

        public float DamagePerTrigger => BaseDamage * Math.Max(1, PelletCount);

        public static WeaponSpec R7()
        {
            return new WeaponSpec
            {
                Id = "r7",
                DisplayName = "R-7 突击步枪",
                Automatic = true,
                BaseDamage = 28f,
                FireRate = 10f,
                MagazineSize = 30,
                ReserveAmmo = 120,
                ReloadDuration = 2f,
                FalloffStart = 25f,
                FalloffEnd = 55f,
                FalloffMinimum = 0.7f,
                HeadMultiplier = 2f,
                LimbMultiplier = 0.75f,
                FirstSpreadDegrees = 0.15f,
                MaxSpreadDegrees = 1.2f,
                MovementSpreadDegrees = 1f,
                AdsSpreadMultiplier = 0.5f,
                RecoilPitch = new[] { 0.38f, 0.45f, 0.52f, 0.58f, 0.62f, 0.57f, 0.53f, 0.49f, 0.46f, 0.44f },
                RecoilYaw = new[] { 0f, 0.12f, -0.16f, 0.20f, -0.11f, 0.24f, -0.22f, 0.14f, -0.18f, 0.10f }
            };
        }

        public static WeaponSpec P9()
        {
            return new WeaponSpec
            {
                Id = "p9",
                DisplayName = "P-9 手枪",
                Automatic = false,
                BaseDamage = 38f,
                FireRate = 4f,
                MagazineSize = 12,
                ReserveAmmo = 48,
                ReloadDuration = 1.5f,
                FalloffStart = 12f,
                FalloffEnd = 30f,
                FalloffMinimum = 0.65f,
                HeadMultiplier = 2f,
                LimbMultiplier = 0.75f,
                FirstSpreadDegrees = 0.2f,
                MaxSpreadDegrees = 0.9f,
                MovementSpreadDegrees = 0.8f,
                AdsSpreadMultiplier = 0.5f,
                RecoilPitch = new[] { 0.72f, 0.52f, 0.34f },
                RecoilYaw = new[] { 0.08f, -0.15f, 0.12f }
            };
        }

        public static WeaponSpec S12()
        {
            return new WeaponSpec
            {
                Id = "s12",
                DisplayName = "S-12 破门霰弹枪",
                Automatic = false,
                BaseDamage = 19f,
                PelletCount = 8,
                FireRate = 1.9f,
                MagazineSize = 6,
                ReserveAmmo = 24,
                ReloadDuration = 2.1f,
                FalloffStart = 12f,
                FalloffEnd = 30f,
                FalloffMinimum = 0.4f,
                HeadMultiplier = 1.5f,
                LimbMultiplier = 0.85f,
                FirstSpreadDegrees = 2.2f,
                MaxSpreadDegrees = 3.5f,
                MovementSpreadDegrees = 0.65f,
                AdsSpreadMultiplier = 0.62f,
                RecoilPitch = new[] { 1.65f, 1.30f, 1.05f },
                RecoilYaw = new[] { 0.18f, -0.28f, 0.22f }
            };
        }

        public static WeaponSpec V4()
        {
            return new WeaponSpec
            {
                Id = "v4",
                DisplayName = "V-4 轨道步枪",
                Automatic = false,
                BaseDamage = 170f,
                FireRate = 1.7f,
                MagazineSize = 5,
                ReserveAmmo = 35,
                ReloadDuration = 2.2f,
                FalloffStart = 65f,
                FalloffEnd = 110f,
                FalloffMinimum = 0.85f,
                HeadMultiplier = 2.3f,
                LimbMultiplier = 0.85f,
                FirstSpreadDegrees = 0.03f,
                MaxSpreadDegrees = 1.0f,
                MovementSpreadDegrees = 0.9f,
                AdsSpreadMultiplier = 0.25f,
                RecoilPitch = new[] { 2.25f, 1.85f, 1.45f, 1.30f },
                RecoilYaw = new[] { 0.24f, -0.42f, 0.34f, -0.26f }
            };
        }

        public static WeaponSpec AWM()
        {
            return new WeaponSpec
            {
                Id = "awm",
                DisplayName = "AWM 反器材狙击枪",
                Automatic = false,
                BaseDamage = 245f,
                FireRate = 0.62f,
                MagazineSize = 5,
                ReserveAmmo = 30,
                ReloadDuration = 2.8f,
                FalloffStart = 95f,
                FalloffEnd = 160f,
                FalloffMinimum = 0.9f,
                HeadMultiplier = 2.8f,
                LimbMultiplier = 0.72f,
                FirstSpreadDegrees = 0.02f,
                MaxSpreadDegrees = 0.75f,
                MovementSpreadDegrees = 1.65f,
                AdsSpreadMultiplier = 0.08f,
                AdsFovScale = 0.30f,
                RecoilPitch = new[] { 4.6f, 3.8f, 3.2f, 2.8f },
                RecoilYaw = new[] { 0.55f, -0.72f, 0.48f, -0.34f }
            };
        }

        public float RecoilPitchAt(int shotIndex)
        {
            return RecoilPitch == null || RecoilPitch.Length == 0 ? 0f : RecoilPitch[shotIndex % RecoilPitch.Length];
        }

        public float RecoilYawAt(int shotIndex)
        {
            return RecoilYaw == null || RecoilYaw.Length == 0 ? 0f : RecoilYaw[shotIndex % RecoilYaw.Length];
        }
    }
}
