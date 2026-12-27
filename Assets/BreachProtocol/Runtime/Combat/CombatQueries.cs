using UnityEngine;

namespace BreachProtocol
{
    public static class CombatQueries
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        public static bool RaycastForTeam(Team team, Ray ray, float maxDistance, out RaycastHit bestHit)
        {
            int mask = team == Team.PlayerTeam ? Layers.PlayerShotMask : Layers.EnemyShotMask;
            int count = Physics.RaycastNonAlloc(ray, Hits, maxDistance, mask, QueryTriggerInteraction.Ignore);
            bestHit = default;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = Hits[i];
                if (candidate.distance >= bestDistance)
                    continue;

                EnergyWall wall = candidate.collider.GetComponentInParent<EnergyWall>();
                if (wall && wall.Team == team)
                    continue;

                bool blocked = false;
                for (int j = 0; j < count; j++)
                {
                    if (j == i || Hits[j].distance >= candidate.distance)
                        continue;
                    EnergyWall nearerWall = Hits[j].collider.GetComponentInParent<EnergyWall>();
                    if (nearerWall && nearerWall.Team != team)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (blocked)
                    continue;

                bestDistance = candidate.distance;
                bestHit = candidate;
            }

            return bestHit.collider != null;
        }

        public static RaycastHit FindNearestForTeam(Team team, Ray ray, float maxDistance)
        {
            RaycastForTeam(team, ray, maxDistance, out RaycastHit hit);
            return hit;
        }
    }
}
