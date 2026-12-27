using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    [CreateAssetMenu(fileName = "WeaponData", menuName = "破阵协议/武器数据")]
    public sealed class WeaponData : ScriptableObject
    {
        [SerializeField] private string id = "weapon";
        [SerializeField] private string displayName = "武器";
        [SerializeField] private bool automatic;
        [SerializeField] private float baseDamage = 28f;
        [SerializeField, Min(1)] private int pelletCount = 1;
        [SerializeField] private float fireRate = 10f;
        [SerializeField] private int magazineSize = 30;
        [SerializeField] private int reserveAmmo = 120;
        [SerializeField] private float reloadDuration = 2f;
        [SerializeField] private float falloffStart = 25f;
        [SerializeField] private float falloffEnd = 55f;
        [SerializeField, Range(0f, 1f)] private float falloffMinimum = 0.7f;
        [SerializeField] private float headMultiplier = 2f;
        [SerializeField] private float limbMultiplier = 0.75f;
        [SerializeField] private float firstSpreadDegrees = 0.15f;
        [SerializeField] private float maxSpreadDegrees = 1.2f;
        [SerializeField] private float movementSpreadDegrees = 1f;
        [SerializeField] private float adsSpreadMultiplier = 0.5f;
        [SerializeField] private float adsFovScale = 0.65f;
        [SerializeField] private float[] recoilPitch = { 0.4f };
        [SerializeField] private float[] recoilYaw = { 0f };

        public string Id => id;
        public string DisplayName => displayName;
        public bool Automatic => automatic;
        public int MagazineSize => magazineSize;
        public int ReserveAmmo => reserveAmmo;

        public WeaponSpec ToSpec()
        {
            return new WeaponSpec
            {
                Id = id,
                DisplayName = displayName,
                Automatic = automatic,
                BaseDamage = baseDamage,
                PelletCount = Mathf.Max(1, pelletCount),
                FireRate = fireRate,
                MagazineSize = magazineSize,
                ReserveAmmo = reserveAmmo,
                ReloadDuration = reloadDuration,
                FalloffStart = falloffStart,
                FalloffEnd = falloffEnd,
                FalloffMinimum = falloffMinimum,
                HeadMultiplier = headMultiplier,
                LimbMultiplier = limbMultiplier,
                FirstSpreadDegrees = firstSpreadDegrees,
                MaxSpreadDegrees = maxSpreadDegrees,
                MovementSpreadDegrees = movementSpreadDegrees,
                AdsSpreadMultiplier = adsSpreadMultiplier,
                AdsFovScale = adsFovScale > 0.05f ? adsFovScale : 0.65f,
                RecoilPitch = (float[])recoilPitch.Clone(),
                RecoilYaw = (float[])recoilYaw.Clone()
            };
        }
    }
}
