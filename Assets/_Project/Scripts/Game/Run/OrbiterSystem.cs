using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 「小型機」の強化（設計書 §9 の 14）。段階の数だけ小型機が自機のまわりを回り、近くの敵へ弾を撃つ。
    /// 回る位置は OrbitRing。弾は IPlayerShotPort.Fire で撃つので、攻撃力・属性・雷の強化もそのまま乗る。
    /// 小型機の見た目は SkillDefinition.EffectVisual の最初のコマ（仮の絵）。調整値：Amount＝1発のダメージ、Distance＝回る半径、
    /// AngleDegrees＝回る速さ（度/秒）、Seconds＝撃つ間隔、SecondaryAmount＝弾の速さ、SecondarySeconds＝弾の寿命、
    /// SecondaryDistance＝狙う範囲、VisualPerStack＝小型機の大きさ。
    /// </summary>
    public sealed class OrbiterSystem : ITickable, IDisposable
    {
        readonly LevelUpSystem _levelUp;
        readonly ITarget _player;
        readonly EnemyRegistry _enemies;
        readonly IPlayerShotPort _shots;
        readonly ShotEffectView _craftPrefab;
        readonly SkillDefinition _definition;
        readonly List<ShotEffectView> _crafts = new List<ShotEffectView>();
        int _stack;
        float _degrees;
        float _fireTimer;

        public OrbiterSystem(SkillCatalog catalog, LevelUpSystem levelUp, ITarget player, EnemyRegistry enemies,
            IPlayerShotPort shots, ShotEffectView craftPrefab)
        {
            _levelUp = levelUp;
            _player = player;
            _enemies = enemies;
            _shots = shots;
            _craftPrefab = craftPrefab;
            _definition = catalog.DefinitionOf(SkillId.Orbiter);
            _levelUp.SkillTaken += OnSkillTaken;
        }

        /// <summary>いま回っている小型機の数。</summary>
        public int CraftCount => _crafts.Count;

        void OnSkillTaken(SkillId id, int stack)
        {
            if (id != SkillId.Orbiter || _definition == null || _craftPrefab == null) return;
            _stack = stack;
            while (_crafts.Count < _stack) _crafts.Add(UnityEngine.Object.Instantiate(_craftPrefab));
        }

        public void Tick(float deltaTime)
        {
            if (_crafts.Count == 0) return;
            _degrees = OrbitRing.Advance(_degrees, _definition.AngleDegrees, deltaTime);
            var sprite = _definition.EffectVisual != null && _definition.EffectVisual.Clip.Frames.Count > 0
                ? _definition.EffectVisual.Clip.Frames[0] : null;
            var size = new Vector2(_definition.VisualPerStack, _definition.VisualPerStack);
            for (int i = 0; i < _crafts.Count; i++)
            {
                var offset = OrbitRing.Offset(i, _crafts.Count, _degrees, _definition.Distance);
                _crafts[i].Show(_player.Position + offset, 0f, size, sprite);
            }
            if (!_player.IsAlive) return;
            _fireTimer += deltaTime;
            if (_fireTimer < _definition.Seconds) return;
            _fireTimer = 0f;
            Fire();
        }

        void Fire()
        {
            for (int i = 0; i < _crafts.Count; i++)
            {
                var from = (Vector2)_crafts[i].transform.position;
                if (!_enemies.TryFindNearest(from, out var target)) continue;
                var toward = target.Position - from;
                if (toward.sqrMagnitude > _definition.SecondaryDistance * _definition.SecondaryDistance) continue;
                _shots.Fire(from, toward, _definition.SecondaryAmount, Mathf.RoundToInt(_definition.AmountPerStack),
                    _definition.SecondarySeconds, _definition.EffectVisual);
            }
        }

        public void Dispose()
        {
            _levelUp.SkillTaken -= OnSkillTaken;
            for (int i = 0; i < _crafts.Count; i++)
            {
                if (_crafts[i] != null) UnityEngine.Object.Destroy(_crafts[i].gameObject);
            }
            _crafts.Clear();
        }
    }
}
