using UnityEngine;

namespace BreachProtocol
{
    public sealed class SessionStats
    {
        public float ElapsedSeconds;
        public int Kills;
        public int ShotsFired;
        public int ShotsHit;
        public float DamageDealt;
        public float[] WeaponDamage = new float[5];
        public float AbilityDamage;
        public int AbilityKills;
        public int HeadshotHits;
        public int WaveReached = 1;
        public int BestKillChain;
        public int BountyRewards;
        public int OverdriveBursts;
        public int OverdriveBurstKills;

        public float Accuracy => ShotsFired <= 0 ? 0f : (float)ShotsHit / ShotsFired;

        public void Reset()
        {
            ElapsedSeconds = 0f;
            Kills = 0;
            ShotsFired = 0;
            ShotsHit = 0;
            DamageDealt = 0f;
            if (WeaponDamage == null || WeaponDamage.Length != 5)
                WeaponDamage = new float[5];
            for (int i = 0; i < WeaponDamage.Length; i++)
                WeaponDamage[i] = 0f;
            AbilityDamage = 0f;
            AbilityKills = 0;
            HeadshotHits = 0;
            WaveReached = 1;
            BestKillChain = 0;
            BountyRewards = 0;
            OverdriveBursts = 0;
            OverdriveBurstKills = 0;
        }

        public void RestoreSnapshot(in LanStatsSnapshot snapshot)
        {
            ElapsedSeconds = Mathf.Max(0f, snapshot.ElapsedSeconds);
            Kills = Mathf.Max(0, snapshot.Kills);
            ShotsFired = Mathf.Max(0, snapshot.ShotsFired);
            ShotsHit = Mathf.Max(0, snapshot.ShotsHit);
            DamageDealt = Mathf.Max(0f, snapshot.DamageDealt);
            if (WeaponDamage == null || WeaponDamage.Length != 5)
                WeaponDamage = new float[5];
            for (int i = 0; i < WeaponDamage.Length; i++)
                WeaponDamage[i] = 0f;
            AbilityDamage = 0f;
            AbilityKills = 0;
            HeadshotHits = 0;
            WaveReached = Mathf.Clamp((int)snapshot.WaveReached, 1, 5);
            BestKillChain = Mathf.Max(0, snapshot.BestKillChain);
            BountyRewards = 0;
            OverdriveBursts = 0;
            OverdriveBurstKills = 0;
        }
    }
}
