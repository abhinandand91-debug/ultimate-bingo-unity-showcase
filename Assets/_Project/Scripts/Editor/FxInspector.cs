using System.Text;
using UnityEditor;
using UnityEngine;

namespace Bingo.EditorTools
{
    /// <summary>Batch helper: prints the particle settings of every imported Epic Toon FX prefab (loop, duration, sizes, lights).</summary>
    public static class FxInspector
    {
        public static void Dump()
        {
            var sb = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/ThirdParty/EpicToonFX/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var systems = go.GetComponentsInChildren<ParticleSystem>(true);
                float maxDur = 0, maxLife = 0, maxSize = 0, maxSpeed = 0; bool anyLoop = false; int mesh = 0, trails = 0;
                foreach (var ps in systems)
                {
                    var m = ps.main;
                    anyLoop |= m.loop;
                    maxDur = Mathf.Max(maxDur, m.duration);
                    maxLife = Mathf.Max(maxLife, m.startLifetime.constantMax);
                    maxSize = Mathf.Max(maxSize, m.startSize.constantMax);
                    maxSpeed = Mathf.Max(maxSpeed, m.startSpeed.constantMax);
                    if (ps.GetComponent<ParticleSystemRenderer>().renderMode == ParticleSystemRenderMode.Mesh) mesh++;
                    if (ps.trails.enabled) trails++;
                }
                sb.AppendLine($"[FX] {go.name,-34} ps={systems.Length,2} loop={anyLoop,-5} dur={maxDur,5:F1} life<={maxLife,4:F1} size<={maxSize,5:F2} speed<={maxSpeed,5:F1} mesh={mesh} trails={trails} lights={go.GetComponentsInChildren<Light>(true).Length} scale={go.transform.localScale.x:F2}");
            }
            Debug.Log(sb.ToString());
        }
    }
}
