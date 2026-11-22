using System.Collections.Generic;
using UnityEngine;

namespace Buzzfield.Flowers
{
    /// <summary>
    /// Flower slots spread like a real meadow over the whole play area: no grid and no mirror,
    /// every slot keeps a little room of its own (dart throwing with a random spacing per slot) and
    /// only a small clearing stays around the hive. The ground the phone camera sees widens toward
    /// the back, so the area does too. The slots nearest the hive open first (Daisies); the kinds
    /// of the others follow a noise with some chance in it, so colours mix in small loose patches.
    /// The same arguments always give the same slots.
    /// </summary>
    /// <summary>One kind and its share of a garden's slots.</summary>
    [System.Serializable]
    public struct FlowerShare
    {
        public FlowerType type;
        [Min(0f)] public float share;

        public FlowerShare(FlowerType type, float share)
        {
            this.type = type;
            this.share = share;
        }
    }

    public static class GardenLayout
    {
        /// <summary>Free edge kept inside the play area.</summary>
        const float Pad = 0.5f;
        const float HiveClearance = 1.7f;
        /// <summary>The phone sees about this much wider at the back of the play area than at the front.</summary>
        const float BackWidening = 1.45f;
        /// <summary>Size of the kind patches: lower is larger.</summary>
        const float PatchFrequency = 0.45f;
        /// <summary>Random share in each slot's kind, so patches stay loose and colours mix.</summary>
        const float KindJitter = 0.35f;

        /// <param name="opener">Kind of the <paramref name="active"/> slots open from the start (they count toward its share).</param>
        /// <param name="mix">Kinds and their shares of all slots; the shares need not add up to 1.</param>
        public static List<FlowerSlot> Natural(int seed, int active, int total, FlowerType opener, IReadOnlyList<FlowerShare> mix,
            Vector2 viewSize, Vector2 hive)
        {
            active = Mathf.Clamp(active, 0, total);
            float minY = -viewSize.y * 0.5f + Pad;
            float maxY = viewSize.y * 0.5f - Pad;
            float nearHalf = viewSize.x * 0.5f - Pad;
            float farHalf = nearHalf * BackWidening;
            float area = (nearHalf + farHalf) * (maxY - minY);
            float spacing = Mathf.Sqrt(area / total) * 0.95f;

            var random = new System.Random(seed);
            var points = new List<Vector2>(total);
            var room = new List<float>(total);
            int limit = Mathf.Max(4000, total * 60);
            for (int attempt = 1; points.Count < total; attempt++)
            {
                if (attempt % limit == 0)
                {
                    // Too tight for this many slots: start over with a little less room each.
                    spacing *= 0.95f;
                    points.Clear();
                    room.Clear();
                }
                float y = Mathf.Lerp(minY, maxY, (float)random.NextDouble());
                float half = Mathf.Lerp(nearHalf, farHalf, (y - minY) / (maxY - minY));
                var point = new Vector2(Mathf.Lerp(-half, half, (float)random.NextDouble()), y);
                if ((point - hive).magnitude < HiveClearance)
                    continue;
                float own = spacing * Mathf.Lerp(0.8f, 1.15f, (float)random.NextDouble());
                bool free = true;
                for (int i = 0; i < points.Count && free; i++)
                    free = (point - points[i]).sqrMagnitude >= (own + room[i]) * (own + room[i]) * 0.25f;
                if (!free)
                    continue;
                points.Add(point);
                room.Add(own);
            }

            // Nearest the hive first: those are open at the start, the rest sprout outward.
            points.Sort((a, b) => (a - hive).sqrMagnitude.CompareTo((b - hive).sqrMagnitude));
            List<Vector2> ordered = points.GetRange(0, active);
            List<Vector2> rest = points.GetRange(active, total - active);
            var offset = new Vector2((float)random.NextDouble() * 100f, (float)random.NextDouble() * 100f);
            var keys = new Dictionary<Vector2, float>(rest.Count);
            for (int i = 0; i < rest.Count; i++)
                keys[rest[i]] = Patch(rest[i], offset) + (float)random.NextDouble() * KindJitter;
            rest.Sort((a, b) => keys[a].CompareTo(keys[b]));
            ordered.AddRange(rest);

            // How many slots each kind gets after the openers, in the order of the mix.
            var counts = new int[mix.Count];
            float shares = 0f;
            for (int m = 0; m < mix.Count; m++)
                shares += mix[m].share;
            int assigned = 0;
            for (int m = 0; m < mix.Count; m++)
            {
                int want = shares > 0f ? Mathf.RoundToInt(mix[m].share / shares * total) : 0;
                if (mix[m].type == opener)
                    want -= active;
                counts[m] = Mathf.Max(0, want);
                assigned += counts[m];
            }
            // Rounding leftovers go to the last kind, overshoot comes off the end.
            int left = total - active - assigned;
            for (int m = mix.Count - 1; m >= 0 && left != 0; m--)
            {
                int change = Mathf.Max(-counts[m], left);
                counts[m] += change;
                left -= change;
            }

            var slots = new List<FlowerSlot>(total);
            int kind = 0;
            int used = 0;
            for (int i = 0; i < total; i++)
            {
                FlowerType type = opener;
                if (i >= active && mix.Count > 0)
                {
                    while (kind < mix.Count - 1 && used >= counts[kind])
                    {
                        kind++;
                        used = 0;
                    }
                    type = mix[kind].type;
                    used++;
                }
                slots.Add(new FlowerSlot
                {
                    position = new Vector2(Mathf.Round(ordered[i].x * 100f) / 100f, Mathf.Round(ordered[i].y * 100f) / 100f),
                    type = type,
                    startsActive = i < active,
                });
            }
            return slots;
        }

        /// <summary>Kinds of <paramref name="slots"/> with their share, in order of first appearance.</summary>
        public static List<FlowerShare> MixOf(IReadOnlyList<FlowerSlot> slots)
        {
            var mix = new List<FlowerShare>();
            for (int i = 0; i < slots.Count; i++)
            {
                int at = mix.FindIndex(m => m.type == slots[i].type);
                if (at < 0)
                    mix.Add(new FlowerShare(slots[i].type, 1f));
                else
                    mix[at] = new FlowerShare(mix[at].type, mix[at].share + 1f);
            }
            return mix;
        }

        /// <summary>
        /// Flower patch scale for <paramref name="total"/> flowers in <paramref name="viewSize"/>: full
        /// size while each has <paramref name="fullSizeRoom"/> units of room, smaller as they crowd,
        /// never under <paramref name="minScale"/>.
        /// </summary>
        public static float CrowdScale(int total, Vector2 viewSize, float fullSizeRoom, float minScale)
        {
            if (total <= 0)
                return 1f;
            float area = viewSize.x * viewSize.y * (1f + BackWidening) * 0.5f;
            return Mathf.Clamp(Mathf.Sqrt(area / total) / fullSizeRoom, minScale, 1f);
        }

        static float Patch(Vector2 point, Vector2 offset) =>
            Mathf.PerlinNoise(point.x * PatchFrequency + offset.x, point.y * PatchFrequency + offset.y);
    }
}
