
namespace Bingo.Core
{
    /// <summary>
    /// One power-up effect. Add a new power-up by implementing this and registering it in
    /// <see cref="PowerUpCatalog"/>; the session, controller and UI don't change.
    /// </summary>
    public interface IPowerUp
    {
        PowerUpId Id { get; }
        bool CanActivate(IBingoSession session);
        void Activate(IBingoSession session, IEventPublisher events);
        /// <summary>0..1 while the effect is still running (for the UI ring), else 0.</summary>
        float ActiveFraction(IBingoSession session);
    }
}
