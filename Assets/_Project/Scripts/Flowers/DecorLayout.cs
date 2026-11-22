using System.Collections.Generic;
using UnityEngine;

namespace Buzzfield.Flowers
{
    /// <summary>One decor piece in garden space.</summary>
    public struct DecorPiece
    {
        public GameObject Prefab;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
        public bool Tinted;
    }

    /// <summary>
    /// Where a garden's decor goes: every scatter of <see cref="GardenDecor"/> in clumps at random
    /// spots clear of the flower slots, the hive and each other, inside pieces anywhere on the ground
    /// and border pieces in a band just outside the play area. The same garden always gets the same
    /// layout (seeded by its config).
    /// </summary>
    public static class DecorLayout
    {
        const int TriesPerPiece = 12;

        public static List<DecorPiece> Place(GardenConfig garden)
        {
            var pieces = new List<DecorPiece>();
            GardenDecor decor = garden.Decor;
            if (decor == null)
                return pieces;

            Vector2 half = garden.GroundSize * 0.5f;
            Vector2 view = garden.ViewSize * 0.5f;

            if (decor.HiveBase != null)
                pieces.Add(new DecorPiece
                {
                    Prefab = decor.HiveBase,
                    Position = GardenConfig.ToWorld(garden.HivePosition),
                    Rotation = Quaternion.Euler(0f, garden.DecorSeed * 37f, 0f),
                    Scale = Vector3.one,
                });

            var random = new System.Random(garden.DecorSeed);
            var placed = new List<Vector2>();
            IReadOnlyList<DecorScatter> scatters = decor.Scatters;
            for (int s = 0; s < scatters.Count; s++)
            {
                DecorScatter scatter = scatters[s];
                int count = scatter.count + Mathf.RoundToInt(scatter.perFlower * garden.Slots.Count);
                if (scatter.prefab == null || count <= 0)
                    continue;
                placed.Clear();
                int tries = count * TriesPerPiece;
                int clusterSize = Mathf.Max(1, scatter.clusterSize);
                for (int t = 0; t < tries && placed.Count < count; t++)
                {
                    Vector2 center = scatter.placement == DecorPlacement.Border
                        ? BorderPoint(random, view, decor.BorderInset, decor.BorderDepth)
                        : InsidePoint(random, half);
                    // A clump takes half to all of its size, so clumps differ from each other.
                    int members = clusterSize == 1 ? 1 : clusterSize / 2 + random.Next(clusterSize / 2 + 1);
                    for (int m = 0; m < members && placed.Count < count; m++)
                    {
                        Vector2 point = clusterSize == 1 ? center : center + InDisk(random, scatter.clusterRadius);
                        if (!IsFree(point, garden, decor, scatter, placed))
                            continue;
                        placed.Add(point);
                        float scale = Mathf.Lerp(scatter.scaleRange.x, scatter.scaleRange.y, (float)random.NextDouble());
                        pieces.Add(new DecorPiece
                        {
                            Prefab = scatter.prefab,
                            Position = GardenConfig.ToWorld(point),
                            Rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                            Scale = Vector3.one * scale,
                            Tinted = scatter.tinted,
                        });
                    }
                }
            }
            if (decor.FlowerFill)
                FillFlowers(garden, decor, random, pieces);
            return pieces;
        }

