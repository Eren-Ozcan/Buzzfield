using System;
using System.Collections.Generic;
using UnityEngine;

namespace Buzzfield.Flowers
{
    /// <summary>One fixed spot where a flower grows. Garden XZ coordinates, origin at the garden centre.</summary>
    [Serializable]
    public struct FlowerSlot
    {
        public Vector2 position;
        public FlowerType type;
        [Tooltip("False = sprout slot that activates when a nearby flower blooms.")]
        public bool startsActive;
    }

    /// <summary>
    /// Layout and value of one garden. Bloom % = bloomed slots / all slots. The flowers grow in the
    /// view area the camera frames; the ground runs on past the screen, so the screen shows a piece
    /// of a larger garden rather than a plot with edges.
    /// </summary>
    [CreateAssetMenu(menuName = "Buzzfield/Garden Config", fileName = "GardenConfig")]
    public sealed class GardenConfig : ScriptableObject
    {
        [Tooltip("The play area the camera frames, around the flowers (x = width, y = depth).")]
        [SerializeField] private Vector2 viewSize = new Vector2(12f, 18f);
        [Tooltip("Ground size in world units (x = width, y = depth); reaches past the screen edges on every shape.")]
        [SerializeField] private Vector2 groundSize = new Vector2(32f, 48f);
        [Tooltip("Ground tile grid used for the bloom colouring.")]
        [SerializeField] private Vector2Int tileGrid = new Vector2Int(32, 48);
        [SerializeField] private Vector2 hivePosition = new Vector2(0f, -6.5f);
        [SerializeField] private List<FlowerSlot> slots = new List<FlowerSlot>();
        [Tooltip("Scale of every flower patch; below 1 where the flowers crowd (GardenLayout.CrowdScale).")]
        [SerializeField, Range(0.3f, 1f)] private float flowerScale = 1f;
        [Tooltip("Multiplies every flower's nectar value in this garden.")]
        [SerializeField, Min(0f)] private float gardenValueMultiplier = 1f;
        [Tooltip("World radius in which a flower's bloom colours the ground.")]
        [SerializeField, Min(0f)] private float bloomInfluenceRadius = 2.5f;
        [Tooltip("Honey cost of moving the Queen away from this garden.")]
        [SerializeField] private double moveHoneyCost = 5000;
        [SerializeField] private HiveView hivePrefab;
        [Tooltip("1x1 ground prefab, scaled to the ground size; its surface shows the bloom tiles.")]
        [SerializeField] private GroundView groundView;
        [Tooltip("The land around the garden (meadow, hills, trees); none when empty.")]
        [SerializeField] private SceneryView scenery;
        [Tooltip("Grass, bushes and stones; none when empty.")]
        [SerializeField] private GardenDecor decor;
        [Tooltip("Seeds the decor layout, so every garden looks its own and always the same.")]
        [SerializeField] private int decorSeed = 1;

        public Vector2 ViewSize => viewSize;
        public Vector2 GroundSize => groundSize;
        public Vector2Int TileGrid => tileGrid;
        public Vector2 HivePosition => hivePosition;
        public IReadOnlyList<FlowerSlot> Slots => slots;
        public float FlowerScale => flowerScale;
        public float GardenValueMultiplier => gardenValueMultiplier;
        public float BloomInfluenceRadius => bloomInfluenceRadius;
        public double MoveHoneyCost => moveHoneyCost;
        public HiveView HivePrefab => hivePrefab;
        public GroundView GroundView => groundView;
        public SceneryView Scenery => scenery;
        public GardenDecor Decor => decor;
        public int DecorSeed => decorSeed;

        public static Vector3 ToWorld(Vector2 gardenPosition) => new Vector3(gardenPosition.x, 0f, gardenPosition.y);

        /// <summary>Garden XZ position of the centre of tile (x, y); tile (0, 0) is the -X/-Z corner.</summary>
        public Vector2 TileCenter(int x, int y) => new Vector2(
            (x + 0.5f) / tileGrid.x * groundSize.x - groundSize.x * 0.5f,
            (y + 0.5f) / tileGrid.y * groundSize.y - groundSize.y * 0.5f);

        /// <summary>
        /// A runtime copy of this garden grown to <paramref name="total"/> flowers: laid out again over
        /// the same play area with the same kinds in the same shares and as many open at the start.
        /// The caller destroys it.
        /// </summary>
        public GardenConfig Grown(int total, int seed, float scale)
        {
            int active = 0;
            FlowerType opener = slots.Count > 0 ? slots[0].type : null;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].startsActive)
                    continue;
                if (active == 0)
                    opener = slots[i].type;
                active++;
            }
            GardenConfig copy = Instantiate(this);
            copy.name = $"{name} ({total})";
            copy.slots = GardenLayout.Natural(seed, active, total, opener, GardenLayout.MixOf(slots), viewSize, hivePosition);
            copy.flowerScale = scale;
            return copy;
        }
    }
}
