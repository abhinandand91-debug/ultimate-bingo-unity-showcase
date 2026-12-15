namespace Bingo.App
{
    /// <summary>Shows some screens and hides all the others.</summary>
    public interface IScreenService
    {
        /// <summary>Shows the given screens and hides every other one.</summary>
        void ShowOnly(params ScreenId[] screens);
    }
}
