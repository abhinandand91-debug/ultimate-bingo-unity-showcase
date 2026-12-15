using System;
using System.Collections.Generic;

namespace Bingo.Infrastructure
{
    /// <summary>
    /// Decides which clips play for one sound id: every layered entry, plus one random pick from the
    /// non-layered ones (so repeated actions don't sound identical).
    /// </summary>
    public static class SfxSelection
    {
        /// <param name="randomBelow">Returns a value in [0, n); injected so tests are deterministic.</param>
        public static List<AudioLibrary.Entry> Pick(IReadOnlyList<AudioLibrary.Entry> entries, Func<int, int> randomBelow)
        {
            var picked = new List<AudioLibrary.Entry>();
            var alternatives = new List<AudioLibrary.Entry>();

            foreach (var entry in entries)
            {
                if (entry.clip == null) continue;
                if (entry.layered) picked.Add(entry);
                else alternatives.Add(entry);
            }

            if (alternatives.Count > 0) picked.Add(alternatives[randomBelow(alternatives.Count)]);
            return picked;
        }
    }
}
