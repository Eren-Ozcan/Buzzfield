using System.Collections.Generic;
using Buzzfield.Ads;
using Buzzfield.Bees;
using Buzzfield.Economy;
using Buzzfield.Flowers;
using Buzzfield.Game;
using Buzzfield.UI;
using Buzzfield.Upgrades;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Buzzfield.Editor
{
    /// <summary>
    /// Menu "Buzzfield > Create Default Data": materials, placeholder prefabs and every
    /// ScriptableObject with starting balance. Existing assets are never overwritten, so
    /// tuned values survive a re-run; delete an asset to regenerate it.
    ///
    /// Balance, checked with the balance report bot (BalanceReportTests):
    /// - One Worker round trip to the nearest Daisy is ~4.5 s for 2 nectar = ~0.45 honey/s,
    ///   so Add Bee at 4 honey is affordable within ~10 s.
    /// - Forager evolve at 100 honey (plus 3 Workers) lands around minute 3.
    /// - Bloom follows collected nectar and sprouts wake one per bloom: garden 1 blooms
    ///   fully in ~9 min and its 2K move follows within a minute; garden 2 takes ~17 min,
    ///   garden 3 ~19 min, and each loop after that ~16-17 min as the Queen grows.
    /// - The bot shakes every flower the moment it has pollen again: 2.5 s of bee income per
    ///   10 s sweep (+25% honey) with 40% of that nectar going to bloom.
    /// - The bot claims every goal (30-150 s of income each): the first eight land within ~4 min,
    ///   and the timings above hold with them (garden 1 move at 8:51, garden 2 16:30, garden 3 19 min).
    /// - From garden 2 the bot takes the free Bumblebee and spends its Dewdrops on rare bee levels:
    ///   garden 2 then takes ~16 min and garden 3 ~18 min (garden 1 unchanged at 8:55).
    /// </summary>
    public static partial class DefaultDataCreator
    {
        const string Data = EditorAssets.DataRoot;

        [MenuItem("Buzzfield/Create Default Data", priority = 0)]
        public static void CreateAll()
        {
            TmpResources.EnsureImported();
            ProjectSetup.Apply();

            Materials materials = CreateMaterials();
            RefreshPaletteMeshes();
            CreateBees(materials);
            var flowers = CreateFlowerTypes(materials);
            CreateRareBees(materials, flowers);
            var hive = CreateHivePrefab(materials);
            var ground = CreateGroundPrefab(materials);
            var gardens = CreateGardens(flowers, hive, ground);
            CreateDecor(materials, gardens);
            CreateScenery(materials, gardens);
            CreatePostProfile();
            CreateBloom(materials);
            CreatePollen(materials);
            CreateVisitors(materials);
            CreateDew(materials);
            CreateGoals();
            CreateSound();
            CreateFeel();

            CreateEconomy(gardens);
            CreateUpgrades();
            CreateMonetization();
            EditorAssets.LoadOrCreate<GameSettings>($"{Data}/Settings/GameSettings.asset", _ => { });
            EditorAssets.LoadOrCreate<UiFeedbackSettings>($"{Data}/Settings/UiFeedbackSettings.asset", _ => { });

            AssetDatabase.SaveAssets();
            Debug.Log("Buzzfield default data ready. Next: Buzzfield > Build Greybox Scene.");
        }

        struct Materials
        {
            public Material Ground, GroundSurface, Stem, MergeFlash, BloomParticle;
            /// <summary>Bees and hive: one Simple Lit material on the palette texture.</summary>
            public Material PaletteMaterial;
            public Material Daisy, Lavender, Orchid;
            public Material Grass, Bush, Stone;
        }

        static readonly Color DaisyColor = new Color(1f, 0.95f, 0.55f);
        static readonly Color LavenderColor = new Color(0.62f, 0.45f, 0.9f);
        static readonly Color OrchidColor = new Color(0.95f, 0.4f, 0.7f);
        static readonly Color TulipColor = new Color(0.9f, 0.2f, 0.23f);
        static readonly Color PoppyColor = new Color(0.93f, 0.33f, 0.18f);
        static readonly Color SunflowerColor = new Color(1f, 0.79f, 0.16f);

        static Materials CreateMaterials() => new Materials
        {
            Ground = EditorAssets.LoadOrCreateMaterial("Ground", new Color(0.55f, 0.6f, 0.5f)),
            // White: the runtime tile texture carries the colour.
            GroundSurface = EditorAssets.LoadOrCreateMaterial("GroundSurface", Color.white),
            Stem = EditorAssets.LoadOrCreateMaterial("FlowerStem", new Color(0.3f, 0.6f, 0.25f)),
            MergeFlash = EditorAssets.LoadOrCreateMaterial("MergeFlash", new Color(1f, 0.97f, 0.75f), "Universal Render Pipeline/Unlit"),
            // White: each burst tints its particles through the start colour.
            BloomParticle = EditorAssets.LoadOrCreateMaterial("BloomParticle", Color.white, "Universal Render Pipeline/Particles/Unlit"),
            PaletteMaterial = Palette.Material(),
            Daisy = EditorAssets.LoadOrCreateMaterial("FlowerDaisy", DaisyColor),
            Lavender = EditorAssets.LoadOrCreateMaterial("FlowerLavender", LavenderColor),
            Orchid = EditorAssets.LoadOrCreateMaterial("FlowerOrchid", OrchidColor),
            // Darker than the bloomed ground, so tufts still read on a green garden.
            Grass = EditorAssets.LoadOrCreateMaterial("DecorGrass", new Color(0.3f, 0.55f, 0.22f)),
            Bush = EditorAssets.LoadOrCreateMaterial("DecorBush", new Color(0.26f, 0.5f, 0.24f)),
            Stone = EditorAssets.LoadOrCreateMaterial("DecorStone", new Color(0.64f, 0.63f, 0.6f)),
        };

        // ---- Bees ----

        static void CreateBees(Materials m)
        {
            BeeTier worker = CreateTier("Worker", m.PaletteMaterial, Palette.Worker, Palette.Wing, pollenBaskets: false, speed: 2.5f, capacity: 2f, collect: 1f, scale: 0.35f, evolveCost: 0);
            // Forager: 3x capacity and faster, so one Forager beats the three Workers it costs (~+30%).
            BeeTier forager = CreateTier("Forager", m.PaletteMaterial, Palette.Forager, Palette.Wing, pollenBaskets: true, speed: 3.5f, capacity: 6f, collect: 0.8f, scale: 0.42f, evolveCost: 100);
            // Golden: pays off on Lavender and Orchid loads; out of reach in garden 1, whose 2K move comes first.
            BeeTier golden = CreateTier("Golden", m.PaletteMaterial, Palette.Golden, Palette.GoldenWing, pollenBaskets: false, speed: 5f, capacity: 16f, collect: 0.6f, scale: 0.5f, evolveCost: 2500);

            GameObject flash = EditorAssets.LoadOrCreatePrefab("MergeFlash", () =>
            {
                var root = new GameObject("MergeFlash");
                EditorAssets.Primitive(PrimitiveType.Sphere, "Glow", root.transform, Vector3.zero, Vector3.one, m.MergeFlash);
                return root;
            });

            BeeSettings settings = EditorAssets.LoadOrCreate<BeeSettings>($"{Data}/Bees/BeeSettings.asset", s =>
            {
                EditorAssets.SetList(s, "tiers", worker, forager, golden);
                EditorAssets.Set(s, ("maxBees", 150), ("startingBees", 1));
            });
            // Added in Phase 2; filled on older data too.
            EditorAssets.SetIfMissing(settings, "mergeFlashPrefab", flash);

            // Only ever emitted into by BeeManager: it loops with no emission of its own.
            ParticleSystem sparkle = CreateParticlePrefab("HoneySparkle", m.BloomParticle, ps =>
            {
                ParticleSystem.MainModule main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.95f, 0.6f));
                main.gravityModifier = -0.15f;
                main.maxParticles = 200;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 0f;

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.1f;
            });
            EditorAssets.SetIfMissing(settings, "depositSparklePrefab", sparkle);
        }

        static BeeTier CreateTier(string name, Material palette, int body, int wing, bool pollenBaskets, float speed, float capacity, float collect, float scale, double evolveCost)
        {
            GameObject prefab = EditorAssets.LoadOrCreatePrefab($"Bee_{name}", () =>
            {
                var root = new GameObject($"Bee_{name}");
                Mesh mesh = EditorAssets.SaveMesh(CharacterModels.Bee($"Bee_{name}", body, wing, pollenBaskets));
                // One renderer: BeeManager treats the first renderer as the body for material overrides.
                // No shadow: 150 bees in the shadow pass cost too much on a phone.
                EditorAssets.MeshObject("Body", root.transform, mesh, palette, castShadows: false);
                return root;
            });

            BeeTier tier = EditorAssets.LoadOrCreate<BeeTier>($"{Data}/Bees/Tier_{name}.asset", t => EditorAssets.Set(t,
                ("speed", speed), ("capacity", capacity), ("collectDuration", collect),
                ("scale", scale), ("prefab", prefab), ("evolveCost", evolveCost)));
            // The modelled bees replaced the sphere placeholders after the first data; filled on older data too.
            EditorAssets.SetIfMissing(tier, "prefab", prefab);
            return tier;
        }

        // ---- Flowers ----

        internal struct FlowerTypes
        {
            public FlowerType Daisy, Lavender, Orchid, Tulip, Poppy, Sunflower;
        }

        internal static FlowerTypes LoadFlowerTypes() => new FlowerTypes
        {
            Daisy = AssetDatabase.LoadAssetAtPath<FlowerType>($"{Data}/Flowers/Flower_Daisy.asset"),
            Lavender = AssetDatabase.LoadAssetAtPath<FlowerType>($"{Data}/Flowers/Flower_Lavender.asset"),
            Orchid = AssetDatabase.LoadAssetAtPath<FlowerType>($"{Data}/Flowers/Flower_Orchid.asset"),
            Tulip = AssetDatabase.LoadAssetAtPath<FlowerType>($"{Data}/Flowers/Flower_Tulip.asset"),
            Poppy = AssetDatabase.LoadAssetAtPath<FlowerType>($"{Data}/Flowers/Flower_Poppy.asset"),
            Sunflower = AssetDatabase.LoadAssetAtPath<FlowerType>($"{Data}/Flowers/Flower_Sunflower.asset"),
        };

        /// <summary>Patches are built at a comfortable size, then scaled up to read from the camera.</summary>
        const float PatchScale = 1.4f;

        enum PatchShape
        {
            Daisy,
            Lavender,
            Orchid,
            Tulip,
            Poppy,
            Sunflower,
        }

        static FlowerTypes CreateFlowerTypes(Materials m) => new FlowerTypes
        {
            // Nectar to bloom over regen is the fastest a flower can bloom: ~2 min for a Daisy,
            // ~6 min for a Lavender and ~12 min for an Orchid. Full flowers hold a Golden-sized load.
            // Daisy: cheap and quick to refill; the whole first garden starts on these.
            Daisy = CreateFlowerType("Daisy", PatchShape.Daisy, m.PaletteMaterial, DaisyColor, maxNectar: 12f, regen: 0.6f, value: 1f, maxBees: 2, nectarToBloom: 70f),
            // Lavender: 3x value, sprouts in garden 1 and is common from garden 2.
            Lavender = CreateFlowerType("Lavender", PatchShape.Lavender, m.PaletteMaterial, LavenderColor, maxNectar: 20f, regen: 0.5f, value: 3f, maxBees: 3, nectarToBloom: 170f),
            // Orchid: slow refill, 8x value; the late-garden earner.
            Orchid = CreateFlowerType("Orchid", PatchShape.Orchid, m.PaletteMaterial, OrchidColor, maxNectar: 32f, regen: 0.35f, value: 8f, maxBees: 3, nectarToBloom: 250f),
            // Tulip: arrives with garden 4; 20x value, ~16 min to bloom.
            Tulip = CreateFlowerType("Tulip", PatchShape.Tulip, m.PaletteMaterial, TulipColor, maxNectar: 44f, regen: 0.3f, value: 20f, maxBees: 3, nectarToBloom: 300f),
            // Poppy: arrives with garden 5; 50x value, ~22 min to bloom.
            Poppy = CreateFlowerType("Poppy", PatchShape.Poppy, m.PaletteMaterial, PoppyColor, maxNectar: 58f, regen: 0.26f, value: 50f, maxBees: 4, nectarToBloom: 350f),
            // Sunflower: arrives with garden 6; 120x value, ~30 min to bloom.
            Sunflower = CreateFlowerType("Sunflower", PatchShape.Sunflower, m.PaletteMaterial, SunflowerColor, maxNectar: 80f, regen: 0.22f, value: 120f, maxBees: 4, nectarToBloom: 400f),
        };

        static FlowerModels.Look[] Looks(PatchShape shape) => shape switch
        {
            PatchShape.Daisy => FlowerModels.DaisyLooks,
            PatchShape.Lavender => FlowerModels.LavenderLooks,
            PatchShape.Orchid => FlowerModels.OrchidLooks,
            PatchShape.Tulip => FlowerModels.TulipLooks,
            PatchShape.Poppy => FlowerModels.PoppyLooks,
            _ => FlowerModels.SunflowerLooks,
        };

        static FlowerType CreateFlowerType(string name, PatchShape shape, Material palette, Color bloomed, float maxNectar, float regen, float value, int maxBees, float nectarToBloom)
        {
            FlowerModels.Look[] looks = Looks(shape);
            var patches = new object[looks.Length];
            for (int i = 0; i < looks.Length; i++)
                patches[i] = CreateFlowerPatch(name, shape, looks[i], palette);
            var patch = (FlowerView)patches[0];
            FlowerType type = EditorAssets.LoadOrCreate<FlowerType>($"{Data}/Flowers/Flower_{name}.asset", t => EditorAssets.Set(t,
                ("maxNectar", maxNectar), ("regenPerSecond", regen), ("nectarValue", value),
                ("maxBeesTargeting", maxBees), ("nectarToBloom", nectarToBloom), ("bloomedColor", bloomed),
                ("prefab", patch)));
            // Patches replaced the single placeholder flower after the first data; filled on older data too.
            EditorAssets.SetIfMissing(type, "prefab", patch);
            // The looks came later; set on every run, so a new look reaches older data.
            EditorAssets.SetList(type, "variants", patches);
            EditorUtility.SetDirty(type);
            return type;
        }

        /// <summary>Set to rebuild the flower patches in place on the next Create Default Data (after a model change).</summary>
        static bool RebuildFlowers => System.Environment.GetEnvironmentVariable("BZ_REBUILD_FLOWERS") == "1";

        /// <summary>
        /// A patch of several flowers of one kind in one look (<see cref="FlowerModels"/>): one mesh for
        /// the stems and leaves, one for the heads (the part the bloom tints), both on the palette
        /// material, and the nectar point just above the tallest head. Patches on another material or
        /// an older palette layout are rebuilt in place, so every reference to them stays.
        /// </summary>
        static FlowerView CreateFlowerPatch(string kind, PatchShape shape, FlowerModels.Look look, Material palette)
        {
            string name = string.IsNullOrEmpty(look.Name) ? kind : $"{kind}_{look.Name}";
            GameObject prefab = EditorAssets.LoadOrCreatePrefab($"FlowerPatch_{name}", () =>
            {
                var root = new GameObject($"FlowerPatch_{name}");
                BuildFlowerPatch(root, name, shape, look, palette);
                return root;
            });
            var heads = prefab.transform.Find("Heads")?.GetComponent<MeshFilter>();
            bool stale = heads != null && (heads.GetComponent<Renderer>().sharedMaterial != palette
                || heads.sharedMesh == null || !Palette.FitsLayout(heads.sharedMesh));
            if (stale || RebuildFlowers)
            {
                string path = AssetDatabase.GetAssetPath(prefab);
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                BuildFlowerPatch(contents, name, shape, look, palette);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Debug.Log($"Rebuilt FlowerPatch_{name}");
            }
            return prefab.GetComponent<FlowerView>();
        }

        /// <summary>Fills <paramref name="root"/> with the patch's greens, heads, nectar point and view (reusing any it has).</summary>
        static void BuildFlowerPatch(GameObject root, string name, PatchShape shape, FlowerModels.Look look, Material palette)
        {
            var greens = new LowPolyBuilder(seed: 11 + (int)shape);
            var heads = new LowPolyBuilder(seed: 23 + (int)shape);
            // A soft shadow under the patch, so it stands in the grass rather than on it.
            DecorModels.Shadow(greens, Vector3.zero, 0.34f);
            float top = shape switch
            {
                PatchShape.Daisy => FlowerModels.Daisy(greens, heads, look),
                PatchShape.Lavender => FlowerModels.Lavender(greens, heads, look),
                PatchShape.Orchid => FlowerModels.Orchid(greens, heads, look),
                PatchShape.Tulip => FlowerModels.Tulip(greens, heads, look),
                PatchShape.Poppy => FlowerModels.Poppy(greens, heads, look),
                _ => FlowerModels.Sunflower(greens, heads, look),
            };
            Mesh greenMesh = EditorAssets.SaveMesh(greens.ToMesh($"FlowerPatch_{name}_Greens", PatchScale));
            Mesh headMesh = EditorAssets.SaveMesh(heads.ToMesh($"FlowerPatch_{name}_Heads", PatchScale));

            GameObject greenObject = root.transform.Find("Greens")?.gameObject ?? EditorAssets.MeshObject("Greens", root.transform, greenMesh, palette);
            GameObject headObject = root.transform.Find("Heads")?.gameObject ?? EditorAssets.MeshObject("Heads", root.transform, headMesh, palette);
            greenObject.GetComponent<MeshFilter>().sharedMesh = greenMesh;
            greenObject.GetComponent<MeshRenderer>().sharedMaterial = palette;
            headObject.GetComponent<MeshFilter>().sharedMesh = headMesh;
            headObject.GetComponent<MeshRenderer>().sharedMaterial = palette;

            Transform nectarPoint = root.transform.Find("NectarPoint");
            if (nectarPoint == null)
            {
                nectarPoint = new GameObject("NectarPoint").transform;
                nectarPoint.SetParent(root.transform, false);
            }
            nectarPoint.localPosition = new Vector3(0f, top * PatchScale + 0.1f, 0f);

            var view = root.GetComponent<FlowerView>();
            if (view == null)
                view = root.AddComponent<FlowerView>();
            EditorAssets.Set(view, ("nectarPoint", nectarPoint), ("headRenderer", headObject.GetComponent<Renderer>()));
        }

        static HiveView CreateHivePrefab(Materials m)
        {
            GameObject prefab = EditorAssets.LoadOrCreatePrefab("Hive", () =>
            {
                var root = new GameObject("Hive");
                // The door faces the camera (-Z), so deposits read clearly.
                Mesh mesh = EditorAssets.SaveMesh(CharacterModels.Hive(out Vector3 entrancePoint));
                EditorAssets.MeshObject("Body", root.transform, mesh, m.PaletteMaterial);
                var entrance = new GameObject("Entrance").transform;
                entrance.SetParent(root.transform, false);
                entrance.localPosition = entrancePoint;

                var view = root.AddComponent<HiveView>();
                EditorAssets.Set(view, ("entrance", entrance));
                return root;
            });
            return prefab.GetComponent<HiveView>();
        }

        static GroundView CreateGroundPrefab(Materials m)
        {
            GameObject prefab = EditorAssets.LoadOrCreatePrefab("GardenGround", () =>
            {
                // 1x1 footprint: GardenSpawner scales the root to the garden size.
                var root = new GameObject("GardenGround");
                EditorAssets.Primitive(PrimitiveType.Cube, "Slab", root.transform, new Vector3(0f, -0.1f, 0f), new Vector3(1f, 0.2f, 1f), m.Ground);
                // Quad lying flat just above the slab: UV u runs along +X, v along +Z, as GroundView expects.
                GameObject surface = EditorAssets.Primitive(PrimitiveType.Quad, "Surface", root.transform, new Vector3(0f, 0.002f, 0f), Vector3.one, m.GroundSurface);
                surface.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var view = root.AddComponent<GroundView>();
                EditorAssets.Set(view, ("surface", surface.GetComponent<Renderer>()));
                return root;
            });
            return prefab.GetComponent<GroundView>();
        }

        // ---- Scenery and post-processing ----

        /// <summary>The land around the gardens: one mesh on the palette material, tinted by SceneryView.</summary>
        static void CreateScenery(Materials m, List<GardenConfig> gardens)
        {
            GameObject prefab = EditorAssets.LoadOrCreatePrefab("Scenery", () =>
            {
                var root = new GameObject("Scenery");
                Mesh mesh = EditorAssets.SaveMesh(SceneryModels.Scenery(seed: 7));
                // Its shadows are baked into the mesh: a real-time pass over this much land is too slow on a phone.
                GameObject land = EditorAssets.MeshObject("Land", root.transform, mesh, m.PaletteMaterial, castShadows: false);
                var view = root.AddComponent<SceneryView>();
                EditorAssets.Set(view, ("tinted", new Object[] { land.GetComponent<Renderer>() }));
                return root;
            });
            // Land built before the garden ground ran past the screen ends too close; rebuilt in place.
            var land = AssetDatabase.LoadAssetAtPath<Mesh>($"{EditorAssets.MeshRoot}/Scenery.asset");
            if (land != null && land.bounds.max.x < SceneryModels.MaxX - SceneryModels.Cell)
            {
                EditorAssets.SaveMesh(SceneryModels.Scenery(seed: 7));
                Debug.Log("Rebuilt Scenery for the larger garden ground");
            }
            var scenery = prefab.GetComponent<SceneryView>();
            foreach (GardenConfig garden in gardens)
                EditorAssets.SetIfMissing(garden, "scenery", scenery);
        }

        /// <summary>Warm, slightly richer colours and a soft vignette; cheap enough for phones.</summary>
        static void CreatePostProfile()
        {
            string path = $"{Data}/Settings/GardenPost.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null)
                return;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var colour = profile.Add<ColorAdjustments>(true);
            colour.postExposure.Override(0.05f);
            colour.contrast.Override(8f);
            colour.saturation.Override(6f);
            var white = profile.Add<WhiteBalance>(true);
            white.temperature.Override(5f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.22f, 0.13f, 0.05f));
            // Volume components live inside the profile asset.
            foreach (VolumeComponent component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            Debug.Log($"Created {path}");
        }

        // ---- Garden decor ----

        static void CreateDecor(Materials m, List<GardenConfig> gardens)
        {
            GameObject grass = DecorPrefab("GrassTuft", m.Grass, 31, b =>
            {
                const int blades = 7;
                for (int i = 0; i < blades; i++)
                {
                    float angle = i * Mathf.PI * 2f / blades + b.Range(-0.3f, 0.3f);
                    var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 tip = direction * b.Range(0.1f, 0.2f) + Vector3.up * b.Range(0.16f, 0.3f);
                    b.Blade(direction * b.Range(0.02f, 0.07f), tip, 0.07f);
                }
            });
            GameObject bush = DecorPrefab("Bush", m.Bush, 37, b =>
            {
                b.Blob(new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.36f, 0.5f), Quaternion.identity, 0.12f);
                b.Blob(new Vector3(0.38f, 0.22f, 0.12f), new Vector3(0.32f, 0.26f, 0.32f), Quaternion.Euler(0f, 40f, 0f), 0.12f);
                b.Blob(new Vector3(-0.32f, 0.2f, -0.14f), new Vector3(0.34f, 0.25f, 0.34f), Quaternion.Euler(0f, 75f, 0f), 0.12f);
            });
            GameObject stone = DecorPrefab("Stone", m.Stone, 41, b =>
                b.Blob(new Vector3(0f, 0.05f, 0f), new Vector3(0.26f, 0.15f, 0.2f), Quaternion.Euler(0f, 20f, 0f), 0.18f));

            Material palette = m.PaletteMaterial;
            GameObject clover = DecorPrefab("Clover", palette, 51, DecorModels.Clover);
            GameObject tallGrass = DecorPrefab("TallGrass", palette, 53, DecorModels.TallGrass);
            GameObject fern = DecorPrefab("Fern", palette, 57, DecorModels.Fern);
            GameObject flowerBush = DecorPrefab("FlowerBush", palette, 59, DecorModels.FlowerBush);
            GameObject mushrooms = DecorPrefab("Mushrooms", palette, 61, DecorModels.Mushrooms);
            GameObject log = DecorPrefab("Log", palette, 67, DecorModels.Log);
            GameObject clearing = DecorPrefab("HiveClearing", palette, 71, DecorModels.HiveClearing);

            object[] scatters =
            {
                // A thick lawn: grass and clover clumps over the whole ground, open patches between them.
                Scatter(grass, 1500, new Vector2(0.8f, 1.35f), clearance: 0.5f, spacing: 0.26f, DecorPlacement.Inside, tinted: true,
                    clusterSize: 18, clusterRadius: 1.6f, perFlower: 3f),
                Scatter(clover, 420, new Vector2(0.8f, 1.3f), clearance: 0.45f, spacing: 0.3f, DecorPlacement.Inside, tinted: true,
                    clusterSize: 9, clusterRadius: 1f, perFlower: 1f),
                // The middle layer between lawn and flowers: tall grass among the flowers, ferns and
                // flowering bushes around the play area, a few dark bushes for depth.
                Scatter(tallGrass, 110, new Vector2(0.8f, 1.2f), clearance: 0.7f, spacing: 0.4f, DecorPlacement.Inside, tinted: true,
                    clusterSize: 4, clusterRadius: 0.7f, perFlower: 0.5f),
                Scatter(flowerBush, 26, new Vector2(0.7f, 1.25f), clearance: 1f, spacing: 0.9f, DecorPlacement.Border, tinted: true,
                    clusterSize: 3, clusterRadius: 1f, perFlower: 0.06f),
                Scatter(fern, 26, new Vector2(0.8f, 1.2f), clearance: 0.9f, spacing: 0.7f, DecorPlacement.Border, tinted: true,
                    clusterSize: 3, clusterRadius: 0.9f, perFlower: 0.06f),
                Scatter(bush, 12, new Vector2(0.6f, 1.2f), clearance: 1f, spacing: 0.9f, DecorPlacement.Border, tinted: true,
                    clusterSize: 2, clusterRadius: 0.8f),
                // Things for the eye to find.
                Scatter(stone, 22, new Vector2(0.6f, 1.3f), clearance: 0.8f, spacing: 0.45f, DecorPlacement.Inside, tinted: false,
                    clusterSize: 3, clusterRadius: 0.7f),
                Scatter(mushrooms, 14, new Vector2(0.8f, 1.2f), clearance: 0.7f, spacing: 1.5f, DecorPlacement.Inside, tinted: false,
                    clusterSize: 2, clusterRadius: 0.5f, perFlower: 0.03f),
                Scatter(log, 4, new Vector2(0.9f, 1.15f), clearance: 1.3f, spacing: 5f, DecorPlacement.Border, tinted: false,
                    clusterSize: 1, clusterRadius: 0f),
            };
            GardenDecor decor = EditorAssets.LoadOrCreate<GardenDecor>($"{Data}/Gardens/GardenDecor.asset", d =>
                EditorAssets.SetList(d, "scatters", scatters));
            // The undergrowth and set pieces came later; older data gets the whole list and the clearing.
            if (decor.Scatters.Count != scatters.Length || decor.HiveBase == null || decor.Scatters[0].perFlower <= 0f)
            {
                EditorAssets.SetList(decor, "scatters", scatters);
                EditorAssets.Set(decor, ("hiveBase", clearing));
                EditorUtility.SetDirty(decor);
            }

            for (int i = 0; i < gardens.Count; i++)
            {
                if (gardens[i].Decor != null)
                    continue;
                // Decor came after the first gardens; filled on older data too, each garden with its own seed.
                EditorAssets.Set(gardens[i], ("decor", decor), ("decorSeed", i + 1));
                EditorUtility.SetDirty(gardens[i]);
            }
        }

        static (string, object)[] Scatter(GameObject prefab, int count, Vector2 scale, float clearance, float spacing, DecorPlacement placement, bool tinted,
            int clusterSize, float clusterRadius, float perFlower = 0f) => new (string, object)[]
        {
            ("prefab", prefab), ("count", count), ("scaleRange", scale), ("clearance", clearance),
            ("spacing", spacing), ("placement", placement), ("tinted", tinted),
            ("clusterSize", clusterSize), ("clusterRadius", clusterRadius), ("perFlower", perFlower),
        };

        /// <summary>Decor piece prefab: one low-poly mesh, one material.</summary>
        static GameObject DecorPrefab(string name, Material material, int seed, System.Action<LowPolyBuilder> build) =>
            EditorAssets.LoadOrCreatePrefab(name, () =>
            {
                var builder = new LowPolyBuilder(seed);
                build(builder);
                Mesh mesh = EditorAssets.SaveMesh(builder.ToMesh(name));
                var root = new GameObject(name);
                EditorAssets.MeshObject("Mesh", root.transform, mesh, material);
                return root;
            });

        // ---- Bloom ----

        static void CreateBloom(Materials m)
        {
            ParticleSystem burst = CreateParticlePrefab("BloomBurst", m.BloomParticle, ps =>
            {
                ParticleSystem.MainModule main = ps.main;
                main.duration = 1f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                main.gravityModifier = 0.6f;
                main.maxParticles = 40;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.15f;
            });

            ParticleSystem confetti = CreateParticlePrefab("GardenConfetti", m.BloomParticle, ps =>
            {
                ParticleSystem.MainModule main = ps.main;
                main.duration = 2f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = 0.25f;
                main.maxParticles = 220;
                var colors = new Gradient();
                colors.SetKeys(
                    new[]
                    {
                        new GradientColorKey(DaisyColor, 0f), new GradientColorKey(LavenderColor, 0.33f),
                        new GradientColorKey(OrchidColor, 0.66f), new GradientColorKey(new Color(0.45f, 0.85f, 0.4f), 1f),
                    },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90), new ParticleSystem.Burst(0.4f, 90) });

                // GardenBloomManager sizes the box to the garden.
                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;

                ParticleSystem.RotationOverLifetimeModule rotation = ps.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            });

            BloomSettings settings = EditorAssets.LoadOrCreate<BloomSettings>($"{Data}/Flowers/BloomSettings.asset", _ => { });
            EditorAssets.SetIfMissing(settings, "bloomBurstPrefab", burst);
            EditorAssets.SetIfMissing(settings, "confettiPrefab", confetti);
        }

        // ---- Pollen ----

        static void CreatePollen(Materials m)
        {
            var pollen = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.25f), new Color(1f, 0.97f, 0.65f));

            // Only ever emitted into by PollenShaker: both loop with no emission of their own.
            ParticleSystem puff = CreateParticlePrefab("PollenPuff", m.BloomParticle, ps =>
            {
                ParticleSystem.MainModule main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
                main.startColor = pollen;
                main.gravityModifier = 0.15f;
                main.maxParticles = 400;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 0f;

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.3f;
            });

            ParticleSystem mote = CreateParticlePrefab("PollenMote", m.BloomParticle, ps =>
            {
                ParticleSystem.MainModule main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.13f);
                main.startColor = pollen;
                // Motes drift up out of the flowers.
                main.gravityModifier = -0.05f;
                main.maxParticles = 200;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 0f;

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.3f;
            });

            PollenSettings settings = EditorAssets.LoadOrCreate<PollenSettings>($"{Data}/Flowers/PollenSettings.asset", _ => { });
            EditorAssets.SetIfMissing(settings, "puffPrefab", puff);
            EditorAssets.SetIfMissing(settings, "motePrefab", mote);
            EditorAssets.SetIfMissing(settings, "trailPrefab", CreateSwipeTrail(m));
        }

        /// <summary>One-shot particle prefab: no play on awake, world space, particles shrink out.</summary>
        static ParticleSystem CreateParticlePrefab(string name, Material material, System.Action<ParticleSystem> setup)
        {
            GameObject prefab = EditorAssets.LoadOrCreatePrefab(name, () =>
            {
                var root = new GameObject(name);
                var ps = root.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                ParticleSystem.MainModule main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

                setup(ps);

                var renderer = root.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return root;
            });
            return prefab.GetComponent<ParticleSystem>();
        }

        // ---- Gardens ----

        static List<GardenConfig> CreateGardens(FlowerTypes f, HiveView hive, GroundView ground)
        {
            var gardens = new List<GardenConfig>();
            for (int n = 1; n <= GardenSpecs.Length; n++)
            {
                GardenSpec spec = GardenSpecs[n - 1];
                gardens.Add(CreateGarden($"Garden_{n:00}", Layout(f, n), spec.ValueMultiplier, spec.MoveCost, n, hive, ground));
            }
            return gardens;
        }

        readonly struct GardenSpec
        {
            public readonly int Total, Active;
            public readonly float ValueMultiplier;
            public readonly double MoveCost;

            public GardenSpec(int total, int active, float valueMultiplier, double moveCost)
            {
                Total = total;
                Active = active;
                ValueMultiplier = valueMultiplier;
                MoveCost = moveCost;
            }
        }

        /// <summary>
        /// The authored gardens: each a little more crowded, and from garden 4 on each brings a new
        /// kind (Tulip, Poppy, Sunflower). Move costs sit just under the honey a full bloom brings in,
        /// so bloom stays the gate. After the last one, every Queen move adds flowers (PrestigeSettings).
        /// </summary>
        static readonly GardenSpec[] GardenSpecs =
        {
            new GardenSpec(16, 6, 1f, 2_000),
            new GardenSpec(24, 8, 3f, 50_000),
            new GardenSpec(32, 10, 9f, 500_000),
            new GardenSpec(64, 12, 20f, 8_000_000),
            new GardenSpec(120, 14, 45f, 150_000_000),
            new GardenSpec(200, 16, 100f, 3_000_000_000),
        };

        static GardenConfig CreateGarden(string name, List<(Vector2 position, FlowerType type, bool active)> slots, float valueMultiplier, double moveCost, int seed, HiveView hive, GroundView ground)
        {
            GardenConfig garden = EditorAssets.LoadOrCreate<GardenConfig>($"{Data}/Gardens/{name}.asset", g =>
            {
                EditorAssets.Set(g,
                    ("viewSize", ViewSize), ("groundSize", new Vector2(32f, 48f)), ("tileGrid", new Vector2Int(32, 48)),
                    ("hivePosition", HivePosition), ("gardenValueMultiplier", valueMultiplier),
                    ("moveHoneyCost", moveCost), ("hivePrefab", hive), ("groundView", ground), ("decorSeed", seed),
                    ("flowerScale", GardenLayout.CrowdScale(slots.Count, ViewSize, FullSizeRoom, MinFlowerScale)));
                SetSlots(g, slots);
            });
            // Phase 3 replaced the plain ground prefab with the tiled one; filled on older data too.
            EditorAssets.SetIfMissing(garden, "groundView", ground);
            // So did the modelled hive with the primitive one.
            EditorAssets.SetIfMissing(garden, "hivePrefab", hive);
            return garden;
        }

        static void SetSlots(GardenConfig garden, List<(Vector2 position, FlowerType type, bool active)> slots)
        {
            var elements = new object[slots.Count];
            for (int i = 0; i < slots.Count; i++)
                elements[i] = new (string, object)[]
                {
                    ("position", slots[i].position), ("type", slots[i].type), ("startsActive", slots[i].active),
                };
            EditorAssets.SetList(garden, "slots", elements);
        }

        /// <summary>Room (world units) a flower patch has at full size; crowded gardens draw them smaller.</summary>
        internal const float FullSizeRoom = 1.8f;
        internal const float MinFlowerScale = 0.5f;

        /// <summary>Kinds and shares of each default garden (1-based); the openers are always Daisies.</summary>
        static List<FlowerShare> Mix(FlowerTypes f, int garden) => garden switch
        {
            1 => new List<FlowerShare> { new(f.Daisy, 0.75f), new(f.Lavender, 0.25f) },
            2 => new List<FlowerShare> { new(f.Daisy, 0.4f), new(f.Lavender, 0.4f), new(f.Orchid, 0.2f) },
            3 => new List<FlowerShare> { new(f.Daisy, 0.25f), new(f.Lavender, 0.4f), new(f.Orchid, 0.35f) },
            4 => new List<FlowerShare> { new(f.Daisy, 0.25f), new(f.Tulip, 0.3f), new(f.Lavender, 0.25f), new(f.Orchid, 0.2f) },
            5 => new List<FlowerShare> { new(f.Daisy, 0.2f), new(f.Poppy, 0.25f), new(f.Lavender, 0.2f), new(f.Tulip, 0.2f), new(f.Orchid, 0.15f) },
            _ => new List<FlowerShare>
            {
                new(f.Daisy, 0.15f), new(f.Sunflower, 0.25f), new(f.Lavender, 0.15f), new(f.Poppy, 0.15f), new(f.Tulip, 0.15f), new(f.Orchid, 0.15f),
            },
        };

        static List<(Vector2, FlowerType, bool)> Layout(FlowerTypes f, int garden)
        {
            GardenSpec spec = GardenSpecs[Mathf.Clamp(garden, 1, GardenSpecs.Length) - 1];
            List<FlowerSlot> slots = GardenLayout.Natural(garden, spec.Active, spec.Total, f.Daisy, Mix(f, garden), ViewSize, HivePosition);
            return slots.ConvertAll(slot => (slot.position, slot.type, slot.startsActive));
        }

        /// <summary>Play area the camera frames (x = width, y = depth), centred on the origin.</summary>
        internal static readonly Vector2 ViewSize = new Vector2(12f, 24f);
        /// <summary>Hive at the bottom middle of the play area.</summary>
        internal static readonly Vector2 HivePosition = new Vector2(0f, -10.3f);

        /// <summary>
        /// Lays the flowers of the default gardens out again from <see cref="Layout"/> over the
        /// current play area (view size, hive, flower scale), keeping every other setting. Saves keep
        /// bloom per slot index, so a garden in progress keeps its count of open and bloomed flowers.
        /// </summary>
        [MenuItem("Buzzfield/Gardens/Lay Out Flowers Again")]
        public static void RelayoutFlowers()
        {
            FlowerTypes f = LoadFlowerTypes();
            for (int n = 1; n <= GardenSpecs.Length; n++)
            {
                var garden = AssetDatabase.LoadAssetAtPath<GardenConfig>($"{Data}/Gardens/Garden_{n:00}.asset");
                if (garden == null)
                    continue;
                List<(Vector2 position, FlowerType type, bool active)> slots = Layout(f, n);
                SetSlots(garden, slots);
                EditorAssets.Set(garden, ("viewSize", ViewSize), ("hivePosition", HivePosition),
                    ("flowerScale", GardenLayout.CrowdScale(slots.Count, ViewSize, FullSizeRoom, MinFlowerScale)));
                EditorUtility.SetDirty(garden);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Laid out the flowers of the default gardens again");
        }

        // ---- Economy, upgrades, monetization ----

        static void CreateEconomy(List<GardenConfig> gardens)
        {
            // Start from zero honey with one Worker (BeeSettings.startingBees).
            EditorAssets.LoadOrCreate<EconomySettings>($"{Data}/Settings/EconomySettings.asset", s => EditorAssets.Set(s,
                ("startingHoney", 0.0), ("honeyRateWindowSeconds", 30f), ("honeyRateBuckets", 30)));
            EditorAssets.LoadOrCreate<BoostSettings>($"{Data}/Settings/BoostSettings.asset", _ => { });
            EditorAssets.LoadOrCreate<OfflineSettings>($"{Data}/Settings/OfflineSettings.asset", _ => { });

            PrestigeSettings prestige = EditorAssets.LoadOrCreate<PrestigeSettings>($"{Data}/Settings/PrestigeSettings.asset", s =>
            {
                EditorAssets.SetList(s, "gardens", gardens.ConvertAll(g => (object)g).ToArray());
                // jellyBase 1000: a ~10K-honey first run gives floor(sqrt(10)) = 3 Royal Jelly, 6 with the full-bloom bonus.
                EditorAssets.Set(s, ("moveUnlockBloom", 0.6f), ("jellyScale", 1f), ("jellyBase", 1000.0));
            });
            // Gardens 4-6 came later; older data gets them appended.
            if (prestige.Gardens.Count < gardens.Count)
            {
                EditorAssets.SetList(prestige, "gardens", gardens.ConvertAll(g => (object)g).ToArray());
                EditorUtility.SetDirty(prestige);
            }

            var abilities = new object[]
            {
                CreateAbility(QueenAbilityIds.RoyalBrood, QueenEffect.StartingWorkers, perLevel: 1f, maxLevel: 5, baseCost: 2, multiplier: 2.5f),
                CreateAbility(QueenAbilityIds.RoyalWings, QueenEffect.FlightSpeedPercent, perLevel: 5f, maxLevel: 10, baseCost: 1, multiplier: 1.8f),
                CreateAbility(QueenAbilityIds.SweetMemory, QueenEffect.OfflineCapHours, perLevel: 1f, maxLevel: 6, baseCost: 3, multiplier: 2f),
                CreateAbility(QueenAbilityIds.PollenTouch, QueenEffect.BloomSpeedPercent, perLevel: 10f, maxLevel: 5, baseCost: 2, multiplier: 2.2f),
            };
            EditorAssets.LoadOrCreate<QueenSettings>($"{Data}/Settings/QueenSettings.asset", s =>
            {
                EditorAssets.SetList(s, "abilities", abilities);
                // Lifetime Royal Jelly per Queen level, +10% honey each. A first move gives a few
                // jelly (Lv 2); the first three gardens reach about Lv 10; Lv 50 is the long tail.
                EditorAssets.Set(s, ("maxLevel", 50), ("honeyBonusPerLevel", 0.1f), ("xpForLevel", LinearCurve(
                    (1, 1), (2, 4), (3, 10), (4, 20), (5, 35), (10, 150), (20, 700), (50, 6000))));
            });
        }

        /// <summary>Straight lines between the keys, so a level never needs less than the curve shows.</summary>
        static AnimationCurve LinearCurve(params (float time, float value)[] points)
        {
            var keys = new Keyframe[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                float inSlope = i > 0 ? Slope(points[i - 1], points[i]) : 0f;
                float outSlope = i < points.Length - 1 ? Slope(points[i], points[i + 1]) : 0f;
                keys[i] = new Keyframe(points[i].time, points[i].value, inSlope, outSlope);
            }
            return new AnimationCurve(keys);
        }

        static float Slope((float time, float value) a, (float time, float value) b) => (b.value - a.value) / (b.time - a.time);

        static QueenAbility CreateAbility(string id, QueenEffect effect, float perLevel, int maxLevel, double baseCost, float multiplier) =>
            EditorAssets.LoadOrCreate<QueenAbility>($"{Data}/Settings/Queen_{id}.asset", a => EditorAssets.Set(a,
                ("id", id), ("effect", effect), ("effectPerLevel", perLevel), ("maxLevel", maxLevel),
                ("baseCost", baseCost), ("costMultiplier", multiplier)));

        static void CreateUpgrades()
        {
            // Add Bee: first one at 4 honey (~10 s), +18% per bee bought.
            CreateUpgrade("AddBee", UpgradeKind.AddBee, baseCost: 4, multiplier: 1.18f, perLevel: 1f, maxLevel: 0);
            // Speed: +10% flight speed per level, capped so bees stay readable.
            CreateUpgrade("Speed", UpgradeKind.Speed, baseCost: 25, multiplier: 1.6f, perLevel: 0.1f, maxLevel: 25);
            // Honey Value: +15% honey per nectar per level.
            CreateUpgrade("HoneyValue", UpgradeKind.HoneyValue, baseCost: 40, multiplier: 1.7f, perLevel: 0.15f, maxLevel: 0);
        }

        static void CreateUpgrade(string name, UpgradeKind kind, double baseCost, float multiplier, float perLevel, int maxLevel) =>
            EditorAssets.LoadOrCreate<UpgradeDefinition>($"{Data}/Upgrades/Upgrade_{name}.asset", u => EditorAssets.Set(u,
                ("kind", kind), ("baseCost", baseCost), ("costMultiplier", multiplier),
                ("effectPerLevel", perLevel), ("maxLevel", maxLevel)));

        static void CreateMonetization()
        {
            EditorAssets.LoadOrCreate<AdSettings>($"{Data}/Settings/AdSettings.asset", _ => { });
            // Shop order: the one-time starter pack, the Dewdrop packs, then the permanent products (docs/DEWDROPS.md 5).
            EditorAssets.LoadOrCreate<StoreCatalog>($"{Data}/Settings/StoreCatalog.asset", s => EditorAssets.SetList(s, "products",
                new (string, object)[] { ("id", "starter_pack"), ("type", StoreProductType.Consumable), ("fallbackPrice", "$0.99"), ("dewGrant", 250), ("honeySecondsGrant", 7200f) },
                DewPack(80, "$0.99"), DewPack(500, "$4.99"), DewPack(1200, "$9.99"), DewPack(2600, "$19.99"), DewPack(7000, "$49.99"),
                new (string, object)[] { ("id", "remove_ads"), ("type", StoreProductType.NonConsumable), ("fallbackPrice", "$2.99") },
                new (string, object)[] { ("id", "permanent_2x_honey"), ("type", StoreProductType.NonConsumable), ("fallbackPrice", "$4.99") }));
        }

        static (string, object)[] DewPack(int dewdrops, string price) =>
            new (string, object)[] { ("id", $"dew_{dewdrops}"), ("type", StoreProductType.Consumable), ("fallbackPrice", price), ("dewGrant", dewdrops) };
    }
}
