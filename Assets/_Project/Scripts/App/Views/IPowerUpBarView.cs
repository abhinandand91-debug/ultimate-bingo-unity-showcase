using System;
using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.App.Views
{
    /// <summary>The row of power-up buttons.</summary>
    public interface IPowerUpBarView
    {
        event Action<PowerUpId> Clicked;

        void Build(IReadOnlyList<PowerUpId> ids);
        void SetStatus(PowerUpId id, bool ready, float cooldown01, int usesLeft, float active01);
        void PlayUsed(PowerUpId id);
        void PlayDenied(PowerUpId id);
        void SetInteractable(bool interactable);
    }
}
