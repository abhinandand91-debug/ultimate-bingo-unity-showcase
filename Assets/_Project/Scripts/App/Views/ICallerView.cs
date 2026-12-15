using Bingo.Core;

namespace Bingo.App.Views
{
    /// <summary>The ball strip: the live ball, the countdown ring and the ball history.</summary>
    public interface ICallerView
    {
        /// <summary>The new ball becomes the live one; earlier balls shift along the strip.</summary>
        void PushBall(BingoBall ball, bool golden);
        /// <summary>Shows the upcoming ball (Reveal Next); cleared automatically when the next ball is called.</summary>
        void ShowNextPreview(BingoBall ball, bool golden);
        void SetFrozen(bool frozen);
        /// <summary>The live ball is the number the player is one away from needing: it glows.</summary>
        void SetLiveBallHot(bool hot);
        void SetTimer(float normalized);
        void Clear();
    }
}