        /// <summary>
        /// Flowers on the ground around the play area, under the HUD and at the sides, about as
        /// dense as the garden's own and in the same mix of kinds; they are decor (no bees, no
        /// shaking) and bloom with the garden.
        /// </summary>
        static void FillFlowers(GardenConfig garden, GardenDecor decor, System.Random random, List<DecorPiece> pieces)
        {
            IReadOnlyList<FlowerSlot> slots = garden.Slots;
            if (slots.Count == 0)
                return;
            Vector2 view = garden.ViewSize;
            Vector3 reach = decor.FillReach;
            // The play area widens toward the back (GardenLayout), so its flowers spread over more than the box.
            float density = slots.Count / (view.x * view.y * 1.225f);
            float minX = -view.x * 0.5f - reach.x, maxX = view.x * 0.5f + reach.x;
            float minY = -view.y * 0.5f - reach.y, maxY = view.y * 0.5f + reach.z;
            float area = (maxX - minX) * (maxY - minY) - view.x * view.y;
            int count = Mathf.RoundToInt(density * area);
            float spacing = Mathf.Sqrt(1f / density) * 0.75f;
            float spacingSq = spacing * spacing;
            var placed = new List<Vector2>(count);
            for (int t = 0; t < count * TriesPerPiece && placed.Count < count; t++)
            {
                var point = new Vector2(Mathf.Lerp(minX, maxX, (float)random.NextDouble()), Mathf.Lerp(minY, maxY, (float)random.NextDouble()));
                if (Mathf.Abs(point.x) < view.x * 0.5f && Mathf.Abs(point.y) < view.y * 0.5f)
                    continue;
                bool free = true;
                for (int i = 0; i < slots.Count && free; i++)
                    free = (point - slots[i].position).sqrMagnitude >= spacingSq;
                for (int i = 0; i < placed.Count && free; i++)
                    free = (point - placed[i]).sqrMagnitude >= spacingSq;
                if (!free)
                    continue;
                placed.Add(point);
                FlowerType type = slots[random.Next(slots.Count)].type;
                if (type == null || type.Prefab == null)
                    continue;
                Transform prefab = type.PrefabFor(random.Next()).transform;
                float scale = garden.FlowerScale * Mathf.Lerp(decor.FillScaleRange.x, decor.FillScaleRange.y, (float)random.NextDouble());
                pieces.Add(new DecorPiece
                {
                    Prefab = prefab.gameObject,
                    Position = GardenConfig.ToWorld(point),
                    Rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                    Scale = prefab.localScale * scale,
                    Tinted = true,
                });
            }
        }

        /// <summary>True when <paramref name="point"/> keeps every distance the scatter and the decor ask for.</summary>
        public static bool IsFree(Vector2 point, GardenConfig garden, GardenDecor decor, DecorScatter scatter, List<Vector2> placed)
        {
            if ((point - garden.HivePosition).sqrMagnitude < decor.HiveClearance * decor.HiveClearance)
                return false;
            IReadOnlyList<FlowerSlot> slots = garden.Slots;
            // Smaller flowers in crowded gardens leave room closer to them.
            float clearance = scatter.clearance * garden.FlowerScale;
            clearance *= clearance;
            for (int i = 0; i < slots.Count; i++)
            {
                if ((point - slots[i].position).sqrMagnitude < clearance)
                    return false;
            }
            float spacing = scatter.spacing * scatter.spacing;
            for (int i = 0; i < placed.Count; i++)
            {
                if ((point - placed[i]).sqrMagnitude < spacing)
                    return false;
            }
            return true;
        }

        /// <summary>A point in a disk of <paramref name="radius"/>, denser toward the middle.</summary>
        static Vector2 InDisk(System.Random random, float radius)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float distance = radius * (float)random.NextDouble();
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }

        static Vector2 InsidePoint(System.Random random, Vector2 half) => new Vector2(
            Mathf.Lerp(-half.x, half.x, (float)random.NextDouble()),
            Mathf.Lerp(-half.y, half.y, (float)random.NextDouble()));

        /// <summary>
        /// A point in the band from <paramref name="inset"/> to <paramref name="inset"/> + <paramref name="depth"/>
        /// outside the play area's edges, each side as likely as its length.
        /// </summary>
        static Vector2 BorderPoint(System.Random random, Vector2 view, float inset, float depth)
        {
            float offset = inset + (float)random.NextDouble() * depth;
            float width = 2f * view.x;
            float height = 2f * view.y;
            float along = (float)random.NextDouble() * (2f * width + 2f * height);
            if (along < height)
                return new Vector2(-view.x - offset, along - view.y);
            along -= height;
            if (along < height)
                return new Vector2(view.x + offset, along - view.y);
            along -= height;
            if (along < width)
                return new Vector2(along - view.x, view.y + offset);
            along -= width;
            return new Vector2(along - view.x, -view.y - offset);
        }
    }
}
