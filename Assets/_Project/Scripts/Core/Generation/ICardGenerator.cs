namespace Bingo.Core
{
    /// <summary>Creates the player's card.</summary>
    public interface ICardGenerator
    {
        BingoCard Generate(BingoVariant variant);
    }
}
