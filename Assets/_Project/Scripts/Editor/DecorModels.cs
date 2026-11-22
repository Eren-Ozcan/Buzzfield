using UnityEngine;

namespace Buzzfield.Editor
{
    /// <summary>
    /// The garden's undergrowth and set pieces, on the palette: clover, tall grass, ferns, flowering
    /// bushes, mushrooms, a fallen log and the dirt clearing the hive stands on. Each brings its own
    /// soft shadow (a darker patch on the ground), so it sits in the grass instead of on it.
    /// </summary>
    internal static class DecorModels
    {
        /// <summary>A flat, darker patch on the ground under a piece.</summary>
        public static void Shadow(LowPolyBuilder b, Vector3 center, float radius)
        {
            // A subdivided disc reads round from above; the meadow's dark green keeps it soft.
            b.Ellipsoid(center + Vector3.up * 0.006f, new Vector3(radius, 0.003f, radius * 0.85f), Quaternion.identity, 1, _ => Palette.MeadowDark);
        }

        /// <summary>A few three-leaf clovers low on the ground, one with a small white flower.</summary>
        public static void Clover(LowPolyBuilder b)
        {
            for (int c = 0; c < 6; c++)
            {
                float angle = c * 2.4f + b.Range(-0.3f, 0.3f);
                var at = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * b.Range(0.03f, 0.16f) + Vector3.up * 0.035f;
                b.Swatch = c % 2 == 0 ? Palette.LeafLight : Palette.MeadowLight;
                for (int l = 0; l < 3; l++)
                {
                    Quaternion turn = Quaternion.Euler(0f, l * 120f + c * 37f, 0f);
                    b.Blob(at + turn * Vector3.forward * 0.03f, new Vector3(0.03f, 0.008f, 0.032f), turn, 0.1f);
                }
            }
            b.Swatch = Palette.White;
            b.Blob(new Vector3(0.05f, 0.09f, 0.02f), new Vector3(0.025f, 0.025f, 0.025f), Quaternion.identity, 0.15f);
        }

        /// <summary>A clump of long, bending grass blades, taller than the lawn.</summary>
        public static void TallGrass(LowPolyBuilder b)
        {
            Shadow(b, Vector3.zero, 0.16f);
            for (int i = 0; i < 11; i++)
            {
                float angle = i * 2.2f + b.Range(-0.4f, 0.4f);
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                b.Swatch = i % 3 == 0 ? Palette.LeafDark : i % 3 == 1 ? Palette.LeafMid : Palette.LeafLight;
                Vector3 foot = direction * b.Range(0.01f, 0.05f);
                Vector3 tip = direction * b.Range(0.12f, 0.24f) + Vector3.up * b.Range(0.4f, 0.65f);
                b.Blade(foot, tip, 0.06f);
            }
        }

        /// <summary>Arching fronds around a centre, each a long leaf with a few side leaflets.</summary>
        public static void Fern(LowPolyBuilder b)
        {
            Shadow(b, Vector3.zero, 0.3f);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 360f / 7f + b.Range(-12f, 12f);
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                b.Swatch = i % 2 == 0 ? Palette.LeafMid : Palette.LeafDark;
                Vector3 tip = direction * b.Range(0.34f, 0.44f) + Vector3.up * b.Range(0.18f, 0.26f);
                b.Leaf(Vector3.up * 0.02f, tip, 0.09f);
                b.Swatch = Palette.LeafLight;
                for (int l = 1; l <= 2; l++)
                {
                    Vector3 on = Vector3.Lerp(Vector3.zero, tip, l * 0.33f);
                    Vector3 side = Vector3.Cross(direction, Vector3.up);
                    b.Leaf(on, on + side * 0.1f + direction * 0.05f + Vector3.up * 0.03f, 0.05f);
                    b.Leaf(on, on - side * 0.1f + direction * 0.05f + Vector3.up * 0.03f, 0.05f);
                }
            }
        }

