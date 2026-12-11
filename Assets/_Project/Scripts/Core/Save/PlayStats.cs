using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// これまでのプレイの統計（遊んだ回数、クリアした回数、倒した敵の合計、遊んだ時間の合計）。作ったあとは変わらない（Add は新しいものを返す）。
    /// おかしな値は作るときに直し、合計は int の一番大きい値で止める。
    /// </summary>
    public sealed class PlayStats
    {
        public PlayStats(int plays, int clears, int kills, float playSeconds)
        {
            Plays = Math.Max(plays, 0);
            Clears = Math.Min(Math.Max(clears, 0), Plays);
            Kills = Math.Max(kills, 0);
            PlaySeconds = IsUsable(playSeconds) ? playSeconds : 0f;
        }

        public static PlayStats Zero() => new PlayStats(0, 0, 0, 0f);

        public int Plays { get; }
        public int Clears { get; }
        public int Kills { get; }
        /// <summary>遊んだ時間の合計（秒。一時停止の間は数えない）。</summary>
        public float PlaySeconds { get; }

        /// <summary>1回のプレイを足したものを返す。負や NaN の値は 0 として足す。</summary>
        public PlayStats Add(bool cleared, int kills, float seconds) => new PlayStats(
            Sum(Plays, 1),
            Sum(Clears, cleared ? 1 : 0),
            Sum(Kills, Math.Max(kills, 0)),
            Math.Min(PlaySeconds + (IsUsable(seconds) ? seconds : 0f), float.MaxValue));

        static int Sum(int a, int b) => (int)Math.Min((long)a + b, int.MaxValue);

        static bool IsUsable(float seconds) => !float.IsNaN(seconds) && !float.IsInfinity(seconds) && seconds >= 0f;
    }
}
