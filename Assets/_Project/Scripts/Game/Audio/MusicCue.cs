namespace PictoArcher.Game
{
    /// <summary>流す曲の場面。戦いの曲はウェーブで決まる（SoundTable.BattleMusicFor）。</summary>
    public enum MusicCue
    {
        /// <summary>曲を止める。</summary>
        Silence,
        Home,
        Battle,
    }
}
