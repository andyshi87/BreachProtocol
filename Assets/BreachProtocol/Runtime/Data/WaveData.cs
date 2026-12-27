using System;
using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    [Serializable]
    public sealed class EnemySpawnEntry
    {
        [SerializeField] private EnemyData enemy;
        [SerializeField, Min(1)] private int count = 1;

        public EnemyData Enemy => enemy;
        public int Count => count;
    }

    [CreateAssetMenu(fileName = "WaveData", menuName = "破阵协议/波次数据")]
    public sealed class WaveData : ScriptableObject
    {
        [SerializeField, Min(1)] private int index = 1;
        [SerializeField] private EnemySpawnEntry[] entries = Array.Empty<EnemySpawnEntry>();
        [SerializeField] private float preparationSeconds = 3f;
        [SerializeField] private float warningSeconds = 1.5f;

        public int Index => index;
        public float PreparationSeconds => preparationSeconds;
        public float WarningSeconds => warningSeconds;
        public EnemySpawnEntry[] Entries => entries;

        public WaveSpec ToSpec()
        {
            WaveEntrySpec[] result = new WaveEntrySpec[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                result[i] = new WaveEntrySpec
                {
                    Kind = entries[i].Enemy != null ? entries[i].Enemy.Kind : EnemyKind.Assault,
                    Count = entries[i].Count
                };
            }
            return new WaveSpec
            {
                Index = index,
                Entries = result,
                PreparationSeconds = preparationSeconds,
                WarningSeconds = warningSeconds
            };
        }
    }
}
