using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    /// <summary>复用地面圆环的线渲染器，避免技能、爆炸和击杀每触发一次就创建一组对象。</summary>
    [DisallowMultipleComponent]
    public sealed class FxRingPool : MonoBehaviour
    {
        private const int InitialCapacity = 12;
        private const int MaximumCapacity = 36;
        private const int RingSegments = 40;

        private sealed class RingSlot
        {
            public LineRenderer Line;
            public Color Color;
            public float Radius;
            public float Lifetime;
            public float Remaining;
            public float StartScale;
            public float EndScale;
            public bool Active;
        }

        private readonly List<RingSlot> _slots = new List<RingSlot>(InitialCapacity);
        private int _nextRecycleIndex;

        public int PooledCount => _slots.Count;
        public int ActiveCount
        {
            get
            {
                int active = 0;
                for (int i = 0; i < _slots.Count; i++)
                    if (_slots[i].Active)
                        active++;
                return active;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < InitialCapacity; i++)
                CreateSlot();
        }

        public void Spawn(Vector3 position, float radius, Color color, float lifetime, float width,
            float startScale)
        {
            RingSlot slot = AcquireSlot();
            slot.Line.gameObject.SetActive(true);
            slot.Line.enabled = true;
            slot.Line.widthMultiplier = width / Mathf.Max(0.01f, radius);
            slot.Line.startColor = color;
            slot.Line.endColor = new Color(color.r, color.g, color.b, color.a * 0.4f);
            slot.Color = color;
            slot.Radius = Mathf.Max(0.01f, radius);
            slot.Lifetime = Mathf.Max(0.01f, lifetime);
            slot.Remaining = slot.Lifetime;
            slot.StartScale = startScale;
            slot.EndScale = 1f;
            slot.Active = true;
            slot.Line.transform.position = position;
            Apply(slot, 0f);
        }

        private RingSlot AcquireSlot()
        {
            for (int i = 0; i < _slots.Count; i++)
                if (!_slots[i].Active)
                    return _slots[i];
            if (_slots.Count < MaximumCapacity)
                return CreateSlot();
            RingSlot oldest = _slots[_nextRecycleIndex];
            _nextRecycleIndex = (_nextRecycleIndex + 1) % _slots.Count;
            return oldest;
        }

        private RingSlot CreateSlot()
        {
            GameObject ring = new GameObject("池内地面圆环 " + (_slots.Count + 1).ToString("00"));
            ring.transform.SetParent(transform, false);
            LineRenderer line = ring.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = RingSegments;
            line.sharedMaterial = WorldFactory.Unlit();
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCornerVertices = 2;
            line.enabled = false;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = (i / (float)RingSegments) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
            }
            ring.SetActive(false);
            RingSlot slot = new RingSlot { Line = line };
            _slots.Add(slot);
            return slot;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _slots.Count; i++)
            {
                RingSlot slot = _slots[i];
                if (!slot.Active)
                    continue;
                if (!slot.Line)
                {
                    slot.Active = false;
                    continue;
                }
                slot.Remaining -= deltaTime;
                if (slot.Remaining <= 0f)
                {
                    slot.Active = false;
                    slot.Line.enabled = false;
                    slot.Line.gameObject.SetActive(false);
                    continue;
                }
                Apply(slot, 1f - Mathf.Clamp01(slot.Remaining / slot.Lifetime));
            }
        }

        private static void Apply(RingSlot slot, float progress)
        {
            float eased = 1f - (1f - progress) * (1f - progress);
            float scale = slot.Radius * Mathf.Lerp(slot.StartScale, slot.EndScale, eased);
            slot.Line.transform.localScale = new Vector3(scale, 1f, scale);
            float alpha = 1f - progress * progress;
            Color color = slot.Color;
            slot.Line.startColor = new Color(color.r, color.g, color.b, color.a * alpha);
            slot.Line.endColor = new Color(color.r, color.g, color.b, color.a * alpha * 0.4f);
        }
    }
}
