namespace Swip
{
    /// <summary>
    /// The feed draws its own controls over the game (a lock button on top; title, like rail and navigation at the bottom).
    /// Games keep their buttons out of these bands. The numbers are fractions of the screen height, from the feed's design
    /// on a typical phone (about 850 CSS px tall): a 7 rem band at the top for the HUD to sit under, 160 px at the bottom.
    /// </summary>
    public static class SwipLayout
    {
        public const float TopFraction = 0.13f;
        public const float BottomFraction = 0.19f;
    }
}
