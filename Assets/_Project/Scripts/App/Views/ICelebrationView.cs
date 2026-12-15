
namespace Bingo.App.Views
{
    /// <summary>Plays a celebration (confetti) over the game.</summary>
    public interface ICelebrationView
    {
        void Celebrate(CelebrationKind kind);
    }
}
