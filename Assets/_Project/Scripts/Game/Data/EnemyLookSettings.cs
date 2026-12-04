using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 敵の見た目の調整値（設計書 §8・§11）。被弾の白い光りと、強化版（少し大きく、色を濃く）。
    /// 敵のプレハブの EnemyView がつなぐ。光りはシェーダー（Art/Shaders/SpriteHitFlash）で出し、コマは描かない。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/EnemyLookSettings")]
    public sealed class EnemyLookSettings : ScriptableObject
    {
        [Header("被弾の白い光り")]
        [SerializeField, Min(0f), Tooltip("当たってから元の色に戻るまでの秒数。0 なら光らない")] float _flashSeconds = 0.1f;
        [SerializeField, Tooltip("光るときの色（照明を当てたあとに混ぜる）")] Color _flashColor = Color.white;

        [Header("強化版")]
        [SerializeField, Min(1f), Tooltip("強化版の大きさの倍率（当たり判定も一緒に大きくなる）")] float _upgradedScale = 1.2f;
        [SerializeField, Tooltip("強化版の体の色に掛ける色。灰色にして元の色のまま濃くする（§5 の5色にしない）")] Color _upgradedTint = new Color(0.6f, 0.6f, 0.6f, 1f);

        public float FlashSeconds => _flashSeconds;
        public Color FlashColor => _flashColor;
        public float UpgradedScale => _upgradedScale;
        public Color UpgradedTint => _upgradedTint;
    }
}
