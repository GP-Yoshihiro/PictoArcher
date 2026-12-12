using System;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 敵が受けたダメージの数字を、当たった所に出して浮かせ、消えたら使い回しに戻す。
    /// 数字はあらかじめ決まった数だけ作っておき、全部出ているときは、いちばん古いものを使い回す。
    /// ほぼ同時に近い所へ出た数字（増えた弾が同じ敵に当たったときなど）は、重ならないようにずらす。
    /// </summary>
    public sealed class DamageNumberSystem : ITickable, IDisposable
    {
        readonly IEnemyEvents _events;
        readonly DamageNumberSettings _settings;
        readonly DamageNumberView[] _views;
        readonly FloatingNumber[] _motions;
        readonly Vector2[] _origins;
        readonly SlotPool _pool;
        readonly NumberStack _stack;

        public DamageNumberSystem(IEnemyEvents events, DamageNumberSettings settings)
        {
            _events = events;
            _settings = settings;
            int size = settings.PoolSize;
            _views = new DamageNumberView[size];
            _motions = new FloatingNumber[size];
            _origins = new Vector2[size];
            _pool = new SlotPool(size);
            _stack = new NumberStack(size, settings.StackWindow, settings.StackRadius, settings.StackStep, settings.MaxStack,
                settings.Duration, settings.RiseDistance);
            for (int i = 0; i < size; i++)
            {
                _views[i] = UnityEngine.Object.Instantiate(settings.Prefab);
                _views[i].Init();
                _motions[i] = new FloatingNumber(settings.Duration, settings.RiseDistance, settings.FadeStart);
            }
            _events.Damaged += HandleDamaged;
        }

        /// <summary>今出ている数字の数（テスト用）。</summary>
        public int ActiveCount => _pool.InUseCount;

        void HandleDamaged(DamageReport report)
        {
            int slot = _pool.Rent();
            var origin = report.Position + _settings.SpawnOffset + _stack.Place(slot, report.Position);
            _origins[slot] = origin;
            _motions[slot].Begin();
            float scale = report.Killed ? _settings.KillScale : _settings.Scale;
            _views[slot].Begin(origin, report.Amount, _settings.Color, scale);
        }

        public void Tick(float deltaTime)
        {
            _stack.Tick(deltaTime);
            for (int i = 0; i < _views.Length; i++)
            {
                if (!_pool.IsInUse(i)) continue;
                var motion = _motions[i];
                if (!motion.Tick(deltaTime))
                {
                    _views[i].Hide();
                    _pool.Return(i);
                    _stack.Release(i);
                    continue;
                }
                _views[i].Show(_origins[i] + new Vector2(0f, motion.Rise), motion.Alpha);
            }
        }

        public void Dispose()
        {
            _events.Damaged -= HandleDamaged;
            for (int i = 0; i < _views.Length; i++)
            {
                if (_views[i] != null) UnityEngine.Object.Destroy(_views[i].gameObject);
            }
        }
    }
}
