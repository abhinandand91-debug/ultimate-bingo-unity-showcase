namespace Bingo.Core
{
    /// <summary>A single called ball, e.g. "N 42".</summary>
    public readonly struct BingoBall
    {
        public int Number { get; }
        public int Column { get; }
        public char Letter { get; }

        public BingoBall(int number, int column, char letter)
        {
            Number = number;
            Column = column;
            Letter = letter;
        }

        public override string ToString() => $"{Letter}{Number}";
    }
}
