using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Infrastructure;
using Bingo.UI;
using Swip;
using UnityEngine;

namespace Bingo.Bootstrap
{
    /// <summary>
    /// Composition root of the Gameplay scene. Everything created here (event bus, session factory, tick loop,
    /// state machine, presenters) belongs to this scene and dies with it. App-wide services come from
    /// <see cref="AppContext"/>; when the scene is opened without Boot they fall back to local or null versions,
    /// and every view is optional, so the flow never depends on any UI being present.
    /// </summary>
    public sealed class GameplayInstaller : MonoBehaviour
    {
        [Header("Fallback (only used when this scene runs without Boot)")]
        [SerializeField] GameConfig config;

        [Header("Scene views (all optional)")]
        [SerializeField] ScreenManager screenManager;
        [SerializeField] MenuView menuView;
        [SerializeField] LevelSelectView levelSelectView;
        [SerializeField] LoadoutView loadoutView;
        [SerializeField] FtueView ftueView;
        [SerializeField] ShopView shopView;
        [SerializeField] BoardView boardView;
        [SerializeField] BallStripView callerView;
        [SerializeField] HudView hudView;
        [SerializeField] PowerUpBarView powerUpBar;
        [SerializeField] CelebrationView celebrationView;
        [SerializeField] EffectsView effectsView;

        TickRunner _ticks;
        GameStateMachine _stateMachine;

        void Awake()
        {
            var cfg = AppContext.Config ? AppContext.Config : config;
            if (cfg == null)
            {
                Debug.LogWarning("GameplayInstaller: no GameConfig available, using defaults.", this);
                cfg = ScriptableObject.CreateInstance<GameConfig>();
            }

            if (!AppContext.IsInitialized)
                Debug.Log("GameplayInstaller: started without Boot, using local fallback services.", this);

            IProgressService progress = AppContext.Progress ?? new PlayerPrefsProgressService();
            IAudioService audio = AppContext.Audio ?? new NullAudioService();
            IDialogService dialogs = AppContext.Dialogs ?? new NullDialogService();
            IScreenService screens = screenManager ? screenManager : new NullScreenService();

            // Owned power-up charges: shared with Boot when it ran, otherwise a throw-away local inventory with the starter pack.
            var inventory = AppContext.Inventory;
            bool continuous = cfg.continuousPlay;
            ContinuousInventory continuousInventory = null;
            if (continuous)
            {
                // Continuous play: one fixed set of power-ups, restocked at the start of every game; nothing is saved or bought.
                var fixedSet = cfg.loadout != null && cfg.loadout.Length > 0 ? cfg.loadout : FirstPowerUps(cfg);
                continuousInventory = new ContinuousInventory(fixedSet, cfg.starterCharges);
                inventory = continuousInventory;
            }
            else if (inventory == null)
            {
                inventory = new PowerUpInventory(new MemoryInventoryStore());
                foreach (PowerUpId id in System.Enum.GetValues(typeof(PowerUpId)))
                    inventory.Grant(id, cfg.starterCharges, "starter.v1." + id);
            }

            var loadout = continuous || AppContext.Loadout == null
                ? new PowerUpLoadout(new MemoryLoadoutStore(), cfg.maxEquipped, cfg.loadout)
                : AppContext.Loadout;

            // The tutorial only exists when the scene has its overlay. Run on its own, the scene counts it as already seen.
            var ftue = AppContext.Ftue ?? new MemoryFtueProgress(completed: true);

            var analytics = AppContext.Analytics ?? new NullAnalyticsService();

            // The shop only exists when the scene has its screen, a catalog, and the app-wide store services from Boot.
            var catalog = cfg.shop;
            var purchases = AppContext.Purchases;
            var processor = AppContext.PurchaseProcessor;
            var ledger = AppContext.PurchaseLedger ?? new MemoryPurchaseLedger();
            bool hasShop = shopView && catalog != null && catalog.Count > 0 && purchases != null && processor != null;

            var bus = new EventBus();
            var levels = new LevelContext(continuous ? null : cfg.levels);   // no levels: every game is a plain timed game
            var sessionFactory = new GameSessionFactory(cfg, bus, null, levels);

            _ticks = new TickRunner();
            _stateMachine = new GameStateMachine();

            // Inside the Swip feed the game starts at once and the feed owns pause, game over and restart.
            bool embedded = SwipBridge.IsEmbedded;
            bool hasTutorial = ftueView && !continuous && !embedded;
            if (continuous && menuView) menuView.HideExtras();
            _stateMachine.Register(new MenuState(menuView ? menuView : null, screens, progress, audio, _stateMachine, levels, ftue, hasTutorial,
                hasShop && !continuous && !embedded, continuous || embedded ? null : AppContext.Consent, dialogs));
            // Choosing a level opens the loadout screen only when that screen exists in the scene.
            _stateMachine.Register(new LevelSelectState(levelSelectView ? levelSelectView : null, levels, progress, screens, audio, _stateMachine,
                loadoutView ? loadout : null, analytics));
            _stateMachine.Register(new LoadoutState(loadoutView ? loadoutView : null, loadout, inventory, levels, screens, audio, _stateMachine, analytics));
            var gameplayViews = new GameplayViews(
                boardView ? boardView : null, callerView ? callerView : null, hudView ? hudView : null,
                powerUpBar ? powerUpBar : null, celebrationView ? celebrationView : null, effectsView ? effectsView : null);
            _stateMachine.Register(new PlayState(
                sessionFactory, new PowerUpFactory(cfg, bus, null, inventory, loadout), gameplayViews, screens, progress, audio, dialogs,
                bus, _ticks, _stateMachine, cfg, levels, inventory, analytics,
                continuousInventory != null ? (System.Action)continuousInventory.Refill : null));
            if (hasTutorial)
                _stateMachine.Register(new TutorialState(cfg, gameplayViews, ftueView, screens, audio, bus, bus, _ticks, _stateMachine, ftue, levels, analytics));
            if (hasShop && !continuous && !embedded)
                _stateMachine.Register(new ShopState(shopView, catalog, purchases, processor, ledger, dialogs, screens, audio, analytics, _stateMachine));
            _stateMachine.Register(new ResultState(dialogs, screens, audio, _stateMachine, levels, continuous, embedded));

            if (embedded)
            {
                if (hudView) hudView.HidePause();        // the feed has its own pause (and no quit)
                _swipPresenter = new SwipPresenter(bus);
                SwipBridge.RestartRequested += OnSwipRestart;
            }
        }

        /// <summary>The first "max equipped" power-ups of the config's list, for a config with no explicit loadout.</summary>
        static PowerUpId[] FirstPowerUps(GameConfig cfg)
        {
            var ids = new System.Collections.Generic.List<PowerUpId>();
            foreach (var settings in cfg.powerUps)
            {
                if (ids.Count >= cfg.maxEquipped) break;
                ids.Add(settings.id);
            }
            return ids.ToArray();
        }

        SwipPresenter _swipPresenter;

        // Embedded: straight into a game, no menu. The feed asks for a new game after its own game-over screen.
        void Start()
        {
            if (SwipBridge.IsEmbedded) _stateMachine.Change<PlayState>();
            else _stateMachine.Change<MenuState>();
        }

        void OnSwipRestart() => _stateMachine.Change<PlayState>();

        void Update() => _ticks.Tick(Time.deltaTime);

        void OnDestroy()
        {
            SwipBridge.RestartRequested -= OnSwipRestart;
            _swipPresenter?.Dispose();
            _stateMachine?.Exit();
        }
    }
}
