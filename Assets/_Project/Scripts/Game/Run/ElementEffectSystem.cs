using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 炎・氷・毒・雷の強化（設計書 §9 の 8）。弾・爆発・光線が敵に当たるたび（PlayerProjectileSystem.EnemyHit）に、
    /// ShotTraits に入っている状態異常を当たった敵にかけ、雷は近くの敵へ連鎖して当てる。
    /// 連鎖で当てるダメージは「当てたダメージ × 割合」（最低 1、種類は雷）。連鎖先の選び方は LightningChain。
    /// 連鎖の線は、雷の強化の見た目（SkillDefinition.EffectVisual）を細く伸ばして出す。連鎖は連鎖を呼ばない。
    /// </summary>
    public sealed class ElementEffectSystem : IDisposable
    {
        readonly PlayerProjectileSystem _shots;
        readonly EnemyRegistry _enemies;
        readonly SkillDefinition _lightning;
        readonly List<Vector2> _positions = new List<Vector2>();
        readonly List<IEnemyTarget> _candidates = new List<IEnemyTarget>();
        readonly List<IEnemyTarget> _picked = new List<IEnemyTarget>();
        readonly List<int> _indexes = new List<int>();

        public ElementEffectSystem(PlayerProjectileSystem shots, EnemyRegistry enemies, SkillCatalog catalog)
        {
            _shots = shots;
            _enemies = enemies;
            _lightning = catalog.DefinitionOf(SkillId.Lightning);
            _shots.EnemyHit += OnEnemyHit;
        }

        public void Dispose() => _shots.EnemyHit -= OnEnemyHit;

        void OnEnemyHit(IEnemyTarget enemy, int damage)
        {
            var traits = _shots.Traits;
            if (traits.Burn.HasValue) enemy.ApplyStatus(traits.Burn.Value);
            if (traits.Freeze.HasValue) enemy.ApplyStatus(traits.Freeze.Value);
            if (traits.Poison.HasValue) enemy.ApplyStatus(traits.Poison.Value);
            if (traits.ChainCount > 0) Chain(enemy, damage, traits);
        }

        // 先に連鎖先を全部決めてから当てる（当てて死ぬと一覧が変わるため）
        void Chain(IEnemyTarget hit, int damage, ShotTraits traits)
        {
            _positions.Clear();
            _candidates.Clear();
            int excluded = -1;
            var active = _enemies.Active;
            for (int i = 0; i < active.Count; i++)
            {
                if (!active[i].IsAlive) continue;
                if (ReferenceEquals(active[i], hit)) excluded = _candidates.Count;
                _candidates.Add(active[i]);
                _positions.Add(active[i].Position);
            }
            if (LightningChain.Build(hit.Position, _positions, excluded, traits.ChainCount, traits.ChainRange, _indexes) == 0) return;

            _picked.Clear();
            for (int i = 0; i < _indexes.Count; i++) _picked.Add(_candidates[_indexes[i]]);
            int chained = Mathf.Max(1, Mathf.RoundToInt(damage * traits.ChainDamageRatio));
            var from = hit.Position;
            for (int i = 0; i < _picked.Count; i++)
            {
                var to = _picked[i].Position;
                ShowLink(from, to);
                _picked[i].TakeHit(new Damage(chained, DamageKind.Lightning));
                from = to;
            }
        }

        void ShowLink(Vector2 from, Vector2 to)
        {
            if (_lightning == null || _lightning.EffectVisual == null) return;
            var delta = to - from;
            float length = delta.magnitude;
            if (length <= 0f) return;
            float degrees = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f;
            _shots.PlayEffect(from + delta * 0.5f, degrees, new Vector2(_lightning.VisualPerStack, length), _lightning.EffectVisual, _lightning.Seconds);
        }
    }
}
