using System.Collections;
using System.Linq;
using System.Reflection;
using Buzzfield.Core;
using Buzzfield.Game;
using Buzzfield.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Buzzfield.Tests.PlayMode
{
    /// <summary>
    /// Full-bloom screenshots of every authored garden and of looped gardens grown toward the
    /// flower cap, HUD included, on a phone: a look at how the gardens read as they crowd.
    /// Explicit: run it by name with BZ_SHOT_DIR set.
    /// </summary>
    [Explicit]
    public class GardenPreviewShots
    {
        static readonly Vector2Int Phone = new Vector2Int(1080, 2340);
        /// <summary>Gardens 1-6, then two loops past the last one (more flowers each loop).</summary>
        static readonly int[] GardenIndices = { 0, 1, 2, 3, 4, 5, 8, 13 };

        GameManager game;
        RenderTexture target;

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale = 1f;
            if (target != null)
            {
                Camera.main.targetTexture = null;
                target.Release();
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryGarden()
        {
            foreach (int index in GardenIndices)
            {
                TestSave.Clear();
                Assert.That(TestSave.Files().Save(new SaveData { gardenIndex = index, movesMade = index }));
                yield return Load();
                yield return Resize(Phone);
                game.DebugGrantHoney(BigNumber.FromDouble(4.2e6));
                game.DebugCompleteGarden();
                int flowers = game.Flowers.Flowers.Count;
                object bees = typeof(GameManager).GetField("beeManager", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(game);
                MethodInfo spawn = bees.GetType().GetMethod("Spawn", new[] { typeof(int) });
                int count = Mathf.Clamp(flowers / 3, 12, 150);
                for (int b = 0; b < count; b++)
                    spawn.Invoke(bees, new object[] { 0 });
                // Let the bees spread out and the garden-complete banner pass.
                Time.timeScale = 4f;
                yield return new WaitForSecondsRealtime(3f);
                Time.timeScale = 1f;
                yield return null;
                Save($"garden_{index + 1:00}_{flowers:000}_{Phone.x}x{Phone.y}.png");
            }
        }

        IEnumerator Load()
        {
            if (target != null)
            {
                Camera.main.targetTexture = null;
                target.Release();
                target = null;
            }
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            Assert.That(game, Is.Not.Null);
        }

        /// <summary>Camera and UI render into a phone-sized texture (as in LayoutTests).</summary>
        IEnumerator Resize(Vector2Int size)
        {
            Camera camera = Camera.main;
            Canvas canvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c => c.isRootCanvas);
            target = new RenderTexture(size.x, size.y, 24);
            camera.targetTexture = target;
            camera.aspect = size.x / (float)size.y;
            camera.SendMessage("Refit", SendMessageOptions.DontRequireReceiver);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + 0.1f;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        void Save(string fileName)
        {
            string directory = System.Environment.GetEnvironmentVariable("BZ_SHOT_DIR");
            if (string.IsNullOrEmpty(directory))
                return;
            Camera.main.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory, fileName), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
