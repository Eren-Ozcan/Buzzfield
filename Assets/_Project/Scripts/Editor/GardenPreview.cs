using System.Collections.Generic;
using System.IO;
using Buzzfield.Core;
using Buzzfield.Flowers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Buzzfield.Editor
{
    /// <summary>
    /// Renders gardens in full bloom from the game camera, without the HUD, to PNG files: the
    /// authored gardens and generated layouts with more flowers, to judge how crowded they read.
    /// Writes to BZ_SHOT_DIR when set, else Temp/GardenPreview.
    /// </summary>
    public static class GardenPreview
    {
        const int Width = 540;
        const int Height = 1170;
        /// <summary>Screen share the top and bottom HUD rows take on a 1080x2340 phone.</summary>
        const float TopInset = 0.19f;
        const float BottomInset = 0.2f;

        [MenuItem("Buzzfield/Render Garden Preview")]
        public static void RenderFromMenu() => EditorUtility.RevealInFinder(RenderToFiles());

        public static string RenderToFiles()
        {
            string directory = System.Environment.GetEnvironmentVariable("BZ_SHOT_DIR");
            if (string.IsNullOrEmpty(directory))
                directory = Path.Combine("Temp", "GardenPreview");
            Directory.CreateDirectory(directory);

            EditorSceneManager.OpenScene($"{EditorAssets.Root}/Scenes/Main.unity");
            CameraFitter fitter = Object.FindFirstObjectByType<CameraFitter>();
            Camera camera = fitter.GetComponent<Camera>();
            // The HUD is not laid out outside play mode: the phone's insets stand in for it.
            EditorAssets.Set(fitter, ("topInset", TopInset), ("bottomInset", BottomInset));
            EditorAssets.SetList(fitter, "topHud");
            EditorAssets.SetList(fitter, "bottomHud");

            var prestige = AssetDatabase.LoadAssetAtPath<Buzzfield.Economy.PrestigeSettings>($"{EditorAssets.DataRoot}/Settings/PrestigeSettings.asset");
            for (int n = 0; n < prestige.Gardens.Count; n++)
            {
                GardenConfig garden = prestige.Gardens[n];
                Render(Path.Combine(directory, $"garden_{n + 1:00}_{garden.Slots.Count:000}.png"), garden, garden.Slots.Count, camera, fitter);
            }
            return Path.GetFullPath(directory);
        }

        static void Render(string path, GardenConfig config, int flowerCount, Camera camera, CameraFitter fitter)
        {
            GardenInstance garden = SpawnBloomed(config, Mathf.Min(80, flowerCount));
            // Frame and render with the game's own camera, light, fog and post volume in Main.unity.
            camera.aspect = Width / (float)Height;
            fitter.Fit(garden.Bounds);
            Texture2D image = RenderCamera(camera, Width, Height);
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(garden.Root.gameObject);
        }

        /// <summary>
        /// Spawns <paramref name="config"/> in the open scene in full bloom (flowers, green ground,
        /// decor and scenery), with <paramref name="bees"/> Workers over the flowers.
        /// </summary>
        internal static GardenInstance SpawnBloomed(GardenConfig config, int bees)
        {
            GardenInstance garden = GardenSpawner.Spawn(config, null);
            float crowd = config.FlowerScale;
            IReadOnlyList<FlowerSlot> slots = config.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                FlowerView view = Object.Instantiate(slots[i].type.PrefabFor(i), GardenConfig.ToWorld(slots[i].position),
                    Quaternion.Euler(0f, i * 137.5f, 0f), garden.Root);
                view.transform.localScale *= crowd;
                view.InitVisuals(slots[i].type.BloomedColor);
            }

            var bloom = AssetDatabase.LoadAssetAtPath<BloomSettings>($"{EditorAssets.DataRoot}/Flowers/BloomSettings.asset");
            if (garden.Ground != null)
            {
                var tiles = new Color32[config.TileGrid.x * config.TileGrid.y];
                for (int i = 0; i < tiles.Length; i++)
                    tiles[i] = bloom.GroundGreen;
                garden.Ground.SetTiles(tiles);
            }
            garden.Decor?.SetBloom(1f);
            garden.Scenery?.SetBloom(1f);

            // A few bees over the flowers, as in a garden at work.
            var bee = AssetDatabase.LoadAssetAtPath<GameObject>($"{EditorAssets.PrefabRoot}/Bee_Worker.prefab");
            var random = new System.Random(slots.Count);
            for (int i = 0; i < bees && bee != null; i++)
            {
                FlowerSlot slot = slots[random.Next(slots.Count)];
                var position = new Vector3(slot.position.x + (float)(random.NextDouble() - 0.5) * 1.5f, 0.9f + (float)random.NextDouble() * 0.8f,
                    slot.position.y + (float)(random.NextDouble() - 0.5) * 1.5f);
                GameObject instance = Object.Instantiate(bee, position, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), garden.Root);
                instance.transform.localScale *= 0.6f;
            }
            return garden;
        }

        /// <summary>Renders <paramref name="camera"/> through the render pipeline into a new readable texture of the given size.</summary>
        internal static Texture2D RenderCamera(Camera camera, int width, int height)
        {
            var texture = new RenderTexture(width, height, 24) { antiAliasing = 1 };
            camera.targetTexture = texture;
            camera.aspect = width / (float)height;
            var request = new RenderPipeline.StandardRequest { destination = texture };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
                RenderPipeline.SubmitRenderRequest(camera, request);
            else
                camera.Render();

            RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(texture);
            return image;
        }
    }
}
