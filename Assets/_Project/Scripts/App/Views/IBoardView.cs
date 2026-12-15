using System;
using System.Collections.Generic;

namespace Bingo.App.Views
{
    /// <summary>The card on screen: the numbers, their marks and the tap input.</summary>
    public interface IBoardView
    {
        event Action<int> CellClicked;

        void Build(int rows, int columns, string columnLetters);
        void SetNumber(int index, string text);
        void SetState(int index, CellVisualState state);
        void PlayWrongFeedback(int index);
        void HighlightCells(IReadOnlyList<int> indices);
        void SetInteractable(bool interactable);
        void ShowHint(IReadOnlyList<int> indices, float seconds);
        void PlayShieldFeedback(int index);
        /// <summary>Cells that would complete a line (or the goal) if marked now: they pulse.</summary>
        void SetNearWinCells(IReadOnlyList<int> indices);
    }
}
