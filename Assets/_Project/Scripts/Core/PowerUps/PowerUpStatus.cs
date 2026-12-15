
namespace Bingo.Core
{
    /// <summary>A snapshot of one power-up for its button: ready, cooldown, charges and active time.</summary>
    public readonly struct PowerUpStatus
    {
        public PowerUpId Id { get; }
        public bool Ready { get; }
        /// <summary>1 right after use, falling to 0 when ready again.</summary>
        public float Cooldown01 { get; }
        /// <summary>Uses left this game; -1 means unlimited.</summary>
        public int UsesLeft { get; }
        public float Active01 { get; }

        public PowerUpStatus(PowerUpId id, bool ready, float cooldown01, int usesLeft, float active01)
        {
            Id = id;
            Ready = ready;
            Cooldown01 = cooldown01;
            UsesLeft = usesLeft;
            Active01 = active01;
        }
    }
}
