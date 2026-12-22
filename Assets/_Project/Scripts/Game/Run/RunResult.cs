using System;
using System.Collections.Generic;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>1回のプレイの結果。Battle が作り、GameContext.FinishRun で Result へ渡す。作ったら変わらない。</summary>
    public sealed class RunResult
    {
        readonly List<SkillId> _skills = new List<SkillId>();

        /// <param name="playSeconds">プレイの時間の合計（統計に足す）。負なら clearSeconds と同じにする。</param>
        public RunResult(RunOutcome outcome, int reachedWave, float clearSeconds, int coins, WeaponId weapon, IReadOnlyList<SkillId> skills, int kills = 0, float playSeconds = -1f)
        {
            if (kills < 0) throw new ArgumentOutOfRangeException(nameof(kills));
            // 上限はない（50 をクリアしたあとはエンドレスで先へ進む）
            if (reachedWave < 0) throw new ArgumentOutOfRangeException(nameof(reachedWave));
            if (!IsValidSeconds(clearSeconds)) throw new ArgumentOutOfRangeException(nameof(clearSeconds));
            if (playSeconds < 0f) playSeconds = clearSeconds;
            if (!IsValidSeconds(playSeconds)) throw new ArgumentOutOfRangeException(nameof(playSeconds));
            Outcome = outcome;
            ReachedWave = reachedWave;
            ClearSeconds = clearSeconds;
            PlaySeconds = playSeconds;
            Coins = coins;
            Weapon = weapon;
            Kills = kills;
            if (skills == null) return;
            // 同じ強化を重ねて取っても1つだけ、取った順に
            for (int i = 0; i < skills.Count; i++)
            {
                if (!_skills.Contains(skills[i])) _skills.Add(skills[i]);
            }
        }

        public RunOutcome Outcome { get; }
        public bool IsCleared => Outcome == RunOutcome.Cleared;
        public int ReachedWave { get; }
        /// <summary>記録に使う時間（秒。一時停止の間は数えない）。クリアなら 50 をクリアしたときのタイム、そうでなければプレイの時間。</summary>
        public float ClearSeconds { get; }
        /// <summary>プレイの時間の合計（秒。エンドレスの間も含む）。統計に足す。</summary>
        public float PlaySeconds { get; }
        /// <summary>50 をクリアしたあと、51 から先まで進んだなら true（∞ の行を出す）。</summary>
        public bool IsEndless => IsCleared && WaveLayout.IsEndless(ReachedWave);
        public int Coins { get; }
        public WeaponId Weapon { get; }
        /// <summary>倒した敵の数（分かれた敵や呼ばれた敵も1体ずつ数える）。</summary>
        public int Kills { get; }
        /// <summary>取った強化（重なりを除いて取った順）。</summary>
        public IReadOnlyList<SkillId> Skills => _skills;

        static bool IsValidSeconds(float seconds) => seconds >= 0f && !float.IsNaN(seconds) && !float.IsInfinity(seconds);
    }
}
