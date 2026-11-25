using System.Collections.Generic;
using UnityEngine;

namespace Buzzfield.Editor
{
    /// <summary>
    /// Low-poly bee and hive meshes after the concept art (pictures/buzzfield/masters/flow):
    /// a chubby smiling bee with dark stripes, and a round pot hive under a mushroom roof.
    /// One mesh each, coloured through the <see cref="Palette"/>, so a bee is one renderer.
    /// </summary>
    internal static class CharacterModels
    {
        /// <summary>
        /// Bee facing +Z (BeeManager turns +Z along the flight), about 0.85 units long before the
        /// tier scale. <paramref name="pollenBaskets"/> adds the Forager's pollen loads.
        /// </summary>
        public static Mesh Bee(string name, int body, int wing, bool pollenBaskets) => BuildBee(name, new BeeLook
        {
            Band = band => IsStripe(band) ? Palette.Stripe : body,
            Wing = wing,
            Girth = 1f,
            Length = 1f,
            PollenBaskets = pollenBaskets,
        });

        /// <summary>The rare bee species (docs/DEWDROPS.md 4.2), each built on the Worker's shape.</summary>
        public enum RareModel
        {
            Bumblebee,
            BlueBanded,
            Mason,
            Orchid,
            Leafcutter,
            Carpenter,
        }

        /// <summary>
        /// A rare bee facing +Z like the tier bees: the same smiling shape in the species' colours,
        /// with its own size and details (the Bumblebee's fur, the Orchid Bee's long tongue, the
        /// Leafcutter's leaf, a glossy shine on the metallic ones).
        /// </summary>
        public static Mesh RareBee(string name, RareModel model)
        {
            switch (model)
            {
                case RareModel.Bumblebee:
                    // Big and round: yellow face and collar, black bands, an orange tail and tufts of fur.
                    return BuildBee(name, new BeeLook
                    {
                        Band = BumbleBand,
                        Wing = Palette.Wing, Girth = 1.18f, Length = 1.04f, Extras = Fuzz,
                    });
                case RareModel.BlueBanded:
                    // Dark and slender with bright turquoise bands and a pale face.
                    return BuildBee(name, new BeeLook
                    {
                        Band = band => band >= 11 ? Palette.BlueBandFace
                            : band % 2 == 1 && band <= 9 ? Palette.BlueBand
                            : Palette.BlueBandBody,
                        Wing = Palette.Wing, Girth = 0.94f, Length = 1.03f,
                    });
                case RareModel.Mason:
                    // Compact and metallic navy, with thin sheen rings and a shine on the back.
                    return BuildBee(name, new BeeLook
                    {
                        Band = band => band == 0 ? Palette.Stripe
                            : band >= 11 || band == 3 || band == 7 ? Palette.MasonSheen
                            : Palette.Mason,
                        Wing = Palette.Wing, Girth = 1f, Length = 0.95f, Extras = Gloss,
                    });
                case RareModel.Orchid:
                    // Bright metallic green with a long tongue reaching forward.
                    return BuildBee(name, new BeeLook
                    {
                        Band = band => band >= 11 || band == 2 || band == 5 || band == 8 ? Palette.OrchidBeeSheen : Palette.OrchidBee,
                        Wing = Palette.Wing, Girth = 0.97f, Length = 1.05f, Extras = Tongue,
                    });
                case RareModel.Leafcutter:
                    // Grey-beige with pale bands, carrying a round piece of leaf under its body.
                    return BuildBee(name, new BeeLook
                    {
                        Band = band => band == 0 ? Palette.Stripe
                            : IsStripe(band) ? Palette.LeafcutterPale
                            : Palette.Leafcutter,
                        Wing = Palette.Wing, Girth = 0.96f, Length = 1f, Extras = LeafLoad,
                    });
                default:
                    // Big, glossy purple-black with violet wings.
                    return BuildBee(name, new BeeLook
                    {
                        Band = band => band >= 11 || band == 3 || band == 7 ? Palette.CarpenterSheen : Palette.Carpenter,
                        Wing = Palette.CarpenterWing, Girth = 1.16f, Length = 1.08f, Extras = Gloss,
                    });
            }
        }

