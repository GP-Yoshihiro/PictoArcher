using System;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>
    /// 1回のプレイの進行。ウェーブを順に始め（WaveSequence）、全滅したら休んで次へ。
    /// チュートリアルを渡されたときはウェーブ0から始め、ウェーブ0はチュートリアルに任せる（終わったら全滅と同じに扱う）。
    /// 50 をクリアしたら FinalCleared を出し、止まらずにエンドレス（51 から先）へ進む。
    /// プレイヤーが死んだら止め、少し待ってから IsOver を true にする（結果の画面へ移るのはシーン）。
    /// </summary>
    public sealed class RunSystem : ITickable, IDisposable, IWaveStatus
    {
        readonly RunDefinition _definition;
        readonly WaveSpawnSystem _spawner;
        readonly IPlayerStatus _player;
        readonly WaveSequence _sequence;
        readonly TutorialSystem _tutorial;
        bool _ended;
        float _endTimer;
        // 時間を数えるのはウェーブ1が始まってから（チュートリアルとそのあとの休みは記録に入れない）
        bool _counting;

        /// <param name="startWave">0 なら definition の始めるウェーブ。デバッグで変えるときだけ渡す。</param>
        /// <param name="tutorial">渡すとウェーブ0（チュートリアル）から始める（startWave は使わない）。</param>
        public RunSystem(RunDefinition definition, WaveSpawnSystem spawner, IPlayerStatus player, int startWave = 0, TutorialSystem tutorial = null)
        {
            if (definition.Waves.Count == 0) throw new ArgumentException("RunDefinition にウェーブが1つもない", nameof(definition));
            _definition = definition;
            _spawner = spawner;
            _player = player;
            _tutorial = tutorial;
            _sequence = new WaveSequence(tutorial != null ? 0 : startWave > 0 ? startWave : definition.StartWave, definition.RestSeconds);
            _sequence.WaveStarted += HandleWaveStarted;
            _sequence.FinalCleared += HandleFinalCleared;
            _spawner.Cleared += HandleCleared;
            if (_tutorial != null) _tutorial.Cleared += HandleCleared;
        }

        public int CurrentWave => _sequence.CurrentWave;
        public int TotalWaves => WaveLayout.TotalWaves;
        public int StageCount => _sequence.Phase == WavePhase.Fighting && _sequence.CurrentWave > 0 && !_ended ? _spawner.StageCount : 0;
        public int ReachedStage => _spawner.ReachedStage;
        /// <summary>50 をクリアしたら true（そのあとエンドレスで死んでもクリアのまま）。</summary>
        public bool IsCleared { get; private set; }
        /// <summary>50 をクリアしたときの ElapsedSeconds（クリアのタイム）。クリアしていなければ 0。</summary>
        public float ClearSeconds { get; private set; }
        public bool IsOver => _ended && _endTimer >= _definition.EndDelaySeconds;
        /// <summary>ウェーブ1が始まってから死ぬまでの Tick の合計（エンドレスの間も数える）。一時停止中は Tick が止まるので数えない。</summary>
        public float ElapsedSeconds { get; private set; }

        /// <summary>ウェーブを全滅させて休みに入った。引数は次に始まるウェーブの番号（障害物の切り替えに使う）。</summary>
        public event Action<int> RestStarted;

        /// <summary>50 をクリアした（1回だけ）。このあとも休みを挟んで 51 へ進む。</summary>
        public event Action FinalCleared;

        public void Begin() => _sequence.Begin();

        public void Tick(float deltaTime)
        {
            if (!_ended && _player.IsDead)
            {
                // 休みの間に死んでも、次のウェーブは始めない
                _sequence.Stop();
                _ended = true;
            }
            if (_ended)
            {
                _endTimer += deltaTime;
                return;
            }
            _sequence.Tick(deltaTime);
            if (_counting) ElapsedSeconds += deltaTime;
        }

        public void Dispose()
        {
            if (_tutorial != null) _tutorial.Cleared -= HandleCleared;
            _spawner.Cleared -= HandleCleared;
            _sequence.FinalCleared -= HandleFinalCleared;
            _sequence.WaveStarted -= HandleWaveStarted;
        }

        void HandleWaveStarted(int wave)
        {
            // ウェーブ0から始めるのは tutorial を渡されたときだけ（コンストラクター）なので、ここで _tutorial は null でない
            if (wave == 0)
            {
                _tutorial.Begin();
                return;
            }
            _counting = true;
            var definition = _definition.WaveFor(wave);
            int stages = WaveStages.Count(wave, _definition.ExtraStageFromWaves, definition.Spawns.Count);
            float lateHp = WaveHpScaling.LateGrowth(wave, _definition.EnemyLateHpGrowthFromWave, _definition.EnemyLateHpGrowthPerWave);
            float stageSeconds = WaveStages.Seconds(wave, WaveLayout.TotalWaves, _definition.StageSeconds, _definition.LastStageSeconds);
            _spawner.Begin(definition, WaveHpScaling.Multiplier(wave, _definition.EnemyHpGrowthPerWave) + lateHp, stages, stageSeconds,
                WaveDamageScaling.Multiplier(wave, _definition.EnemyDamageGrowthFromWave, _definition.EnemyDamageGrowthPerWave), 1f + lateHp);
        }

        void HandleCleared()
        {
            if (_ended) return;
            _sequence.NotifyCleared();
            if (_sequence.Phase == WavePhase.Resting) RestStarted?.Invoke(_sequence.CurrentWave);
        }

        void HandleFinalCleared()
        {
            IsCleared = true;
            ClearSeconds = ElapsedSeconds;
            FinalCleared?.Invoke();
        }
    }
}
