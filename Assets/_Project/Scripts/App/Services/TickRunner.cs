using System.Collections.Generic;

namespace Bingo.App
{
    /// <summary>Plain-C# update loop. One MonoBehaviour pumps it; everything else stays Unity-free and testable.</summary>
    public sealed class TickRunner : ITickRunner
    {
        readonly List<ITickable> _tickables = new List<ITickable>();
        readonly List<ITickable> _snapshot = new List<ITickable>();

        public void Add(ITickable tickable)
        {
            if (!_tickables.Contains(tickable)) _tickables.Add(tickable);
        }

        public void Remove(ITickable tickable) => _tickables.Remove(tickable);

        public void Tick(float deltaTime)
        {
            _snapshot.Clear();
            _snapshot.AddRange(_tickables);

            for (int i = 0; i < _snapshot.Count; i++)
            {
                // A tickable may have been removed by an earlier one this frame.
                if (_tickables.Contains(_snapshot[i])) _snapshot[i].Tick(deltaTime);
            }
        }
    }
}
