using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// ランキングの画面の1行に出す中身。1〜3位はメダル（Medal が 1〜3）、4位からは順位の数字。
    /// クリアした記録は ⏱ の時間、クリアしていない記録は到達したウェーブ（23/50）を出す。
    /// 50 を倒して先へ進んだ記録（エンドレス）は、∞ の絵と到達したウェーブ（63）も出す。
    /// </summary>
    public sealed class RankingLine
    {
        /// <summary>メダルを出す順位の下限（3位まで）。</summary>
        public const int MedalPlaces = 3;

        RankingLine(int rank, bool isCleared, bool isEndless, string waveText, string valueText, string weapon)
        {
            Rank = rank;
            IsCleared = isCleared;
            IsEndless = isEndless;
            WaveText = waveText;
            ValueText = valueText;
            Weapon = weapon;
        }

        /// <summary>順位（1から）。</summary>
        public int Rank { get; }

        /// <summary>1〜3位はその順位、4位からは 0（メダルなし）。</summary>
        public int Medal => Rank <= MedalPlaces ? Rank : 0;

        /// <summary>メダルのない行に出す順位の数字。</summary>
        public string RankText => DigitText.Count(Rank);

        public bool IsCleared { get; }

        /// <summary>50 を倒して先へ進んだ記録なら true（∞ の絵と WaveText を出す）。</summary>
        public bool IsEndless { get; }

        /// <summary>エンドレスで到達したウェーブ（63）。エンドレスでなければ空。</summary>
        public string WaveText { get; }

        /// <summary>クリアなら時間（12:34）、クリアしていなければ到達したウェーブ（23/50）。</summary>
        public string ValueText { get; }

        /// <summary>武器の名前（WeaponId の名前）。古い版から読み替えた記録は空。</summary>
        public string Weapon { get; }

        public static RankingLine From(int rank, RankingEntry entry)
        {
            if (rank < 1) throw new ArgumentOutOfRangeException(nameof(rank));
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            string value = entry.Cleared
                ? DigitText.Duration(entry.Seconds)
                : DigitText.Progress(entry.ReachedWave, WaveLayout.TotalWaves);
            bool endless = entry.Cleared && WaveLayout.IsEndless(entry.ReachedWave);
            string wave = endless ? DigitText.Count(entry.ReachedWave) : string.Empty;
            return new RankingLine(rank, entry.Cleared, endless, wave, value, entry.Weapon);
        }
    }
}
