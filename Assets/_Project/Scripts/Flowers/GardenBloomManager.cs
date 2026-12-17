using System;
using System.Collections.Generic;
using Buzzfield.Core;
using UnityEngine;

namespace Buzzfield.Flowers
{
    /// <summary>
    /// Garden bloom (design doc section 3): every nectar collection adds bloom to its
    /// flower; at 100% the flower turns from grey to its colour with a pop and a burst,
    /// and wakes the nearest sprout slots. Also owns the ground tiles, the garden bloom
    /// fraction and the Garden Complete moment. GameManager calls <see cref="Tick"/>.
    /// </summary>
    public sealed class GardenBloomManager : IDisposable
    {
        private readonly BloomSettings settings;
        private readonly FlowerManager flowerManager;
        private readonly List<Flower> animating = new List<Flower>(64);

        private GardenConfig garden;
        private GroundView ground;
        private GardenDecorView decor;
        private SceneryView scenery;
        private Color32[] tileColors;
        private float[] tileGreen;
        private float[] tileShade;
        private float[] tileEdge;
        private readonly ParticlePool bursts;
        private readonly ParticleSystem confetti;
        private int bloomedCount;
        private bool groundDirty;

        /// <param name="effectsRoot">Parent of the pooled bloom bursts and the confetti; outlives every garden.</param>
        public GardenBloomManager(BloomSettings settings, FlowerManager flowerManager, Transform effectsRoot)
        {
            this.settings = settings;
            this.flowerManager = flowerManager;
            flowerManager.OnNectarCollected += HandleNectarCollected;

            if (settings.BloomBurstPrefab != null)
                bursts = new ParticlePool(settings.BloomBurstPrefab, effectsRoot, settings.BurstPoolSize);
            if (settings.ConfettiPrefab != null)
            {
                confetti = UnityEngine.Object.Instantiate(settings.ConfettiPrefab, effectsRoot);
                confetti.name = "Confetti";
            }
        }

        /// <summary>Scales how fast collected nectar blooms every flower (the Pollen Touch Queen ability).</summary>
        public float BloomSpeedMultiplier { get; set; } = 1f;

        public int BloomedCount => bloomedCount;
        public int TotalSlots => flowerManager.Flowers.Count;
        public float Fraction => BloomMath.GardenFraction(bloomedCount, TotalSlots);
        public int Percent => BloomMath.DisplayPercent(bloomedCount, TotalSlots);
        public bool IsComplete { get; private set; }

        public event Action<Flower> OnFlowerBloomed;
        public event Action<Flower> OnSproutActivated;
        /// <summary>Raised when a flower blooms and after a garden loads; read <see cref="Fraction"/> or <see cref="Percent"/>.</summary>
        public event Action OnBloomChanged;
        public event Action OnGardenCompleted;

        /// <summary>Takes over the garden that FlowerManager and GardenSpawner just built.</summary>
        public void Load(GardenConfig config, GardenInstance instance)
        {
            garden = config;
            ground = instance.Ground;
            decor = instance.Decor;
            scenery = instance.Scenery;
            animating.Clear();
            bloomedCount = 0;
            IsComplete = false;

            IReadOnlyList<Flower> flowers = flowerManager.Flowers;
            for (int i = 0; i < flowers.Count; i++)
            {
                Flower flower = flowers[i];
                flower.Animation = FlowerAnimation.None;
                flower.View.InitVisuals(HeadColor(flower));
                if (flower.IsBloomed)
                    bloomedCount++;
            }

            Vector2Int grid = config.TileGrid;
            tileColors = new Color32[Mathf.Max(1, grid.x) * Mathf.Max(1, grid.y)];
            tileGreen = new float[tileColors.Length];
            tileShade = GroundShade(config);
            tileEdge = GroundEdge(config);
            PlaceEffects(instance.Root);
            RefreshGround();
            groundDirty = false;
            IsComplete = TotalSlots > 0 && bloomedCount >= TotalSlots;
            OnBloomChanged?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            if (groundDirty)
            {
                // Many collections can land in one frame; the tiles are rebuilt once.
                groundDirty = false;
                RefreshGround();
            }

            for (int i = animating.Count - 1; i >= 0; i--)
            {
                Flower flower = animating[i];
                if (Animate(flower, deltaTime))
                    continue;
                if (IsComplete && flower.Animation == FlowerAnimation.Bloom)
                {
                    // It bloomed as the garden finished: its place in the wave comes after its own pop.
                    flower.Animation = FlowerAnimation.Pulse;
                    flower.AnimationTime = -PulseWave(flower);
                    continue;
                }
                flower.Animation = FlowerAnimation.None;
                int last = animating.Count - 1;
                animating[i] = animating[last];
                animating.RemoveAt(last);
            }
        }

        public void Dispose()
        {
            flowerManager.OnNectarCollected -= HandleNectarCollected;
        }

        private void HandleNectarCollected(Flower flower, double taken) => AddNectar(flower, taken);

