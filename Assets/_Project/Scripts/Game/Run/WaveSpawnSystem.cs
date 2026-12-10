using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 1ウェーブの出現と全滅の見張り。ウェーブの敵を段階（群れ）に分け、Begin で最初の段階の出現位置に同時に予兆を出す。
    /// 段階の敵が出たあと、場の敵が全部倒れるか決めた秒数がたつかの早い方で次の段階を出す（WaveStageTimer）。
    /// 出た敵は WaveProgress に登録し、最後の段階の予兆が終わったら出し終わりにし、分裂の子を含めて全部死んだら Cleared を出す。
    /// 中ボス・ボスが倒れたら、残りの段階と出かけの予兆はやめる（残っている敵を倒せばクリア）。
    /// </summary>
    public sealed class WaveSpawnSystem : ITickable, IDisposable
    {
        struct Tracked
        {
            public IEnemyTarget Enemy;
            public int Id;
        }

        readonly EnemySystem _enemies;
        readonly List<Tracked> _alive = new List<Tracked>();
        WaveProgress _progress;
        WaveDefinition _wave;
        int[] _stageSizes;
        WaveStageTimer _stages;
        int _nextSpawnIndex;
        bool _waitingForSpawns;
        int _nextId;

        public event Action Cleared;

        /// <summary>今のウェーブの段階の数（まだ始めていなければ 0）。</summary>
        public int StageCount => _stages != null ? _stages.StageCount : 0;
        /// <summary>何段階目まで出したか（0 から）。ボスが倒れて残りをやめたら、最後まで出したことにする。</summary>
        public int ReachedStage => _stages != null ? _stages.ReachedStage : 0;

        public WaveSpawnSystem(EnemySystem enemies)
        {
            _enemies = enemies;
            _enemies.Spawned += HandleSpawned;
            _enemies.Died += HandleDied;
        }

        /// <param name="hpMultiplier">ふつうの敵の HP の倍率（ウェーブが進むほど大きい）。中ボス・ボスには掛けない。</param>
        /// <param name="stageCount">敵を何段階に分けて出すか（WaveStages.Count）。並びの前から均等に分ける。</param>
        /// <param name="stageSeconds">段階の敵が出てから、倒しきらなくても次の段階を出すまでの秒数。</param>
        /// <param name="damageMultiplier">ふつうの敵がプレイヤーに与えるダメージの倍率（2周目で上がる）。中ボス・ボスには掛けない。</param>
        /// <param name="bossHpMultiplier">中ボス・ボスの HP の倍率（後半の上乗せ）。出るたびの伸びのあとに掛ける。</param>
        public void Begin(WaveDefinition wave, float hpMultiplier = 1f, int stageCount = 1, float stageSeconds = 1f, float damageMultiplier = 1f,
            float bossHpMultiplier = 1f)
        {
            if (_waitingForSpawns) throw new InvalidOperationException("前のウェーブを出し終わる前に、次のウェーブは始められません");
            if (_progress != null) _progress.Cleared -= HandleCleared;
            _alive.Clear();
            _progress = new WaveProgress();
            _progress.Cleared += HandleCleared;
            _enemies.SetHpMultiplier(hpMultiplier);
            _enemies.SetBossHpMultiplier(bossHpMultiplier);
            _enemies.SetDamageMultiplier(damageMultiplier);
            _wave = wave;
            _stageSizes = WaveStages.Split(wave.Spawns.Count, stageCount);
            _stages = new WaveStageTimer(stageCount, stageSeconds);
            _nextSpawnIndex = 0;
            SpawnStage(0);
            _waitingForSpawns = true;
        }

        public void Tick(float deltaTime)
        {
            // 予兆が終わって敵になるまで待つ（段階の時間は、敵が出てから数える）
            if (!_waitingForSpawns || _enemies.PendingCount > 0) return;
            if (_stages.HasNext)
            {
                if (_stages.Tick(deltaTime, _alive.Count == 0)) SpawnStage(_stages.CurrentStage);
                return;
            }
            // 最後の段階の予兆が全部終わったら、出し終わり（敵が0体なら、ここでクリアになる）
            _waitingForSpawns = false;
            _progress.FinishSpawning();
        }

        public void Dispose()
        {
            if (_progress != null) _progress.Cleared -= HandleCleared;
            _enemies.Died -= HandleDied;
            _enemies.Spawned -= HandleSpawned;
            _alive.Clear();
        }

        void SpawnStage(int stage)
        {
            var spawns = _wave.Spawns;
            for (int i = 0; i < _stageSizes[stage]; i++, _nextSpawnIndex++)
            {
                var spawn = spawns[_nextSpawnIndex];
                _enemies.Spawn(spawn.Enemy, spawn.Position, _wave.TelegraphSeconds, _wave.Tier, spawn.Upgraded, new EnemyPair(_wave.GroupA, _wave.GroupB));
            }
        }

        void HandleSpawned(IEnemyTarget enemy)
        {
            if (_progress == null) return;
            int id = _nextId++;
            _alive.Add(new Tracked { Enemy = enemy, Id = id });
            _progress.RegisterEnemy(id);
        }

        // EnemyDeath は敵そのものを持たないので、死んでいて同じ位置にいる1体を探す
        // （分裂する敵は子を出すまで Died が遅れて届くので、IsAlive だけで探すと早くクリアになる）
        // EnemyDeath に敵の参照がないので、死んでいて位置が同じ敵で数える。
        // まだ数えていない死んだ敵は、Died がこれから届く敵だけ（分裂の親も、子を出した次の Tick の始めに届き、見た目はまだ消えていない）
        void HandleDied(EnemyDeath death)
        {
            if (_waitingForSpawns && death.Definition != null && death.Definition.IsBoss) StopStages();
            int fallback = -1;
            for (int i = 0; i < _alive.Count; i++)
            {
                var tracked = _alive[i];
                if (tracked.Enemy.IsAlive) continue;
                if (fallback < 0) fallback = i;
                if (tracked.Enemy.Position != death.Position) continue;
                MarkKilledAt(i);
                return;
            }
            // 位置が食い違っても、ウェーブが終わらなくならないよう、先頭の死んだ敵で数える
            if (fallback >= 0) MarkKilledAt(fallback);
        }

        void StopStages()
        {
            if (!_stages.HasNext && _enemies.PendingCount == 0) return;
            _stages.Stop();
            _enemies.CancelWaveSpawns();
        }

        void MarkKilledAt(int index)
        {
            var tracked = _alive[index];
            _alive.RemoveAt(index);
            _progress.MarkKilled(tracked.Id);
        }

        void HandleCleared() => Cleared?.Invoke();
    }
}
