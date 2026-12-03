namespace PictoArcher.Core
{
    /// <summary>StatusTracker.Tick の結果。その Tick で与える継続ダメージ（炎と毒、整数）。</summary>
    public readonly struct StatusTick
    {
        public StatusTick(int burn, int poison)
        {
            Burn = burn;
            Poison = poison;
        }

        public int Burn { get; }
        public int Poison { get; }
    }
}
