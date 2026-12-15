using UnityEngine;

namespace Bingo.UI
{
    /// <summary>
    /// The B-I-N-G-O balls on the main menu. They hop one after another in a wave from left to right, squashing a little
    /// when they land, then pause and start again. Pure decoration: it only moves the images it is given.
    /// </summary>
    public sealed class TitleBallsView : MonoBehaviour
    {
        [SerializeField] RectTransform[] bodies;      // what moves (ball + letter)
        [SerializeField] RectTransform[] shadows;     // stay on the ground, shrink as the ball rises

        [Header("Motion")]
        [SerializeField] float hopHeight = 130f;
        [SerializeField] float hopSeconds = 0.6f;
        [Tooltip("Delay between one ball starting its hop and the next one starting.")]
        [SerializeField] float stagger = 0.13f;
        [Tooltip("Rest between two waves.")]
        [SerializeField] float pauseSeconds = 1.1f;
        [SerializeField] float tiltDegrees = 9f;

        Vector2[] _bodyRest;

        void Awake()
        {
            _bodyRest = new Vector2[bodies.Length];
            for (int i = 0; i < bodies.Length; i++) _bodyRest[i] = bodies[i].anchoredPosition;
        }

        void Update()
        {
            float cycle = stagger * bodies.Length + hopSeconds + pauseSeconds;
            float time = Time.unscaledTime % cycle;

            for (int i = 0; i < bodies.Length; i++)
            {
                // Progress through this ball's own hop: 0..1 while it is in the air, otherwise resting.
                float k = (time - i * stagger) / hopSeconds;
                bool airborne = k > 0f && k < 1f;

                float lift = airborne ? Mathf.Sin(k * Mathf.PI) : 0f;                 // 0 -> 1 -> 0
                bodies[i].anchoredPosition = _bodyRest[i] + Vector2.up * (hopHeight * lift);
                bodies[i].localRotation = Quaternion.Euler(0f, 0f, airborne ? Mathf.Sin(k * Mathf.PI * 2f) * tiltDegrees * (i % 2 == 0 ? 1f : -1f) : 0f);

                // Stretch while rising and falling fast, squash right after landing.
                float squash = 0f;
                if (airborne) squash = -0.06f * lift;
                else if (k >= 1f && k < 1.25f) squash = 0.14f * (1f - (k - 1f) / 0.25f);
                bodies[i].localScale = new Vector3(1f + squash, 1f - squash, 1f);

                if (shadows != null && i < shadows.Length)
                    shadows[i].localScale = Vector3.one * (1f - 0.35f * lift);
            }
        }
    }
}
