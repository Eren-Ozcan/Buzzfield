using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Buzzfield.Editor
{
    /// <summary>
    /// Colours of the modelled art (bees, hive, scenery) as swatches of one small texture, so they
    /// all share one material and one draw setup: a mesh picks its colours through UVs
    /// (<see cref="LowPolyBuilder.Swatch"/>). The texture is rewritten in place (same asset, same
    /// references) whenever a colour or the layout here no longer matches it; a layout change
    /// moves every swatch, so the palette meshes are rebuilt too (<see cref="FitsLayout"/>).
    /// </summary>
    internal static class Palette
    {
        public const int Worker = 0;
        public const int Forager = 1;
        public const int Golden = 2;
        public const int Stripe = 3;
        public const int Eye = 4;
        public const int Wing = 5;
        public const int Pollen = 6;
        public const int HiveLight = 7;
        public const int HiveDark = 8;
        public const int Door = 9;
        public const int Wood = 10;
        public const int Honey = 11;
        public const int GoldenWing = 12;
        public const int Cheek = 13;
        public const int White = 14;
        public const int MeadowLight = 16;
        public const int MeadowMid = 17;
        public const int MeadowDark = 18;
        public const int HillFar = 19;
        public const int LeafLight = 20;
        public const int LeafMid = 21;
        public const int LeafDark = 22;
        public const int Pine = 23;
        public const int Trunk = 24;
        public const int Rock = 25;
        public const int RockDark = 26;
        public const int Dirt = 27;
        public const int Shade = 28;
        public const int ButterflyWing = 15;
        public const int ButterflySpot = 29;
        public const int Dew = 30;
        public const int DewLight = 31;
        public const int BumbleYellow = 32;
        public const int BumbleBlack = 33;
        public const int BumbleTail = 34;
        public const int BlueBand = 35;
        public const int BlueBandBody = 36;
        public const int BlueBandFace = 37;
        public const int Mason = 38;
        public const int MasonSheen = 39;
        public const int OrchidBee = 40;
        public const int OrchidBeeSheen = 41;
        public const int Leafcutter = 42;
        public const int LeafcutterPale = 43;
        public const int Carpenter = 44;
        public const int CarpenterSheen = 45;
        public const int CarpenterWing = 46;
        public const int PetalCream = 47;
        public const int PetalShade = 48;
        public const int DaisyCentre = 49;
        public const int DaisyCentreDark = 50;
        public const int LavenderLight = 51;
        public const int LavenderDark = 52;
        public const int OrchidPink = 53;
        public const int OrchidPale = 54;
        public const int OrchidLip = 55;
        public const int DaisyYellow = 56;
        public const int DaisyYellowShade = 57;
        public const int DaisyPink = 58;
        public const int DaisyPinkShade = 59;
        public const int LavenderWhite = 60;
        public const int LavenderWhiteDark = 61;
        public const int LavenderPink = 62;
        public const int LavenderPinkDark = 63;
        public const int OrchidPurple = 64;
        public const int OrchidPurplePale = 65;
        public const int OrchidPurpleLip = 66;
        public const int OrchidWhiteShade = 67;
        public const int OrchidWhiteLip = 68;
        public const int TulipRed = 69;
        public const int TulipRedDark = 70;
        public const int TulipYellow = 71;
        public const int TulipYellowDark = 72;
        public const int TulipPink = 73;
        public const int TulipPinkDark = 74;
        public const int PoppyRed = 75;
        public const int PoppyRedDark = 76;
        public const int PoppyOrange = 77;
        public const int PoppyOrangeDark = 78;
        public const int PoppyWhite = 79;
        public const int PoppyWhiteShade = 80;
        public const int PoppyCentre = 81;
        public const int SunPetal = 82;
        public const int SunPetalDeep = 83;
        public const int SunCentre = 84;
        public const int SunCentreDark = 85;
        public const int SunRed = 86;
        public const int SunRedDeep = 87;
        public const int HiveRoof = 88;
        public const int HoneyLight = 89;
        public const int Comb = 90;
        public const int CombDeep = 91;

        const int Columns = 8;
        const int Rows = 16;
        const int SwatchPixels = 4;
        const string TexturePath = EditorAssets.Root + "/Textures/Palette.png";

        static readonly Color[] Colors =
        {
            Hex(0xFFD11A), // Worker body
            Hex(0xFF8C1A), // Forager body
            Hex(0xFFE673), // Golden body
            Hex(0x3A2A12), // stripes, antennae, smile
            Hex(0x1A1410), // eyes
            Hex(0xEBF5FF), // wings
            Hex(0xFFD94D), // pollen baskets
            Hex(0xEDAD33), // hive
            Hex(0xC98A24), // hive grooves
            Hex(0x40260D), // hive door
            Hex(0x996B40), // wood
            Hex(0xF59E1B), // honey drip
            Hex(0xFFF1C2), // Golden bee wings
            Hex(0xFF9E7A), // cheeks
            Color.white,
            Hex(0xFF9F43), // butterfly wings
            Hex(0x6CAD52), // meadow, light (close to the bloomed garden ground)
            Hex(0x63A44B), // meadow
            Hex(0x5A9A46), // meadow, dark
            Hex(0x7AA97A), // far hills, toward the haze
            Hex(0x6BB24C), // leaves, light
            Hex(0x4E9640), // leaves
            Hex(0x3A7A36), // leaves, dark
            Hex(0x2F6B45), // pines
            Hex(0x7A5230), // trunks
            Hex(0xA9A79E), // rocks
            Hex(0x8C8A82), // rocks, shaded
            Hex(0xC2A273), // dirt
            Hex(0x4C8A3E), // shade baked under trees and rocks
            Hex(0xFFF0B8), // butterfly wing spots
            Hex(0x3CC8D8), // Dewdrop crystal
            Hex(0x86E3EE), // Dewdrop highlight
            Hex(0xFFC92E), // Bumblebee yellow
            Hex(0x2E2823), // Bumblebee black
            Hex(0xFF7A2E), // Bumblebee tail
            Hex(0x2FC6D9), // Blue Banded Bee bands
            Hex(0x2C2B33), // Blue Banded Bee body
            Hex(0xEBDCAE), // Blue Banded Bee face
            Hex(0x3A55B8), // Mason Bee
            Hex(0x7393EC), // Mason Bee sheen
            Hex(0x1FAF5A), // Orchid Bee
            Hex(0x8BEA9A), // Orchid Bee sheen
            Hex(0xA99D86), // Leafcutter Bee
            Hex(0xEFE6D0), // Leafcutter Bee pale bands
            Hex(0x30223F), // Carpenter Bee
            Hex(0x7352B3), // Carpenter Bee sheen
            Hex(0xC9B8F2), // Carpenter Bee wings
            Hex(0xFFF7E3), // daisy petals
            Hex(0xE9D9B4), // daisy petals, back ring
            Hex(0xFFC21F), // daisy centre
            Hex(0xDE7F1C), // daisy centre, rim
            Hex(0xB196F2), // lavender buds, light
            Hex(0x7651C8), // lavender buds, dark
            Hex(0xF263BC), // orchid petals
            Hex(0xFFA6DA), // orchid sepals and buds
            Hex(0xB01E77), // orchid lip
            Hex(0xF7D54A), // yellow daisy petals
            Hex(0xE0B12E), // yellow daisy petals, back ring
            Hex(0xFFB4CE), // pink daisy petals
            Hex(0xEC8FB2), // pink daisy petals, back ring
            Hex(0xF3EEFF), // white lavender, light
            Hex(0xD2C4F2), // white lavender, dark
            Hex(0xF2A8DC), // pink lavender, light
            Hex(0xC65FAA), // pink lavender, dark
            Hex(0xB06FE8), // purple orchid petals
            Hex(0xD8B6FB), // purple orchid sepals
            Hex(0x5B228D), // purple orchid lip
            Hex(0xEFE4F0), // white orchid sepals
            Hex(0xE2589C), // white orchid lip
            Hex(0xE5333B), // red tulip
            Hex(0xAE1E2B), // red tulip, inner
            Hex(0xFFD43B), // yellow tulip
            Hex(0xE39E17), // yellow tulip, inner
            Hex(0xFF93B6), // pink tulip
            Hex(0xDA5784), // pink tulip, inner
            Hex(0xEE3B2E), // red poppy
            Hex(0xB5221A), // red poppy, shade
            Hex(0xFF8A2A), // orange poppy
            Hex(0xD85C13), // orange poppy, shade
            Hex(0xFBF6EE), // white poppy
            Hex(0xE3DBCE), // white poppy, shade
            Hex(0x2B2433), // poppy centre
            Hex(0xFFC928), // sunflower petals
            Hex(0xF0961A), // sunflower petals, back ring
            Hex(0x6B4321), // sunflower centre
            Hex(0x43290F), // sunflower centre, rim
            Hex(0xE2622B), // red sunflower petals
            Hex(0xB23F1B), // red sunflower petals, back ring
            Hex(0xE9BA5C), // hive roof
            Hex(0xFFC94A), // honey drop, lit side
            Hex(0xF2A93B), // honeycomb rim
            Hex(0xD98A1E), // honeycomb cell
        };

        /// <summary>Swatches in use; the rest of the texture is left white.</summary>
        static int Used => Colors.Length;

        /// <summary>UV at the centre of swatch <paramref name="index"/>.</summary>
        public static Vector2 Uv(int index) => new Vector2(
            (index % Columns + 0.5f) / Columns,
            (index / Columns + 0.5f) / Rows);

        /// <summary>
        /// Every UV of <paramref name="mesh"/> sits on a swatch centre of this layout. A mesh built
        /// for an older layout (fewer rows) does not, and would show the wrong colours.
        /// </summary>
        public static bool FitsLayout(Mesh mesh)
        {
            var uvs = new List<Vector2>();
            mesh.GetUVs(0, uvs);
            foreach (Vector2 uv in uvs)
            {
                float column = uv.x * Columns - 0.5f;
                float row = uv.y * Rows - 0.5f;
                if (Mathf.Abs(column - Mathf.Round(column)) > 0.01f || Mathf.Abs(row - Mathf.Round(row)) > 0.01f)
                    return false;
            }
            return true;
        }

        /// <summary>The palette material (Simple Lit on the palette texture), created on first use.</summary>
        public static Material Material()
        {
            Texture2D texture = LoadOrCreateTexture();
            Material material = EditorAssets.LoadOrCreateMaterial("Palette", Color.white);
            if (material.GetTexture("_BaseMap") != texture)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTexture("_MainTex", texture);
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        static Texture2D LoadOrCreateTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (existing != null)
            {
                if (Matches(existing))
                    return existing;
                // A colour changed: rewrite the file in place; its import settings stay.
                WritePng();
                AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);
                Debug.Log($"Updated {TexturePath}");
                return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            }

            EditorAssets.EnsureFolder(Path.GetDirectoryName(TexturePath));
            WritePng();
            AssetDatabase.ImportAsset(TexturePath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.sRGBTexture = true;
            // 32x64 pixels: readable costs nothing and lets tests check a mesh's colours.
            importer.isReadable = true;
            importer.SaveAndReimport();
            Debug.Log($"Created {TexturePath}");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        static void WritePng()
        {
            var texture = new Texture2D(Columns * SwatchPixels, Rows * SwatchPixels, TextureFormat.RGBA32, false);
            for (int i = 0; i < Columns * Rows; i++)
            {
                int x0 = i % Columns * SwatchPixels;
                int y0 = i / Columns * SwatchPixels;
                Color colour = i < Used ? Colors[i] : Color.white;
                for (int y = 0; y < SwatchPixels; y++)
                for (int x = 0; x < SwatchPixels; x++)
                    texture.SetPixel(x0 + x, y0 + y, colour);
            }
            File.WriteAllBytes(TexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        /// <summary>The (readable) texture has this layout and every swatch still has its colour from the table.</summary>
        static bool Matches(Texture2D texture)
        {
            if (!texture.isReadable)
                return true;
            if (texture.width != Columns * SwatchPixels || texture.height != Rows * SwatchPixels)
                return false;
            for (int i = 0; i < Used; i++)
            {
                Color32 have = texture.GetPixel(i % Columns * SwatchPixels + 1, i / Columns * SwatchPixels + 1);
                Color32 want = Colors[i];
                if (Mathf.Abs(have.r - want.r) > 1 || Mathf.Abs(have.g - want.g) > 1 || Mathf.Abs(have.b - want.b) > 1)
                    return false;
            }
            return true;
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
