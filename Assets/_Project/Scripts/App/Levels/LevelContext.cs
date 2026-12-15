namespace Bingo.App
{
    /// <summary>Remembers which level is selected and answers "is there a next one?".</summary>
    public sealed class LevelContext : ILevelContext
    {
        readonly LevelCatalog _catalog;
        int _current;

        public LevelContext(LevelCatalog catalog) { _catalog = catalog; }

        public int Count => _catalog != null ? _catalog.Count : 0;
        public int CurrentIndex => _current;
        public LevelDefinition Current => Count == 0 ? null : _catalog[_current];
        public bool HasNext => _current + 1 < Count;
        public LevelDefinition Get(int index) => _catalog[index];

        public void Select(int index) => _current = Count == 0 ? 0 : UnityEngine.Mathf.Clamp(index, 0, Count - 1);
    }
}
