using UnityEngine;

namespace Buzzfield.Editor
{
    /// <summary>
    /// The flower patches, after the Flow concept art: daisies with a domed centre, lavender spikes
    /// of stacked bud whorls, orchids with broad petals and a deep lip, cupped tulips, papery
    /// poppies and tall sunflowers. Every kind comes in a few looks (<see cref="Look"/>): the same
    /// shape in other palette colours. Stems and leaves go to <c>greens</c>, everything the bloom
    /// tints to <c>heads</c>. Each patch stays near 1500 triangles, as crowded gardens draw hundreds
    /// of them. Every builder returns the patch's top height.
    /// </summary>
    internal static class FlowerModels
    {
        /// <summary>Palette swatches of one look: main, shade, accent and deep accent (each kind reads them its own way).</summary>
        public readonly struct Look
        {
            public readonly string Name;
            public readonly int Main, Shade, Accent, Deep;

            public Look(string name, int main, int shade, int accent, int deep)
            {
                Name = name;
                Main = main;
                Shade = shade;
                Accent = accent;
                Deep = deep;
            }
        }

        public static readonly Look[] DaisyLooks =
        {
            new Look("", Palette.PetalCream, Palette.PetalShade, Palette.DaisyCentre, Palette.DaisyCentreDark),
            new Look("Yellow", Palette.DaisyYellow, Palette.DaisyYellowShade, Palette.DaisyCentreDark, Palette.SunCentre),
            new Look("Pink", Palette.DaisyPink, Palette.DaisyPinkShade, Palette.DaisyCentre, Palette.DaisyCentreDark),
        };

        public static readonly Look[] LavenderLooks =
        {
            new Look("", Palette.LavenderLight, Palette.LavenderDark, 0, 0),
            new Look("White", Palette.LavenderWhite, Palette.LavenderWhiteDark, 0, 0),
            new Look("Pink", Palette.LavenderPink, Palette.LavenderPinkDark, 0, 0),
        };

        public static readonly Look[] OrchidLooks =
        {
            new Look("", Palette.OrchidPink, Palette.OrchidPale, Palette.OrchidLip, Palette.Pollen),
            new Look("Purple", Palette.OrchidPurple, Palette.OrchidPurplePale, Palette.OrchidPurpleLip, Palette.Pollen),
            new Look("White", Palette.White, Palette.OrchidWhiteShade, Palette.OrchidWhiteLip, Palette.Pollen),
        };

        public static readonly Look[] TulipLooks =
        {
            new Look("", Palette.TulipRed, Palette.TulipRedDark, 0, 0),
            new Look("Yellow", Palette.TulipYellow, Palette.TulipYellowDark, 0, 0),
            new Look("Pink", Palette.TulipPink, Palette.TulipPinkDark, 0, 0),
        };

        public static readonly Look[] PoppyLooks =
        {
            new Look("", Palette.PoppyRed, Palette.PoppyRedDark, Palette.PoppyCentre, Palette.BumbleBlack),
            new Look("Orange", Palette.PoppyOrange, Palette.PoppyOrangeDark, Palette.PoppyCentre, Palette.BumbleBlack),
            new Look("White", Palette.PoppyWhite, Palette.PoppyWhiteShade, Palette.PoppyCentre, Palette.DaisyCentre),
        };

        public static readonly Look[] SunflowerLooks =
        {
            new Look("", Palette.SunPetal, Palette.SunPetalDeep, Palette.SunCentre, Palette.SunCentreDark),
            new Look("Red", Palette.SunRed, Palette.SunRedDeep, Palette.SunCentre, Palette.SunCentreDark),
        };

