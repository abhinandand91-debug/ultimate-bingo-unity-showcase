using Bingo.Core;
using UnityEngine;

namespace Bingo.App
{
    /// <summary>All the tunable numbers of the game in one asset (timings, scoring, power-ups, levels). Edit it in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Bingo/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Caller")]
        [Min(0.5f)] public float callIntervalSeconds = 5f;

        [Header("Flow")]
        [Min(0f)] public float resultDelaySeconds = 1.2f;

        [Header("Levels")]
        [Tooltip("The level list. Leave empty for a single free-play round (blackout) using the Round settings below.")]
        public LevelCatalog levels;

        [Header("Shop")]
        [Tooltip("What can be bought. Leave empty to have no shop.")]
        public ShopCatalog shop;

        [Header("Round")]
        [Tooltip("Round length in seconds; the clock counts down and the game ends at 0. Use 0 for no limit.")]
        [Min(0f)] public float roundSeconds = 120f;
        [Tooltip("Score needed for 1 / 2 / 3 stars on the result screen.")]
        public int[] starScores = { 600, 1500, 3000 };

        [Header("Randomness")]
        [Tooltip("0 = different game every time. Any other value gives a repeatable game (QA / replays).")]
        public int randomSeed;

        [Header("Testing")]
        [Tooltip("Call the numbers on the card first (row by row, skipping the free cell), then the rest at random. Only for testing wins: leave off for real play.")]
        public bool callCardNumbersFirst;

        [Header("Continuous play (the PlaySwip version)")]
        [Tooltip("Plays one game after another: no levels, loadout, tutorial or shop. Every game starts with the fixed power-ups below, fully stocked, and the result screen only offers Play Again.")]
        public bool continuousPlay;

        [Header("Inventory")]
        [Tooltip("Charges of every power-up a new player starts with (granted once, never again).")]
        [Min(0)] public int starterCharges = 3;

        [Header("Power-ups (order = button order)")]
        public PowerUpSettings[] powerUps = PowerUpSettings.Defaults();
        [Tooltip("How many power-up buttons a game shows. The bar auto-sizes to fit them.")]
        [Range(1, 6)] public int maxEquipped = 5;
        [Tooltip("Which power-ups are equipped, in button order. Empty = the first 'Max Equipped' entries of the list above.")]
        public PowerUpId[] loadout;

        [Header("Scoring")]
        public ScoringSettings scoring = new ScoringSettings();
    }
}
