using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public sealed partial class ArenaController
    {
        private void ConfigureTrainingRange()
        {
            if (Player && Player.Weapons)
            {
                Player.Weapons.UnlockAllWeapons();
                Player.Weapons.SetInfiniteReserve(true);
                Player.Weapons.SetInfiniteMagazine(false);
            }
            _trainingHits = 0;
            _trainingHeadshots = 0;
            _trainingScore = 0;
            _lastTrainingTarget = string.Empty;
            BuildTrainingRangeEnvironment();
            _trainingTargets.Clear();
            AddTrainingTarget("A-01", ScaledTrainingPoint(-3f, 3.12f, -0.8f), false,
                Vector3.right, 0f, 0f, 0f);
            AddTrainingTarget("A-02", ScaledTrainingPoint(3f, 3.12f, 1.2f), true,
                Vector3.right, 1.6f, 1.05f, 0.4f);
            AddTrainingTarget("B-01", ScaledTrainingPoint(-9.8f, 1.55f, 2.3f), false,
                Vector3.right, 0f, 0f, 0f);
            AddTrainingTarget("B-02", ScaledTrainingPoint(9.8f, 1.55f, 2.3f), false,
                Vector3.right, 0f, 0f, 0f);
            AddTrainingTarget("C-01", ScaledTrainingPoint(-15.3f, 1.55f, 7.4f), true,
                Vector3.right, 2.6f, 1.85f, 0f);
            AddTrainingTarget("C-02", ScaledTrainingPoint(15.3f, 1.55f, 7.4f), true,
                Vector3.right, 2.6f, 1.85f, Mathf.PI);
        }

        private void BuildTrainingRangeEnvironment()
        {
            if (!DynamicRoot)
                return;
            GameObject root = new GameObject("训练靶场标识");
            root.transform.SetParent(DynamicRoot, false);
            root.transform.localScale = new Vector3(GameRules.ArenaScaleX, 1f, GameRules.ArenaScaleZ);
            Material laneMaterial = WorldFactory.Glow(new Color(0.06f, 0.62f, 0.58f, 1f), 0.45f);
            Material lineMaterial = WorldFactory.Glow(new Color(1f, 0.38f, 0.10f, 1f), 0.62f);

            WorldFactory.VisualCube("训练射击线", root.transform, new Vector3(0f, 0.055f, -12.8f),
                new Vector3(14f, 0.025f, 0.14f), lineMaterial);
            float[] lanes = { -4.5f, 0f, 4.5f };
            for (int i = 0; i < lanes.Length; i++)
            {
                WorldFactory.VisualCube("靶道分界线" + i, root.transform, new Vector3(lanes[i], 0.042f, -1.8f),
                    new Vector3(0.065f, 0.02f, 22f), laneMaterial);
            }
            float[] distances = { -8f, 0f, 8f };
            for (int i = 0; i < distances.Length; i++)
            {
                WorldFactory.VisualCube("距离刻度左" + i, root.transform, new Vector3(-8.8f, 0.048f, distances[i]),
                    new Vector3(1.4f, 0.02f, 0.09f), laneMaterial);
                WorldFactory.VisualCube("距离刻度右" + i, root.transform, new Vector3(8.8f, 0.048f, distances[i]),
                    new Vector3(1.4f, 0.02f, 0.09f), laneMaterial);
            }
        }

        private void AddTrainingTarget(string targetId, Vector3 anchor, bool moving, Vector3 motionAxis,
            float travelDistance, float speed, float phase)
        {
            TrainingTarget target = TrainingTarget.Create(this, DynamicRoot, targetId, anchor, moving,
                motionAxis, travelDistance, speed, phase);
            if (target)
                _trainingTargets.Add(target);
        }

        private static Vector3 ScaledTrainingPoint(float x, float y, float z)
        {
            return new Vector3(x * GameRules.ArenaScaleX, y, z * GameRules.ArenaScaleZ);
        }

        public void RegisterTrainingHit(TrainingTarget target, float damage, bool headshot, int score)
        {
            if (!IsTrainingMode || target == null || _ended)
                return;
            _trainingHits++;
            if (headshot)
                _trainingHeadshots++;
            _trainingScore += Mathf.Max(0, score);
            _lastTrainingTarget = target.TargetId;
            if (_game != null && _game.Stats != null)
            {
                _game.Stats.DamageDealt += Mathf.Max(0f, damage);
                if (headshot)
                    _game.Stats.HeadshotHits++;
            }
            if (Player && Player.Abilities)
                Player.Abilities.GrantUltimateCharge(headshot ? 5f : 2.5f);
        }

        public void ResetTrainingStats()
        {
            if (!IsTrainingMode || _ended)
                return;
            _trainingHits = 0;
            _trainingHeadshots = 0;
            _trainingScore = 0;
            _lastTrainingTarget = string.Empty;
            for (int i = 0; i < _trainingTargets.Count; i++)
            {
                if (_trainingTargets[i])
                    _trainingTargets[i].ResetStats();
            }
            if (_game != null && _game.Stats != null)
                _game.Stats.Reset();
        }

        public void FinishTrainingSession()
        {
            if (!IsTrainingMode || _ended)
                return;
            EndRun(true);
        }
    }
}
