using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ボスがほかの敵の攻撃を借りるときの攻撃の口。ボスの口を包み、予兆と攻撃はそのまま通す（元の敵と同じ赤い線・赤い円で予告する）。
    /// 自爆はボスを倒さず、その場の爆発（予兆なしの床の攻撃を一瞬だけ）に変える。消える・残り時間の表示・体の色は無視する（ボスのもの）。
    /// </summary>
    public sealed class LentAttackPort : IEnemyAttackPort
    {
        readonly BossGimmickDefinition _gimmick;
        IEnemyAttackPort _inner;
        Vector2 _origin;

        public LentAttackPort(BossGimmickDefinition gimmick) => _gimmick = gimmick;

        /// <summary>この Tick に予兆か攻撃を出したか。</summary>
        public bool WasActive { get; private set; }
        /// <summary>元の敵なら倒れて終わるところ（自爆・消える）まで来たか。</summary>
        public bool IsFinished { get; private set; }

        /// <summary>借りた攻撃をはじめからにする。</summary>
        public void Restart() => IsFinished = false;

        /// <summary>毎 Tick、借りた部品を動かす前に呼ぶ。inner はボスの口、origin はボスの位置（自爆の爆発の中心）。</summary>
        public void BeginTick(IEnemyAttackPort inner, Vector2 origin)
        {
            _inner = inner;
            _origin = origin;
            WasActive = false;
        }

        public void ShowLine(int slot, Vector2 origin, Vector2 direction, float length, float width, float progress)
        {
            WasActive = true;
            _inner.ShowLine(slot, origin, direction, length, width, progress);
        }

        public void ShowCircle(Vector2 center, float radius, float progress)
        {
            WasActive = true;
            _inner.ShowCircle(center, radius, progress);
        }

        public void Shoot(EnemyProjectileDefinition projectile, Vector2 direction)
        {
            WasActive = true;
            _inner.Shoot(projectile, direction);
        }

        // 予告の赤い円は元の自爆と同じに出し終えているので、爆発はすぐに有効にする（ダメージは出た瞬間の1回だけ）
        public void SelfDestruct(float radius, int damage)
        {
            WasActive = true;
            IsFinished = true;
            float seconds = _gimmick.BlastSeconds;
            _inner.PlaceHazard(new HazardRequest(_origin, radius, 0f, seconds, Mathf.Max(seconds, 0.01f), damage, DamageKind.Explosion,
                _gimmick.BlastPrefab, _gimmick.BlastVisual, _gimmick.BlastColor));
        }

        public void PlaceHazard(in HazardRequest request)
        {
            WasActive = true;
            _inner.PlaceHazard(request);
        }

        public void HitTarget(int damage, DamageKind kind)
        {
            WasActive = true;
            _inner.HitTarget(damage, kind);
        }

        public void Summon(EnemyDefinition enemy, Vector2 position, float seconds)
        {
            WasActive = true;
            _inner.Summon(enemy, position, seconds);
        }

        public void ShowGlow(Color color, float amount)
        {
            WasActive = true;
            _inner.ShowGlow(color, amount);
        }

        // 体の色はボスのものなので変えない
        public void SetTint(Color color)
        {
        }

        // 残り時間の表示は元の敵の頭の上のものなので出さない
        public void ShowCountdown(CountdownView prefab, int seconds, float flashAlpha)
        {
        }

        // ボスは消えない。元の敵ならここで終わる
        public void Vanish() => IsFinished = true;
    }
}
