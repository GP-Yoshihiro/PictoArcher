using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// キャラの足元の影と縁取り（オーラ）を出す部品（#161）。自分では動かない（PlayerView・EnemyView が呼ぶ）。
    /// プレハブの形：キャラの根に付ける。影（SpriteRenderer）は根の子、縁取り（SpriteRenderer）は体の絵の子に置く。
    /// 縁取りは体の絵の倍率・揺れについていき、影は根の倍率（強化・縮小）についていく。
    /// どちらも照明を受けないマテリアル（Sprite-Unlit-Default）で、体より下・予兆より下に描く。プレハブでは消しておく。
    /// </summary>
    public sealed class CharacterAuraView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _shadow;
        [SerializeField] SpriteRenderer _aura;
        [SerializeField, Tooltip("影と縁取りの調整値（プレイヤーは PlayerAura、敵は EnemyAura）")] CharacterAuraSettings _settings;

        public SpriteRenderer Shadow => _shadow;
        public SpriteRenderer Aura => _aura;
        public CharacterAuraSettings Settings => _settings;

        /// <summary>
        /// 色・大きさ・位置を入れて出す。characterScale はキャラの絵の倍率（CharacterVisual.Scale。中ボス・ボスは 2）。
        /// 縁取りは体の絵の子なので倍率がすでに掛かっている。影には倍率をここで掛ける。調整値がなければ出さない。
        /// </summary>
        public void Init(float characterScale)
        {
            if (_settings == null)
            {
                SetVisible(false);
                return;
            }
            _aura.color = _settings.AuraColor;
            SetSize(_aura, new Vector2(_settings.AuraSize, _settings.AuraSize));
            _shadow.color = _settings.ShadowColor;
            SetSize(_shadow, _settings.ShadowSize * characterScale);
            _shadow.transform.localPosition = _settings.ShadowOffset * characterScale;
            SetVisible(true);
        }

        public void SetVisible(bool visible)
        {
            _shadow.enabled = visible;
            _aura.enabled = visible;
        }

        // 絵の元の大きさ（ユニット）から、size になる倍率を入れる
        static void SetSize(SpriteRenderer renderer, Vector2 size)
        {
            if (renderer.sprite == null) return;
            var native = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / native.x, size.y / native.y, 1f);
        }
    }
}
