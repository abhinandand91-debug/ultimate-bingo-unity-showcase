using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>Describes one move of a ball between strip slots. Everything but <see cref="To"/>/<see cref="Scale"/> is optional.</summary>
    public struct BallMotion
    {
        public Vector2 To;
        public float Scale;
        public float Seconds;
        /// <summary>Seconds to wait before starting (used to stagger a wave of balls).</summary>
        public float Delay;
        /// <summary>Peak height of a parabolic hop/throw added on top of the straight path.</summary>
        public float ArcHeight;
        /// <summary>Extra rotation the face spins off while moving (ends upright).</summary>
        public float SpinDegrees;
        /// <summary>1 = fully lit (near), lower = darker (far away).</summary>
        public float Shade;
        public bool FadeOut;
        public bool SquashOnLand;
        public Action OnDone;
    }
}
