using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーのプレハブに付く部品。自分では動かない（PlayerSystem が Tick で動かす）。
    /// プレハブの形：根に Rigidbody2D（Dynamic、Gravity Scale 0、回転を固定、Interpolate）・CircleCollider2D・この部品（レイヤー Player）。子に SpriteRenderer を1つ置く。
    /// 根に CharacterAuraView（足元の影と青い縁取り、#161）を付ける。無敵の点滅（SetVisible）は体の絵だけを消すので、影と縁取りは残る。
    /// </summary>
    public sealed class PlayerView : MonoBehaviour
    {
        [SerializeField] Rigidbody2D _rigidbody;
        [SerializeField] SpriteRenderer _sprite;
        [SerializeField, Tooltip("足元の影と青い縁取り（自キャラを見つけやすくする）")] CharacterAuraView _aura;
        [SerializeField, Tooltip("無敵時間の点滅の、消える・出るの1回の長さ（秒）")] float _blinkSeconds = 0.08f;

        public SpriteRenderer Sprite => _sprite;
        /// <summary>足元の影と縁取り。つないでいないときは null（出さない）。</summary>
        public CharacterAuraView Aura => _aura;
        public float BlinkSeconds => _blinkSeconds;
        /// <summary>物理の位置（狙う・撃つ・当てるときに使う）。</summary>
        public Vector2 Position => _rigidbody.position;
        /// <summary>絵が描かれている位置。Rigidbody2D の補間で、動いている間は Position より少し遅れる。</summary>
        public Vector2 DrawnPosition => transform.position;

        public void Init(Vector2 position)
        {
            transform.position = position;
            _rigidbody.position = position;
            _rigidbody.linearVelocity = Vector2.zero;
            if (_aura != null) _aura.Init(1f);
        }

        public void SetVelocity(Vector2 velocity) => _rigidbody.linearVelocity = velocity;

        /// <summary>体を当たりごと倍率 scale にする（縮小の強化）。</summary>
        public void SetBodyScale(float scale) => transform.localScale = new Vector3(scale, scale, 1f);

        public void SetVisible(bool visible) => _sprite.enabled = visible;

        public void SetTint(Color color) => _sprite.color = color;
    }
}
