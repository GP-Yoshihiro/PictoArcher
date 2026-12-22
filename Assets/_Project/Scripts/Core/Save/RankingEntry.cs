using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// ランキングの1行（1回のプレイの記録）。作ったあとは変わらない。
    /// 読み込んだファイルが壊れていても続けて遊べるように、作るときにおかしな値を直す。武器は名前の文字列で持つ（空ならわからない）。
    /// </summary>
    public sealed class RankingEntry
    {
        public RankingEntry(int reachedWave, bool cleared, float seconds, string weapon)
        {
            bool validTime = !float.IsNaN(seconds) && !float.IsInfinity(seconds) && seconds >= 0f;
            Seconds = validTime ? seconds : 0f;
            Cleared = cleared && validTime;
            // クリアしたなら最後のウェーブまでは進んでいて、上限はない（エンドレスで 50 を超える）。クリアしていなければ 50 を超えない
            ReachedWave = Cleared ? Math.Max(reachedWave, WaveLayout.TotalWaves) : Math.Min(Math.Max(reachedWave, 0), WaveLayout.TotalWaves);
            Weapon = weapon ?? string.Empty;
        }

        public int ReachedWave { get; }
        public bool Cleared { get; }
        /// <summary>プレイの時間（秒）。クリアしたなら 50 を倒したときのクリアのタイム。</summary>
        public float Seconds { get; }
        /// <summary>使った武器の名前。空ならわからない（版2までの保存から作った行）。</summary>
        public string Weapon { get; }

        /// <summary>other より上に並ぶなら true。先まで進んだほうが上で、同じならクリアが先、それも同じなら速いほう。</summary>
        public bool RanksAbove(RankingEntry other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (ReachedWave != other.ReachedWave) return ReachedWave > other.ReachedWave;
            if (Cleared != other.Cleared) return Cleared;
            return Seconds < other.Seconds;
        }
    }
}