        /// <summary>Grows the flower's bloom by <paramref name="nectar"/> units (a bee's load or a pollen shake).</summary>
        public void AddNectar(Flower flower, double nectar)
        {
            if (flower.IsBloomed || nectar <= 0)
                return;
            flower.Bloom = BloomMath.AddNectar(flower.Bloom, nectar, flower.Type.NectarToBloom, BloomSpeedMultiplier);
            groundDirty = true;
            if (flower.IsBloomed)
                BloomFlower(flower);
            else
                flower.View.SetHeadColor(HeadColor(flower));
        }

        private void BloomFlower(Flower flower)
        {
            bloomedCount++;
            StartAnimation(flower, FlowerAnimation.Bloom, 0f);
            PlayBurst(flower);
            ActivateNearestSprouts(flower);

            OnFlowerBloomed?.Invoke(flower);
            OnBloomChanged?.Invoke();
            if (!IsComplete && bloomedCount >= TotalSlots)
                CompleteGarden();
        }

        private void ActivateNearestSprouts(Flower source)
        {
            IReadOnlyList<Flower> flowers = flowerManager.Flowers;
            for (int k = 0; k < settings.SproutsPerBloom; k++)
            {
                Flower nearest = null;
                float nearestDistance = float.MaxValue;
                for (int i = 0; i < flowers.Count; i++)
                {
                    Flower candidate = flowers[i];
                    if (candidate.IsActive)
                        continue;
                    float distance = (candidate.GardenPosition - source.GardenPosition).sqrMagnitude;
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearest = candidate;
                    }
                }
                if (nearest == null)
                    return;

                flowerManager.Activate(nearest);
                nearest.View.SetScale(0f);
                StartAnimation(nearest, FlowerAnimation.Sprout, 0f);
                OnSproutActivated?.Invoke(nearest);
            }
        }

        /// <summary>Confetti when the garden completes; off under the reduce motion setting.</summary>
        public bool ConfettiOn { get; set; } = true;

        private void CompleteGarden()
        {
            IsComplete = true;
            if (confetti != null && ConfettiOn)
            {
                confetti.Clear(true);
                confetti.Play(true);
            }

            // Every flower pulses once the last bloom pop is over, in a wave out from the hive.
            IReadOnlyList<Flower> flowers = flowerManager.Flowers;
            for (int i = 0; i < flowers.Count; i++)
            {
                Flower flower = flowers[i];
                // One still blooming finishes that first; Tick then starts its pulse.
                if (flower.Animation != FlowerAnimation.Bloom)
                    StartAnimation(flower, FlowerAnimation.Pulse, -settings.BloomDuration - PulseWave(flower));
            }
            OnGardenCompleted?.Invoke();
        }

        /// <summary>Seconds after the last bloom pop at which the wave from the hive reaches the flower.</summary>
        private float PulseWave(Flower flower) => (flower.GardenPosition - garden.HivePosition).magnitude * 0.04f;

        private void StartAnimation(Flower flower, FlowerAnimation animation, float startTime)
        {
            // A bloom cut short still has to end on the full colour.
            if (flower.Animation == FlowerAnimation.Bloom)
                flower.View.SetHeadColor(flower.Type.HeadTint);
            if (flower.Animation == FlowerAnimation.None)
                animating.Add(flower);
            flower.Animation = animation;
            flower.AnimationTime = startTime;
        }

        /// <summary>Advances one flower's animation; false once it has finished.</summary>
        private bool Animate(Flower flower, float deltaTime)
        {
            flower.AnimationTime += deltaTime;
            float time = flower.AnimationTime;
            if (time < 0f)
                return true;

            FlowerView view = flower.View;
            switch (flower.Animation)
            {
                case FlowerAnimation.Sprout:
                {
                    float t = Mathf.Clamp01(time / settings.SproutGrowDuration);
                    view.SetScale(EaseOutBack(t));
                    return t < 1f;
                }
                case FlowerAnimation.Bloom:
                {
                    float t = Mathf.Clamp01(time / settings.BloomDuration);
                    Color from = Color.Lerp(settings.UnbloomedHeadColor, flower.Type.HeadTint, settings.ProgressTint);
                    view.SetHeadColor(Color.Lerp(from, flower.Type.HeadTint, t));
                    view.SetScale(1f + settings.BloomScalePop * Mathf.Sin(t * Mathf.PI));
                    return t < 1f;
                }
                case FlowerAnimation.Pulse:
                {
                    float t = Mathf.Clamp01(time / settings.CompletePulseDuration);
                    view.SetScale(1f + settings.CompletePulseScale * Mathf.Sin(t * Mathf.PI));
                    return t < 1f;
                }
                default:
                    return false;
            }
        }

        private Color HeadColor(Flower flower)
        {
            if (flower.IsBloomed)
                return flower.Type.HeadTint;
            return Color.Lerp(settings.UnbloomedHeadColor, flower.Type.HeadTint, flower.Bloom * settings.ProgressTint);
        }

