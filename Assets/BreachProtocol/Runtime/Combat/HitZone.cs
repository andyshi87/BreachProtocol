using UnityEngine;

namespace BreachProtocol
{
    public sealed class HitZone : MonoBehaviour
    {
        [SerializeField] private EnemyController owner;
        [SerializeField] private TrainingTarget trainingTarget;
        [SerializeField] private HitZoneType zone = HitZoneType.Torso;

        public EnemyController Owner => owner;
        public TrainingTarget Target => trainingTarget;
        public HitZoneType Zone => zone;

        public void Configure(EnemyController enemy, HitZoneType hitZone)
        {
            owner = enemy;
            trainingTarget = null;
            zone = hitZone;
        }

        public void Configure(TrainingTarget target, HitZoneType hitZone)
        {
            owner = null;
            trainingTarget = target;
            zone = hitZone;
        }
    }
}
