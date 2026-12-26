using System;

namespace PictoArcher.Core
{
    public sealed class WaveSequence
    {
        public const float DefaultRestSeconds = 1.5f;

        readonly float _restSeconds;
        float _restElapsed;

        public int CurrentWave { get; private set; }
        public WavePhase Phase { get; private set; } = WavePhase.NotStarted;
        public event Action<int> WaveStarted;
        /// <summary>最後のウェーブ（50）を倒したとき（1回だけ）。止まらずに休みを挟んで 51 へ進む。</summary>
        public event Action FinalCleared;

        public WaveSequence(int startWave, float restSeconds)
        {
            if (startWave < 0) throw new ArgumentOutOfRangeException(nameof(startWave));
            CurrentWave = startWave;
            _restSeconds = restSeconds;
        }

        public void Begin()
        {
            if (Phase != WavePhase.NotStarted) return;
            Phase = WavePhase.Fighting;
            WaveStarted?.Invoke(CurrentWave);
        }

        public void NotifyCleared()
        {
            if (Phase != WavePhase.Fighting) return;
            bool final = CurrentWave == WaveLayout.TotalWaves;
            CurrentWave++;
            _restElapsed = 0f;
            Phase = WavePhase.Resting;
            if (final) FinalCleared?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            if (Phase != WavePhase.Resting) return;
            _restElapsed += deltaTime;
            if (_restElapsed < _restSeconds) return;
            _restElapsed = 0f;
            Phase = WavePhase.Fighting;
            WaveStarted?.Invoke(CurrentWave);
        }

        public void Stop()
        {
            Phase = WavePhase.Stopped;
        }
    }
}
