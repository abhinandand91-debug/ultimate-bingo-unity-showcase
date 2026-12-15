using System;
using System.Collections.Generic;
using Bingo.Core.Events;

namespace Bingo.Core
{
    // Level goal tracking: how far the player is, and which cells would finish a line or the goal.
    public sealed partial class BingoSession
    {
        /// <returns>True when the objective has just been (or already was) met.</returns>
        bool UpdateObjective()
        {
            UpdateNearWin();
            ObjectiveEvaluator.Progress(Objective, Card, Score, out int current, out int target);
            bool met = current >= target;
            if (current != ObjectiveCurrent || target != ObjectiveTarget || met != ObjectiveMet)
            {
                ObjectiveCurrent = current;
                ObjectiveTarget = target;
                ObjectiveMet = met;
                _events.Publish(new ObjectiveProgressed(current, target, met));
            }
            return met;
        }

        void ClearNearWin()
        {
            if (NearWinCells.Count == 0) return;
            NearWinCells = new int[0];
            _events.Publish(new NearWinChanged(NearWinCells));
        }

        void UpdateNearWin()
        {
            var cells = ObjectiveEvaluator.NearCompleteCells(Objective, Card);
            bool same = cells.Count == NearWinCells.Count;
            for (int i = 0; same && i < cells.Count; i++) same = cells[i] == NearWinCells[i];
            if (same) return;

            NearWinCells = cells;
            _events.Publish(new NearWinChanged(cells));
        }
    }
}
