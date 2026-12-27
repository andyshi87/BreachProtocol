using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>固定或往返移动的射击靶，始终存活，方便反复统计命中、伤害与爆头积分。</summary>
    public sealed class TrainingTarget : MonoBehaviour, IDamageable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static readonly Color BodyColor = new Color(0.92f, 0.36f, 0.10f, 1f);
        private static readonly Color HeadColor = new Color(1f, 0.72f, 0.20f, 1f);

        private ArenaController _arena;
        private string _targetId = string.Empty;
        private Transform _aimTransform;
        private Vector3 _anchor;
        private Vector3 _motionAxis = Vector3.right;
        private float _travelDistance;
        private float _moveSpeed;
        private float _phase;
        private bool _moving;
        private Renderer[] _bodyRenderers;
        private Color[] _baseColors;
        private MaterialPropertyBlock _propertyBlock;
        private TextMesh _label;
        private float _flashRemaining;
        private float _hitLabelRemaining;
        private bool _flashApplied;
        private int _hitCount;

        public Team Team => Team.EnemyTeam;
        public bool IsAlive => _arena != null && _arena.IsTrainingMode && !_arena.IsEnded;
        public Transform AimTransform => _aimTransform != null ? _aimTransform : transform;
        public string TargetId => _targetId;
        public int HitCount => _hitCount;

        public float DistanceMeters
        {
            get
            {
                Camera camera = _arena != null && _arena.Player != null ? _arena.Player.PlayerCamera : null;
                if (camera != null)
                    return Vector3.Distance(camera.transform.position, AimTransform.position);
                return _arena != null && _arena.Player != null
                    ? Vector3.Distance(_arena.Player.transform.position + Vector3.up * 1.6f, AimTransform.position)
                    : 0f;
            }
        }

        public static TrainingTarget Create(ArenaController arena, Transform parent, string targetId,
            Vector3 anchor, bool moving, Vector3 motionAxis, float travelDistance, float speed, float phase)
        {
            GameObject root = new GameObject("训练靶_" + targetId);
            root.transform.SetParent(parent, false);
            root.transform.position = anchor;
            TrainingTarget target = root.AddComponent<TrainingTarget>();
            target._arena = arena;
            target._targetId = string.IsNullOrEmpty(targetId) ? "TARGET" : targetId;
            target._anchor = anchor;
            target._moving = moving && travelDistance > 0.01f && speed > 0.01f;
            target._motionAxis = motionAxis.sqrMagnitude > 0.001f ? motionAxis.normalized : Vector3.right;
            target._travelDistance = Mathf.Max(0f, travelDistance);
            target._moveSpeed = Mathf.Max(0f, speed);
            target._phase = phase;
            target.BuildVisuals();
            target.RefreshLabel();
            return target;
        }

        private void BuildVisuals()
        {
            Material frameMaterial = WorldFactory.Material(new Color(0.09f, 0.12f, 0.11f), 0.58f, 0.42f);
            WorldFactory.VisualCube("靶板背框", transform, new Vector3(0f, 0.16f, -0.11f),
                new Vector3(1.34f, 1.96f, 0.08f), frameMaterial, true);
            WorldFactory.VisualCube("靶板左立柱", transform, new Vector3(-0.59f, 0.16f, -0.055f),
                new Vector3(0.10f, 1.82f, 0.13f), frameMaterial);
            WorldFactory.VisualCube("靶板右立柱", transform, new Vector3(0.59f, 0.16f, -0.055f),
                new Vector3(0.10f, 1.82f, 0.13f), frameMaterial);
            WorldFactory.VisualCube("靶板下横梁", transform, new Vector3(0f, -0.72f, -0.055f),
                new Vector3(1.22f, 0.12f, 0.13f), frameMaterial);
            WorldFactory.VisualCube("靶位地台", transform, new Vector3(0f, -1.535f, 0f),
                new Vector3(1.62f, 0.035f, 1.06f),
                WorldFactory.Glow(new Color(0.05f, 0.24f, 0.23f, 1f), 0.28f));

            GameObject frame = WorldFactory.VisualCube("靶架", transform, new Vector3(0f, -1.25f, 0f),
                new Vector3(0.16f, 0.72f, 0.16f), WorldFactory.Material(new Color(0.16f, 0.19f, 0.18f), 0.3f, 0.3f),
                false, null, Layers.TriggerZone);
            frame.transform.localRotation = Quaternion.identity;
            WorldFactory.VisualCube("靶座", transform, new Vector3(0f, -1.56f, 0f),
                new Vector3(1.05f, 0.12f, 0.72f), WorldFactory.Material(new Color(0.12f, 0.14f, 0.13f), 0.25f, 0.2f),
                false, null, Layers.TriggerZone);

            GameObject torso = WorldFactory.CreatePrimitive(PrimitiveType.Cube, "躯干靶板", transform,
                new Vector3(0f, -0.25f, 0f), new Vector3(1.02f, 1.22f, 0.16f), BodyColor, Layers.Enemy, false);
            torso.AddComponent<HitZone>().Configure(this, HitZoneType.Torso);
            GameObject head = WorldFactory.CreatePrimitive(PrimitiveType.Sphere, "头部靶球", transform,
                new Vector3(0f, 0.76f, 0f), new Vector3(0.58f, 0.58f, 0.24f), HeadColor, Layers.Enemy, false);
            head.AddComponent<HitZone>().Configure(this, HitZoneType.Head);
            _aimTransform = head.transform;

            GameObject ring = WorldFactory.Visual(PrimitiveType.Cylinder, "命中环", transform,
                new Vector3(0f, -0.20f, 0.095f), new Vector3(0.52f, 0.025f, 0.52f),
                WorldFactory.Glow(new Color(0.12f, 0.82f, 0.72f), 1.2f), false,
                Quaternion.Euler(90f, 0f, 0f), Layers.TriggerZone);
            ring.name = "靶心环";
            WorldFactory.Visual(PrimitiveType.Cylinder, "靶心", transform,
                new Vector3(0f, -0.20f, 0.115f), new Vector3(0.17f, 0.030f, 0.17f),
                WorldFactory.Glow(new Color(1f, 0.82f, 0.26f), 1.4f), false,
                Quaternion.Euler(90f, 0f, 0f), Layers.TriggerZone);

            Renderer torsoRenderer = torso.GetComponent<Renderer>();
            Renderer headRenderer = head.GetComponent<Renderer>();
            _bodyRenderers = new[] { torsoRenderer, headRenderer };
            _baseColors = new[] { BodyColor, HeadColor };
            _propertyBlock = new MaterialPropertyBlock();

            GameObject labelObject = new GameObject("距离与命中标签");
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            _label = labelObject.AddComponent<TextMesh>();
            _label.fontSize = 42;
            _label.characterSize = 0.055f;
            _label.anchor = TextAnchor.MiddleCenter;
            _label.alignment = TextAlignment.Center;
            _label.color = new Color(0.90f, 0.96f, 0.93f, 1f);
            _label.text = _targetId;
        }

        private void Update()
        {
            if (_arena == null)
                return;
            float deltaTime = Time.deltaTime;
            if (_moving && deltaTime > 0f)
            {
                float offset = Mathf.Sin(Time.time * _moveSpeed + _phase) * _travelDistance * 0.5f;
                transform.position = _anchor + _motionAxis * offset;
            }

            FacePlayer();
            if (_flashRemaining > 0f)
            {
                _flashRemaining = Mathf.Max(0f, _flashRemaining - deltaTime);
                float strength = _flashRemaining > 0f ? Mathf.Clamp01(_flashRemaining / 0.16f) : 0f;
                ApplyFlash(strength);
            }
            else if (_flashApplied)
            {
                ApplyFlash(0f);
            }

            if (_hitLabelRemaining > 0f)
                _hitLabelRemaining = Mathf.Max(0f, _hitLabelRemaining - deltaTime);
            if (_hitLabelRemaining <= 0f)
                RefreshLabel();
        }

        private void FacePlayer()
        {
            Camera camera = _arena.Player != null ? _arena.Player.PlayerCamera : null;
            if (camera == null)
                return;
            Vector3 toCamera = camera.transform.position - transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
            if (_label != null)
            {
                Vector3 labelDirection = _label.transform.position - camera.transform.position;
                _label.transform.rotation = Quaternion.LookRotation(labelDirection.normalized, Vector3.up);
            }
        }

        public float ReceiveDamage(in DamageInfo info)
        {
            if (!IsAlive)
                return 0f;
            float damage = Mathf.Max(0f, info.Amount);
            bool headshot = info.HitZone == HitZoneType.Head;
            int score = TrainingRules.HitScore(damage, headshot);
            _hitCount++;
            _flashRemaining = 0.16f;
            _hitLabelRemaining = 0.7f;
            ApplyFlash(1f);
            if (_label != null)
                _label.text = _targetId + "  +" + score + (headshot ? "  ×2" : string.Empty);
            _arena.RegisterTrainingHit(this, damage, headshot, score);
            return damage;
        }

        public void ResetStats()
        {
            _hitCount = 0;
            _flashRemaining = 0f;
            _hitLabelRemaining = 0f;
            ApplyFlash(0f);
            RefreshLabel();
        }

        private void RefreshLabel()
        {
            if (_label != null)
                _label.text = _targetId + "  " + TrainingRules.DistanceLabel(DistanceMeters);
        }

        private void ApplyFlash(float strength)
        {
            if (_bodyRenderers == null || _propertyBlock == null)
                return;
            _flashApplied = strength > 0.001f;
            Color flashColor = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.72f), 0.22f);
            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                Renderer targetRenderer = _bodyRenderers[i];
                if (!targetRenderer)
                    continue;
                Color color = Color.Lerp(_baseColors[i], flashColor, strength);
                targetRenderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(LegacyColorId, color);
                targetRenderer.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
