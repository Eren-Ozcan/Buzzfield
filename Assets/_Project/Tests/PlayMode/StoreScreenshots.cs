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
    /// The Play listing's phone screenshots (1080x1920, 9:16), HUD included: an early garden with
    /// upgrades to buy, two gardens in bloom with a busy swarm and the Hive with its rare bees.
    /// Explicit: run it by name with BZ_SHOT_DIR set
    /// (-runTests -testPlatform PlayMode -testFilter StoreScreenshots).
    /// </summary>
    [Explicit]
    public class StoreScreenshots
    {
        static readonly Vector2Int Phone = new Vector2Int(1080, 1920);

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
                target = null;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ListingShots()
        {
            // 1: garden 2 coming into bloom, honey for the next upgrades.
            yield return Load(gardenIndex: 1, honey: 4.2e4, dewdrops: 60, upgrades: 9);
            yield return Bloom(share: 0.95f);
            yield return Swarm(24);
            Save("store_1_garden.png");

            // 2: garden 3 nearly in full bloom.
            yield return Load(gardenIndex: 2, honey: 3.8e6, dewdrops: 180, upgrades: 24);
            game.DebugCompleteGarden();
            // The "Garden Complete!" banner comes and goes first.
            yield return Settle(4f);
            yield return Swarm(40);
            Save("store_2_bloom.png");

            // 3: garden 5 with tulips, poppies and a big swarm.
            yield return Load(gardenIndex: 4, honey: 7.2e9, dewdrops: 420, upgrades: 48);
            game.DebugCompleteGarden();
            // The "Garden Complete!" banner comes and goes first.
            yield return Settle(4f);
            yield return Swarm(90);
            Save("store_3_big_garden.png");

            // 4: the Hive, rare bees moved in.
            yield return Load(gardenIndex: 4, honey: 7.2e9, dewdrops: 420, upgrades: 48);
            yield return Bloom(share: 0.85f);
            yield return Swarm(60);
            for (int i = 0; i < 4; i++)
                game.DebugLevelRareBees();
            Assert.That(game.OpenHive());
            yield return Settle(1f);
            Save("store_4_hive.png");
        }

        /// <param name="upgrades">Speed and Honey Value level (and half the bees bought), as a player this far would have them.</param>
        IEnumerator Load(int gardenIndex, double honey, long dewdrops, int upgrades)
        {
            if (target != null)
            {
                Camera.main.targetTexture = null;
                target.Release();
                target = null;
            }
            TestSave.Clear();
            var save = new SaveData
            {
                gardenIndex = gardenIndex,
                movesMade = gardenIndex,
                dewdrops = dewdrops,
                // Add Bee shows the price of the next bee, as for a player with this swarm.
                beesBought = upgrades * 2,
                speedLevel = upgrades,
                honeyValueLevel = upgrades,
                // Every "show me" hint seen and the swipe learnt: no hand over the shot.
                tutorialsDone = ~0,
            };
            save.stats.flowersShaken = 500;
            Assert.That(TestSave.Files().Save(save));
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            Assert.That(game, Is.Not.Null);
            yield return Resize(Phone);
            game.DebugGrantHoney(BigNumber.FromDouble(honey));
        }

        IEnumerator Bloom(float share)
        {
            int flowers = game.Flowers.Flowers.Count;
            int count = Mathf.RoundToInt(flowers * share);
            for (int i = 0; i < count; i++)
            {
                if (!game.DebugBloomNext())
                    break;
            }
            yield return null;
        }

        /// <summary>Workers from the hive, given a few seconds to spread over the flowers.</summary>
        IEnumerator Swarm(int count)
        {
            object bees = typeof(GameManager).GetField("beeManager", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(game);
            MethodInfo spawn = bees.GetType().GetMethod("Spawn", new[] { typeof(int) });
            for (int b = 0; b < count; b++)
                spawn.Invoke(bees, new object[] { 0 });
            yield return Settle(3f);
        }

        static IEnumerator Settle(float seconds)
        {
            Time.timeScale = 4f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
            yield return null;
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
