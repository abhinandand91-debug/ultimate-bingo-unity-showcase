using System;
using System.Collections.Generic;
using Bingo.Core.Events;

namespace Bingo.Core
{
    /// <summary>Owns cooldowns and per-game charges for the equipped power-ups and applies them to a session.</summary>
    public sealed class PowerUpController
    {
        sealed class Slot
        {
            public PowerUpSettings Settings;
            public IPowerUp Effect;
            public float Cooldown;
            public int UsesLeft;
        }

        readonly IBingoSession _session;
        readonly IEventPublisher _events;
        readonly IPowerUpInventory _inventory;
        readonly List<Slot> _slots = new List<Slot>();

        public int Count => _slots.Count;

        /// <param name="inventory">
        /// Owned charges. When given, a use spends one owned charge (only after the activation succeeds) and the old
        /// per-game "uses" are ignored. When null the controller falls back to the per-game uses in the settings.
        /// </param>
        public PowerUpController(IBingoSession session, IEventPublisher events,
            IEnumerable<PowerUpSettings> settings, PowerUpCatalog catalog, IPowerUpInventory inventory = null)
        {
            _session = session;
            _events = events;
            _inventory = inventory;

            foreach (var s in settings)
            {
                _slots.Add(new Slot
                {
                    Settings = s,
                    Effect = catalog.Create(s),
                    UsesLeft = s.usesPerGame <= 0 ? -1 : s.usesPerGame
                });
            }
        }

        public PowerUpId IdAt(int index) => _slots[index].Settings.id;

        public PowerUpStatus StatusAt(int index)
        {
            var slot = _slots[index];
            float cooldown01 = slot.Settings.cooldownSeconds <= 0f ? 0f : Math.Min(1f, slot.Cooldown / slot.Settings.cooldownSeconds);
            return new PowerUpStatus(slot.Settings.id, IsReady(slot), cooldown01, ChargesOf(slot), slot.Effect.ActiveFraction(_session));
        }

        public void Tick(float deltaTime)
        {
            foreach (var slot in _slots)
                if (slot.Cooldown > 0f) slot.Cooldown = Math.Max(0f, slot.Cooldown - deltaTime);
        }

        /// <returns>False when the power-up isn't ready (cooldown, no charges, nothing to affect, game over).</returns>
        public bool TryUse(PowerUpId id)
        {
            var slot = _slots.Find(s => s.Settings.id == id);
            if (slot == null) return false;

            if (!IsReady(slot))
            {
                // Tell the player when the real reason is "none left", not a cooldown or a pointless moment.
                if (_session.State == SessionState.Running && ChargesOf(slot) == 0 && slot.Cooldown <= 0f)
                    _events.Publish(new PowerUpDenied(id, outOfCharges: true));
                return false;
            }

            slot.Effect.Activate(_session, _events);
            slot.Cooldown = slot.Settings.cooldownSeconds;
            if (_inventory != null) _inventory.TryConsume(id);      // spent only now that the effect really happened
            else if (slot.UsesLeft > 0) slot.UsesLeft--;

            _events.Publish(new PowerUpUsed(id));
            return true;
        }

        /// <summary>Charges the player can still use: owned charges, or this game's remaining uses (-1 = unlimited).</summary>
        int ChargesOf(Slot slot) => _inventory != null ? _inventory.CountOf(slot.Settings.id) : slot.UsesLeft;

        bool IsReady(Slot slot) =>
            _session.State == SessionState.Running
            && slot.Cooldown <= 0f
            && ChargesOf(slot) != 0
            && slot.Effect.CanActivate(_session);
    }
}
