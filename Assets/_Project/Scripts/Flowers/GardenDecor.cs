using System;
using System.Collections.Generic;
using UnityEngine;

namespace Buzzfield.Flowers
{
    public enum DecorPlacement
    {
        /// <summary>Anywhere on the ground between the flowers.</summary>
        Inside,

        /// <summary>In a band around the play area, just outside the flowers.</summary>
        Border,
    }

    /// <summary>One kind of decor piece and how many of it a garden scatters.</summary>
    [Serializable]
    public struct DecorScatter
    {
        public GameObject prefab;
        [Min(0)] public int count;
        [Tooltip("Extra pieces per flower slot of the garden, so crowded gardens get a thicker undergrowth too.")]
        [Min(0f)] public float perFlower;
        [Tooltip("Random uniform scale between x and y.")]
        public Vector2 scaleRange;
        [Tooltip("Free distance kept to every flower slot.")]
        [Min(0f)] public float clearance;
        [Tooltip("Free distance kept between two pieces of this kind.")]
        [Min(0f)] public float spacing;
        public DecorPlacement placement;
        [Tooltip("Turns from the dry colour to its own colour as the garden blooms.")]
        public bool tinted;
        [Tooltip("Pieces per clump, up to this many (1 = every piece on its own). Clumps leave open lawn between them.")]
        [Min(1)] public int clusterSize;
        [Tooltip("Radius of one clump in world units.")]
        [Min(0f)] public float clusterRadius;
    }

    /// <summary>
    /// Non-interactive dressing that makes a garden read as one: grass, bushes and stones. Every garden scatters it from its own seed (<see cref="GardenConfig.DecorSeed"/>);
    /// the pieces are prefabs whose meshes are merged per material when the garden spawns.
    /// </summary>
    [CreateAssetMenu(menuName = "Buzzfield/Garden Decor", fileName = "GardenDecor")]
    public sealed class GardenDecor : ScriptableObject
    {
        [SerializeField] private List<DecorScatter> scatters = new List<DecorScatter>();
        [Tooltip("Set piece under the hive (a worn clearing); none when empty.")]
        [SerializeField] private GameObject hiveBase;
        [Tooltip("Free distance kept between decor and the hive.")]
        [SerializeField, Min(0f)] private float hiveClearance = 1.6f;
        [Tooltip("Border pieces start this far outside the play area's edge (negative: inside it).")]
        [SerializeField] private float borderInset = 0.3f;
        [Tooltip("Width of the band border pieces are scattered in.")]
        [SerializeField, Min(0f)] private float borderDepth = 2.5f;

        [Header("Flower fill")]
        [Tooltip("Non-interactive flowers around the play area (under the HUD and at the sides), as dense as the garden's own flowers.")]
        [SerializeField] private bool flowerFill = true;
        [Tooltip("How far the fill reaches past the play area: x = sides, y = front (toward the camera), z = back.")]
        [SerializeField] private Vector3 fillReach = new Vector3(7f, 8f, 16f);
        [Tooltip("Random scale of a fill flower, times the garden's flower scale.")]
        [SerializeField] private Vector2 fillScaleRange = new Vector2(0.8f, 1.05f);

        [Header("Tint")]
        [Tooltip("Colour tinted decor leans toward in a garden that has not bloomed at all.")]
        [SerializeField] private Color dryColor = new Color(0.66f, 0.64f, 0.55f);
        [Tooltip("How far tinted decor leans toward the dry colour before any bloom; below 1 a bush stays a bush.")]
        [SerializeField, Range(0f, 1f)] private float dryStrength = 0.7f;

        public IReadOnlyList<DecorScatter> Scatters => scatters;
        public float HiveClearance => hiveClearance;
        public GameObject HiveBase => hiveBase;
        public float BorderInset => borderInset;
        public float BorderDepth => borderDepth;
        public bool FlowerFill => flowerFill;
        public Vector3 FillReach => fillReach;
        public Vector2 FillScaleRange => fillScaleRange;
        public Color DryColor => dryColor;
        public float DryStrength => dryStrength;

        /// <summary>Unbloomed colour of a tinted piece whose own colour is <paramref name="color"/>.</summary>
        public Color Dry(Color color) => Color.Lerp(color, dryColor, dryStrength);
    }
}
