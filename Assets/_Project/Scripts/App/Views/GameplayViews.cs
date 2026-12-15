
namespace Bingo.App.Views
{
    /// <summary>Everything the gameplay screen is made of, passed around as one unit.</summary>
    public sealed class GameplayViews
    {
        public IBoardView Board { get; }
        public ICallerView Caller { get; }
        public IHudView Hud { get; }
        public IPowerUpBarView PowerUpBar { get; }
        public ICelebrationView Celebration { get; }
        public IEffectsView Effects { get; }

        /// <summary>Any view may be null (missing or inactive UI): it is replaced by a do-nothing null object.</summary>
        public GameplayViews(IBoardView board = null, ICallerView caller = null, IHudView hud = null,
            IPowerUpBarView powerUpBar = null, ICelebrationView celebration = null, IEffectsView effects = null)
        {
            Board = board ?? new NullBoardView();
            Caller = caller ?? new NullCallerView();
            Hud = hud ?? new NullHudView();
            PowerUpBar = powerUpBar ?? new NullPowerUpBarView();
            Celebration = celebration ?? new NullCelebrationView();
            Effects = effects ?? new NullEffectsView();
        }

        public static GameplayViews Headless() => new GameplayViews();
    }
}
