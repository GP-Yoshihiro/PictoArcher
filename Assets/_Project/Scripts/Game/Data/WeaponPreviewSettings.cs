using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ホームの武器の実演（WeaponPreviewSystem）の調整値。舞台は戦いの画面を縦長のまま縮めたもので、真ん中が (0, 0)、単位はゲームと同じユニット。
    /// 床と壁は戦いと同じタイルを敷き、下にプレイヤー、上に的の敵を置いて、選んだ武器で的へ撃ち続ける。弾の速さ・撃つ間隔などは武器の定義そのまま。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/WeaponPreviewSettings")]
    public sealed class WeaponPreviewSettings : ScriptableObject
    {
        [SerializeField, Tooltip("舞台の大きさ（ユニット）。戦いの床と壁の範囲と同じにする。舞台の RectTransform の横幅がこの横幅に合う")] Vector2 _stageSize = new Vector2(17f, 30f);
        [SerializeField, Tooltip("床と壁のタイルと照明の色（戦いと同じ表）")] FieldVisual _field;
        [SerializeField, Min(0), Tooltip("上の壁の段の数（タイル）")] int _topWallRows = 4;
        [SerializeField, Min(0), Tooltip("下の壁の段の数（タイル）")] int _bottomWallRows = 1;
        [SerializeField, Min(0), Tooltip("左右の壁の列の数（タイル）")] int _sideWallColumns = 1;
        [SerializeField, Tooltip("プレイヤーの位置（舞台の真ん中から、ユニット）")] Vector2 _playerPosition = new Vector2(-1.5f, -9f);
        [SerializeField, Tooltip("的の敵の位置（舞台の真ん中から、ユニット）")] Vector2 _targetPosition = new Vector2(1.5f, 6f);
        [SerializeField, Min(0.1f), Tooltip("的に当たる半径。弾の中心がこの距離の内に入ったら当たる")] float _targetRadius = 0.8f;
        [SerializeField, Tooltip("的の敵の見た目（灰・白・黒・茶・桃の敵から選ぶ）")] CharacterVisual _target;
        [SerializeField, Min(0f), Tooltip("当たったときに的を点滅させる秒数")] float _hitFlashSeconds = 0.08f;
        [SerializeField, Tooltip("当たった瞬間の的の色。掛け算では明るくできないので、少し透かして点滅に見せる")] Color _hitFlashColor = new Color(1f, 1f, 1f, 0.45f);

        public Vector2 StageSize => _stageSize;
        public Sprite Floor => _field != null ? _field.Floor : null;
        public Sprite Wall => _field != null ? _field.Wall : null;
        public int TopWallRows => _topWallRows;
        public int BottomWallRows => _bottomWallRows;
        public int SideWallColumns => _sideWallColumns;
        /// <summary>はじめのウェーブの照明の色。床・壁・キャラに掛ける</summary>
        public Color Light => _field != null ? _field.LightingFor(1) : Color.white;
        public Vector2 PlayerPosition => _playerPosition;
        public Vector2 TargetPosition => _targetPosition;
        public float TargetRadius => _targetRadius;
        public CharacterVisual Target => _target;
        public float HitFlashSeconds => _hitFlashSeconds;
        public Color HitFlashColor => _hitFlashColor;
    }
}
