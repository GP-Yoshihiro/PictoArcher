using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>弾1発の残りの性質（すり抜けられる数、壁で跳ね返れる数、敵から敵へ跳ねられる数）。弾ごとに1つ持つ。</summary>
    public sealed class ShotLife
    {
        public int PierceLeft { get; private set; }
        public int WallBouncesLeft { get; private set; }
        public int EnemyBouncesLeft { get; private set; }

        public ShotLife(int pierce, int wallBounces, int enemyBounces)
        {
            PierceLeft = Mathf.Max(pierce, 0);
            WallBouncesLeft = Mathf.Max(wallBounces, 0);
            EnemyBouncesLeft = Mathf.Max(enemyBounces, 0);
        }

        /// <summary>敵に当たったとき。すり抜けが残っていればそれを先に使い、次に敵から敵への跳ね返り。</summary>
        public ShotFate OnEnemyHit()
        {
            if (PierceLeft > 0)
            {
                PierceLeft--;
                return ShotFate.Pass;
            }
            if (EnemyBouncesLeft > 0)
            {
                EnemyBouncesLeft--;
                return ShotFate.Bounce;
            }
            return ShotFate.Stop;
        }

        /// <summary>壁に当たったとき。跳ね返れるなら true（残りを1つ使う）、だめなら false（消える）。</summary>
        public bool OnWallHit()
        {
            if (WallBouncesLeft <= 0) return false;
            WallBouncesLeft--;
            return true;
        }

        /// <summary>壁の法線 normal で velocity を跳ね返した向き。法線が進行方向と同じ側を向いていても、向きを正して使う。</summary>
        public static Vector2 Reflect(Vector2 velocity, Vector2 normal)
        {
            if (normal.sqrMagnitude <= 0f) return -velocity;
            var unit = normal.normalized;
            if (Vector2.Dot(velocity, unit) > 0f) unit = -unit;
            return velocity - 2f * Vector2.Dot(velocity, unit) * unit;
        }

        /// <summary>from から to までが range 以内（ちょうども含む）なら true。敵から敵へ跳ねる相手が遠すぎないかを見る。</summary>
        public static bool IsWithin(Vector2 from, Vector2 to, float range) => (to - from).sqrMagnitude <= range * range;
    }
}