        /// <summary>A round, leafy bush in two greens dotted with small pink, white and yellow flowers.</summary>
        public static void FlowerBush(LowPolyBuilder b)
        {
            Shadow(b, new Vector3(-0.05f, 0f, 0.08f), 0.6f);
            var lobes = new[]
            {
                (new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.34f, 0.42f)),
                (new Vector3(0.3f, 0.22f, 0.1f), new Vector3(0.28f, 0.24f, 0.28f)),
                (new Vector3(-0.28f, 0.2f, -0.08f), new Vector3(0.3f, 0.24f, 0.3f)),
                (new Vector3(0.05f, 0.2f, -0.3f), new Vector3(0.26f, 0.22f, 0.26f)),
            };
            for (int i = 0; i < lobes.Length; i++)
            {
                b.Swatch = i == 0 ? Palette.LeafLight : Palette.LeafMid;
                b.Blob(lobes[i].Item1, lobes[i].Item2, Quaternion.Euler(0f, i * 50f, 0f), 0.12f);
            }
            int[] colours = { Palette.Cheek, Palette.White, Palette.Pollen, Palette.DaisyPink };
            for (int i = 0; i < 14; i++)
            {
                (Vector3 center, Vector3 radii) = lobes[i % lobes.Length];
                Vector3 direction = new Vector3(b.Range(-1f, 1f), b.Range(0.2f, 1f), b.Range(-1f, 1f)).normalized;
                b.Swatch = colours[i % colours.Length];
                b.Blob(center + Vector3.Scale(direction, radii) * 0.97f, Vector3.one * 0.035f, Quaternion.identity, 0.1f);
            }
        }

        /// <summary>Three toadstools: red caps with white spots, and a small brown one.</summary>
        public static void Mushrooms(LowPolyBuilder b)
        {
            Shadow(b, Vector3.zero, 0.16f);
            var caps = new[] { (new Vector3(0f, 0f, 0f), 1f, true), (new Vector3(0.11f, 0f, 0.06f), 0.7f, true), (new Vector3(-0.08f, 0f, 0.1f), 0.55f, false) };
            foreach ((Vector3 at, float size, bool red) in caps)
            {
                b.Swatch = Palette.PetalCream;
                b.Stalk(at, at + Vector3.up * 0.09f * size, 0.022f * size, 5);
                b.Swatch = red ? Palette.TulipRed : Palette.Trunk;
                Vector3 cap = at + Vector3.up * 0.1f * size;
                b.Blob(cap, new Vector3(0.07f, 0.04f, 0.07f) * size, Quaternion.identity, 0.08f);
                if (!red)
                    continue;
                b.Swatch = Palette.White;
                for (int s = 0; s < 4; s++)
                {
                    Quaternion turn = Quaternion.Euler(0f, s * 90f + 20f, 0f);
                    b.Blob(cap + turn * Vector3.forward * 0.035f * size + Vector3.up * 0.03f * size, Vector3.one * 0.012f * size, Quaternion.identity);
                }
            }
        }

        /// <summary>A mossy fallen log with pale cut ends and a sprig of grass beside it.</summary>
        public static void Log(LowPolyBuilder b)
        {
            Shadow(b, new Vector3(0f, 0f, 0.05f), 0.65f);
            var from = new Vector3(-0.55f, 0.13f, 0f);
            var to = new Vector3(0.55f, 0.11f, 0.06f);
            b.Swatch = Palette.Trunk;
            b.Stalk(from, to, 0.13f, 7);
            b.Swatch = Palette.HiveLight;
            b.Blob(from, new Vector3(0.012f, 0.12f, 0.12f), Quaternion.identity);
            b.Blob(to, new Vector3(0.012f, 0.12f, 0.12f), Quaternion.identity);
            b.Swatch = Palette.LeafMid;
            for (int i = 0; i < 4; i++)
                b.Blob(Vector3.Lerp(from, to, 0.2f + i * 0.2f) + Vector3.up * 0.11f, new Vector3(0.1f, 0.035f, 0.08f), Quaternion.Euler(0f, i * 40f, 0f), 0.15f);
            b.Swatch = Palette.LeafLight;
            b.Blade(new Vector3(0.2f, 0f, -0.16f), new Vector3(0.26f, 0.3f, -0.22f), 0.05f);
            b.Blade(new Vector3(0.24f, 0f, -0.14f), new Vector3(0.34f, 0.24f, -0.12f), 0.05f);
        }

        /// <summary>The worn, round patch of earth the hive stands on, rimmed with flat stones.</summary>
        public static void HiveClearing(LowPolyBuilder b)
        {
            b.Ellipsoid(new Vector3(0f, 0.004f, 0f), new Vector3(1.15f, 0.006f, 1.05f), Quaternion.identity, 2, _ => Palette.Dirt);
            b.Ellipsoid(new Vector3(0f, 0.012f, 0.1f), new Vector3(0.7f, 0.004f, 0.58f), Quaternion.identity, 2, _ => Palette.Shade);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 40f + b.Range(-10f, 10f);
                Vector3 at = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * b.Range(1.05f, 1.2f);
                b.Swatch = i % 2 == 0 ? Palette.Rock : Palette.RockDark;
                b.Blob(at + Vector3.up * 0.03f, new Vector3(0.13f, 0.05f, 0.1f) * b.Range(0.8f, 1.2f), Quaternion.Euler(0f, angle, 0f), 0.2f);
            }
        }
    }
}
