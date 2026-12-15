using System.Collections.Generic;
using System.IO;
using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>
    /// Appends events to a local file, one JSON object per line. It is the stand-in for a real analytics backend:
    /// the data is complete and in a standard format, so a backend sink can be added next to it later without touching
    /// any game code. A failed write never throws.
    /// </summary>
    public sealed class JsonLinesFileAnalyticsSink : IAnalyticsSink
    {
        readonly string _path;

        public JsonLinesFileAnalyticsSink(string fileName = "analytics.jsonl")
        {
            _path = Path.Combine(Application.persistentDataPath, fileName);
        }

        public string FilePath => _path;

        public void Send(IReadOnlyList<string> jsonEvents)
        {
            try { File.AppendAllLines(_path, jsonEvents); }
            catch (IOException e) { Debug.LogWarning("Analytics: could not write " + _path + ": " + e.Message); }
        }
    }
}
