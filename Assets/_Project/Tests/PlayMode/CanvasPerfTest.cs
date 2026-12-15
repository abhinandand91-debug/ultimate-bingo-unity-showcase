using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>
    /// Opt-in (BINGO_SHOT_DIR): plays a few seconds of a round and writes the average per-frame cost of the
    /// uGUI markers (canvas batching, layout, graphic rebuild) to perf.txt, so canvas changes can be compared.
    /// </summary>
    public class CanvasPerfTest
    {
        [UnityTest]
        public IEnumerator Measure_Canvas_Cost_During_A_Round()
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("BINGO_SHOT_DIR not set");
            Directory.CreateDirectory(dir);

            yield return BootHelper.LoadGameplayThroughBoot();
            yield return BootHelper.StartFirstLevel();
            yield return new WaitForSeconds(1f);

            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var recorders = new List<KeyValuePair<string, ProfilerRecorder>>();
            foreach (var h in handles)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                if (d.Name.StartsWith("Canvas.") || d.Name.StartsWith("UI.") || d.Name.StartsWith("Layout.")
                    || d.Name.StartsWith("Graphic.") || d.Name.StartsWith("Update.Canvas"))
                    recorders.Add(new KeyValuePair<string, ProfilerRecorder>(d.Name, ProfilerRecorder.StartNew(d.Category, d.Name, 600)));
            }

            int frames = 0;
            var cells = Object.FindObjectsByType<Bingo.UI.CellView>(FindObjectsSortMode.None);
            float end = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < end)
            {
                if (frames % 40 == 0) cells[(frames / 40) % cells.Length].GetComponent<Button>().onClick.Invoke();
                frames++;
                yield return null;
            }

            var sb = new StringBuilder($"frames={frames}\n");
            double total = 0;
            foreach (var kv in recorders)
            {
                var r = kv.Value;
                int n = r.Count;
                double sum = 0;
                for (int i = 0; i < n; i++) sum += r.GetSample(i).Value;
                double avgMs = n > 0 ? sum / n / 1e6 : 0;
                if (avgMs > 0) { sb.AppendLine($"{kv.Key} avg {avgMs:F4} ms/frame");  }
                total += avgMs;
                r.Dispose();
            }
            sb.AppendLine($"sum(all uGUI markers) {total:F4} ms/frame");
            File.WriteAllText(Path.Combine(dir, "perf.txt"), sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}
