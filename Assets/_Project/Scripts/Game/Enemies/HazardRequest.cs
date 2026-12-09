using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 地面の範囲攻撃（着弾の爆発、燃える床）を出す頼み。動く部品が作って IEnemyAttackPort.PlaceHazard に渡す。
    /// 予兆の秒数が 0 なら、赤い円なしで最初から有効（先に敵自身が赤い円を出し終えたとき）。
    /// </summary>
    public readonly struct HazardRequest
    {
        public HazardRequest(Vector2 center, float radius, float telegraphSeconds, float activeSeconds, float damageInterval,
            int damage, DamageKind damageKind, ShotEffectView zonePrefab, SpriteVisual zoneVisual, Color zoneColor,
            EnemyProjectileDefinition shell = null, Vector2 shellOrigin = default)
        {
            Center = center;
            Radius = radius;
            TelegraphSeconds = telegraphSeconds;
            ActiveSeconds = activeSeconds;
            DamageInterval = damageInterval;
            Damage = damage;
            DamageKind = damageKind;
            ZonePrefab = zonePrefab;
            ZoneVisual = zoneVisual;
            ZoneColor = zoneColor;
            Shell = shell;
            ShellOrigin = shellOrigin;
        }

        public Vector2 Center { get; }
        public float Radius { get; }
        public float TelegraphSeconds { get; }
        public float ActiveSeconds { get; }
        public float DamageInterval { get; }
        public int Damage { get; }
        public DamageKind DamageKind { get; }
        /// <summary>有効の間に出す床の絵のプレハブ（光線・爆発の見た目と同じ ShotEffect）。null なら絵なし。</summary>
        public ShotEffectView ZonePrefab { get; }
        public SpriteVisual ZoneVisual { get; }
        public Color ZoneColor { get; }
        /// <summary>予兆の間、ShellOrigin から Center へ飛ばす弾（見た目だけ。当たりは持たない）。null なら飛ばさない。</summary>
        public EnemyProjectileDefinition Shell { get; }
        public Vector2 ShellOrigin { get; }

        /// <summary>ダメージだけ damage に変えた写し。</summary>
        public HazardRequest WithDamage(int damage)
            => new HazardRequest(Center, Radius, TelegraphSeconds, ActiveSeconds, DamageInterval, damage, DamageKind, ZonePrefab, ZoneVisual, ZoneColor,
                Shell, ShellOrigin);
    }
}
