using UnityEngine;

namespace Bingo.App
{
    /// <summary>
    /// The few services that live for the whole app, created once by the Boot scene. Scene composition roots read
    /// them here; when it is empty (a scene opened on its own) they fall back to local or null services.
    /// Gameplay objects (session, presenters, timers, event bus) are NOT here: they are scene-scoped.
    /// </summary>
    public static class AppContext
    {
        public static bool IsInitialized { get; private set; }
        public static GameConfig Config { get; private set; }
        public static IProgressService Progress { get; private set; }
        public static IAudioService Audio { get; private set; }
        public static IDialogService Dialogs { get; private set; }
        public static Bingo.Core.IPowerUpInventory Inventory { get; private set; }
        public static Bingo.Core.ILoadout Loadout { get; private set; }
        public static IFtueProgress Ftue { get; private set; }
        public static IAnalyticsService Analytics { get; private set; }
        public static IAnalyticsConsent Consent { get; private set; }
        public static IPurchaseService Purchases { get; private set; }
        public static PurchaseProcessor PurchaseProcessor { get; private set; }
        public static IPurchaseLedger PurchaseLedger { get; private set; }

        public static void Initialize(GameConfig config, IProgressService progress, IAudioService audio, IDialogService dialogs,
            Bingo.Core.IPowerUpInventory inventory = null, Bingo.Core.ILoadout loadout = null, IFtueProgress ftue = null,
            IAnalyticsService analytics = null, IAnalyticsConsent consent = null, IPurchaseService purchases = null,
            PurchaseProcessor purchaseProcessor = null, IPurchaseLedger purchaseLedger = null)
        {
            Analytics = analytics;
            Consent = consent;
            Purchases = purchases;
            PurchaseProcessor = purchaseProcessor;
            PurchaseLedger = purchaseLedger;
            Ftue = ftue;
            Inventory = inventory;
            Loadout = loadout;
            Config = config;
            Progress = progress;
            Audio = audio ?? new NullAudioService();
            Dialogs = dialogs ?? new NullDialogService();
            IsInitialized = true;
        }

        public static void Reset()
        {
            IsInitialized = false;
            Config = null;
            Progress = null;
            Audio = null;
            Dialogs = null;
            Inventory = null;
            Loadout = null;
            Ftue = null;
            Analytics = null;
            Consent = null;
            Purchases = null;
            PurchaseProcessor = null;
            PurchaseLedger = null;
        }

        /// <summary>A copy of everything in the context, so a test can empty it and put it back afterwards.</summary>
        public sealed class Snapshot
        {
            internal bool IsInitialized;
            internal GameConfig Config;
            internal IProgressService Progress;
            internal IAudioService Audio;
            internal IDialogService Dialogs;
            internal Bingo.Core.IPowerUpInventory Inventory;
            internal Bingo.Core.ILoadout Loadout;
            internal IFtueProgress Ftue;
            internal IAnalyticsService Analytics;
            internal IAnalyticsConsent Consent;
            internal IPurchaseService Purchases;
            internal PurchaseProcessor PurchaseProcessor;
            internal IPurchaseLedger PurchaseLedger;
        }

        public static Snapshot Save() => new Snapshot
        {
            IsInitialized = IsInitialized, Config = Config, Progress = Progress, Audio = Audio, Dialogs = Dialogs,
            Inventory = Inventory, Loadout = Loadout, Ftue = Ftue, Analytics = Analytics, Consent = Consent,
            Purchases = Purchases, PurchaseProcessor = PurchaseProcessor, PurchaseLedger = PurchaseLedger
        };

        public static void Restore(Snapshot s)
        {
            IsInitialized = s.IsInitialized; Config = s.Config; Progress = s.Progress; Audio = s.Audio; Dialogs = s.Dialogs;
            Inventory = s.Inventory; Loadout = s.Loadout; Ftue = s.Ftue; Analytics = s.Analytics; Consent = s.Consent;
            Purchases = s.Purchases; PurchaseProcessor = s.PurchaseProcessor; PurchaseLedger = s.PurchaseLedger;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnDomainReload() => Reset();
    }
}
