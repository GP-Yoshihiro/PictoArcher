using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 1ウェーブの中の段階を進める判断。今の段階の敵が出てから、場に敵がいなくなるか、決めた秒数がたつかの早い方で次の段階へ進む。
    /// Tick は今の段階の敵が出終わってから呼ぶ（予兆の間は呼ばない）。最後の段階では進まない。
    /// </summary>
    public sealed class WaveStageTimer
    {
        readonly int _stageCount;
        readonly float _stageSeconds;
        float _elapsed;

        public WaveStageTimer(int stageCount, float stageSeconds)
        {
            if (stageCount < 1) throw new ArgumentOutOfRangeException(nameof(stageCount), "Stage count must be 1 or more.");
            if (stageSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(stageSeconds), "Stage seconds must be positive.");
            _stageCount = stageCount;
            _stageSeconds = stageSeconds;
        }

        public int CurrentStage { get; private set; }
        public int StageCount => _stageCount;
        public bool HasNext => !_stopped && CurrentStage < _stageCount - 1;
        bool _stopped;

        /// <summary>何段階目まで来たか（0 から。HUD の段階の点）。止めたら、最後の段階まで来たことにする。</summary>
        public int ReachedStage => _stopped ? _stageCount - 1 : CurrentStage;

        /// <summary>残りの段階を出さないことにする（ボスが倒れたとき）。</summary>
        public void Stop() => _stopped = true;

        /// <param name="fieldEmpty">場の敵（前の段階の残りも含む）が全部倒れた。</param>
        /// <returns>次の段階へ進んだら true（呼んだ側が次の段階の敵を出す）。</returns>
        public bool Tick(float deltaTime, bool fieldEmpty)
        {
            if (!HasNext) return false;
            _elapsed += deltaTime;
            if (!fieldEmpty && _elapsed < _stageSeconds) return false;
            CurrentStage++;
            _elapsed = 0f;
            return true;
        }
    }
}