        /// <summary>How a bee is built: colours of its body bands, wings, size and extra details.</summary>
        struct BeeLook
        {
            /// <summary>Palette swatch of body band 0..13, tail to face.</summary>
            public System.Func<int, int> Band;
            public int Wing;
            /// <summary>Body radius and half length as factors of the Worker's.</summary>
            public float Girth;
            public float Length;
            public bool PollenBaskets;
            /// <summary>Added last, with the builder and the body's shape.</summary>
            public System.Action<LowPolyBuilder, BeeShape> Extras;
        }

        static Mesh BuildBee(string name, BeeLook look)
        {
            var b = new LowPolyBuilder(seed: 51);
            float g = look.Girth;
            var shape = new BeeShape(BodyRadius * g, BodyHalfLength * look.Length);
            // Bean body turned along +Z: a full, round head end drawn in toward the tail, so the stripes are clean rings.
            var profile = new List<Vector2>();
            for (int i = 0; i <= BodySegments; i++)
            {
                float z = -shape.Half + 2f * shape.Half * i / BodySegments;
                profile.Add(new Vector2(shape.RadiusAt(z), z));
            }
            b.Lathe(Vector3.zero, profile, 14, look.Band, Quaternion.Euler(90f, 0f, 0f));

            // Eyes with a small highlight, rosy cheeks and a wide smile.
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 eye = shape.Surface(new Vector3(0.32f * side, 0.14f, 0.94f), out Vector3 normal);
                Quaternion facing = Quaternion.LookRotation(normal, Vector3.up);
                b.Swatch = Palette.Eye;
                b.Blob(eye + normal * 0.005f, new Vector3(0.062f, 0.076f, 0.03f) * g, facing);
                b.Swatch = Palette.White;
                b.Blob(eye + normal * 0.03f + facing * (new Vector3(0.022f, 0.03f, 0f) * g), new Vector3(0.02f, 0.02f, 0.01f) * g, facing);

                Vector3 cheek = shape.Surface(new Vector3(0.58f * side, -0.1f, 0.8f), out Vector3 cheekNormal);
                b.Swatch = Palette.Cheek;
                b.Blob(cheek, new Vector3(0.07f, 0.045f, 0.02f) * g, Quaternion.LookRotation(cheekNormal, Vector3.up));
            }
            b.Swatch = Palette.Stripe;
            Vector3 previous = Vector3.zero;
            for (int k = 0; k <= 4; k++)
            {
                float u = (k - 2f) / 2f;
                Vector3 point = shape.Surface(new Vector3(0.13f * u, -0.06f - 0.05f * (1f - u * u), 1f), out Vector3 n);
                point += n * 0.012f;
                if (k > 0)
                    b.Stalk(previous, point, 0.016f, 4);
                previous = point;
            }

            // Antennae with round tips.
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 root = shape.Surface(new Vector3(0.26f * side, 0.74f, 0.6f), out _);
                Vector3 tip = root + new Vector3(0.08f * side, 0.2f, 0.13f);
                b.Stalk(root, tip, 0.02f, 4);
                b.Blob(tip, Vector3.one * 0.045f, Quaternion.identity);
            }

