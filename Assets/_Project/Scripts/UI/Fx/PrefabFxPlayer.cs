using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>
    /// Plays particle prefabs from an <see cref="FxLibrary"/> over the UI. Instances are pooled, re-scaled for the
    /// canvas, stripped of lights and sorted above the UI (the gameplay canvas is Screen Space – Camera, so
    /// world-space particles sit between the camera and the canvas plane).
    /// </summary>
    public sealed class PrefabFxPlayer : MonoBehaviour
    {
        sealed class Instance
        {
            public GameObject Go;
            public GameObject Prefab;
            public ParticleSystem[] Systems;
            public float Life;
            public Vector3 BaseScale;
            public int Generation;
        }

        [SerializeField] FxLibrary library;

        readonly Dictionary<GameObject, Stack<Instance>> _pool = new Dictionary<GameObject, Stack<Instance>>();
        readonly Dictionary<GameObject, Instance> _byObject = new Dictionary<GameObject, Instance>();
        Transform _root;

        public bool HasLibrary => library != null;

        void Awake()
        {
            // Not a child of the canvas: UI transforms carry the canvas scale.
            _root = new GameObject("FxPool").transform;
        }

        void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
        }

        readonly List<FxLibrary.Entry> _found = new List<FxLibrary.Entry>();

        public bool Has(FxId id) => library != null && library.Find(id, _found);

        /// <summary>Plays a one-shot effect. Returns false when the library has nothing for it.</summary>
        public bool Play(FxId id, Vector3 worldPosition, float scaleMultiplier = 1f)
        {
            if (library == null || !library.Find(id, _found)) return false;
            foreach (var entry in _found.ToArray())
            {
                var instance = Rent(entry.prefab, entry);
                Place(instance, entry, worldPosition, scaleMultiplier);
                StartCoroutine(ReturnLater(instance, entry));
            }
            return true;
        }

        /// <summary>Starts an effect that keeps running until <see cref="Stop"/> (menu ambience).</summary>
        public List<GameObject> Loop(FxId id, Vector3 worldPosition, float scaleMultiplier = 1f)
        {
            var started = new List<GameObject>();
            if (library == null || !library.Find(id, _found)) return started;
            foreach (var entry in _found.ToArray())
            {
                var instance = Rent(entry.prefab, entry);
                Place(instance, entry, worldPosition, scaleMultiplier);
                started.Add(instance.Go);
            }
            return started;
        }

        public void Stop(List<GameObject> loops)
        {
            if (loops == null) return;
            foreach (var go in loops)
            {
                if (go == null) continue;
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                go.SetActive(false);
                if (_byObject.TryGetValue(go, out var instance))
                {
                    instance.Generation++;
                    _pool[instance.Prefab].Push(instance);
                }
            }
            loops.Clear();
        }

        // ───────────────────────── internals ─────────────────────────

        Instance Rent(GameObject prefab, FxLibrary.Entry entry)
        {
            if (!_pool.TryGetValue(prefab, out var stack)) _pool[prefab] = stack = new Stack<Instance>();
            while (stack.Count > 0)
            {
                var reused = stack.Pop();
                if (reused.Go != null) return reused;
            }

            var go = Instantiate(prefab, _root);
            go.name = prefab.name;
            foreach (var light in go.GetComponentsInChildren<Light>(true)) Destroy(light);   // a UI-only game needs no lights

            var systems = go.GetComponentsInChildren<ParticleSystem>(true);
            float life = 0.5f;
            for (int i = 0; i < systems.Length; i++)
            {
                var main = systems[i].main;
                main.playOnAwake = false;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;   // so scaling the root scales sizes and speeds
                main.stopAction = ParticleSystemStopAction.None;
                if (!Mathf.Approximately(entry.speedScale, 1f)) main.startSpeedMultiplier *= entry.speedScale;
                if (!Mathf.Approximately(entry.lifetimeScale, 1f)) main.startLifetimeMultiplier *= entry.lifetimeScale;
                if (entry.riseSpeed > 0f)
                {
                    var drift = systems[i].velocityOverLifetime;
                    drift.enabled = true;
                    drift.space = ParticleSystemSimulationSpace.World;
                    drift.x = new ParticleSystem.MinMaxCurve(0f);
                    drift.y = new ParticleSystem.MinMaxCurve(entry.riseSpeed);
                    drift.z = new ParticleSystem.MinMaxCurve(0f);
                }
                float systemLife = (main.loop ? entry.emitSeconds : main.duration) + main.startLifetime.constantMax;
                if (main.startLifetime.mode == ParticleSystemCurveMode.TwoCurves || main.startLifetime.mode == ParticleSystemCurveMode.Curve)
                    systemLife = (main.loop ? entry.emitSeconds : main.duration) + main.startLifetime.curveMultiplier;
                life = Mathf.Max(life, systemLife + main.startDelay.constantMax);

                var renderer = systems[i].GetComponent<ParticleSystemRenderer>();
                if (renderer != null) renderer.sortingOrder = entry.sortingOrder + i;
            }

            var created = new Instance { Go = go, Prefab = prefab, Systems = systems, Life = Mathf.Min(life, 8f), BaseScale = go.transform.localScale };
            _byObject[go] = created;
            return created;
        }

        void Place(Instance instance, FxLibrary.Entry entry, Vector3 position, float scaleMultiplier)
        {
            instance.Generation++;
            var t = instance.Go.transform;
            t.position = position;
            t.localScale = instance.BaseScale * (entry.scale * scaleMultiplier);
            instance.Go.SetActive(true);
            foreach (var ps in instance.Systems)
            {
                ps.Clear(true);
                ps.Play(false);
            }
            if (entry.emitSeconds > 0f) StartCoroutine(StopEmitting(instance, entry.emitSeconds));
        }

        IEnumerator StopEmitting(Instance instance, float seconds)
        {
            int generation = instance.Generation;
            yield return new WaitForSecondsRealtime(seconds);
            if (instance.Go == null || instance.Generation != generation) yield break;
            foreach (var ps in instance.Systems) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        IEnumerator ReturnLater(Instance instance, FxLibrary.Entry entry)
        {
            int generation = instance.Generation;
            yield return new WaitForSecondsRealtime(instance.Life + 0.25f);
            if (instance.Go == null || instance.Generation != generation) yield break;
            instance.Go.SetActive(false);
            _pool[instance.Prefab].Push(instance);
        }
    }
}
