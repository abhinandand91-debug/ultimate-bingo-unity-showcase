using UnityEngine;

namespace Bingo.App
{
    /// <summary>The ordered list of levels. Level N+1 unlocks when level N is won.</summary>
    [CreateAssetMenu(menuName = "Bingo/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] LevelDefinition[] levels = new LevelDefinition[0];

        /// <summary>Which builder migrations have run on this asset (so a rebuild never undoes hand edits).</summary>
        [HideInInspector] public int schema;

        public LevelDefinition[] Levels { get => levels; set => levels = value; }
        public int Count => levels?.Length ?? 0;
        public LevelDefinition this[int index] => levels[index];
    }
}
