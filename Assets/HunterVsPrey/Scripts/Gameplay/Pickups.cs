using System.Collections.Generic;
using UnityEngine;

namespace HunterVsPrey
{
    /// <summary>A collectible ball. Only one per colour exists at a time.</summary>
    public class Ball : MonoBehaviour
    {
        public PreyColor Color { get; private set; }
        /// <summary>Every Prey sees it through walls: a Prey pointed it out (for a few seconds), or it's been revealed.</summary>
        public bool Marked => Revealed || Time.time < markedUntil;
        /// <summary>Nobody collected it for a while after it appeared, so every Prey is shown where it is until it's collected.</summary>
        public bool Revealed { get; private set; }
        /// <summary>Seconds since it appeared.</summary>
        public float Age => Time.time - spawnedAt;
        float markedUntil = -1f, spawnedAt;
        Vector3 basePos;

        public void Mark(float duration) => markedUntil = Time.time + duration;
        public void Reveal() => Revealed = true;

        public static Ball Spawn(PreyColor c, Vector3 pos)
        {
            var go = Palette.Shape(PrimitiveType.Sphere, null, pos, Vector3.one * 0.6f, Palette.Of(c), true);
            go.name = $"Ball_{c}";
            var b = go.AddComponent<Ball>();
            b.Color = c;
            b.basePos = pos;
            b.spawnedAt = Time.time;
            return b;
        }

