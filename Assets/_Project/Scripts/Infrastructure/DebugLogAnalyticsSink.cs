using System.Collections.Generic;
using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>Prints each event to the Unity console. Handy while developing.</summary>
    public sealed class DebugLogAnalyticsSink : IAnalyticsSink
    {
        public void Send(IReadOnlyList<string> jsonEvents)
        {
            foreach (var line in jsonEvents) Debug.Log("[analytics] " + line);
        }
    }
}
