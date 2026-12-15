using UnityEngine;

namespace Bingo.UI
{
    /// <summary>Per-column (B, I, N, G, O) colours and ball sprites. Swap the asset to re-skin the game.</summary>
    [CreateAssetMenu(menuName = "Bingo/Ball Palette", fileName = "BallPalette")]
    public sealed class BallPalette : ScriptableObject
    {
        public Color[] columnColors =
        {
            new Color(0.98f, 0.78f, 0.15f), new Color(0.30f, 0.72f, 0.35f), new Color(0.25f, 0.55f, 0.90f),
            new Color(0.88f, 0.40f, 0.78f), new Color(0.90f, 0.20f, 0.20f)
        };

        public Sprite[] ballSprites;
        [Tooltip("Ball art used for golden balls (Golden Ball power-up). Empty = the column's normal ball.")]
        public Sprite goldenBallSprite;
        [Tooltip("Optional ready-made column header tiles (letter baked in). Empty = tinted generic tile + text.")]
        public Sprite[] headerSprites;
        [Tooltip("True when the header sprites already contain the B-I-N-G-O letter; false = the view draws the letter on a blank tile.")]
        public bool headerTilesHaveLetters;

        public Color ForColumn(int column) =>
            columnColors == null || columnColors.Length == 0 ? Color.white : columnColors[Mathf.Abs(column) % columnColors.Length];

        public Sprite HeaderSprite(int column) =>
            headerSprites == null || headerSprites.Length == 0 ? null : headerSprites[Mathf.Abs(column) % headerSprites.Length];

        public Sprite GoldenSprite => goldenBallSprite;

        public Sprite BallSprite(int column) =>
            ballSprites == null || ballSprites.Length == 0 ? null : ballSprites[Mathf.Abs(column) % ballSprites.Length];
    }
}
