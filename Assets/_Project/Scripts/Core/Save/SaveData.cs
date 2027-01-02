using System;
using System.Collections.Generic;

namespace PictoArcher.Core
{
    /// <summary>
    /// 保存する中身（最高記録、コインの合計、前回の武器、チュートリアルを終えたか、ランキング、統計、音量、操作方法）。作ったあとは変わらない。
    /// 読み込んだファイルが壊れていても続けて遊べるように、作るときにおかしな値を直す（範囲の外、負、NaN、null）。
    /// 武器は Core が武器の種類を知らないので名前の文字列で持つ（読み戻しは Game）。
    /// </summary>
    public sealed class SaveData
    {
        readonly RankingEntry[] _ranking;

        /// <summary>ranking・stats・volume・control を省いたら、空・0・はじめの音量・指の追従。ranking は並べ直して写す。</summary>
        public SaveData(int bestWave, bool hasCleared, float bestClearSeconds, int coins, string weapon, bool tutorialDone = false,
            IReadOnlyList<RankingEntry> ranking = null, PlayStats stats = null, VolumeSettings volume = null, ControlMode control = ControlMode.FingerFollow)
        {
            bool validTime = !float.IsNaN(bestClearSeconds) && !float.IsInfinity(bestClearSeconds) && bestClearSeconds >= 0f;
            HasCleared = hasCleared && validTime;
            // クリアしたなら最後のウェーブまでは進んでいて、上限はない（エンドレスで 50 を超える）。クリアしていなければ 50 を超えない
            BestWave = HasCleared ? Math.Max(bestWave, WaveLayout.TotalWaves) : Math.Min(Math.Max(bestWave, 0), WaveLayout.TotalWaves);
            BestClearSeconds = HasCleared ? bestClearSeconds : 0f;
            Coins = Math.Max(coins, 0);
            Weapon = weapon ?? string.Empty;
            TutorialDone = tutorialDone;
            _ranking = new RankingTable(ranking).ToArray();
            Stats = stats ?? PlayStats.Zero();
            Volume = volume ?? VolumeSettings.Full();
            Control = control == ControlMode.Pad ? ControlMode.Pad : ControlMode.FingerFollow;   // 知らない番号は指の追従
        }

        /// <summary>何も保存していないとき（初めての起動、ファイルが壊れていたとき）。</summary>
        public static SaveData Empty() => new SaveData(0, false, 0f, 0, string.Empty);

        public static SaveData From(BestRecord record, int coins, string weapon, bool tutorialDone = false,
            RankingTable ranking = null, PlayStats stats = null, VolumeSettings volume = null, ControlMode control = ControlMode.FingerFollow)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            return new SaveData(record.BestWave, record.HasCleared, record.BestClearSeconds, coins, weapon, tutorialDone, ranking?.ToArray(), stats, volume, control);
        }

        public int BestWave { get; }
        public bool HasCleared { get; }
        /// <summary>クリアの最短タイム（秒）。HasCleared のときだけ意味がある。</summary>
        public float BestClearSeconds { get; }
        /// <summary>これまでに拾ったコインの合計。</summary>
        public int Coins { get; }
        /// <summary>前回選んだ武器の名前。空なら選んでいない。</summary>
        public string Weapon { get; }
        /// <summary>チュートリアル（ウェーブ0）を終えたか。終えていれば次のプレイはウェーブ1から始める。</summary>
        public bool TutorialDone { get; }

        /// <summary>ランキング（上から順、多くて RankingTable.Capacity 件）。</summary>
        public IReadOnlyList<RankingEntry> Ranking => _ranking;
        public PlayStats Stats { get; }
        public VolumeSettings Volume { get; }
        /// <summary>指（マウス）での動かし方。</summary>
        public ControlMode Control { get; }

        public BestRecord ToRecord() => new BestRecord(BestWave, HasCleared, BestClearSeconds);

        /// <summary>ランキングを書き換えられる表にして返す（毎回新しく作る）。</summary>
        public RankingTable ToRanking() => new RankingTable(_ranking);
    }
}