        void Update()
        {
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.12f);
            transform.Rotate(0f, 90f * Time.deltaTime, 0f);
        }
    }

    /// <summary>
    /// Stores progress for one colour. Carried on a Prey's back; once full it's brought to the Gate and left there.
    /// Dropped where its carrier dies, then picked up by a surviving Prey whose own buckets are already full (or
    /// delivered). It never moves once dropped: a Hunter camping it risks a long stun instead (see HunterActor.TakePaintball).
    /// </summary>
    public class Bucket : MonoBehaviour
    {
        public const int Capacity = 3;

        public PreyColor Color { get; private set; }
        public int Count { get; private set; }
        public bool Full => Count >= Capacity;
        public PreyActor Holder { get; private set; }
        /// <summary>Brought to the Gate: it stays there, safe.</summary>
        public bool Delivered { get; private set; }
        /// <summary>Lying where its carrier was caught, waiting to be picked up.</summary>
        public bool Dropped => Holder == null && !Delivered;

        GameObject ring;

        public static Bucket Create(PreyColor c)
        {
            var root = new GameObject($"Bucket_{c}");
            var col = Palette.Of(c);
            Palette.Shape(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.22f, 0), new Vector3(0.45f, 0.22f, 0.45f), col);
            Palette.Shape(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.02f, 0.5f), col * 0.6f);
            var b = root.AddComponent<Bucket>();
            b.Color = c;
            b.ring = Palette.Shape(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.02f, 0), new Vector3(1.6f, 0.01f, 1.6f), col, true);
            b.ring.SetActive(false);
            return b;
        }

        public void Add() => Count = Mathf.Min(Capacity, Count + 1);

        public void AttachTo(PreyActor p)
        {
            Holder = p;
            if (!p.Carried.Contains(this)) p.Carried.Add(this);
            transform.SetParent(p.transform, false);
            int slot = p.Carried.IndexOf(this);
            transform.localPosition = new Vector3((slot % 2 == 0 ? -0.18f : 0.18f), 0.9f + 0.45f * (slot / 2), -0.45f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.7f;
            ring.SetActive(false);
        }

        public void DropAt(Vector3 groundPos)
        {
            if (Holder) Holder.Carried.Remove(this);
            Holder = null;
            transform.SetParent(null, true);
            transform.position = groundPos;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            ring.SetActive(true);
        }

        /// <summary>Left at the Gate: sits on top of the frame (everyone can see how many are in) and stays there.</summary>
        public void DeliverTo(Gate gate, int slot)
        {
            if (Holder) Holder.Carried.Remove(this);
            Holder = null;
            Delivered = true;
            transform.SetParent(gate.transform, false);
            transform.localPosition = new Vector3(-1.05f + 0.7f * slot, Gate.Height + 0.15f, 0f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.7f;
            ring.SetActive(false);
        }
    }

    /// <summary>
    /// Exit gate. It stands closed (dark) from the start; the Prey bring their full buckets to it, and once every
    /// bucket is in, it opens (lights up) and the Prey escape through it. No colliders: it's a goal volume checked by distance.
    /// </summary>
    public class Gate : MonoBehaviour
    {
        public const float Width = 3f, Height = 3.2f;
        /// <summary>Come this close with a full bucket to leave it at the Gate.</summary>
        public const float DeliverRadius = 3f;
        public CampTimer Camp { get; } = new();
        public bool IsOpen { get; private set; }
        readonly List<Bucket> delivered = new();
        public int DeliveredCount => delivered.Count;

        Renderer portal;
        Light glow;

        public static Gate Create()
        {
            var root = new GameObject("Gate");
            var gold = Palette.GateGold;
            Palette.Shape(PrimitiveType.Cube, root.transform, new Vector3(-Width / 2, Height / 2, 0), new Vector3(0.3f, Height, 0.4f), gold, true);
            Palette.Shape(PrimitiveType.Cube, root.transform, new Vector3(Width / 2, Height / 2, 0), new Vector3(0.3f, Height, 0.4f), gold, true);
            Palette.Shape(PrimitiveType.Cube, root.transform, new Vector3(0, Height, 0), new Vector3(Width + 0.3f, 0.3f, 0.4f), gold, true);
            var portal = Palette.Shape(PrimitiveType.Cube, root.transform, new Vector3(0, Height / 2, 0), new Vector3(Width - 0.3f, Height - 0.15f, 0.05f), new Color(1f, 0.9f, 0.55f), true);
            portal.name = "Portal";
            var light = new GameObject("GateLight").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = Vector3.up * 2f;
            light.color = gold;
            light.range = 12f;
            var gate = root.AddComponent<Gate>();
            gate.portal = portal.GetComponent<Renderer>();
            gate.glow = light;
            gate.SetOpen(false);
            return gate;
        }

        /// <summary>Closed: dark doorway, dim light. Open: the bright gold portal of the original Gate.</summary>
        public void SetOpen(bool open)
        {
            IsOpen = open;
            portal.sharedMaterial = open ? Palette.Get(new Color(1f, 0.9f, 0.55f), true) : Palette.Get(new Color(0.16f, 0.14f, 0.12f));
            glow.intensity = open ? 3f : 0.8f;
        }

        /// <summary>A Prey standing here can leave its full buckets at the Gate.</summary>
        public bool InDeliverZone(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            return d.magnitude < DeliverRadius;
        }

        public void Receive(Bucket b)
        {
            delivered.Add(b);
            b.DeliverTo(this, delivered.Count - 1);
        }

        public void PlaceAt(Vector3 pos, float yaw)
        {
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            Camp.Reset();
        }

        public bool Contains(Vector3 p)
        {
            Vector3 local = transform.InverseTransformPoint(p);
            return Mathf.Abs(local.x) < Width / 2 && Mathf.Abs(local.z) < 0.9f && local.y > -0.5f && local.y < Height;
        }
    }

    /// <summary>
    /// Anti-camping: fills while any active Hunter stays within the radius, drains at half speed
    /// when they leave (so stepping out for a second doesn't reset it). Returns true when it fires.
    /// </summary>
    public class CampTimer
    {
        public float Elapsed { get; private set; }
        public float Limit { get; private set; } = 1f;
        public float Progress => Elapsed / Limit;

        public void Reset() => Elapsed = 0f;

        public bool Tick(Vector3 pos, float radius, float limit, System.Collections.Generic.IEnumerable<HunterActor> hunters, float dt)
        {
            Limit = limit;
            bool camped = false;
            foreach (var h in hunters)
            {
                if (!h.IsActive) continue;
                Vector3 d = h.transform.position - pos;
                d.y = 0;
                if (d.sqrMagnitude < radius * radius) { camped = true; break; }
            }
            Elapsed = camped ? Elapsed + dt : Mathf.Max(0f, Elapsed - dt * 0.5f);
            if (Elapsed < limit) return false;
            Elapsed = 0f;
            return true;
        }
    }
}
