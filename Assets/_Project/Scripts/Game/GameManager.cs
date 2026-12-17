using Buzzfield.Ads;
using Buzzfield.Audio;
using Buzzfield.Bees;
using Buzzfield.Core;
using Buzzfield.Economy;
using Buzzfield.Flowers;
using Buzzfield.Platform;
using Buzzfield.Save;
using Buzzfield.UI;
using Buzzfield.Upgrades;
using Unity.Profiling;
using UnityEngine;

namespace Buzzfield.Game
{
    /// <summary>
    /// Composition root: owns the init order, wires the managers together and drives
    /// the per-frame ticks in a fixed order (flowers regenerate before bees read them).
    /// Saving, loading and offline earnings live in GameManager.Save.cs, ads in
    /// GameManager.Ads.cs, the store in GameManager.Store.cs, Queen bonuses in GameManager.Queen.cs,
    /// the pollen shake in GameManager.Pollen.cs, sound and touch feedback in GameManager.Feel.cs,
    /// the goal chain in GameManager.Goals.cs, the butterfly in GameManager.Visitors.cs, the
    /// settings panel in GameManager.Settings.cs, Dewdrops in GameManager.Dew.cs, the daily
    /// login streak in GameManager.Daily.cs and the rare bees in GameManager.RareBees.cs.
    /// </summary>
    public sealed partial class GameManager : MonoBehaviour
    {
        /// <summary>Profiler sample around every per-frame tick; the performance test reads it.</summary>
        public const string TickMarkerName = "Buzzfield.GameTick";

        private static readonly ProfilerMarker TickMarker = new ProfilerMarker(TickMarkerName);

        [Header("Data")]
        [SerializeField] private GameSettings gameSettings;
        [SerializeField] private EconomySettings economySettings;
        [SerializeField] private BeeSettings beeSettings;
        [SerializeField] private BloomSettings bloomSettings;
        [SerializeField] private PollenSettings pollenSettings;
        [SerializeField] private PrestigeSettings prestigeSettings;
        [SerializeField] private BoostSettings boostSettings;
        [SerializeField] private OfflineSettings offlineSettings;
        [SerializeField] private AdSettings adSettings;
        [SerializeField] private StoreCatalog storeCatalog;
        [SerializeField] private UiFeedbackSettings feedbackSettings;
        [SerializeField] private UpgradeDefinition addBeeUpgrade;
        [SerializeField] private UpgradeDefinition speedUpgrade;
        [SerializeField] private UpgradeDefinition honeyValueUpgrade;

        [Header("Scene")]
        [SerializeField] private FlowerManager flowerManager;
        [SerializeField] private BeeManager beeManager;
        [SerializeField] private HudView hud;
        [SerializeField] private BottomBarView bottomBar;
        [SerializeField] private GardenCompleteView gardenComplete;
        [SerializeField] private QueenPanelView queenPanel;
        [SerializeField] private WelcomeBackView welcomeBack;
        [SerializeField] private RewardedBoostView rewardedBoostView;
        [SerializeField] private ShopPanelView shopPanel;
        [SerializeField] private SwipeCatcher swipeCatcher;
        [SerializeField] private SwipeHintView swipeHint;
        [SerializeField] private BackButtonHandler backButton;
        [Tooltip("Press feel on every button; initialised here with the shared tweener.")]
        [SerializeField] private ButtonFeedback[] buttonFeedbacks;
        [SerializeField] private CameraFitter cameraFitter;
        [SerializeField] private Transform worldRoot;

        private EconomyManager economy;
        private UpgradeManager upgrades;
        private GardenBloomManager bloom;
        private PrestigeManager prestige;
        private BoostManager boosts;
        private AdManager ads;
        private StoreManager store;
        private GardenInstance garden;
        private Tweener tweener;

        public EconomyManager Economy => economy;
        public UpgradeManager Upgrades => upgrades;
        public BeeManager Bees => beeManager;
        public FlowerManager Flowers => flowerManager;
        public GardenBloomManager Bloom => bloom;
        public PrestigeManager Prestige => prestige;
        public BoostManager Boosts => boosts;
        public AdManager Ads => ads;
        public StoreManager Store => store;
        public LifetimeStats Stats => stats;

        private void Awake()
        {
            Application.targetFrameRate = gameSettings.TargetFrameRate;

            tweener = new Tweener(feedbackSettings.TweenCapacity);
            for (int i = 0; i < buttonFeedbacks.Length; i++)
                buttonFeedbacks[i].Init(tweener, feedbackSettings, this);

            economy = new EconomyManager(economySettings, Time.timeAsDouble);
            flowerManager.BloomedTargetPenalty = bloomSettings.BloomedTargetPenalty;
            beeManager.Init(beeSettings, flowerManager);
            beeManager.OnNectarDeposited += HandleNectarDeposited;
            beeManager.OnBeeEvolved += HandleBeeEvolved;
            upgrades = new UpgradeManager(addBeeUpgrade, speedUpgrade, honeyValueUpgrade, beeSettings, economy, beeManager);
            hud.Init(economy, economySettings, tweener, feedbackSettings);
            bottomBar.Init(upgrades, economy, beeManager, beeSettings);
            bloom = new GardenBloomManager(bloomSettings, flowerManager, worldRoot);
            bloom.OnBloomChanged += HandleBloomChanged;
            bloom.OnFlowerBloomed += HandleFlowerBloomed;
            bloom.OnGardenCompleted += HandleGardenCompleted;
            prestige = new PrestigeManager(prestigeSettings);
            InitQueen();
            queenPanel.Init(prestige, queen, economy, bloom, TryMoveQueen, tweener, feedbackSettings);
            boosts = new BoostManager(boostSettings, economy);
            InitPollen();
            InitAds();
            InitStore();
            InitFeel();
            InitDew();
            InitRareBees();
            InitGoals();
            InitGuide();
            InitSave();
            InitDaily();
            InitVisitors();
            InitSettings();

            SaveData data = saveManager.Load();
            if (data != null)
            {
                RestoreGame(data);
            }
            else
            {
                LoadGarden(null);
                SpawnStartingBees();
            }
            SpawnRareBees();
        }

