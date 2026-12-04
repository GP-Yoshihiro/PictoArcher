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

        /// <summary>範囲アップ。爆発の半径・光線の太さ・弾の当たりの大きさにかかる倍率。</summary>
        public float AreaScale { get; set; } = 1f;

        /// <summary>弾が当たった敵にかける状態異常（強化を取るまでは null）。</summary>
        public StatusEffect? Burn { get; set; }
        public StatusEffect? Freeze { get; set; }
        public StatusEffect? Poison { get; set; }

        /// <summary>雷：当たった敵から次の敵へ飛ぶ数、その威力（当てたダメージの割合）、次の敵を探す範囲。0 なら雷なし。</summary>
        public int ChainCount { get; set; }
        public float ChainDamageRatio { get; set; }
        public float ChainRange { get; set; }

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