        /// <summary>Direction <paramref name="index"/> of a sunflower spiral, so stems never line up.</summary>
        static Vector3 SpiralDirection(int index, float offsetDegrees)
        {
            float angle = (index * 137.5f + offsetDegrees) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        /// <summary>Repeatable 0..1 spread for the heights in a patch.</summary>
        static float Spread(int index) => index * 0.618f % 1f;

        /// <summary>A stem in two segments that leans out a little more toward the top.</summary>
        static void CurvedStem(LowPolyBuilder greens, Vector3 foot, Vector3 tip, float radius, Vector3 lean)
        {
            Vector3 middle = Vector3.Lerp(foot, tip, 0.55f) - lean * 0.06f;
            greens.Stalk(foot, middle, radius, 4);
            greens.Stalk(middle, tip, radius * 0.85f, 4);
        }

        /// <summary>A loose rosette of leaves in two greens, each its own length and lift.</summary>
        static void Rosette(LowPolyBuilder greens, int count, float length, float lift, float width, float offsetDegrees, int dark = Palette.LeafMid)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 360f / count + offsetDegrees + 17f * Spread(i)) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float own = length * (0.75f + 0.4f * Spread(i + 3));
                greens.Swatch = i % 3 == 0 ? Palette.LeafLight : dark;
                greens.Leaf(new Vector3(0f, 0.02f, 0f), direction * own + Vector3.up * (lift * (0.7f + 0.6f * Spread(i + 1))), width);
            }
        }

        /// <summary>Faces lean out and toward the camera (-Z), so each bloom reads from the game view.</summary>
        static Vector3 Facing(Vector3 direction, float up, float outward, float back) =>
            (Vector3.up * up + direction * outward + Vector3.back * back).normalized;

        // ---- Daisy ----

        public static float Daisy(LowPolyBuilder greens, LowPolyBuilder heads, Look look)
        {
            const int count = 4;
            float top = 0f;
            for (int k = 0; k < count; k++)
            {
                Vector3 direction = SpiralDirection(k, 20f);
                float radius = 0.06f + 0.26f * Mathf.Sqrt((k + 0.5f) / count);
                float height = 0.46f + 0.24f * Spread(k);
                Vector3 tip = direction * radius + Vector3.up * height;
                greens.Swatch = Palette.LeafMid;
                CurvedStem(greens, direction * (radius * 0.35f), tip, 0.022f, direction);
                Vector3 facing = Facing(direction, 1.6f, 0.5f, 0.6f);
                Quaternion face = Quaternion.FromToRotation(Vector3.up, facing) * Quaternion.Euler(0f, k * 47f, 0f);
                DaisyHead(heads, tip + facing * 0.02f, face, 1.3f - 0.15f * Spread(k + 2), look);
                top = Mathf.Max(top, height + 0.1f);
            }

            // One closed bud: green cup with a petal-coloured tip.
            Vector3 budDirection = SpiralDirection(count, 20f);
            Vector3 budTip = budDirection * 0.2f + Vector3.up * 0.36f;
            greens.Swatch = Palette.LeafMid;
            greens.Stalk(budDirection * 0.07f, budTip, 0.018f, 4);
            greens.Swatch = Palette.LeafLight;
            greens.Blob(budTip, new Vector3(0.04f, 0.05f, 0.04f), Quaternion.identity, 0.1f);
            heads.Swatch = look.Shade;
            heads.Blob(budTip + Vector3.up * 0.045f, new Vector3(0.028f, 0.035f, 0.028f), Quaternion.identity, 0.1f);

            Rosette(greens, 7, 0.36f, 0.14f, 0.12f, 10f);
            return top;
        }

        /// <summary>Two rings of petals (the back ring shaded) around a domed centre.</summary>
        static void DaisyHead(LowPolyBuilder heads, Vector3 center, Quaternion face, float size, Look look)
        {
            Vector3 up = face * Vector3.up;
            heads.Swatch = look.Shade;
            for (int i = 0; i < 6; i++)
            {
                Quaternion along = face * Quaternion.Euler(0f, i * 60f + 30f, 0f);
                heads.Blob(center - up * 0.012f * size + along * Vector3.forward * (0.08f * size),
                    new Vector3(0.036f, 0.01f, 0.08f) * size, along * Quaternion.Euler(-6f, 0f, 0f));
            }
            heads.Swatch = look.Main;
            for (int i = 0; i < 10; i++)
            {
                Quaternion along = face * Quaternion.Euler(0f, i * 36f, 0f);
                heads.Blob(center + along * Vector3.forward * (0.09f * size),
                    new Vector3(0.034f, 0.012f, 0.09f) * size, along * Quaternion.Euler(-12f, 0f, 0f));
            }
            heads.Swatch = look.Deep;
            heads.Blob(center + up * (0.012f * size), new Vector3(0.052f, 0.022f, 0.052f) * size, face);
            heads.Swatch = look.Accent;
            heads.Blob(center + up * (0.026f * size), new Vector3(0.04f, 0.026f, 0.04f) * size, face, 0.08f);
        }

        // ---- Lavender ----

        public static float Lavender(LowPolyBuilder greens, LowPolyBuilder heads, Look look)
        {
            const int count = 5;
            const int tiers = 7;
            float top = 0f;
            for (int k = 0; k < count; k++)
            {
                Vector3 direction = SpiralDirection(k, 60f);
                float radius = 0.04f + 0.22f * Mathf.Sqrt((k + 0.5f) / count);
                float height = 0.72f + 0.3f * Spread(k);
                Vector3 foot = direction * (radius * 0.3f);
                Vector3 tip = direction * radius + Vector3.up * height;
                greens.Swatch = Palette.LeafLight;
                greens.Stalk(foot, tip, 0.016f, 4);

                // Whorls of buds up the last part of the stem, smaller and lighter toward the top.
                Vector3 axis = (tip - foot).normalized;
                Quaternion upright = Quaternion.FromToRotation(Vector3.up, axis);
                for (int t = 0; t < tiers; t++)
                {
                    float along = t / (float)(tiers - 1);
                    Vector3 center = Vector3.Lerp(foot, tip, 0.6f + 0.4f * along) + axis * 0.03f;
                    float ring = Mathf.Lerp(0.034f, 0.016f, along);
                    float bud = Mathf.Lerp(0.04f, 0.026f, along);
                    heads.Swatch = along < 0.5f ? look.Shade : look.Main;
                    int buds = t == tiers - 1 ? 1 : 3;
                    for (int b = 0; b < buds; b++)
                    {
                        float angle = (b * 120f + t * 50f + k * 30f) * Mathf.Deg2Rad;
                        Vector3 outward = upright * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        Vector3 position = buds == 1 ? center + axis * 0.02f : center + outward * ring;
                        heads.Blob(position, new Vector3(bud, bud * 1.25f, bud), upright, 0.12f);
                    }
                }
                top = Mathf.Max(top, height + 0.06f);
            }

            // Narrow grey-green leaves standing up around the stems.
            for (int i = 0; i < 8; i++)
            {
                float angle = (i * 45f + 25f) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                greens.Swatch = i % 2 == 0 ? Palette.LeafLight : Palette.LeafMid;
                greens.Leaf(new Vector3(0f, 0.02f, 0f), direction * (0.16f + 0.1f * Spread(i)) + Vector3.up * (0.3f + 0.12f * Spread(i + 2)), 0.045f);
            }
            return top;
        }

        // ---- Orchid ----

        public static float Orchid(LowPolyBuilder greens, LowPolyBuilder heads, Look look)
        {
            const int count = 3;
            float top = 0f;
            for (int k = 0; k < count; k++)
            {
                float angle = (k * 120f + 15f) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float height = 0.6f + 0.16f * Spread(k);
                Vector3 foot = direction * 0.05f;
                Vector3 bend = direction * 0.14f + Vector3.up * (height * 0.7f);
                Vector3 tip = direction * 0.3f + Vector3.up * height;
                greens.Swatch = Palette.LeafMid;
                greens.Stalk(foot, bend, 0.024f, 4);
                greens.Stalk(bend, tip, 0.02f, 4);

                Vector3 facing = Facing(direction, 0.9f, 0.7f, 0.6f);
                OrchidBloom(heads, tip + facing * 0.04f, Quaternion.FromToRotation(Vector3.up, facing), facing, 1.25f, look);

                // Two buds further down the arch, pale then deeper.
                heads.Swatch = look.Shade;
                heads.Blob(Vector3.Lerp(bend, tip, 0.45f) + Vector3.up * 0.05f, new Vector3(0.04f, 0.05f, 0.04f), Quaternion.identity, 0.1f);
                heads.Swatch = look.Main;
                heads.Blob(Vector3.Lerp(bend, tip, 0.15f) + Vector3.up * 0.04f, new Vector3(0.03f, 0.038f, 0.03f), Quaternion.identity, 0.1f);
                top = Mathf.Max(top, height + 0.2f);
            }

            // Broad, glossy dark leaves at the foot.
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 50f) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                greens.Swatch = i % 2 == 0 ? Palette.LeafDark : Palette.LeafMid;
                greens.Leaf(new Vector3(0f, 0.03f, 0f), direction * (0.38f + 0.08f * Spread(i)) + Vector3.up * 0.06f, 0.24f);
            }
            return top;
        }

        /// <summary>Three narrow sepals, two broad petals, a deep lip and a golden column.</summary>
        static void OrchidBloom(LowPolyBuilder heads, Vector3 center, Quaternion face, Vector3 facing, float size, Look look)
        {
            heads.Swatch = look.Shade;
            foreach (float angle in new[] { 0f, 135f, 225f })
            {
                Quaternion along = face * Quaternion.Euler(0f, angle, 0f);
                heads.Blob(center + along * Vector3.forward * (0.085f * size), new Vector3(0.042f, 0.012f, 0.085f) * size, along * Quaternion.Euler(-8f, 0f, 0f));
            }
            heads.Swatch = look.Main;
            foreach (float angle in new[] { 70f, 290f })
            {
                Quaternion along = face * Quaternion.Euler(0f, angle, 0f);
                heads.Blob(center + facing * 0.008f + along * Vector3.forward * (0.075f * size), new Vector3(0.075f, 0.014f, 0.08f) * size, along * Quaternion.Euler(-6f, 0f, 0f));
            }
            heads.Swatch = look.Accent;
            Quaternion lip = face * Quaternion.Euler(0f, 180f, 0f);
            heads.Blob(center + facing * 0.02f + lip * Vector3.forward * (0.045f * size), new Vector3(0.045f, 0.028f, 0.055f) * size, lip * Quaternion.Euler(-20f, 0f, 0f));
            heads.Swatch = look.Deep;
            heads.Blob(center + facing * 0.035f, new Vector3(0.018f, 0.018f, 0.024f) * size, face);
        }

        // ---- Tulip ----

        /// <summary>Four upright cups of six petals (three inner, darker) on stiff stems among long blade leaves.</summary>
        public static float Tulip(LowPolyBuilder greens, LowPolyBuilder heads, Look look)
        {
            const int count = 4;
            float top = 0f;
            for (int k = 0; k < count; k++)
            {
                Vector3 direction = SpiralDirection(k, 35f);
                float radius = 0.05f + 0.22f * Mathf.Sqrt((k + 0.5f) / count);
                float height = 0.55f + 0.2f * Spread(k);
                Vector3 tip = direction * radius + Vector3.up * height;
                greens.Swatch = Palette.LeafMid;
                greens.Stalk(direction * (radius * 0.5f), tip, 0.022f, 4);

                Quaternion lean = Quaternion.FromToRotation(Vector3.up, Facing(direction, 3f, 0.4f, 0.4f)) * Quaternion.Euler(0f, k * 40f, 0f);
                Vector3 cup = tip + lean * Vector3.up * 0.08f;
                heads.Swatch = look.Shade;
                for (int i = 0; i < 3; i++)
                {
                    Quaternion along = lean * Quaternion.Euler(0f, i * 120f + 60f, 0f);
                    heads.Blob(cup + along * Vector3.forward * 0.035f, new Vector3(0.05f, 0.1f, 0.03f), along * Quaternion.Euler(8f, 0f, 0f), 0.06f);
                }
                heads.Swatch = look.Main;
                for (int i = 0; i < 3; i++)
                {
                    Quaternion along = lean * Quaternion.Euler(0f, i * 120f, 0f);
                    heads.Blob(cup + along * Vector3.forward * 0.05f + lean * Vector3.up * 0.01f, new Vector3(0.058f, 0.11f, 0.032f), along * Quaternion.Euler(14f, 0f, 0f), 0.06f);
                }
                top = Mathf.Max(top, height + 0.2f);
            }

            // Long, broad blade leaves curling out from the foot.
            for (int i = 0; i < 5; i++)
            {
                float angle = (i * 72f + 10f) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                greens.Swatch = i % 2 == 0 ? Palette.LeafLight : Palette.LeafMid;
                greens.Leaf(new Vector3(0f, 0.02f, 0f), direction * (0.26f + 0.08f * Spread(i)) + Vector3.up * (0.34f + 0.1f * Spread(i + 1)), 0.1f);
            }
            return top;
        }

        // ---- Poppy ----

        /// <summary>Three papery, cupped blooms of four wide petals with a dark centre ring, and a nodding bud.</summary>
        public static float Poppy(LowPolyBuilder greens, LowPolyBuilder heads, Look look)
        {
            const int count = 3;
            float top = 0f;
            for (int k = 0; k < count; k++)
            {
                Vector3 direction = SpiralDirection(k, 80f);
                float radius = 0.08f + 0.22f * Mathf.Sqrt((k + 0.5f) / count);
                float height = 0.58f + 0.22f * Spread(k);
                Vector3 tip = direction * radius + Vector3.up * height;
                greens.Swatch = Palette.LeafLight;
                CurvedStem(greens, direction * (radius * 0.3f), tip, 0.016f, direction);

                Vector3 facing = Facing(direction, 1.5f, 0.45f, 0.7f);
                Quaternion face = Quaternion.FromToRotation(Vector3.up, facing) * Quaternion.Euler(0f, k * 33f, 0f);
                Vector3 center = tip + facing * 0.02f;
                for (int i = 0; i < 4; i++)
                {
                    heads.Swatch = i % 2 == 0 ? look.Main : look.Shade;
                    Quaternion along = face * Quaternion.Euler(0f, i * 90f + 45f * (k % 2), 0f);
                    heads.Blob(center + along * Vector3.forward * 0.075f + facing * (0.012f * (i % 2)),
                        new Vector3(0.1f, 0.014f, 0.085f), along * Quaternion.Euler(-24f, 0f, 0f), 0.08f);
                }
                heads.Swatch = look.Deep;
                heads.Blob(center + facing * 0.02f, new Vector3(0.05f, 0.016f, 0.05f), face);
                heads.Swatch = look.Accent;
                heads.Blob(center + facing * 0.034f, new Vector3(0.028f, 0.024f, 0.028f), face);
                top = Mathf.Max(top, height + 0.08f);
            }

            // A hairy bud nodding on a crooked stem.
            Vector3 budDirection = SpiralDirection(count, 80f);
            Vector3 crook = budDirection * 0.14f + Vector3.up * 0.42f;
            greens.Swatch = Palette.LeafLight;
            greens.Stalk(budDirection * 0.05f, crook, 0.014f, 4);
            greens.Swatch = Palette.LeafMid;
            greens.Blob(crook + budDirection * 0.04f - Vector3.up * 0.03f, new Vector3(0.035f, 0.05f, 0.035f), Quaternion.identity, 0.12f);

            // Feathery, deeply cut grey-green leaves.
            for (int i = 0; i < 6; i++)
            {
                float angle = (i * 60f + 30f) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                greens.Swatch = Palette.LeafLight;
                greens.Leaf(new Vector3(0f, 0.02f, 0f), direction * (0.24f + 0.08f * Spread(i)) + Vector3.up * 0.12f, 0.08f);
                greens.Leaf(direction * 0.1f + Vector3.up * 0.04f, direction * (0.2f + 0.05f * Spread(i + 2)) + Vector3.up * 0.2f, 0.06f);
            }
            return top;
        }

        // ---- Sunflower ----

        /// <summary>Two tall sunflowers with big seed discs and a smaller one, over large heart leaves.</summary>
        public static float Sunflower(LowPolyBuilder greens, LowPolyBuilder heads, Look look)
        {
            float top = 0f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 direction = SpiralDirection(k, 15f);
                float size = k == 2 ? 0.7f : 1f - 0.12f * k;
                float height = k == 2 ? 0.62f : 0.95f + 0.15f * Spread(k);
                Vector3 foot = direction * 0.06f;
                Vector3 tip = direction * (0.12f + 0.12f * k) + Vector3.up * height;
                greens.Swatch = Palette.LeafMid;
                greens.Stalk(foot, tip, 0.032f * size, 5);
                // Leaves up the stem.
                for (int l = 0; l < 2; l++)
                {
                    Vector3 on = Vector3.Lerp(foot, tip, 0.35f + 0.3f * l);
                    Vector3 side = Quaternion.Euler(0f, 90f + 180f * l + k * 30f, 0f) * direction;
                    greens.Swatch = l == 0 ? Palette.LeafMid : Palette.LeafLight;
                    greens.Leaf(on, on + side * 0.2f * size + Vector3.up * 0.04f, 0.16f * size);
                }

                Vector3 facing = Facing(direction, 1.1f, 0.35f, 0.9f);
                Quaternion face = Quaternion.FromToRotation(Vector3.up, facing) * Quaternion.Euler(0f, k * 21f, 0f);
                Vector3 center = tip + facing * 0.03f;
                heads.Swatch = look.Shade;
                for (int i = 0; i < 9; i++)
                {
                    Quaternion along = face * Quaternion.Euler(0f, i * 40f + 20f, 0f);
                    heads.Blob(center - facing * 0.012f + along * Vector3.forward * (0.12f * size), new Vector3(0.036f, 0.01f, 0.075f) * size, along * Quaternion.Euler(-4f, 0f, 0f));
                }
                heads.Swatch = look.Main;
                for (int i = 0; i < 12; i++)
                {
                    Quaternion along = face * Quaternion.Euler(0f, i * 30f, 0f);
                    heads.Blob(center + along * Vector3.forward * (0.13f * size), new Vector3(0.036f, 0.012f, 0.08f) * size, along * Quaternion.Euler(-10f, 0f, 0f));
                }
                heads.Swatch = look.Deep;
                heads.Blob(center + facing * 0.008f, new Vector3(0.09f, 0.025f, 0.09f) * size, face);
                heads.Swatch = look.Accent;
                heads.Blob(center + facing * 0.024f, new Vector3(0.068f, 0.024f, 0.068f) * size, face, 0.1f);
                top = Mathf.Max(top, height + 0.15f);
            }
            Rosette(greens, 4, 0.3f, 0.08f, 0.2f, 40f, Palette.LeafDark);
            return top;
        }
    }
}
