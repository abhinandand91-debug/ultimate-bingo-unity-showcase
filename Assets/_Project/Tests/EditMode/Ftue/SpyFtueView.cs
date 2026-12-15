using System;
using System.Collections.Generic;
using Bingo.App.Views;

namespace Bingo.Tests
{
    /// <summary>A stand-in tutorial overlay that records what it was asked to show and lets a test press its buttons.</summary>
    public sealed class SpyFtueView : IFtueView
    {
        public event Action ContinueClicked;
        public event Action SkipClicked;

        public readonly List<FtueStepInfo> Shown = new List<FtueStepInfo>();
        public FtueStepInfo Last => Shown.Count > 0 ? Shown[Shown.Count - 1] : null;
        public int HideCalls;

        public void Show(FtueStepInfo step) => Shown.Add(step);
        public void Hide() => HideCalls++;

        public void PressContinue() => ContinueClicked?.Invoke();
        public void PressSkip() => SkipClicked?.Invoke();
    }
}
