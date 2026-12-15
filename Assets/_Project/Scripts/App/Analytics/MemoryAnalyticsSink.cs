using System.Collections.Generic;

namespace Bingo.App
{
    /// <summary>Keeps everything it receives in a list. For tests.</summary>
    public sealed class MemoryAnalyticsSink : IAnalyticsSink
    {
        public readonly List<string> Events = new List<string>();
        public int Batches;

        public void Send(IReadOnlyList<string> jsonEvents)
        {
            Batches++;
            Events.AddRange(jsonEvents);
        }
    }
}
