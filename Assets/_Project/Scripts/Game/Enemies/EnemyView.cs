using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 敵のプレハブに付く部品。自分では動かない（動かすのは EnemySystem が Tick で呼ぶ EnemyUnit）。
    /// プレハブの形：根（足元、レイヤー Enemy）に Rigidbody2D（Dynamic、Gravity Scale 0、回転固定）・Collider2D・CollisionRelay2D・この部品。
    /// 子に SpriteRenderer を1つ置く（CharacterSpriteAnimator が倍率と足元のずれを入れる）。
    /// 根に CharacterAuraView（足元の影と赤い縁取り、#161）を付ける。出すのは EnemyUnit（ShowAura／HideAura）。
    /// </summary>
    public sealed class EnemyView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _sprite;
        [SerializeField] Rigidbody2D _rigidbody;
        [SerializeField] Collider2D _body;
        [SerializeField] CollisionRelay2D _relay;
        [SerializeField, Tooltip("被弾の白い光りと強化版の見た目の調整値")] EnemyLookSettings _look;
        [SerializeField, Tooltip("足元の影と赤い縁取り")] CharacterAuraView _aura;

        static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        Transform _transform;
        MaterialPropertyBlock _block;
        float _shownFlash;

        public SpriteRenderer Sprite => _sprite;
        /// <summary>弾が当たる Collider2D。EnemyRegistry に登録する。</summary>
        public Collider2D Body => _body;
        public CollisionRelay2D Relay => _relay;
        public Vector2 Position => _transform.position;
        /// <summary>見た目の調整値。つないでいないときは null（光らず、強化版も同じ見た目）。</summary>
        public EnemyLookSettings Look => _look;
        /// <summary>足元の影と縁取り。つないでいないときは null（出さない）。</summary>
        public CharacterAuraView Aura => _aura;

        public void Init(Vector2 position)
        {
            _transform = transform;
            gameObject.layer = Layers.Enemy;
            _transform.position = position;
        }

        /// <summary>
        /// 白い光りの強さ（0〜1）をシェーダー（SpriteHitFlash）に入れる。変わったときだけ入れる。
        /// マテリアルは共有のまま、MaterialPropertyBlock で敵ごとに値を持つ。
        /// </summary>
        public void SetFlash(float amount)
        {
            if (amount == _shownFlash) return;
            _shownFlash = amount;
            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
                _block.SetColor(FlashColorId, _look != null ? _look.FlashColor : Color.white);
            }
            _block.SetFloat(FlashAmountId, amount);
            _sprite.SetPropertyBlock(_block);
        }

        /// <summary>足元の影と縁取りを出す。characterScale は絵の倍率（CharacterVisual.Scale。中ボス・ボスは 2）。</summary>
        public void ShowAura(float characterScale)
        {
            if (_aura != null) _aura.Init(characterScale);
        }

        /// <summary>足元の影と縁取りを消す（倒れたとき）。</summary>
        public void HideAura()
        {
            if (_aura != null) _aura.SetVisible(false);
        }

        /// <summary>根の大きさの倍率（強化版）。当たり判定も一緒に大きくなる。</summary>
        public void SetScale(float scale) => _transform.localScale = new Vector3(scale, scale, 1f);

        public void SetVelocity(Vector2 velocity) => _rigidbody.linearVelocity = velocity;

        /// <summary>死んだあと、当たらず動かない状態にする。</summary>
        public void Freeze()
        {
            _rigidbody.linearVelocity = Vector2.zero;
            _body.enabled = false;
        }
    }
}
