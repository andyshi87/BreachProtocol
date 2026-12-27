using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    [DisallowMultipleComponent]
    public sealed class FxTracerPool : MonoBehaviour
    {
        public const int InitialCapacity = 16;
        public const int MaximumCapacity = 48;

        private sealed class TracerSlot
        {
            public LineRenderer Line;
            public Color Color;
            public float Lifetime;
            public float Remaining;
            public float Width;
            public bool Active;
        }

        private readonly List<TracerSlot> _slots = new List<TracerSlot>(InitialCapacity);
        private int _nextRecycleIndex;

        public int PooledCount => _slots.Count;
        public int ActiveCount
        {
            get
            {
                int active = 0;
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (_slots[i].Active)
                        active++;
                }
                return active;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < InitialCapacity; i++)
                CreateSlot();
        }

        public void Spawn(Vector3 from, Vector3 to, Color color, float width, float lifetime)
        {
            TracerSlot slot = AcquireSlot();
            slot.Line.gameObject.SetActive(true);
            slot.Line.enabled = true;
            slot.Line.useWorldSpace = true;
            slot.Line.positionCount = 2;
            slot.Line.SetPosition(0, from);
            slot.Line.SetPosition(1, to);
            slot.Line.widthMultiplier = width;
            slot.Line.transform.localScale = Vector3.one;
            slot.Line.startColor = color;
            slot.Line.endColor = new Color(color.r, color.g, color.b, color.a * 0.4f);
            slot.Color = color;
            slot.Width = width;
            slot.Lifetime = Mathf.Max(0.01f, lifetime);
            slot.Remaining = slot.Lifetime;
            slot.Active = true;
        }

        private TracerSlot AcquireSlot()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].Active)
                    return _slots[i];
            }
            if (_slots.Count < MaximumCapacity)
                return CreateSlot();

            TracerSlot oldest = _slots[_nextRecycleIndex];
            _nextRecycleIndex = (_nextRecycleIndex + 1) % _slots.Count;
            return oldest;
        }

        private TracerSlot CreateSlot()
        {
            GameObject tracer = new GameObject("池内曳光 " + (_slots.Count + 1).ToString("00"));
            tracer.transform.SetParent(transform, false);
            LineRenderer line = tracer.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sharedMaterial = WorldFactory.Unlit();
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            tracer.SetActive(false);
            TracerSlot slot = new TracerSlot { Line = line };
            _slots.Add(slot);
            return slot;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _slots.Count; i++)
            {
                TracerSlot slot = _slots[i];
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
                float progress = 1f - Mathf.Clamp01(slot.Remaining / slot.Lifetime);
                float alpha = 1f - progress * progress;
                Color color = slot.Color;
                slot.Line.startColor = new Color(color.r, color.g, color.b, color.a * alpha);
                slot.Line.endColor = new Color(color.r, color.g, color.b, color.a * alpha * 0.4f);
            }
        }
    }
}
