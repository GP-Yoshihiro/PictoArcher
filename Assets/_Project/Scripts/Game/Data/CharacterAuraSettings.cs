using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// キャラの足元の影と縁取り（オーラ）の調整値（#161、設計書 §5・§11）。プレイヤー用と敵用のアセットを1つずつ置く。
    /// キャラのプレハブの CharacterAuraView がつなぐ。大きさはキャラの倍率 1 のときの値（中ボス・ボスは倍率を掛ける）。
    /// 縁取りの濃さは攻撃の予兆（赤い線・円）の半分以下、影は灰か黒（CharacterAuraSettingsTests が確かめる）。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/CharacterAuraSettings")]
    public sealed class CharacterAuraSettings : ScriptableObject
    {
        [Header("縁取り")]
        [SerializeField, Tooltip("縁取りの色と濃さ（α）。プレイヤーは青、敵は赤。α は予兆の線の半分以下")] Color _auraColor = new Color(1f, 1f, 1f, 0.24f);
        [SerializeField, Min(0f), Tooltip("縁取りの直径（ユニット）")] float _auraSize = 2.6f;

        [Header("影")]
        [SerializeField, Tooltip("影の色と濃さ。灰か黒（R=G=B）にし、§5 の5色を使わない")] Color _shadowColor = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField, Tooltip("影の幅と高さ（ユニット）")] Vector2 _shadowSize = new Vector2(1.4f, 0.5f);
        [SerializeField, Tooltip("足元からの影のずれ（ユニット）")] Vector2 _shadowOffset = Vector2.zero;

        public Color AuraColor => _auraColor;
        public float AuraSize => _auraSize;
        public Color ShadowColor => _shadowColor;
        public Vector2 ShadowSize => _shadowSize;
        public Vector2 ShadowOffset => _shadowOffset;
    }
}
