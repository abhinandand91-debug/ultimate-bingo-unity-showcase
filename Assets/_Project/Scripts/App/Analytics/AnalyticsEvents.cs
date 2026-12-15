namespace Bingo.App
{
    /// <summary>
    /// The names of every analytics event, in one place. Keeping them here (and not scattered as strings) means a
    /// typo cannot create a new, silent event, and the whole list can be read at a glance.
    /// </summary>
    public static class AnalyticsEvents
    {
        // Session and onboarding
        public const string AppStart = "app_start";
        public const string FtueStep = "ftue_step";
        public const string FtueCompleted = "ftue_completed";
        public const string FtueSkipped = "ftue_skipped";

        // Levels and rounds
        public const string LevelSelected = "level_selected";
        public const string LoadoutConfirmed = "loadout_confirmed";
        public const string RoundStart = "round_start";
        public const string RoundFinish = "round_finish";
        public const string PatternCompleted = "pattern_completed";

        // Power-ups and rewards
        public const string PowerUpUsed = "power_up_used";
        public const string PowerUpDenied = "power_up_denied";
        public const string RewardGranted = "reward_granted";

        // Shop
        public const string ShopOpened = "shop_opened";
        public const string PurchaseStarted = "purchase_started";
        public const string PurchaseSucceeded = "purchase_succeeded";
        public const string PurchaseFailed = "purchase_failed";
        public const string PurchasesRestored = "purchases_restored";
    }
}
