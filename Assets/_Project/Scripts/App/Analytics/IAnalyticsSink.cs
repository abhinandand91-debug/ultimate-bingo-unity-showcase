using System.Collections.Generic;

namespace Bingo.App
{
    /// <summary>Somewhere analytics events can be sent: a log, a file, or (later) a real analytics backend.</summary>
    public interface IAnalyticsSink
    {
        void Send(IReadOnlyList<string> jsonEvents);
    }
}
