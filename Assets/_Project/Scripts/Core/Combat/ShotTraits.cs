using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// これから撃つ弾に付く性質（強化で決まる）。攻撃力の倍率、弾の大きさの倍率、
    /// すり抜け・壁での跳ね返り・敵から敵への跳ね返りの数と、跳ねる相手を探す範囲。
    /// </summary>
    public sealed class ShotTraits
    {
        public float DamageMultiplier { get; set; } = 1f;
        public float SizeScale { get; set; } = 1f;
        public int Pierce { get; set; }
        public int WallBounces { get; set; }
        public int EnemyBounces { get; set; }
        public float EnemyBounceRange { get; set; }

        /// <summary>武器の威力に倍率をかけた値（四捨五入、最低 1）。</summary>
        public int ScaleDamage(int baseDamage)
        {
            if (baseDamage <= 0) return 0;
            return Mathf.Max(1, (int)System.Math.Round(baseDamage * DamageMultiplier, System.MidpointRounding.AwayFromZero));
        }

        /// <summary>弾1発ぶんの ShotLife を今の性質から作る。</summary>
        public ShotLife NewLife() => new ShotLife(Pierce, WallBounces, EnemyBounces);
    }
}
