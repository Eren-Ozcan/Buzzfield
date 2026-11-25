using System.Collections.Generic;
using System.IO;
using Buzzfield.Core;
using Buzzfield.Flowers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Buzzfield.Editor
{
    /// <summary>
    /// Menu "Buzzfield > Render Store Art": the Play listing's app icon (512x512, the Worker hugging a
    /// honey drop before a honeycomb cell, concept 1a) and feature graphic (1024x500, a bloomed garden
    /// seen low from the front, hive on the left and the right third left calm for the title, concept 2a),
    /// rendered from the game's own models. Both are drawn at twice the size and scaled down, which
    /// smooths the edges. Writes to BZ_SHOT_DIR when set, else Temp/StoreArt; never into the project.
    /// Batchmode: -executeMethod Buzzfield.Editor.StoreShots.RenderToFiles -quit
    /// </summary>
    public static class StoreShots
    {
        const int Supersample = 2;
        static readonly Color IconInner = new Color(0.72f, 0.88f, 0.55f);
        static readonly Color IconOuter = new Color(0.36f, 0.66f, 0.3f);
        /// <summary>Flat colour the icon is rendered over, swapped for the gradient afterwards.</summary>
        static readonly Color IconKey = new Color(0.54f, 0.77f, 0.42f);

        [MenuItem("Buzzfield/Render Store Art", priority = 4)]
        public static void RenderFromMenu() => EditorUtility.RevealInFinder(RenderToFiles());

        public static string RenderToFiles()
        {
            string directory = System.Environment.GetEnvironmentVariable("BZ_SHOT_DIR");
            if (string.IsNullOrEmpty(directory))
                directory = Path.Combine("Temp", "StoreArt");
            Directory.CreateDirectory(directory);
            RenderIcon(Path.Combine(directory, "icon_512.png"));
            RenderFeature(Path.Combine(directory, "feature_1024x500.png"));
            Debug.Log($"Store art written to {Path.GetFullPath(directory)}");
            return Path.GetFullPath(directory);
        }

        static void RenderIcon(string path)
        {
            const int size = 512;
            var preview = new PreviewRenderUtility();
            var meshes = new List<Mesh>();
            try
            {
                Camera camera = preview.camera;
                camera.fieldOfView = 24f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 50f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = IconKey;
                camera.transform.position = new Vector3(0f, 0.35f, -6.2f);
                camera.transform.LookAt(new Vector3(0f, 0.02f, 0f));

                preview.lights[0].intensity = 1.15f;
                preview.lights[0].color = new Color(1f, 0.96f, 0.88f);
                preview.lights[0].transform.rotation = Quaternion.Euler(38f, -35f, 0f);
                preview.lights[1].intensity = 0.35f;
                preview.lights[1].color = new Color(1f, 0.9f, 0.7f);
                preview.lights[1].transform.rotation = Quaternion.Euler(-10f, 150f, 0f);
                preview.ambientColor = new Color(0.62f, 0.64f, 0.66f);

                Material palette = Palette.Material();
                // The honeycomb cell behind, a corner up, large enough to frame the bee.
                Mesh comb = CharacterModels.Honeycomb();
                meshes.Add(comb);
                AddMesh(preview, comb, palette, new Vector3(0f, 0.05f, 1.2f), Quaternion.Euler(0f, 0f, 30f), 1.32f);

                // The Worker turned a little toward the drop it holds, at its feet and to the left.
                var bee = AssetDatabase.LoadAssetAtPath<GameObject>($"{EditorAssets.PrefabRoot}/Bee_Worker.prefab");
                GameObject instance = preview.InstantiatePrefabInScene(bee);
                instance.transform.SetPositionAndRotation(new Vector3(0.1f, -0.02f, 0f), Quaternion.Euler(6f, 198f, -4f));
                instance.transform.localScale = Vector3.one * 1.4f;

                Mesh drop = CharacterModels.HoneyDrop();
                meshes.Add(drop);
                AddMesh(preview, drop, palette, new Vector3(-0.22f, -0.62f, -0.95f), Quaternion.Euler(0f, 20f, 8f), 0.56f);

                Texture2D image = Render(preview, size * Supersample, size * Supersample);
                Texture2D small = Downsample(image, Supersample);
                ReplaceKey(small, IconKey, IconInner, IconOuter);
                File.WriteAllBytes(path, small.EncodeToPNG());
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(small);
            }
            finally
            {
                preview.Cleanup();
                foreach (Mesh mesh in meshes)
                    Object.DestroyImmediate(mesh);
            }
        }

        static void AddMesh(PreviewRenderUtility preview, Mesh mesh, Material material, Vector3 position, Quaternion rotation, float scale)
        {
            var go = new GameObject(mesh.name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;
            preview.AddSingleGO(go);
        }

        static Texture2D Render(PreviewRenderUtility preview, int width, int height)
        {
            preview.BeginStaticPreview(new Rect(0, 0, width, height));
            preview.Render(true);
            return preview.EndStaticPreview();
        }

        /// <summary>
        /// The bloomed garden from the game scene (its light, shadows, fog and post volume), seen from
        /// low in front of the hive, which stands on the left; the far meadow and sky fill the right.
        /// </summary>
        static void RenderFeature(string path)
        {
            const int width = 1024;
            const int height = 500;
            EditorSceneManager.OpenScene($"{EditorAssets.Root}/Scenes/Main.unity");
            CameraFitter fitter = Object.FindFirstObjectByType<CameraFitter>();
            Camera camera = fitter.GetComponent<Camera>();
            fitter.enabled = false;

            var prestige = AssetDatabase.LoadAssetAtPath<Buzzfield.Economy.PrestigeSettings>($"{EditorAssets.DataRoot}/Settings/PrestigeSettings.asset");
            GardenConfig config = prestige.Gardens[FeatureGarden];
            GardenInstance garden = GardenPreview.SpawnBloomed(config, bees: 0);
            Vector3 hive = GardenConfig.ToWorld(config.HivePosition);

            // Bees leaving the door in a loose line toward the flowers, and a few over the patches.
            var bee = AssetDatabase.LoadAssetAtPath<GameObject>($"{EditorAssets.PrefabRoot}/Bee_Worker.prefab");
            var random = new System.Random(5);
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                var position = hive + new Vector3(0.5f + t * 4.2f + (float)(random.NextDouble() - 0.5) * 0.5f,
                    0.55f + t * 1.1f + (float)random.NextDouble() * 0.35f, -0.9f + t * 2.2f + (float)(random.NextDouble() - 0.5) * 0.8f);
                Object.Instantiate(bee, position, Quaternion.Euler(0f, 70f + (float)(random.NextDouble() - 0.5) * 50f, 0f), garden.Root)
                    .transform.localScale = Vector3.one * 0.36f;
            }
            IReadOnlyList<FlowerSlot> slots = config.Slots;
            for (int i = 0; i < 6; i++)
            {
                FlowerSlot slot = slots[random.Next(slots.Count)];
                var position = GardenConfig.ToWorld(slot.position) + new Vector3(0f, 1.1f + (float)random.NextDouble() * 0.5f, 0f);
                Object.Instantiate(bee, position, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), garden.Root)
                    .transform.localScale = Vector3.one * 0.36f;
            }

            // No hills: the meadow runs out into a hazy sky, as in the concept, through a nearer fog.
            if (garden.Scenery != null)
                garden.Scenery.gameObject.SetActive(false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            RenderSettings.fogStartDistance = FeatureFogStart;
            RenderSettings.fogEndDistance = FeatureFogEnd;

            camera.fieldOfView = FeatureFov;
            camera.transform.position = hive + FeatureCameraOffset;
            camera.transform.LookAt(hive + FeatureLookOffset);

            Texture2D image = GardenPreview.RenderCamera(camera, width * Supersample, height * Supersample);
            Texture2D small = Downsample(image, Supersample);
            PaintSky(small, RenderSettings.fogColor);
            File.WriteAllBytes(path, small.EncodeToPNG());
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(small);
            Object.DestroyImmediate(garden.Root.gameObject);
        }

        /// <summary>Garden 3: daisies, lavender and orchids in 32 flowers, open enough to read the patches.</summary>
        const int FeatureGarden = 2;
        const float FeatureFov = 34f;
        const float FeatureFogStart = 14f;
        const float FeatureFogEnd = 34f;
        static readonly Vector3 FeatureCameraOffset = new Vector3(3f, 2.6f, -7.5f);
        static readonly Vector3 FeatureLookOffset = new Vector3(2.6f, 0.6f, 4f);

        /// <summary>
        /// Turns the flat sky (the fog colour, which the far meadow fades into) into a sky that deepens
        /// toward the top, with a warm glow in the top left corner; the horizon keeps the fog colour.
        /// </summary>
        static void PaintSky(Texture2D texture, Color haze)
        {
            var top = new Color(0.56f, 0.76f, 0.9f);
            var glow = new Color(1f, 0.97f, 0.85f);
            Color[] pixels = texture.GetPixels();
            int width = texture.width;
            int height = texture.height;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float v = (float)y / (height - 1);
                float u = (float)x / (width - 1);
                Color sky = Color.Lerp(haze, top, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, v)));
                float sun = Mathf.Clamp01(1f - new Vector2(u * 2.05f, (1f - v)).magnitude / 0.9f);
                sky = Color.Lerp(sky, glow, sun * sun * 0.8f);
                Color pixel = pixels[y * width + x];
                float difference = Mathf.Abs(pixel.r - haze.r) + Mathf.Abs(pixel.g - haze.g) + Mathf.Abs(pixel.b - haze.b);
                float share = Mathf.Clamp01(1f - difference / 0.08f);
                pixels[y * width + x] = Color.Lerp(pixel, sky, share);
            }
            texture.SetPixels(pixels);
            texture.Apply();
        }

        static Texture2D Downsample(Texture2D source, int factor)
        {
            int width = source.width / factor;
            int height = source.height / factor;
            Color[] pixels = source.GetPixels();
            var result = new Color[width * height];
            float share = 1f / (factor * factor);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color sum = Color.clear;
                for (int dy = 0; dy < factor; dy++)
                for (int dx = 0; dx < factor; dx++)
                    sum += pixels[(y * factor + dy) * source.width + x * factor + dx];
                result[y * width + x] = sum * share;
            }
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.SetPixels(result);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Swaps the flat key colour for a radial gradient, light in the middle; edge pixels that are
        /// part key keep their share of the model's colour.
        /// </summary>
        static void ReplaceKey(Texture2D texture, Color key, Color inner, Color outer)
        {
            Color[] pixels = texture.GetPixels();
            int width = texture.width;
            int height = texture.height;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float dx = (x + 0.5f) / width - 0.5f;
                float dy = (y + 0.5f) / height - 0.5f;
                float distance = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 0.7071f);
                Color background = Color.Lerp(inner, outer, Mathf.SmoothStep(0f, 1f, distance));
                Color pixel = pixels[y * width + x];
                float difference = Mathf.Abs(pixel.r - key.r) + Mathf.Abs(pixel.g - key.g) + Mathf.Abs(pixel.b - key.b);
                // 0: pure key, 1: clear of it.
                float model = Mathf.Clamp01(difference / 0.12f);
                pixels[y * width + x] = Color.Lerp(background, pixel, model);
            }
            texture.SetPixels(pixels);
            texture.Apply();
        }
    }
}
