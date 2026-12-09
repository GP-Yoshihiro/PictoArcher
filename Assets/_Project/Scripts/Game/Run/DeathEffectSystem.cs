using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 「敵の死亡時」の強化（設計書 §9 の 11・12）：縦・横・円の爆発と、まわりの敵の吸い寄せ。
    /// IEnemyEvents.Died で死んだ位置を覚え、Tick でまとめて処理する（爆発で死んだ敵の爆発も、同じ Tick の中で続けて起こる）。
    /// 爆発のダメージは 量 × 段階 を ShotTraits で倍にしたもの（種類は爆発）。範囲は AreaScale で広がる。吸い寄せは EnemyUnit.Pull。
    /// 吸い寄せは一度起きると、SecondarySeconds（クールタイム）の間は起きない（爆発は毎回起きる）。
    /// 量・長さ・秒数・見た目は SkillDefinition の調整値。強化の段階は LevelUpSystem.SkillTaken で受ける。
    /// </summary>
    public sealed class DeathEffectSystem : ITickable, IDisposable
    {
        const int MaxPerTick = 64;

        readonly SkillCatalog _catalog;
        readonly LevelUpSystem _levelUp;
        readonly IEnemyEvents _events;
        readonly EnemyRegistry _enemies;
        readonly PlayerProjectileSystem _shots;
        readonly Queue<Vector2> _deaths = new Queue<Vector2>();
        readonly List<IEnemyTarget> _targets = new List<IEnemyTarget>();
        int _vertical;
        int _horizontal;
        int _ring;
        int _pull;
        IntervalGate _pullGate;

        public DeathEffectSystem(SkillCatalog catalog, LevelUpSystem levelUp, IEnemyEvents events, EnemyRegistry enemies, PlayerProjectileSystem shots)
        {
            _catalog = catalog;
            _levelUp = levelUp;
            _events = events;
            _enemies = enemies;
            _shots = shots;
            _levelUp.SkillTaken += OnSkillTaken;
            _events.Died += OnDied;
        }

        /// <summary>吸い寄せや爆発の順番待ちの数（テスト用）。</summary>
        public int PendingCount => _deaths.Count;

        public void Dispose()
        {
            _levelUp.SkillTaken -= OnSkillTaken;
            _events.Died -= OnDied;
        }

        void OnSkillTaken(SkillId id, int stack)
        {
            switch (id)
            {
                case SkillId.DeathBlastVertical: _vertical = stack; break;
                case SkillId.DeathBlastHorizontal: _horizontal = stack; break;
                case SkillId.DeathBlastRing: _ring = stack; break;
                case SkillId.DeathPull:
                    _pull = stack;
                    if (_pullGate == null) _pullGate = new IntervalGate(PullCooldown());
                    break;
            }
        }

        void OnDied(EnemyDeath death)
        {
            if (_vertical + _horizontal + _ring + _pull > 0) _deaths.Enqueue(death.Position);
        }

        public void Tick(float deltaTime)
        {
            _pullGate?.Tick(deltaTime);
            int budget = MaxPerTick;
            while (_deaths.Count > 0 && budget-- > 0)
            {
                var position = _deaths.Dequeue();
                if (_pull > 0 && _pullGate.TryPass()) Pull(position);
                if (_vertical > 0) Blast(SkillId.DeathBlastVertical, BlastShape.Vertical, _vertical, position);
                if (_horizontal > 0) Blast(SkillId.DeathBlastHorizontal, BlastShape.Horizontal, _horizontal, position);
                if (_ring > 0) Blast(SkillId.DeathBlastRing, BlastShape.Ring, _ring, position);
            }
            _deaths.Clear();   // 上限を超えた分は捨てる（連鎖が止まらなくならないように）
        }

        void Blast(SkillId id, BlastShape shape, int stack, Vector2 center)
        {
            var definition = _catalog.DefinitionOf(id);
            if (definition == null) return;
            var traits = _shots.Traits;
            float length = (definition.Distance + definition.VisualPerStack * (stack - 1)) * traits.AreaScale;
            float halfWidth = definition.SecondaryDistance * traits.AreaScale;
            int damage = traits.ScaleDamage(Mathf.RoundToInt(definition.AmountPerStack * stack));

            // 当てて死ぬと一覧が変わるので、先に集めてから当てる
            _targets.Clear();
            var active = _enemies.Active;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].IsAlive && BlastArea.Contains(shape, center, active[i].Position, length, halfWidth)) _targets.Add(active[i]);
            }
            for (int i = 0; i < _targets.Count; i++) _targets[i].TakeHit(new Damage(damage, DamageKind.Explosion));

            if (definition.EffectVisual == null) return;
            var size = shape == BlastShape.Vertical ? new Vector2(halfWidth * 2f, length * 2f)
                : shape == BlastShape.Horizontal ? new Vector2(length * 2f, halfWidth * 2f)
                : new Vector2(length * 2f, length * 2f);
            _shots.PlayEffect(center, 0f, size, definition.EffectVisual, definition.Seconds);
        }

        float PullCooldown()
        {
            var definition = _catalog.DefinitionOf(SkillId.DeathPull);
            return definition != null ? definition.SecondarySeconds : 0f;
        }

        void Pull(Vector2 center)
        {
            var definition = _catalog.DefinitionOf(SkillId.DeathPull);
            if (definition == null) return;
            float radius = definition.Distance * _shots.Traits.AreaScale;
            _enemies.FindWithin(center, radius, _targets);
            for (int i = 0; i < _targets.Count; i++)
            {
                if (_targets[i] is IEnemyPullable pullable && _targets[i].IsAlive)
                {
                    pullable.Pull(center, definition.AmountPerStack * _pull, definition.Seconds);
                }
            }
            if (definition.EffectVisual != null)
            {
                _shots.PlayEffect(center, 0f, new Vector2(radius * 2f, radius * 2f), definition.EffectVisual, definition.Seconds);
            }
        }
    }
}
