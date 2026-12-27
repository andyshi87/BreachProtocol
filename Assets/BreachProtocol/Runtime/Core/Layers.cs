using UnityEngine;

namespace BreachProtocol
{
    public enum Team
    {
        PlayerTeam = 0,
        EnemyTeam = 1
    }

    public static class Layers
    {
        public const int Player = 8;
        public const int Enemy = 9;
        public const int World = 10;
        public const int Pickup = 11;
        public const int TriggerZone = 12;
        public const int EnergyWall = 13;
        public const int Projectile = 14;

        public const int PlayerShotMask = (1 << World) | (1 << Enemy) | (1 << EnergyWall);
        public const int EnemyShotMask = (1 << World) | (1 << Player) | (1 << EnergyWall);
        public const int EnemyMask = 1 << Enemy;
        public const int PickupMask = 1 << Pickup;
        public const int GroundMask = 1 << World;

        public static void ConfigureCollisionMatrix()
        {
            // 同阵营能量墙与弹体的忽略关系在对象注册时按阵营成对设置。
            Physics.IgnoreLayerCollision(Projectile, Pickup, true);
            Physics.IgnoreLayerCollision(Projectile, TriggerZone, true);
            Physics.IgnoreLayerCollision(Enemy, Enemy, true);
        }
    }
}