        /// <summary>
        /// Tile green = strongest nearby flower influence, never below the garden-wide share.
        /// The decor greens and the scenery brightens with the garden-wide bloom.
        /// </summary>
        private void RefreshGround()
        {
            if (decor != null)
                decor.SetBloom(Fraction);
            if (scenery != null)
                scenery.SetBloom(Fraction);
            if (ground == null || garden == null)
                return;

            IReadOnlyList<Flower> flowers = flowerManager.Flowers;
            Vector2Int grid = garden.TileGrid;
            Vector2 size = garden.GroundSize;
            float radius = garden.BloomInfluenceRadius;
            float floor = Fraction * settings.GardenWideGreen;
            for (int i = 0; i < tileGreen.Length; i++)
                tileGreen[i] = floor;

            // Each flower only reaches the tiles within its radius; the rest of the ground keeps the floor.
            float tilesPerUnitX = grid.x / size.x;
            float tilesPerUnitY = grid.y / size.y;
            for (int i = 0; i < flowers.Count; i++)
            {
                Flower flower = flowers[i];
                if (flower.Bloom <= 0f)
                    continue;
                Vector2 position = flower.GardenPosition;
                float tileX = (position.x + size.x * 0.5f) * tilesPerUnitX - 0.5f;
                float tileY = (position.y + size.y * 0.5f) * tilesPerUnitY - 0.5f;
                int minX = Mathf.Max(0, Mathf.FloorToInt(tileX - radius * tilesPerUnitX));
                int maxX = Mathf.Min(grid.x - 1, Mathf.CeilToInt(tileX + radius * tilesPerUnitX));
                int minY = Mathf.Max(0, Mathf.FloorToInt(tileY - radius * tilesPerUnitY));
                int maxY = Mathf.Min(grid.y - 1, Mathf.CeilToInt(tileY + radius * tilesPerUnitY));
                for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float influence = BloomMath.Influence(flower.Bloom, (position - garden.TileCenter(x, y)).sqrMagnitude, radius);
                    int index = y * grid.x + x;
                    if (influence > tileGreen[index])
                        tileGreen[index] = influence;
                }
            }

            Color grey = settings.GroundGrey;
            Color green = settings.GroundGreen;
            Color edge = settings.GroundEdgeColor * (scenery != null ? scenery.Tint : Color.white);
            for (int i = 0; i < tileColors.Length; i++)
            {
                Color color = Color.Lerp(grey, green, tileGreen[i]) * tileShade[i];
                color = Color.Lerp(color, edge, tileEdge[i]);
                color.a = 1f;
                tileColors[i] = color;
            }
            ground.SetTiles(tileColors);
        }

        /// <summary>
        /// Share of the meadow colour per tile: full at the far edge, the only one on screen, so the dry
        /// ground runs into the land behind it. The patch noise shifts the fade, so it never reads as a line.
        /// </summary>
        private float[] GroundEdge(GardenConfig config)
        {
            Vector2Int grid = config.TileGrid;
            var edge = new float[Mathf.Max(1, grid.x) * Mathf.Max(1, grid.y)];
            float width = settings.GroundEdgeFade;
            // The last row of tile centres already takes the full meadow colour.
            float farRow = config.TileCenter(0, grid.y - 1).y;
            float frequency = 1f / settings.GroundPatchSize;
            var offset = new Vector2(config.DecorSeed * 11.9f, config.DecorSeed * 23.1f);
            for (int y = 0; y < grid.y; y++)
            for (int x = 0; x < grid.x; x++)
            {
                Vector2 center = config.TileCenter(x, y);
                float noise = Mathf.PerlinNoise(center.x * frequency + offset.x, center.y * frequency + offset.y);
                edge[y * grid.x + x] = BloomMath.EdgeBlend((farRow - center.y) * (0.6f + noise), width);
            }
            return edge;
        }

        /// <summary>Broad light and dark patches over the ground, seeded by the garden so it always looks the same.</summary>
        private float[] GroundShade(GardenConfig config)
        {
            Vector2Int grid = config.TileGrid;
            var shade = new float[Mathf.Max(1, grid.x) * Mathf.Max(1, grid.y)];
            float strength = settings.GroundPatchStrength;
            float frequency = 1f / settings.GroundPatchSize;
            var offset = new Vector2(config.DecorSeed * 31.7f, config.DecorSeed * 17.3f);
            for (int y = 0; y < grid.y; y++)
            for (int x = 0; x < grid.x; x++)
            {
                Vector2 center = config.TileCenter(x, y);
                float noise = Mathf.PerlinNoise(center.x * frequency + offset.x, center.y * frequency + offset.y);
                shade[y * grid.x + x] = 1f + (noise * 2f - 1f) * strength;
            }
            return shade;
        }

        /// <summary>Stops leftover particles and fits the confetti box over the new garden.</summary>
        private void PlaceEffects(Transform gardenRoot)
        {
            bursts?.Clear();
            if (confetti == null)
                return;
            confetti.Clear(true);
            Vector2 size = garden.ViewSize;
            confetti.transform.position = gardenRoot.position + new Vector3(0f, 4f, 0f);
            ParticleSystem.ShapeModule shape = confetti.shape;
            shape.scale = new Vector3(size.x, 0.5f, size.y);
        }

        private void PlayBurst(Flower flower)
        {
            bursts?.Play(flower.NectarPoint, flower.Type.BloomedColor);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
