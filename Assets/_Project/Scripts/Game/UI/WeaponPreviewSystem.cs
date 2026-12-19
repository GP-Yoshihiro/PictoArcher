using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ホームの武器の実演。戦いと同じ武器の定義（WeaponDefinition.Create）と FireTimer で、プレイヤーが的の敵へ撃ち続ける。
    /// 撃つ間隔・弾の速さ・寿命・爆発の大きさ・光線の太さと見せる秒数は定義の値そのまま。当たりの判定は的の円だけで、ダメージは与えない。
    /// 描くのは IWeaponPreviewCanvas（WeaponPreviewView）に任せる。
    /// </summary>
    public sealed class WeaponPreviewSystem : IPlayerShotPort, ITickable, IDisposable
    {
        struct Shot
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Remaining;
            public float Age;
            public SpriteVisual Visual;
            public bool Explodes;
            public float BlastRadius;
            public SpriteVisual BlastVisual;
            public float BlastShowSeconds;
        }

        struct Effect
        {
            public SpriteVisual Visual;
            public Vector2 Center;
            public Vector2 Size;
            public float Degrees;
            public float Remaining;
            public float Age;
        }

        readonly WeaponPreviewSettings _settings;
        readonly IWeaponPreviewCanvas _canvas;
        readonly List<Shot> _shots = new List<Shot>();
        readonly List<Effect> _effects = new List<Effect>();
        IWeapon _weapon;
        FireTimer _timer;
        CharacterVisual _player;
        float _elapsed;
        float _sinceFire;
        float _flashRemaining;

        public WeaponPreviewSystem(WeaponPreviewSettings settings, IWeaponPreviewCanvas canvas)
        {
            _settings = settings;
            _canvas = canvas;
        }

        /// <summary>今飛んでいる弾の数。</summary>
        public int ShotCount => _shots.Count;
        /// <summary>今出ている光線と爆発の数。</summary>
        public int EffectCount => _effects.Count;
        /// <summary>今の武器で撃った回数。</summary>
        public int ShotsFired { get; private set; }
        /// <summary>今の武器で的に当たった回数。</summary>
        public int Hits { get; private set; }
        /// <summary>最後に撃った光線の長さ（ユニット）。</summary>
        public float LastBeamReach { get; private set; }

        /// <summary>見せる武器を替える。前の弾と効果は消し、タイマーを作り直すので、次の Tick ですぐ撃つ。</summary>
        public void Show(WeaponDefinition weapon, CharacterVisual player)
        {
            _weapon = weapon != null ? weapon.Create() : null;
            _timer = _weapon != null ? new FireTimer(_weapon.FireInterval, 1f) : null;
            _player = player;
            _shots.Clear();
            _effects.Clear();
            _sinceFire = float.PositiveInfinity;
            _flashRemaining = 0f;
            ShotsFired = 0;
            Hits = 0;
            LastBeamReach = 0f;
        }

        public void Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            _sinceFire += deltaTime;
            _flashRemaining = Mathf.Max(0f, _flashRemaining - deltaTime);
            AgeEffects(deltaTime);
            MoveShots(deltaTime);
            if (_timer != null && _timer.Tick(deltaTime, true, false))
            {
                Vector2 toTarget = _settings.TargetPosition - _settings.PlayerPosition;
                Vector2 direction = toTarget.sqrMagnitude > 0f ? toTarget.normalized : Vector2.right;
                _sinceFire = 0f;
                ShotsFired++;
                _weapon.Fire(_settings.PlayerPosition, direction, this);
            }
            Draw();
        }

        public void Dispose()
        {
            _shots.Clear();
            _effects.Clear();
            _weapon = null;
            _timer = null;
            // 描いた枠はシーンごと消える。アプリの終わりには枠がもう消えているので、ここでは触らない。
        }

        public void Fire(Vector2 origin, Vector2 direction, float speed, int damage, float lifetime, SpriteVisual visual)
            => _shots.Add(new Shot { Position = origin, Velocity = direction * speed, Remaining = lifetime, Visual = visual });

        public void FireShell(Vector2 origin, Vector2 direction, float speed, int damage, float lifetime, SpriteVisual visual,
            float blastRadius, SpriteVisual blastVisual, float blastShowSeconds)
            => _shots.Add(new Shot
            {
                Position = origin,
                Velocity = direction * speed,
                Remaining = lifetime,
                Visual = visual,
                Explodes = true,
                BlastRadius = blastRadius,
                BlastVisual = blastVisual,
                BlastShowSeconds = blastShowSeconds,
            });

        public void FireBeam(Vector2 origin, Vector2 direction, float length, float hitRadius, int damage,
            SpriteVisual visual, float visualWidth, float showSeconds)
        {
            Vector2 unit = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
            float reach = length;
            Vector2 toTarget = _settings.TargetPosition - origin;
            float along = Vector2.Dot(toTarget, unit);
            float across = Mathf.Abs(unit.x * toTarget.y - unit.y * toTarget.x);
            if (along > 0f && across <= _settings.TargetRadius + hitRadius && along - _settings.TargetRadius < length)
            {
                // 実演では光線を的の手前で止める（戦いでは敵を突き抜けて壁まで届く）
                reach = Mathf.Max(0f, along - _settings.TargetRadius);
                Hit();
            }
            LastBeamReach = reach;
            float degrees = Mathf.Atan2(unit.y, unit.x) * Mathf.Rad2Deg - 90f;
            _effects.Add(new Effect
            {
                Visual = visual,
                Center = origin + unit * (reach * 0.5f),
                Size = new Vector2(visualWidth, reach),
                Degrees = degrees,
                Remaining = showSeconds,
            });
        }

        void AgeEffects(float deltaTime)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.Remaining -= deltaTime;
                effect.Age += deltaTime;
                if (effect.Remaining <= 0f) _effects.RemoveAt(i);
                else _effects[i] = effect;
            }
        }

        void MoveShots(float deltaTime)
        {
            float radius = _settings.TargetRadius;
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                var shot = _shots[i];
                Vector2 from = shot.Position;
                shot.Position += shot.Velocity * deltaTime;
                shot.Remaining -= deltaTime;
                shot.Age += deltaTime;
                if (ClosestOnSegment(from, shot.Position, _settings.TargetPosition, radius, out Vector2 hitAt))
                {
                    if (shot.Explodes)
                    {
                        float diameter = shot.BlastRadius * 2f;
                        _effects.Add(new Effect
                        {
                            Visual = shot.BlastVisual,
                            Center = hitAt,
                            Size = new Vector2(diameter, diameter),
                            Remaining = shot.BlastShowSeconds,
                        });
                    }
                    Hit();
                    _shots.RemoveAt(i);
                }
                else if (shot.Remaining <= 0f) _shots.RemoveAt(i);
                else _shots[i] = shot;
            }
        }

        // 動いた線分（from → to）が円に入ったか。入ったら、線分の上で円の中心に一番近い点を返す。
        static bool ClosestOnSegment(Vector2 from, Vector2 to, Vector2 center, float radius, out Vector2 closest)
        {
            Vector2 segment = to - from;
            float lengthSq = segment.sqrMagnitude;
            float t = lengthSq > 0f ? Mathf.Clamp01(Vector2.Dot(center - from, segment) / lengthSq) : 0f;
            closest = from + segment * t;
            return (closest - center).sqrMagnitude <= radius * radius;
        }

        void Hit()
        {
            Hits++;
            _flashRemaining = _settings.HitFlashSeconds;
        }

        void Draw()
        {
            _canvas.Begin();
            Color light = _settings.Light;
            var target = _settings.Target;
            if (target != null)
            {
                Color color = (_flashRemaining > 0f ? _settings.HitFlashColor : Color.white) * light;
                DrawCharacter(target, target.Idle, _elapsed, _settings.TargetPosition, Faces(_settings.TargetPosition, _settings.PlayerPosition), color);
            }
            if (_player != null)
            {
                var attack = _player.Attack;
                bool attacking = attack.Frames.Count > 0 && attack.FramesPerSecond > 0f
                    && _sinceFire < attack.Frames.Count / attack.FramesPerSecond;
                bool mirrored = Faces(_settings.PlayerPosition, _settings.TargetPosition);
                if (attacking) DrawCharacter(_player, attack, _sinceFire, _settings.PlayerPosition, mirrored, light);
                else DrawCharacter(_player, _player.Idle, _elapsed, _settings.PlayerPosition, mirrored, light);
            }
            for (int i = 0; i < _effects.Count; i++)
            {
                var effect = _effects[i];
                if (effect.Visual == null) continue;
                var sprite = FrameAt(effect.Visual.Clip, effect.Age);
                if (sprite != null) _canvas.Draw(sprite, effect.Center, effect.Size, effect.Degrees, false, Color.white);
            }
            for (int i = 0; i < _shots.Count; i++)
            {
                var shot = _shots[i];
                if (shot.Visual == null) continue;
                var sprite = FrameAt(shot.Visual.Clip, shot.Age);
                if (sprite == null) continue;
                // 弾の絵は右向き。進む向きに回す
                float degrees = Mathf.Atan2(shot.Velocity.y, shot.Velocity.x) * Mathf.Rad2Deg;
                _canvas.Draw(sprite, shot.Position, SizeOf(sprite, shot.Visual.Scale), degrees, false, Color.white);
            }
            _canvas.End();
        }

        void DrawCharacter(CharacterVisual visual, SpriteClip clip, float seconds, Vector2 position, bool mirrored, Color color)
        {
            var sprite = FrameAt(clip, seconds);
            if (sprite != null) _canvas.Draw(sprite, position, SizeOf(sprite, visual.Scale), 0f, mirrored, color);
        }

        // キャラの絵は右向き。相手が左にいれば左右を返す（戦いの向きと同じ）
        static bool Faces(Vector2 self, Vector2 other) => other.x < self.x;

        static Vector2 SizeOf(Sprite sprite, float scale) => sprite.rect.size / sprite.pixelsPerUnit * scale;

        static Sprite FrameAt(SpriteClip clip, float seconds)
        {
            if (clip == null) return null;
            var frames = clip.Frames;
            if (frames.Count == 0) return null;
            int index = Mathf.Max(0, Mathf.FloorToInt(seconds * clip.FramesPerSecond));
            index = clip.Loops ? index % frames.Count : Mathf.Min(index, frames.Count - 1);
            return frames[index];
        }
    }
}
