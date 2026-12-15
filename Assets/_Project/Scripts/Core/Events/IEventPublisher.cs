
namespace Bingo.Core
{
    /// <summary>Segregated: producers only see Publish, consumers only see Subscribe.</summary>
    public interface IEventPublisher
    {
        void Publish<TEvent>(TEvent evt);
    }
}
