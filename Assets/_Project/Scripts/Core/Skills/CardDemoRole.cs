namespace PictoArcher.Core
{
    /// <summary>実演に出る役者の役。どの絵を当てるかは Game の側（CardDemoSettings）が決める。</summary>
    public enum CardDemoRole
    {
        Player,
        Enemy,
        Shot,
        Blast,
        PullRing,
        Experience,
        Coin,
        Orbiter,
        /// <summary>雷の稲妻。Size.x が長さ、Size.y が太さ。</summary>
        Bolt,
        /// <summary>HP や経験値のバー、壁の線。</summary>
        Bar,
    }
}
