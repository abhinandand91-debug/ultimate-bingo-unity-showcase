using System;
using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.App.Views
{
    /// <summary>One power-up line on a page of the power-up guide.</summary>
    public readonly struct FtuePowerUpRow
    {
        public PowerUpId Id { get; }
        public string Name { get; }
        public string Description { get; }

        public FtuePowerUpRow(PowerUpId id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
        }
    }

    /// <summary>Everything the tutorial overlay needs to draw one step.</summary>
    public sealed class FtueStepInfo
    {
        public int Number { get; set; }
        public int Total { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public FtueTarget Target { get; set; }
        /// <summary>For <see cref="FtueTarget.Cell"/>: the cell index on the card.</summary>
        public int CellIndex { get; set; } = -1;
        public PowerUpId PowerUp { get; set; }
        /// <summary>True: dim everything except the target and block taps elsewhere. False: just a small hint, no dimming.</summary>
        public bool Dim { get; set; }
        public bool ShowContinue { get; set; }
        public string ContinueLabel { get; set; }
        /// <summary>Point at the target with a hand (the player is meant to tap it).</summary>
        public bool ShowHand { get; set; }
        public IReadOnlyList<FtuePowerUpRow> PowerUpRows { get; set; }
    }

    /// <summary>The tutorial overlay: a spotlight, a message bubble, Continue and Skip.</summary>
    public interface IFtueView
    {
        event Action ContinueClicked;
        event Action SkipClicked;
        void Show(FtueStepInfo step);
        void Hide();
    }
}
