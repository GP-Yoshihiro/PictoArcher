using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーの体（移動、選んだ武器での自動射撃、被弾と無敵時間の点滅、アニメ）。シーンが Init で作り、Tick で1行呼び、Dispose で片付ける。
    /// 敵からは ITarget（追う先）と IHittable（当たり）、HUD からは IPlayerStatus と IDrawnBody（頭上の HP バーを重ねる先）として見える。
    /// </summary>
    public sealed class PlayerSystem : ITickable, IDisposable, ITarget, IHittable, IPlayerStatus, IPlayerEvents, IDrawnBody
    {
        readonly PlayerView _view;
        readonly PlayerStats _stats;
        readonly IWeapon _weapon;
        readonly IMoveInput _input;
        readonly EnemyRegistry _enemies;
        readonly IPlayerShotPort _shots;
        readonly Health _health;
        readonly HitInvulnerability _invulnerability;
        readonly FireTimer _fireTimer;
        readonly CharacterSpriteAnimator _animator;
        readonly VolleyQueue _volley = new VolleyQueue();
        readonly List<ShotSpec> _specs = new List<ShotSpec>();
        float _now;
        float _moveSpeedMultiplier = 1f;
        float _flashRemaining;
        float _flashSeconds;

        /// <summary>弾を撃ったとき（その場で撃った斉射に1回、マルチショットで続けて撃った弾にも1回。音は AudioSystem が間引く）。</summary>
        public event Action Fired;
        /// <summary>被弾して HP が減ったとき（減った量）。</summary>
        public event Action<int> Damaged;
        /// <summary>HP が 0 になったとき（1回だけ）。</summary>
        public event Action Died;

        public PlayerSystem(PlayerView prefab, Vector2 position, PlayerStats stats, CharacterVisual visual, IWeapon weapon,
            IMoveInput input, EnemyRegistry enemies, IPlayerShotPort shots)
        {
            _stats = stats;
            _weapon = weapon;
            _input = input;
            _enemies = enemies;
            _shots = shots;
            _health = new Health(stats.MaxHp);
            _invulnerability = new HitInvulnerability(stats.InvulnerabilitySeconds);
            _fireTimer = new FireTimer(weapon.FireInterval, stats.MoveFireRateMultiplier);
            _view = UnityEngine.Object.Instantiate(prefab);
            _view.Init(position);
            _animator = new CharacterSpriteAnimator(_view.Sprite, visual);
        }

        /// <summary>「弾が増える」強化の段階と並べ方。強化の System が書き換える。</summary>
        public ShotLoadout Loadout { get; } = new ShotLoadout();

        public Vector2 Position => _view.Position;
        public Vector2 DrawnPosition => _view.DrawnPosition;
        public bool IsAlive => !_health.IsDead;
        public int Hp => _health.Current;
        public int MaxHp => _health.Max;
        public bool IsDead => _health.IsDead;
        public bool IsInvulnerable => _invulnerability.IsActive(_now);

        public void Tick(float deltaTime)
        {
            _now += deltaTime;
            if (IsDead)
            {
                _view.SetVelocity(Vector2.zero);
                _view.SetVisible(true);
                _animator.Tick(deltaTime);
                return;
            }

            float maxSpeed = _stats.MoveSpeed * _moveSpeedMultiplier;
            Vector2 move = Vector2.ClampMagnitude(_input.ReadMove(_stats.DragSensitivity, maxSpeed, deltaTime), 1f);
            bool moving = move.sqrMagnitude > 0f;
            _view.SetVelocity(move * maxSpeed);
            if (move.x < 0f) _animator.SetFacingLeft(true);
            else if (move.x > 0f) _animator.SetFacingLeft(false);

            bool hasTarget = _enemies.TryFindNearest(Position, out var target);
            FireDueVolley(deltaTime);
            if (_fireTimer.Tick(deltaTime, hasTarget, moving))
            {
                FireVolley(AimDirection(target.Position - Position));
                _animator.Play(CharacterPose.Attack);
            }
            else if (_animator.Pose != CharacterPose.Attack || _animator.IsFinished)
            {
                _animator.Play(moving ? CharacterPose.Move : CharacterPose.Idle);
            }
            _animator.Tick(deltaTime);

            _view.SetVisible(!IsInvulnerable || Mathf.Repeat(_now, _view.BlinkSeconds * 2f) >= _view.BlinkSeconds);
            TickFlash(deltaTime);
        }

        /// <summary>HP を amount 回復する（回復の強化）。緑に flashSeconds の間光る。回復した量を返す。</summary>
        public int Heal(int amount, float flashSeconds)
        {
            int healed = _health.Heal(amount);
            if (healed > 0 && flashSeconds > 0f)
            {
                _flashSeconds = flashSeconds;
                _flashRemaining = flashSeconds;
            }
            return healed;
        }

        /// <summary>最大HPを amount 増やし、同じ量だけ回復する（最大HPアップ）。</summary>
        /// <summary>体の大きさ（当たりも）。縮小の強化が書き換える。</summary>
        public void SetBodyScale(float scale) => _view.SetBodyScale(Mathf.Max(scale, 0.1f));

        public void IncreaseMaxHp(int amount) => _health.IncreaseMax(amount);

        /// <summary>移動の速さの倍率（移動速度の強化。1 が元の速さ）。</summary>
        public void SetMoveSpeedMultiplier(float multiplier) => _moveSpeedMultiplier = Mathf.Max(multiplier, 0f);

        /// <summary>撃つ速さの倍率（攻撃速度の強化。1 が武器の元の間隔、2 なら間隔が半分）。</summary>
        public void SetFireRateMultiplier(float multiplier) => _fireTimer.Interval = _weapon.FireInterval / Mathf.Max(multiplier, 0.01f);

        // 今の強化で決まる弾の並びで撃つ。待ちのない弾はその場で、続けて撃つ弾は待ちに入れる
        void FireVolley(Vector2 aim)
        {
            Loadout.Build(aim, _specs);
            bool fired = false;
            for (int i = 0; i < _specs.Count; i++)
            {
                var spec = _specs[i];
                if (spec.Delay <= 0f)
                {
                    _weapon.Fire(Position + spec.Offset, spec.Direction, _shots);
                    fired = true;
                }
                else _volley.Add(spec);
            }
            if (fired) Fired?.Invoke();
        }

        // マルチショットで待っていた弾のうち、時間が来たものを今の位置から撃つ
        void FireDueVolley(float deltaTime)
        {
            if (_volley.Count == 0) return;
            _volley.Tick(deltaTime, _specs);
            for (int i = 0; i < _specs.Count; i++) _weapon.Fire(Position + _specs[i].Offset, _specs[i].Direction, _shots);
            if (_specs.Count > 0) Fired?.Invoke();
        }

        // 回復したあとしばらく、体を緑に光らせて白へ戻す
        void TickFlash(float deltaTime)
        {
            if (_flashRemaining <= 0f) return;
            _flashRemaining = Mathf.Max(_flashRemaining - deltaTime, 0f);
            float ratio = _flashSeconds > 0f ? _flashRemaining / _flashSeconds : 0f;
            _view.SetTint(Color.Lerp(Color.white, Color.green, ratio));
        }

        public void TakeHit(Damage damage)
        {
            if (IsDead) return;
            if (!damage.IgnoresInvulnerability && !_invulnerability.TryHit(_now)) return;
            int dealt = _health.ApplyDamage(damage.Amount);
            Damaged?.Invoke(dealt);
            if (!_health.IsDead) return;
            _animator.Play(CharacterPose.Death);
            Died?.Invoke();
        }

        // 敵と完全に重なっていると向きが (0,0) になり弾が止まるので、向いている側へ撃つ
        Vector2 AimDirection(Vector2 toTarget)
        {
            if (toTarget.sqrMagnitude > 0.0001f) return toTarget;
            return _view.Sprite.flipX ? Vector2.left : Vector2.right;
        }

        public void Dispose()
        {
            if (_view != null) UnityEngine.Object.Destroy(_view.gameObject);
        }
    }
}
