using UnityEngine;
using UnityEngine.Serialization;

namespace PictoArcher.Game
{
    /// <summary>プレイヤーの調整値。撃つ間隔・威力・弾の速さは武器の定義（WeaponDefinition）が持つ。</summary>
    [CreateAssetMenu(menuName = "PictoArcher/PlayerStats")]
    public sealed class PlayerStats : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("maxHp")] int _maxHp = 100;
        [SerializeField, FormerlySerializedAs("moveSpeed")] float _moveSpeed = 6f;
        [SerializeField, FormerlySerializedAs("moveFireRateMultiplier")] float _moveFireRateMultiplier = 1f;
        [SerializeField, FormerlySerializedAs("invulnerabilitySeconds")] float _invulnerabilitySeconds = 0.6f;
        [SerializeField, Tooltip("指の移動に掛ける倍率。1 で指と自キャラが盤面の上で同じ距離だけ動く（速さの上限は moveSpeed）")] float _dragSensitivity = 1f;
        [SerializeField, Tooltip("指の追従：指がこれより大きく逆へ戻ったら、遅れた分を捨てて向きを変える（ユニット）")] float _dragReverseSlack = 0.05f;
        [SerializeField, Tooltip("コントロールパッドの円の半径（ユニット）")] float _padRadius = 2f;
        [SerializeField, Tooltip("コントロールパッドをつかめる範囲。円の中心からの距離（ユニット）。円より少し広くして、外しにくくする")] float _padGrabRadius = 3f;
        [SerializeField, Tooltip("コントロールパッドの遊び。中心からこれより近いときは動かない（ユニット）")] float _padDeadZone = 0.4f;

        public int MaxHp => _maxHp;
        public float MoveSpeed => _moveSpeed;
        public float MoveFireRateMultiplier => _moveFireRateMultiplier;
        public float InvulnerabilitySeconds => _invulnerabilitySeconds;
        public float DragSensitivity => _dragSensitivity;
        public float DragReverseSlack => _dragReverseSlack;
        public float PadRadius => _padRadius;
        public float PadGrabRadius => _padGrabRadius;
        public float PadDeadZone => _padDeadZone;
    }
}
