using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 敵1体の実行時の状態（HP、動き、アニメ、予兆）。定義（EnemyDefinition）からは値を読むだけで、書き換えない。
    /// EnemySystem が作って Tick を呼ぶ。弾などは IHittable.TakeHit で当てる。
    /// 動きと攻撃は IEnemyBehavior（定義から作る）に任せ、その予兆と攻撃はこのクラスが IEnemyAttackPort として受ける。
    /// </summary>
    public sealed class EnemyUnit : IEnemyTarget, IEnemyPullable, IEnemyAttackPort
    {
        const float FaceThreshold = 0.01f;

        readonly EnemyDefinition _definition;
        readonly EnemyView _view;
        readonly Health _health;
        readonly IEnemyBehavior _behavior;
        readonly CharacterSpriteAnimator _animator;
        readonly ITarget _player;
        readonly IHittable _playerBody;
        readonly AttackTelegraphView _telegraphPrefab;
        readonly EnemyProjectileSystem _projectiles;
        readonly List<Collider2D> _enteredScratch = new List<Collider2D>();
        readonly List<AttackTelegraphView> _lineViews = new List<AttackTelegraphView>();
        AttackTelegraphView _circleView;
        CountdownView _countdownView;
        readonly BoardFrameRequests _boardFrames;   // null なら頼まない（テストなど）
        bool _countdownUsed;
        int _linesUsed;
        bool _circleUsed;
        Color _tint = Color.white;
        Color _glowColor;
        float _glowAmount;
        bool _glowUsed;
        Color _shownColor = Color.white;
        readonly HitFlash _flash;
        readonly Color _upgradedTint = Color.white;
        readonly SplitTracker _splitTracker;
        readonly float _moveSpeed;
        readonly IChaseRoute _route;
        readonly EnemyPair _pair;   // 出たウェーブの組の雑魚 A・B（ボスのギミック用）
        readonly EnemyHazardSystem _hazards;
        readonly float _damageMultiplier;   // プレイヤーに与えるダメージの倍率（2周目のふつうの敵だけ 1 より大きい）
        readonly float _bodyRadius;
        bool _deathRaised;
        readonly StatusTracker _status = new StatusTracker();
        Vector2 _pullCenter;
        float _pullSpeed;
        float _pullRemaining;
        readonly ProceduralMotion _motion;   // プログラムで出す動き。定義にないときは null
        float _telegraphProgress = NoTelegraph;   // この Tick に出した予兆の進みの最大。出していなければ負
        const float NoTelegraph = -1f;

        public EnemyUnit(EnemyDefinition definition, EnemyView view, ITarget player, IHittable playerBody,
            AttackTelegraphView telegraphPrefab, EnemyProjectileSystem projectiles, int tier = 0, IChaseRoute route = null, EnemyHazardSystem hazards = null,
            bool upgraded = false, float hpMultiplier = 1f, EnemyPair pair = default, float damageMultiplier = 1f,
            BoardFrameRequests boardFrames = null)
        {
            if (definition.Behavior == null) throw new ArgumentException(definition.name + " に動きと攻撃（Behavior）が入っていません。", nameof(definition));
            if (definition.MoveSpeed < 0f) throw new ArgumentOutOfRangeException(nameof(definition), definition.name + " の速度が負です。");
            _definition = definition;
            _view = view;
            _player = player;
            _playerBody = playerBody;
            _telegraphPrefab = telegraphPrefab;
            _projectiles = projectiles;
            _route = route;
            _hazards = hazards;
            _damageMultiplier = damageMultiplier;
            _boardFrames = boardFrames;
            var look = view.Look;
            _flash = new HitFlash(look != null ? look.FlashSeconds : 0f);
            IsUpgraded = upgraded;
            _pair = pair;
            if (upgraded && look != null)
            {
                // 強化版：少し大きく、色を濃く（5色にはしない。灰色を掛けて元の色のまま暗くする）
                _upgradedTint = look.UpgradedTint;
                view.SetScale(look.UpgradedScale);
            }
            _bodyRadius = BodyRadiusOf(view.Body);   // 強化版の大きさを入れたあとに測る
            Tier = tier;
            // hpMultiplier はウェーブが進んだぶんの HP の倍率（中ボス・ボスは後半の上乗せだけ。EnemySystem が選んで渡す）
            _health = new Health(WaveHpScaling.Apply(TierScaling.Scale(definition.MaxHp, definition.HpGrowthPerTier, tier), hpMultiplier));
            _moveSpeed = TierScaling.Scale(definition.MoveSpeed, definition.SpeedGrowthPerTier, tier);
            _splitTracker = definition.Split == null ? null : new SplitTracker(definition.Split.HpThresholds);
            _behavior = definition.Behavior.Create();
            _animator = new CharacterSpriteAnimator(view.Sprite, definition.Visual);
            view.ShowAura(definition.Visual.Scale);   // 足元の影と赤い縁取り（#161）。中ボス・ボスは影も倍率ぶん大きく
            if (definition.Motion != null)
            {
                _motion = new ProceduralMotion(definition.Motion.Settings, StartPhaseOf(view.Position));
                _animator.SetMotion(_motion.Offset, _motion.Angle);
            }
            UpdateColor();
        }

        // 出た位置から揺れの始めの位相を決める（たくさん出ても揃って揺れないように）
        static float StartPhaseOf(Vector2 position) => Mathf.Repeat(position.x * 0.37f + position.y * 0.61f, 1f);

        public event Action<DamageReport> Damaged;
        /// <summary>死んだとき1回だけ。EnemySystem が自分を渡して受け取り、Registry から外す。</summary>
        public event Action<EnemyUnit, EnemyDeath> Died;

        /// <summary>HP が減って分裂するとき、出す数。EnemySystem が受け取って、次の Tick で出す。</summary>
        public event Action<EnemyUnit, int> SplitRequested;

        /// <summary>雑魚を呼ぶとき（呼んだ敵、呼ぶ敵、位置、予兆の秒数）。EnemySystem が受け取って予兆を出す。</summary>
        public event Action<EnemyUnit, EnemyDefinition, Vector2, float> SummonRequested;

        /// <summary>何回目の登場か（0 が最初）。HP・速さ・分裂の数がこれで増える。</summary>
        public int Tier { get; }
        /// <summary>強化版か（ウェーブのデータで1体ずつ決める。見た目だけ変わる）。</summary>
        public bool IsUpgraded { get; }
        public EnemyDefinition Definition => _definition;
        public EnemyView View => _view;
        public Collider2D Body => _view.Body;
        public Vector2 Position => _view.Position;
        public bool IsAlive => !_health.IsDead;
        public int Hp => _health.Current;
        public int MaxHp => _health.Max;

        /// <summary>死んで、やられのアニメも終わった。EnemySystem が片付けてよい。</summary>
        public bool IsRemovable => _health.IsDead && _animator.IsFinished;

        public void TakeHit(Damage damage)
        {
            int dealt = _health.ApplyDamage(damage.Amount);
            if (dealt <= 0) return;   // 死んだあとの当たり、0 ダメージは何も起こさない
            bool killed = _health.IsDead;
            // 炎・毒の続くダメージでは光らせない（炎・毒の色が見えなくなるため）
            if (damage.Kind != DamageKind.Burn && damage.Kind != DamageKind.Poison) _flash.Trigger();
            Damaged?.Invoke(new DamageReport(this, Position, dealt, damage.Kind, killed));
            if (killed) Die();
            else RequestSplit();
        }

        /// <summary>炎・氷・毒をかける（計算は StatusTracker）。死んだあとは何も起こらない。</summary>
        public void ApplyStatus(StatusEffect effect)
        {
            if (IsAlive) _status.Apply(effect);
        }

        /// <summary>seconds の間、center へ speed で引き寄せる（死亡時の吸い寄せ）。死んだあとは何も起こらない。</summary>
        public void Pull(Vector2 center, float speed, float seconds)
        {
            if (!IsAlive) return;
            _pullCenter = center;
            _pullSpeed = speed;
            _pullRemaining = seconds;
        }

        public void Tick(float deltaTime)
        {
            if (IsAlive) TickAlive(deltaTime);
            // 倒した一撃でも光るように、死んだあとも進める
            _flash.Tick(deltaTime);
            // 点滅は被弾の白い光りと同じ仕組み。強いほうを出す
            _view.SetFlash(_motion != null ? Mathf.Max(_flash.Amount, _motion.BlinkAmount) : _flash.Amount);
            _animator.Tick(deltaTime);
        }

        /// <summary>予兆の見た目を片付ける（EnemySystem が敵を消すときに呼ぶ）。</summary>
        public void ReleaseTelegraphs()
        {
            for (int i = 0; i < _lineViews.Count; i++) DestroyView(_lineViews[i]);
            _lineViews.Clear();
            DestroyView(_circleView);
            _circleView = null;
            if (_countdownView != null) UnityEngine.Object.Destroy(_countdownView.gameObject);
            _countdownView = null;
        }

        void TickAlive(float deltaTime)
        {
            _linesUsed = 0;
            _circleUsed = false;
            _countdownUsed = false;
            _telegraphProgress = NoTelegraph;
            _glowUsed = false;
            TickStatus(deltaTime);
            if (!IsAlive) return;   // 炎や毒で倒れたときは、このあとの動きや見た目を更新しない
            var velocity = Vector2.zero;
            if (_player.IsAlive)
            {
                var position = Position;
                var target = _player.Position;
                var chasePoint = _route != null ? _route.Waypoint(position, _bodyRadius) : target;
                var context = new EnemyContext(position, target, chasePoint, _moveSpeed, (float)_health.Current / _health.Max, Tier, _pair);
                velocity = _behavior.Tick(deltaTime, context, this);
            }
            if (!IsAlive) return;   // 自爆したときは、このあとの動きや見た目を更新しない
            velocity = ApplyMotionEffects(velocity, deltaTime);
            HideUnusedTelegraphs();
            UpdateColor();

            _view.SetVelocity(velocity);
            UpdateAppearance(velocity);
            TickMotion(deltaTime);
            DiscardEntered();
            HitPlayerOnContact();
        }

        // 炎・毒の継続ダメージ。ダメージ表示の種類は炎・毒
        void TickStatus(float deltaTime)
        {
            var tick = _status.Tick(deltaTime);
            if (tick.Burn > 0) TakeHit(new Damage(tick.Burn, DamageKind.Burn));
            if (tick.Poison > 0 && IsAlive) TakeHit(new Damage(tick.Poison, DamageKind.Poison));
        }

        // 氷で遅くし、吸い寄せ中は中心へ向かう速さに置き換える
        Vector2 ApplyMotionEffects(Vector2 velocity, float deltaTime)
        {
            if (_pullRemaining > 0f)
            {
                _pullRemaining -= deltaTime;
                return PullMotion.Velocity(Position, _pullCenter, _pullSpeed, 0.5f, deltaTime);
            }
            return velocity * _status.SpeedMultiplier;
        }

        void UpdateAppearance(Vector2 velocity)
        {
            float faceX = Mathf.Abs(velocity.x) > FaceThreshold ? velocity.x : _player.Position.x - Position.x;
            if (Mathf.Abs(faceX) > FaceThreshold) _animator.SetFacingLeft(faceX < 0f);

            bool telegraphing = _linesUsed > 0 || _circleUsed;
            var pose = telegraphing ? CharacterPose.Attack : velocity != Vector2.zero ? CharacterPose.Move : CharacterPose.Idle;
            if (_animator.Pose != pose) _animator.Play(pose);
        }

        // プログラムで出す動き（揺れ・回転・点滅）。予兆の進みで、回る・点滅するかが決まる
        void TickMotion(float deltaTime)
        {
            if (_motion == null) return;
            _motion.Tick(deltaTime, _telegraphProgress);
            _animator.SetMotion(_motion.Offset, _motion.Angle);
        }

        // 体の色と光り。変わったときだけ SpriteRenderer に入れる
        void UpdateColor()
        {
            var color = _glowUsed ? Color.Lerp(_tint, _glowColor, _glowAmount) : _tint;
            color *= StatusTint.Of(_status);
            color *= _upgradedTint;
            if (color == _shownColor) return;
            _shownColor = color;
            _view.Sprite.color = color;
        }

        // 「入ってきた」記録は使わないが、溜まり続けないよう毎回捨てる
        void DiscardEntered()
        {
            _enteredScratch.Clear();
            _view.Relay.DrainEntered(_enteredScratch);
            _enteredScratch.Clear();
        }

        // 触れている間は毎フレーム当てる。続けて減らないのはプレイヤー側の無敵時間で防ぐ
        void HitPlayerOnContact()
        {
            if (!_player.IsAlive) return;
            foreach (var other in _view.Relay.Touching)
            {
                if (other == null || other.gameObject.layer != Layers.Player) continue;
                _playerBody.TakeHit(new Damage(Scaled(_definition.ContactDamage)));
                break;
            }
        }

        void RequestSplit()
        {
            if (_splitTracker == null) return;
            int crossed = _splitTracker.Update(_health.Current, _health.Max);
            if (crossed <= 0) return;
            var split = _definition.Split;
            int perSplit = TierScaling.AddPerTier(split.ChildrenPerSplit, split.ExtraChildrenPerTier, Tier);
            SplitRequested?.Invoke(this, crossed * perSplit);
        }

        void Die()
        {
            if (_deathRaised) return;
            _deathRaised = true;
            _view.Freeze();
            _view.HideAura();   // やられの演出の間は影も縁取りも出さない
            ReleaseTelegraphs();
            _status.Clear();
            _glowUsed = false;   // 光っている途中で倒れても、やられの絵は体の色で出す
            UpdateColor();
            if (_motion != null)
            {
                // やられの絵はまっすぐ、元の位置で出す（被弾の白い光りは残る）
                _motion.Reset();
                _animator.SetMotion(Vector2.zero, 0f);
            }
            _animator.Play(CharacterPose.Death);
            Died?.Invoke(this, new EnemyDeath(_definition, Position, _definition.XpReward, _definition.CoinReward));
        }

        // ---- IEnemyAttackPort ----

        public void ShowLine(int slot, Vector2 origin, Vector2 direction, float length, float width, float progress)
        {
            while (_lineViews.Count <= slot) _lineViews.Add(NewTelegraph());
            _lineViews[slot].ShowLine(origin, direction, length, width, progress);
            if (slot + 1 > _linesUsed) _linesUsed = slot + 1;
            if (progress > _telegraphProgress) _telegraphProgress = progress;
        }

        public void ShowCircle(Vector2 center, float radius, float progress)
        {
            if (_circleView == null) _circleView = NewTelegraph();
            _circleView.ShowCircle(center, radius, progress);
            _circleUsed = true;
            if (progress > _telegraphProgress) _telegraphProgress = progress;
        }

        public void Shoot(EnemyProjectileDefinition projectile, Vector2 direction) => _projectiles.Fire(projectile, Position, direction, Scaled(projectile.Damage));

        // ウェーブの倍率を掛けたダメージ（倍率 1 なら元のまま）
        int Scaled(int damage) => WaveDamageScaling.Apply(damage, _damageMultiplier);

        public void SelfDestruct(float radius, int damage)
        {
            if (!IsAlive) return;
            if (_player.IsAlive && (_player.Position - Position).sqrMagnitude <= radius * radius)
            {
                _playerBody.TakeHit(new Damage(Scaled(damage), DamageKind.Explosion));
            }
            _health.ApplyDamage(_health.Max);
            Die();
        }

        public void ShowCountdown(CountdownView prefab, int seconds, float flashAlpha)
        {
            if (prefab == null) return;
            if (_countdownView == null)
            {
                _countdownView = UnityEngine.Object.Instantiate(prefab);
                _countdownView.Init();
                // 縁の点滅は画面の上に重ねる Canvas。全画面でも盤面の縁に出るよう、枠を Root に合わせてもらう
                if (_boardFrames != null) _boardFrames.Add(_countdownView.Frame);
            }
            _countdownView.Show(Position, seconds, flashAlpha);
            _countdownUsed = true;
        }

        public void Vanish()
        {
            if (!IsAlive) return;
            _health.ApplyDamage(_health.Max);
            Die();
        }

        public void Summon(EnemyDefinition enemy, Vector2 position, float seconds)
        {
            if (IsAlive) SummonRequested?.Invoke(this, enemy, position, seconds);
        }

        public void PlaceHazard(in HazardRequest request)
        {
            if (IsAlive && _hazards != null) _hazards.Place(request.WithDamage(Scaled(request.Damage)));
        }

        public void HitTarget(int damage, DamageKind kind)
        {
            if (IsAlive && _player.IsAlive) _playerBody.TakeHit(new Damage(Scaled(damage), kind));
        }

        public void SetTint(Color color) => _tint = color;

        public void ShowGlow(Color color, float amount)
        {
            _glowColor = color;
            _glowAmount = Mathf.Clamp01(amount);
            _glowUsed = true;
        }

        AttackTelegraphView NewTelegraph()
        {
            var view = UnityEngine.Object.Instantiate(_telegraphPrefab);
            view.Init();
            return view;
        }

        // その Tick に出さなかった予兆は消す
        void HideUnusedTelegraphs()
        {
            for (int i = _linesUsed; i < _lineViews.Count; i++) _lineViews[i].Hide();
            if (!_circleUsed && _circleView != null) _circleView.Hide();
            if (!_countdownUsed && _countdownView != null) _countdownView.Hide();
        }

        static void DestroyView(AttackTelegraphView view)
        {
            if (view != null) UnityEngine.Object.Destroy(view.gameObject);
        }

        // 障害物を回り込むときに空ける、足元から体の端までの長さ（ユニット）
        static float BodyRadiusOf(Collider2D body)
        {
            if (body == null) return 0f;
            var scale = body.transform.lossyScale;
            float size = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            switch (body)
            {
                case CircleCollider2D circle: return circle.radius * size + (circle.offset * size).magnitude;
                case BoxCollider2D box: return (box.size * 0.5f * size + Abs(box.offset) * size).magnitude;
                case CapsuleCollider2D capsule: return Mathf.Max(capsule.size.x, capsule.size.y) * 0.5f * size + (capsule.offset * size).magnitude;
                default: return Mathf.Max(body.bounds.extents.x, body.bounds.extents.y);
            }
        }

        static Vector2 Abs(Vector2 v) => new Vector2(Mathf.Abs(v.x), Mathf.Abs(v.y));
    }
}
