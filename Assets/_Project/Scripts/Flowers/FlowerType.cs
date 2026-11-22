using UnityEngine;

namespace Buzzfield.Flowers
{
    /// <summary>Balance and visuals of one flower species (Daisy, Lavender, Orchid).</summary>
    [CreateAssetMenu(menuName = "Buzzfield/Flower Type", fileName = "FlowerType")]
    public sealed class FlowerType : ScriptableObject
    {
        [Tooltip("Nectar units the flower holds when full.")]
        [SerializeField, Min(1f)] private float maxNectar = 6f;
        [Tooltip("Nectar units regenerated per second.")]
        [SerializeField, Min(0f)] private float regenPerSecond = 0.5f;
        [Tooltip("Honey per nectar unit before multipliers.")]
        [SerializeField, Min(0f)] private float nectarValue = 1f;
        [Tooltip("How many bees may fly to this flower at the same time.")]
        [SerializeField, Min(1)] private int maxBeesTargeting = 2;
        [Tooltip("Nectar units bees must collect from this flower before it blooms.")]
        [SerializeField, Min(1f)] private float nectarToBloom = 60f;
        [SerializeField] private Color bloomedColor = Color.white;
        [Tooltip("Tint on the head material once bloomed; white shows the model's own palette colours.")]
        [SerializeField] private Color headTint = Color.white;
        [SerializeField] private FlowerView prefab;
        [Tooltip("Looks of this kind (other colours of the same shape); each slot keeps one. Empty: always the prefab.")]
        [SerializeField] private System.Collections.Generic.List<FlowerView> variants = new System.Collections.Generic.List<FlowerView>();

        public float MaxNectar => maxNectar;
        public float RegenPerSecond => regenPerSecond;
        public float NectarValue => nectarValue;
        public int MaxBeesTargeting => maxBeesTargeting;
        public float NectarToBloom => nectarToBloom;
        public Color BloomedColor => bloomedColor;
        public Color HeadTint => headTint;
        public FlowerView Prefab => prefab;

        /// <summary>The look slot <paramref name="slotIndex"/> grows: the same one every time, spread over the variants.</summary>
        public FlowerView PrefabFor(int slotIndex)
        {
            if (variants == null || variants.Count == 0)
                return prefab;
            uint hash = (uint)slotIndex * 2654435761u;
            FlowerView view = variants[(int)((hash >> 16) % (uint)variants.Count)];
            return view != null ? view : prefab;
        }
    }
}
