using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// Title と Home の背景（MenuBackdropView）の調整値と絵。ピクトグラムの人とロボットの影が2段で右へ歩き、白い粒が上へ漂う。
    /// 長さは Canvas の単位（基準 1080×1920）。影の色は灰色だけにする（意味の5色は背景に使わない）。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/MenuBackdropSettings")]
    public sealed class MenuBackdropSettings : ScriptableObject
    {
        [Header("歩く影")]
        [SerializeField, Tooltip("歩く人のコマ。順に繰り返す")] Sprite[] _walkFrames;
        [SerializeField, Min(0f), Tooltip("奥の列が右へ進む速さ（単位／秒。画面の幅は 1080）")] float _farSpeed = 36f;
        [SerializeField, Min(0f), Tooltip("手前の列が右へ進む速さ（単位／秒）")] float _nearSpeed = 84f;
        [SerializeField, Min(0f), Tooltip("奥の人のコマ送り（コマ／秒）")] float _farWalkFps = 5f;
        [SerializeField, Min(0f), Tooltip("手前の人のコマ送り（コマ／秒）")] float _nearWalkFps = 7f;
        [SerializeField, Min(0f), Tooltip("ロボットがはねる高さ（単位）")] float _hopHeight = 10f;
        [SerializeField, Min(0f), Tooltip("ロボットが1秒にはねる回数")] float _hopsPerSecond = 1.6f;
        [SerializeField, Min(1f), Tooltip("画面の外へ出てから反対の端に戻るまでの余白（左右それぞれ。影の幅より広くする）")] float _wrapMargin = 180f;
        [SerializeField, Tooltip("奥の列の影の色（暗い灰）")] Color _farTint = new Color(0.21f, 0.22f, 0.28f, 1f);
        [SerializeField, Tooltip("手前の列の影の色（少し明るい灰）")] Color _nearTint = new Color(0.26f, 0.27f, 0.33f, 1f);

        [Header("粒")]
        [SerializeField, Min(0f), Tooltip("粒が上へ漂う速さの下限（単位／秒）")] float _dustRiseMin = 8f;
        [SerializeField, Min(0f), Tooltip("粒が上へ漂う速さの上限（単位／秒）")] float _dustRiseMax = 26f;
        [SerializeField, Min(0f), Tooltip("粒が左右に揺れる幅（単位）")] float _dustSway = 14f;
        [SerializeField, Min(0.1f), Tooltip("粒が左右に1往復する秒数")] float _dustSwaySeconds = 6f;
        [SerializeField, Tooltip("一番明るい粒の色。ほかの粒はこれより薄くする")] Color _dustColor = new Color(0.9f, 0.91f, 0.94f, 0.45f);

        public Sprite[] WalkFrames => _walkFrames;
        public float FarSpeed => _farSpeed;
        public float NearSpeed => _nearSpeed;
        public float FarWalkFps => _farWalkFps;
        public float NearWalkFps => _nearWalkFps;
        public float HopHeight => _hopHeight;
        public float HopsPerSecond => _hopsPerSecond;
        public float WrapMargin => _wrapMargin;
        public Color FarTint => _farTint;
        public Color NearTint => _nearTint;
        public float DustRiseMin => _dustRiseMin;
        public float DustRiseMax => _dustRiseMax;
        public float DustSway => _dustSway;
        public float DustSwaySeconds => _dustSwaySeconds;
        public Color DustColor => _dustColor;
    }
}