        private void Start()
        {
            // Views hide their panels in Awake; the Welcome back panel may only open after that.
            RefreshSwipeHint();
            StartSession(loadedClock);
            ads.Start();
            store.Start();
        }

        private void Update()
        {
            using ProfilerMarker.AutoScope tick = TickMarker.Auto();
            float deltaTime = Time.deltaTime;
            boosts.Tick(GameClock.DeviceUtc);
            flowerManager.Tick(deltaTime);
            pollen.Tick(deltaTime);
            beeManager.Tick(deltaTime);
            bloom.Tick(deltaTime);
            TickVisitors(deltaTime);
            ads.Tick(Time.unscaledDeltaTime);
            TickInterstitial(Time.unscaledDeltaTime);
            store.Tick(Time.unscaledDeltaTime);
            TickAutosave(Time.unscaledDeltaTime);
            TickGoals(Time.unscaledDeltaTime);
            TickWelcomeBack();
            TickDaily(Time.unscaledDeltaTime);
            TickFeel(Time.unscaledDeltaTime);
            tweener.Tick(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (beeManager != null)
            {
                beeManager.OnNectarDeposited -= HandleNectarDeposited;
                beeManager.OnBeeEvolved -= HandleBeeEvolved;
            }
            if (bloom != null)
            {
                bloom.OnBloomChanged -= HandleBloomChanged;
                bloom.OnFlowerBloomed -= HandleFlowerBloomed;
                bloom.OnGardenCompleted -= HandleGardenCompleted;
                bloom.Dispose();
            }
            DisposePollen();
            DisposeVisitors();
            DisposeFeel();
            DisposeGuide();
            DisposeAds();
            DisposeQueen();
            DisposeRareBees();
            DisposeStore();
            DisposeSave();
        }

        /// <summary>
        /// "Move the Queen" (design doc section 3b). Resets honey, upgrades, bees and the
        /// garden (with its pollen); keeps Royal Jelly, the Queen level and abilities, the rare bees,
        /// lifetime stats and the rewarded boost, and loads the next garden. Store entitlements are not touched. Returns false when the bloom gate or the honey cost is not met.
        /// </summary>
        public bool TryMoveQueen()
        {
            float fraction = bloom.Fraction;
            if (!prestige.CanMove(fraction, economy.Honey))
                return false;

            // The honey cost is a gate only: the whole balance resets right after.
            BigNumber jelly = prestige.PreviewJelly(economy.RunHoneyEarned, fraction);
            DropHoneyOffers();
            beeManager.DespawnAll();
            upgrades.ResetLevels();
            economy.ResetRun(Time.timeAsDouble);
            prestige.CommitMove(jelly);

            LoadGarden(null);
            SpawnStartingBees();
            SaveNow();
            Celebrate(FeelEvent.QueenMoved, CelebrationIcon.Crown, Strings.QueenMovedTitle,
                string.Format(Strings.QueenMovedFormat, NumberFormat.Abbreviate(jelly), prestige.GardenIndex + 1));
            FirebaseServices.Log("queen_move", ("moves", prestige.MovesMade), ("play_minutes", (long)(stats.playSeconds / 60)));
            ads.MarkNaturalBreak(BreakQueenMove);
            return true;
        }

        /// <summary>Spawns the current garden; <paramref name="data"/> restores its flower slots when given.</summary>
        private void LoadGarden(SaveData data)
        {
            if (garden.Root != null)
                Destroy(garden.Root.gameObject);
            visitors?.Cancel();
            goalRewardSet = false;

            GardenConfig config = prestige.CurrentGarden;
            garden = GardenSpawner.Spawn(config, worldRoot);
            flowerManager.Init(config, prestige.GardenValueMultiplier, garden.Root);
            if (data != null)
                RestoreSlots(data);
            bloom.Load(config, garden);
            if (garden.Hive != null)
                beeManager.SetHive(garden.Hive.EntrancePoint);
            beeManager.RehomeRareBees();
            cameraFitter.Fit(garden.Bounds);
            RefreshSwipeHintPath();
        }

        private void SpawnStartingBees()
        {
            int workers = StartingWorkers;
            for (int i = 0; i < workers; i++)
                beeManager.Spawn(0);
        }

        private void HandleNectarDeposited(double nectar, double flowerValue)
        {
            economy.Deposit(nectar, flowerValue, Time.timeAsDouble);
            sound.Play(Sfx.HoneyDeposit);
        }

        private void HandleBloomChanged() => hud.ShowBloom(bloom.Percent, bloom.Fraction);

        private void HandleFlowerBloomed(Flower _)
        {
            stats.flowersBloomed++;
            sound.PlayNote(Sfx.FlowerBloom);
        }

        private void HandleBeeEvolved(Bee _)
        {
            stats.beesEvolved++;
            Feel(FeelEvent.BeeEvolved);
        }

        private void HandleGardenCompleted()
        {
            stats.gardensCompleted++;
            gardenComplete.Play();
            Feel(FeelEvent.GardenCompleted);
            GrantGardenDew();
            FirebaseServices.Log("garden_complete", ("garden", prestige.MovesMade + 1), ("play_minutes", (long)(stats.playSeconds / 60)));
            ads.MarkNaturalBreak(BreakGardenComplete);
        }
    }
}
