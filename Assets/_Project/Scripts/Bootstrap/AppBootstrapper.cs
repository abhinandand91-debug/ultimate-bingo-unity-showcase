using Bingo.App;
using Bingo.Core;
using Bingo.Infrastructure;
using Bingo.UI;
using Bingo.UI.Dialogs;
using UnityEngine;

namespace Bingo.Bootstrap
{
    /// <summary>
    /// Entry point of the app (Boot scene). Creates the app-wide services once, keeps them alive across scenes,
    /// preloads the Gameplay scene and switches to it when the player agrees. Everything here is optional:
    /// a missing view or service is replaced by a do-nothing stand-in, never by an exception.
    /// </summary>
    public sealed class AppBootstrapper : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [Tooltip("Parent of every object that must survive scene loads (audio, dialog service and its canvases).")]
        [SerializeField] GameObject persistentRoot;
        [SerializeField] AudioService audioService;
        [SerializeField] UIKitDialogService dialogService;
        [SerializeField] BootView bootView;
        [Tooltip("Off = go straight to the game when loading finishes.")]
        [SerializeField] bool requireConsent = true;

        [Tooltip("The loading screen stays at least this long, even when everything is ready sooner.")]
        [SerializeField, Min(0f)] float minLoadSeconds = 2f;

        // The surviving services root. Tracked here (not on the bootstrapper, which dies with the Boot scene) so a
        // second Boot load can never create a second set of services.
        static GameObject s_servicesRoot;
        BootController _controller;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var sequence = new BootSequence();
            IAudioService audio;
            if (s_servicesRoot != null)
            {
                // Boot was loaded again: the services from the first run are still alive, never create a second set.
                if (persistentRoot) Destroy(persistentRoot);
                audio = AppContext.Audio ?? new NullAudioService();
            }
            else
            {
                audio = audioService ? audioService : new NullAudioService();
                sequence
                    .Add("Loading settings", LoadConfig)
                    .Add("Loading services", InitializeServices)
                    .Add("Starting services", KeepServicesAlive);
            }

            _controller = new BootController(sequence, new UnitySceneLoader(), bootView ? bootView : null, audio,
                SceneNames.Gameplay, requireConsent, minLoadSeconds);
        }

        void Start() => _controller.Start();

        void Update() => _controller.Tick(Time.deltaTime);

        void OnDestroy()
        {
            _controller?.Stop();
        }

        void LoadConfig()
        {
            if (config != null) return;
            Debug.LogWarning("AppBootstrapper: no GameConfig assigned, using defaults.", this);
            config = ScriptableObject.CreateInstance<GameConfig>();
        }

        /// <summary>Creates every service that lives for the whole app and publishes them through <see cref="AppContext"/>.</summary>
        void InitializeServices()
        {
            var consent = new PlayerPrefsAnalyticsConsent();
            var analytics = CreateAnalytics(consent);
            var inventory = LoadInventory();
            var ledger = new PlayerPrefsPurchaseLedger();

            // The store is optional: no catalog means no shop, and the rest of the game never notices.
            var shop = config.shop;
            var store = CreatePurchaseService();
            PurchaseProcessor processor = null;
            if (shop != null && shop.Count > 0)
            {
                processor = new PurchaseProcessor(store, shop, inventory, ledger, analytics);   // must exist before the store reports anything
                store.Initialize(shop);
            }

            AppContext.Initialize(config, new PlayerPrefsProgressService(),
                audioService ? audioService : null, dialogService ? dialogService : null, inventory,
                new PowerUpLoadout(new PlayerPrefsLoadoutStore(), config.maxEquipped, config.loadout),
                new PlayerPrefsFtueProgress(), analytics, consent, store, processor, ledger);

            analytics.Track(AnalyticsEvents.AppStart);
        }

        /// <summary>Events are written to a local file (a stand-in for a backend) and, in the editor, to the console.</summary>
        static IAnalyticsService CreateAnalytics(IAnalyticsConsent consent)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // In a browser a local file means repeated IndexedDB writes, and the Swip feed handles analytics and consent itself.
            return new NullAnalyticsService();
#else
            var sinks = new System.Collections.Generic.List<IAnalyticsSink> { new JsonLinesFileAnalyticsSink() };
#if UNITY_EDITOR
            sinks.Add(new DebugLogAnalyticsSink());
#endif
            var common = new System.Collections.Generic.Dictionary<string, object>
            {
                ["platform"] = Application.platform.ToString(),
                ["version"] = Application.version
            };
            return new AnalyticsService(consent, sinks, null, common);
#endif
        }

        /// <summary>
        /// Which store to use. In the editor: always the pretend store (predictable, no network). On a device: the real store
        /// when the billing assembly registered one, else a pretend one in development builds, else "unavailable".
        /// </summary>
        static IPurchaseService CreatePurchaseService()
        {
#if UNITY_EDITOR
            return new FakePurchaseService();
#else
            var real = PurchaseServiceRegistry.Create();
            if (real != null) return real;
#if DEVELOPMENT_BUILD
            return new FakePurchaseService();
#else
            return new UnavailablePurchaseService();
#endif
#endif
        }

        /// <summary>Opens the saved inventory and gives a new player the starter charges (once: the grant id is remembered).</summary>
        PowerUpInventory LoadInventory()
        {
            var inventory = new PowerUpInventory(new PlayerPrefsInventoryStore());
            foreach (PowerUpId id in System.Enum.GetValues(typeof(PowerUpId)))
                inventory.Grant(id, config.starterCharges, "starter.v1." + id);
            return inventory;
        }

        void KeepServicesAlive()
        {
            if (persistentRoot)
            {
                persistentRoot.AddComponent<AppLifecycle>();
                DontDestroyOnLoad(persistentRoot);
                s_servicesRoot = persistentRoot;
            }
            else Debug.LogWarning("AppBootstrapper: no persistent root assigned, services will not survive the scene change.", this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_servicesRoot = null;
    }
}
