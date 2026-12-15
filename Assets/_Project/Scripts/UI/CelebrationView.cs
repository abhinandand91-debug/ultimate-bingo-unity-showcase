using Bingo.App.Views;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>
    /// Fires world-space confetti prefabs over the UI. Requires a Screen Space – Camera canvas
    /// (the particles sit between the camera and the canvas plane).
    /// </summary>
    public sealed class CelebrationView : MonoBehaviour, ICelebrationView
    {
        [Header("Prefabs")]
        [SerializeField] GameObject coneConfettiPrefab;
        [SerializeField] GameObject burstConfettiPrefab;

        [Header("Anchors (RectTransforms on the canvas)")]
        [SerializeField] RectTransform bottomLeft;
        [SerializeField] RectTransform bottomRight;
        [SerializeField] RectTransform centre;

        [Header("Placement")]
        [SerializeField] float towardCamera = 3f;
        [SerializeField] float lifetimeSeconds = 8f;
        [SerializeField] float cannonTiltDegrees = 14f;

        [Header("Cannon (units are canvas-world: the screen is ~10 tall)")]
        [SerializeField] float cannonSpeed = 11f;
        [SerializeField] float cannonEmitSeconds = 1.2f;
        [SerializeField] float cannonRate = 70f;

        [Header("Burst")]
        [SerializeField] float burstSpeed = 4.5f;
        [SerializeField] float burstEmitSeconds = 0.25f;
        [SerializeField] float burstRate = 420f;

        [Header("Shared")]
        [Tooltip("Start size. The prefab's mesh is a 10x10 Plane, so 0.01 renders ~0.1 canvas units (~20px).")]
        [SerializeField] Vector2 pieceSize = new Vector2(0.012f, 0.026f);
        [SerializeField] float gravity = 1f;
        [SerializeField] float pieceLifetime = 3.5f;
        [SerializeField, Range(0f, 1f)] float noiseStrength = 0.15f;

        public void Celebrate(CelebrationKind kind)
        {
            if (kind == CelebrationKind.Blackout)
            {
                Spawn(burstConfettiPrefab, centre, Quaternion.identity, burstSpeed, burstEmitSeconds, burstRate);
                SpawnCannons();
                return;
            }
            SpawnCannons();
        }

        void SpawnCannons()
        {
            // Two cannons from the bottom corners, aimed slightly inward.
            Spawn(coneConfettiPrefab, bottomLeft, Cannon(-cannonTiltDegrees), cannonSpeed, cannonEmitSeconds, cannonRate);
            Spawn(coneConfettiPrefab, bottomRight, Cannon(cannonTiltDegrees), cannonSpeed, cannonEmitSeconds, cannonRate);
        }

        /// <summary>Cone particle systems emit along local +Z, so rotate that to world up, then tilt.</summary>
        static Quaternion Cannon(float tiltZ) => Quaternion.Euler(0f, 0f, -tiltZ) * Quaternion.Euler(-90f, 0f, 0f);

        void Spawn(GameObject prefab, RectTransform anchor, Quaternion rotation, float speed, float emitSeconds, float rate)
        {
            if (prefab == null || anchor == null) return;

            Vector3 position = anchor.position;
            position.z -= towardCamera;

            var instance = Instantiate(prefab, position, rotation);
            Tune(instance, speed, emitSeconds, rate);
            Destroy(instance, lifetimeSeconds);
        }

        /// <summary>
        /// The packaged prefabs are authored for a far larger scene (0.02-unit pieces, 10x simulation speed),
        /// so size, speed, gravity and emission are re-targeted to this canvas at spawn time.
        /// </summary>
        void Tune(GameObject root, float speed, float emitSeconds, float rate)
        {
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                if (ps.gameObject != root)
                {
                    ps.gameObject.SetActive(false); // the glitter flash child isn't needed
                    continue;
                }

                var main = ps.main;
                main.loop = false;
                main.simulationSpeed = 1f;
                main.duration = emitSeconds;
                main.startLifetime = pieceLifetime;
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.75f, speed * 1.1f);
                main.startSize3D = false; // the prefab sizes X/Y/Z separately (0.02 x 1 x 1), which shears pieces
                main.startSize = new ParticleSystem.MinMaxCurve(pieceSize.x, pieceSize.y);
                main.gravityModifier = gravity;

                var emission = ps.emission;
                emission.rateOverTime = rate;

                var trails = ps.trails;
                trails.enabled = false; // the prefab's ribbon trails balloon with piece size; plain confetti reads better

                var noise = ps.noise;
                if (noise.enabled) noise.strengthMultiplier *= noiseStrength;

                ps.Play(true);
            }
        }
    }
}