            // Little arms tucked under the head, reaching forward, and a small stinger.
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 shoulder = shape.Surface(new Vector3(0.5f * side, -0.55f, 0.6f), out Vector3 n);
                Vector3 hand = shoulder + (n * 0.03f + new Vector3(0f, -0.01f, 0.07f)) * g;
                b.Stalk(shoulder - n * 0.02f, hand, 0.034f * g, 5);
                b.Blob(hand, Vector3.one * (0.045f * g), Quaternion.identity);
            }
            b.Spike(new Vector3(0f, 0.02f, -shape.Half + 0.05f), new Vector3(0f, -0.02f, -shape.Half - 0.1f * look.Length), 0.045f * g, 5);

            // Wings: rounded paddles standing up from the back, leaning outward and a little back.
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 root = shape.Surface(new Vector3(0.22f * side, 1f, 0.02f), out _);
                Quaternion lean = Quaternion.Euler(-22f, 10f * side, -42f * side);
                Vector3 radii = new Vector3(0.035f, 0.25f, 0.16f) * g;
                b.Ellipsoid(root + lean * new Vector3(0f, radii.y * 0.85f, 0f), radii, lean, 1, _ => look.Wing);
            }

            if (look.PollenBaskets)
            {
                b.Swatch = Palette.Pollen;
                foreach (float side in new[] { -1f, 1f })
                    b.Blob(new Vector3(0.3f * side * g, -0.24f * g, -0.2f * look.Length), Vector3.one * (0.1f * g), Quaternion.identity, 0.1f);
            }
            look.Extras?.Invoke(b, shape);
            return b.ToMesh(name);
        }

        /// <summary>
        /// The bee's body: a surface of revolution along Z with radius <see cref="RadiusAt"/>, round
        /// and a little fuller at the head end (+Z), drawn in toward the tail.
        /// </summary>
        sealed class BeeShape
        {
            public readonly float Radius;
            public readonly float Half;

            public BeeShape(float radius, float half)
            {
                Radius = radius;
                Half = half;
            }

            public float RadiusAt(float z)
            {
                float t = Mathf.Clamp(z / Half, -1f, 1f);
                return Radius * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * (1f + HeadBulge * t);
            }

            /// <summary>Outward normal at a point of the surface.</summary>
            public Vector3 Normal(Vector3 point)
            {
                var around = new Vector2(point.x, point.y);
                if (around.sqrMagnitude < 1e-8f)
                    return new Vector3(0f, 0f, Mathf.Sign(point.z));
                around.Normalize();
                const float step = 0.002f;
                float slope = (RadiusAt(point.z + step) - RadiusAt(point.z - step)) / (2f * step);
                return new Vector3(around.x, around.y, -slope).normalized;
            }

            /// <summary>Point where the ray from the centre along <paramref name="direction"/> leaves the body, and the normal there.</summary>
            public Vector3 Surface(Vector3 direction, out Vector3 normal)
            {
                Vector3 d = direction.normalized;
                float inside = 0f;
                float outside = 2f * Mathf.Max(Radius, Half);
                for (int i = 0; i < 40; i++)
                {
                    float middle = (inside + outside) * 0.5f;
                    Vector3 p = d * middle;
                    if (Mathf.Abs(p.z) < Half && new Vector2(p.x, p.y).magnitude < RadiusAt(p.z))
                        inside = middle;
                    else
                        outside = middle;
                }
                Vector3 point = d * inside;
                normal = Normal(point);
                return point;
            }
        }

        /// <summary>The Bumblebee's bands, tail to face: orange tail, black, a yellow band, black, then the yellow collar and face.</summary>
        static int BumbleBand(int band) => band <= 2 ? Palette.BumbleTail
            : band <= 4 || (band >= 7 && band <= 9) ? Palette.BumbleBlack
            : Palette.BumbleYellow;

        /// <summary>
        /// The Bumblebee's fur: small rough tufts over the back half and the sides, each in the colour
        /// of its band, clear of the face so they never frame it.
        /// </summary>
        static void Fuzz(LowPolyBuilder b, BeeShape shape)
        {
            const int tufts = 26;
            for (int k = 0; k < tufts; k++)
            {
                float z = b.Range(-0.95f, 0f) * shape.Half;
                float angle = b.Range(-0.15f, 1.15f) * Mathf.PI;
                float ring = shape.RadiusAt(z);
                var point = new Vector3(Mathf.Cos(angle) * ring, Mathf.Sin(angle) * ring, z);
                Vector3 normal = shape.Normal(point);
                int band = Mathf.Clamp(Mathf.FloorToInt((z + shape.Half) / (2f * shape.Half) * BodySegments), 0, BodySegments - 1);
                b.Swatch = BumbleBand(band);
                b.Blob(point + normal * 0.008f, new Vector3(0.06f, 0.06f, 0.035f), Quaternion.LookRotation(normal, Vector3.up), 0.3f);
            }
        }

        /// <summary>White shine on the back of the metallic species: a long highlight and a small one ahead of it.</summary>
        static void Gloss(LowPolyBuilder b, BeeShape shape)
        {
            b.Swatch = Palette.White;
            Vector3 spot = shape.Surface(new Vector3(-0.3f, 0.9f, -0.35f), out Vector3 normal);
            b.Blob(spot + normal * 0.006f, new Vector3(0.09f, 0.05f, 0.012f), Quaternion.LookRotation(normal, Vector3.forward));
            spot = shape.Surface(new Vector3(-0.2f, 0.95f, 0.15f), out normal);
            b.Blob(spot + normal * 0.006f, new Vector3(0.04f, 0.03f, 0.01f), Quaternion.LookRotation(normal, Vector3.forward));
        }

        /// <summary>The Orchid Bee's long tongue, a short way forward and down from under the smile, and its shine.</summary>
        static void Tongue(LowPolyBuilder b, BeeShape shape)
        {
            Vector3 root = shape.Surface(new Vector3(0f, -0.45f, 0.9f), out _);
            Vector3 tip = root + new Vector3(0f, -0.07f, 0.15f);
            b.Swatch = Palette.Stripe;
            b.Stalk(root, tip, 0.014f, 4);
            b.Blob(tip, Vector3.one * 0.018f, Quaternion.identity);
            Gloss(b, shape);
        }

        /// <summary>
        /// The Leafcutter's load: a round, rough-edged piece of leaf held under the body and wider than
        /// it, its front tipped up, so it shows from the game camera above; with its midrib.
        /// </summary>
        static void LeafLoad(LowPolyBuilder b, BeeShape shape)
        {
            var centre = new Vector3(0.03f, -shape.Radius * 0.82f, 0.1f);
            Quaternion tilt = Quaternion.Euler(-16f, 28f, 8f);
            b.Swatch = Palette.LeafLight;
            b.Blob(centre, new Vector3(0.38f, 0.03f, 0.27f), tilt, 0.18f);
            b.Swatch = Palette.LeafDark;
            b.Stalk(centre + tilt * new Vector3(-0.3f, 0.035f, 0f), centre + tilt * new Vector3(0.3f, 0.035f, 0f), 0.014f, 3);
        }

        /// <summary>
        /// Round pot hive under a wide mushroom roof, with an arched door in a wooden frame facing -Z
        /// (toward the camera) and a drip of honey. About 1.9 units wide (the roof) and 1.55 tall.
        /// </summary>
        /// <param name="entrance">Point in front of the door where bees arrive.</param>
        public static Mesh Hive(out Vector3 entrance)
        {
            var b = new LowPolyBuilder(seed: 53);
            // The pot: faceted and barrel round, closed under the roof.
            var body = new List<Vector2>();
            for (int k = 0; k <= HiveBodyRings; k++)
            {
                float y = HiveBodyHeight * k / HiveBodyRings;
                body.Add(new Vector2(HiveRadius(y), y));
            }
            body.Add(new Vector2(0f, HiveBodyHeight + 0.02f));
            b.Lathe(Vector3.zero, body, HiveSides, band => band == 0 ? Palette.HiveDark : Palette.HiveLight);

            // The roof: a dark underside lip, an overhanging rim and a low dome with a small peak.
            var roof = new List<Vector2>
            {
                new Vector2(0.5f, HiveBodyHeight - 0.08f),
                new Vector2(0.9f, HiveBodyHeight - 0.03f),
                new Vector2(0.95f, HiveBodyHeight + 0.05f),
                new Vector2(0.9f, HiveBodyHeight + 0.16f),
                new Vector2(0.77f, HiveBodyHeight + 0.29f),
                new Vector2(0.57f, HiveBodyHeight + 0.4f),
                new Vector2(0.32f, HiveBodyHeight + 0.47f),
                new Vector2(0.08f, HiveBodyHeight + 0.51f),
                new Vector2(0f, HiveBodyHeight + 0.52f),
            };
            b.Lathe(Vector3.zero, roof, HiveSides + 2, band => band == 0 ? Palette.HiveDark : Palette.HiveRoof);

            // The door: a dark arch sunk into the front, in a wooden frame of two posts and a round top.
            const float doorWidth = 0.24f;
            const float doorTop = 0.5f;
            const float frameDepth = 0.03f;
            float front = -HiveRadius(0.35f);
            b.Ellipsoid(new Vector3(0f, 0.34f, front + 0.03f), new Vector3(doorWidth - 0.02f, 0.36f, 0.08f), Quaternion.identity, 1,
                _ => Palette.Door);
            b.Swatch = Palette.Wood;
            Vector3 FramePoint(float x, float y) => new Vector3(x, y, -Mathf.Sqrt(Mathf.Max(0f, HiveRadius(y) * HiveRadius(y) - x * x)) - frameDepth);
            const int archSegments = 6;
            Vector3 last = FramePoint(-doorWidth, 0.02f);
            Vector3 next = FramePoint(-doorWidth, doorTop);
            b.Stalk(last, next, 0.045f, 5);
            last = next;
            for (int k = 1; k <= archSegments; k++)
            {
                float angle = Mathf.PI * (1f - (float)k / archSegments);
                next = FramePoint(Mathf.Cos(angle) * doorWidth, doorTop + Mathf.Sin(angle) * doorWidth * 0.9f);
                b.Stalk(last, next, 0.045f, 5);
                b.Blob(next, Vector3.one * 0.045f, Quaternion.identity);
                last = next;
            }
            b.Stalk(last, FramePoint(doorWidth, 0.02f), 0.045f, 5);
            // The threshold board the bees land on.
            b.Stalk(new Vector3(-0.3f, 0.04f, front - 0.1f), new Vector3(0.3f, 0.04f, front - 0.1f), 0.04f, 4);

            // A drip of honey running down the front right from under the roof.
            Quaternion onSurface = Quaternion.LookRotation(new Vector3(0.7f, 0f, -0.7f));
            float driftRadius = HiveRadius(0.95f) * 0.72f;
            b.Ellipsoid(new Vector3(driftRadius, 0.95f, -driftRadius), new Vector3(0.08f, 0.15f, 0.05f), onSurface, 1, _ => Palette.Honey);
            driftRadius = HiveRadius(0.76f) * 0.72f;
            b.Ellipsoid(new Vector3(driftRadius, 0.76f, -driftRadius), Vector3.one * 0.05f, Quaternion.identity, 1, _ => Palette.Honey);

            entrance = new Vector3(0f, 0.4f, -1f);
            return b.ToMesh("Hive");
        }

        /// <summary>
        /// Butterfly body facing +Z: a slim dark body, a round head and two antennae, about
        /// 0.75 units long. The wings are separate meshes (<see cref="ButterflyWing"/>) so they can beat.
        /// </summary>
        public static Mesh ButterflyBody()
        {
            var b = new LowPolyBuilder(seed: 61);
            b.Swatch = Palette.Stripe;
            b.Ellipsoid(new Vector3(0f, 0f, -0.06f), new Vector3(0.07f, 0.07f, 0.3f), Quaternion.identity, 1, _ => Palette.Stripe);
            b.Blob(new Vector3(0f, 0.02f, 0.27f), Vector3.one * 0.09f, Quaternion.identity);
            foreach (float side in new[] { -1f, 1f })
            {
                var root = new Vector3(0.03f * side, 0.07f, 0.32f);
                Vector3 tip = root + new Vector3(0.1f * side, 0.16f, 0.2f);
                b.Stalk(root, tip, 0.012f, 4);
                b.Blob(tip, Vector3.one * 0.03f, Quaternion.identity);
            }
            return b.ToMesh("ButterflyBody");
        }

        /// <summary>
        /// One wing, hinged at the body's long axis (x = 0) and reaching out along +X for the right
        /// wing or -X for the left: a big front lobe, a smaller back lobe and pale spots on top.
        /// About 0.7 units out from the hinge.
        /// </summary>
        public static Mesh ButterflyWing(bool right)
        {
            float side = right ? 1f : -1f;
            var b = new LowPolyBuilder(seed: right ? 63 : 67);
            b.Swatch = Palette.ButterflyWing;
            b.Blob(new Vector3(0.36f * side, 0f, 0.12f), new Vector3(0.36f, 0.025f, 0.27f), Quaternion.Euler(0f, -22f * side, 0f));
            b.Blob(new Vector3(0.27f * side, -0.01f, -0.2f), new Vector3(0.25f, 0.025f, 0.2f), Quaternion.Euler(0f, 28f * side, 0f));
            b.Swatch = Palette.ButterflySpot;
            b.Blob(new Vector3(0.5f * side, 0.025f, 0.2f), new Vector3(0.09f, 0.012f, 0.07f), Quaternion.identity);
            b.Blob(new Vector3(0.3f * side, 0.02f, -0.24f), new Vector3(0.07f, 0.012f, 0.06f), Quaternion.identity);
            b.Swatch = Palette.Stripe;
            b.Blob(new Vector3(0.68f * side, 0.02f, 0.22f), new Vector3(0.05f, 0.012f, 0.05f), Quaternion.identity);
            return b.ToMesh(right ? "ButterflyWingRight" : "ButterflyWingLeft");
        }

        /// <summary>
        /// The Dewdrop: a faceted crystal drop, round below and drawn to a point on top, with a pale
        /// highlight facet. About 1 unit tall; it stands on y = 0. Rendered into the currency icon.
        /// </summary>
        public static Mesh Dewdrop()
        {
            var b = new LowPolyBuilder(seed: 71);
            var profile = new List<Vector2>
            {
                new Vector2(0f, 0f),
                new Vector2(0.2f, 0.03f),
                new Vector2(0.33f, 0.12f),
                new Vector2(0.39f, 0.26f),
                new Vector2(0.36f, 0.42f),
                new Vector2(0.25f, 0.62f),
                new Vector2(0.12f, 0.82f),
                new Vector2(0f, 1.02f),
            };
            // Few sides: big flat facets read as a cut stone. The upper shoulder catches the light.
            b.Lathe(Vector3.zero, profile, 8, band => band == 4 || band == 5 ? Palette.DewLight : Palette.Dew);
            b.Swatch = Palette.White;
            b.Blob(new Vector3(-0.16f, 0.5f, -0.22f), new Vector3(0.045f, 0.08f, 0.02f), Quaternion.Euler(0f, 35f, 25f));
            return b.ToMesh("Dewdrop");
        }

        /// <summary>
        /// The butterfly's Dewdrops pouch: a round burlap sack tied at the neck, a small crystal
        /// peeking out of it, hanging on a short thread. The origin is the top of the thread (where
        /// it meets the butterfly); the sack hangs below, about 0.55 units in all.
        /// </summary>
        public static Mesh DewPouch()
        {
            var b = new LowPolyBuilder(seed: 73);
            const float top = -0.14f;
            var sack = new List<Vector2>
            {
                new Vector2(0f, top - 0.3f),
                new Vector2(0.1f, top - 0.29f),
                new Vector2(0.16f, top - 0.24f),
                new Vector2(0.18f, top - 0.16f),
                new Vector2(0.15f, top - 0.08f),
                new Vector2(0.08f, top - 0.03f),
                new Vector2(0.06f, top - 0.01f),
                new Vector2(0.1f, top + 0.03f),
                new Vector2(0.07f, top + 0.05f),
                new Vector2(0f, top + 0.04f),
            };
            // The neck (bands 5 and 6) is the tie.
            b.Lathe(Vector3.zero, sack, 7, band => band == 5 || band == 6 ? Palette.Wood : Palette.Dirt);

            // Stuffed in the opening and leaning out, big enough to read from the game camera; the thread is tied beside it.
            var crystal = new List<Vector2>
            {
                new Vector2(0f, 0f),
                new Vector2(0.08f, 0.03f),
                new Vector2(0.1f, 0.09f),
                new Vector2(0.06f, 0.16f),
                new Vector2(0f, 0.22f),
            };
            b.Lathe(new Vector3(0.025f, top - 0.08f, 0f), crystal, 6, band => band == 2 ? Palette.DewLight : Palette.Dew,
                Quaternion.Euler(0f, 0f, -20f));

            b.Swatch = Palette.Stripe;
            b.Stalk(new Vector3(-0.06f, top + 0.04f, 0f), Vector3.zero, 0.009f, 4);
            return b.ToMesh("DewPouch", 1.3f);
        }

        /// <summary>
        /// A drop of honey for the store art: round below, drawn to a soft point on top, with a lit
        /// side and a white glint. About 1 unit tall, standing on y = 0.
        /// </summary>
        public static Mesh HoneyDrop()
        {
            var b = new LowPolyBuilder(seed: 79);
            var profile = new List<Vector2>();
            const int rings = 12;
            for (int k = 0; k <= rings; k++)
            {
                float t = (float)k / rings;
                // Round bottom half, then a curved taper to the tip.
                float radius = t < 0.45f
                    ? 0.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((0.45f - t) / 0.45f, 2f)))
                    : 0.4f * Mathf.Pow(1f - (t - 0.45f) / 0.55f, 1.6f);
                profile.Add(new Vector2(radius, t * 1.05f));
            }
            b.Lathe(Vector3.zero, profile, 14, band => band >= 4 && band <= 7 ? Palette.HoneyLight : Palette.Honey);
            b.Swatch = Palette.White;
            b.Blob(new Vector3(-0.17f, 0.52f, -0.3f), new Vector3(0.05f, 0.1f, 0.02f), Quaternion.Euler(0f, 30f, 20f));
            return b.ToMesh("HoneyDrop");
        }

        /// <summary>
        /// One honeycomb cell for the store art: a flat hexagon with a raised rim and a sunken middle,
        /// its face toward -Z, about 2 units across the corners.
        /// </summary>
        public static Mesh Honeycomb()
        {
            var b = new LowPolyBuilder(seed: 83);
            var profile = new List<Vector2>
            {
                new Vector2(0f, -0.12f),
                new Vector2(1f, -0.12f),
                new Vector2(1f, 0.04f),
                new Vector2(0.92f, 0.04f),
                new Vector2(0.84f, -0.02f),
                new Vector2(0.66f, -0.02f),
                new Vector2(0.62f, -0.06f),
                new Vector2(0f, -0.06f),
            };
            // A six-sided lathe is a hexagon; turned so its face looks at -Z and a corner points up.
            b.Lathe(Vector3.zero, profile, 6, band => band >= 5 ? Palette.CombDeep : Palette.Comb,
                Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 30f, 0f));
            return b.ToMesh("Honeycomb");
        }

        const float BodyRadius = 0.39f;
        const float BodyHalfLength = 0.54f;
        /// <summary>How much fuller the head end is than the tail end of the body.</summary>
        const float HeadBulge = 0.12f;
        const int BodySegments = 14;

        /// <summary>
        /// Body bands (tail to face, 14 of them) drawn dark: the tail tip and two stripes behind
        /// the middle, leaving the front half for the face.
        /// </summary>
        static bool IsStripe(int band) => band == 0 || band == 3 || band == 4 || band == 7 || band == 8;

        const float HiveBodyHeight = 1.05f;
        const int HiveBodyRings = 7;
        const int HiveSides = 12;

        /// <summary>Radius of the pot at height <paramref name="y"/>: a barrel, widest at the middle.</summary>
        static float HiveRadius(float y) => 0.76f * (0.8f + 0.2f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(y / (HiveBodyHeight + 0.05f))));
    }
}
