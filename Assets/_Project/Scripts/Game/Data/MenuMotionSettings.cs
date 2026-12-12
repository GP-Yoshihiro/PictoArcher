using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// Title と Home の動き（MenuMotionView）の調整値。画面に入ったときの黒からのフェードと、下から順に上がって出る動き、
    /// ロゴの揺れとときどきの脈打ち、ボタンを押したときに縮んで戻る動き。長さは Canvas の単位（基準 1080×1920）。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/MenuMotionSettings")]
    public sealed class MenuMotionSettings : ScriptableObject
    {
        [Header("入り")]
        [SerializeField, Min(0f), Tooltip("黒い板が消えるまでの秒数")] float _coverSeconds = 0.45f;
        [SerializeField, Min(0f), Tooltip("上がりはじめるまでの待ち（秒）")] float _riseDelay = 0.1f;
        [SerializeField, Min(0f), Tooltip("1つが上がりきるまでの秒数")] float _riseSeconds = 0.55f;
        [SerializeField, Min(0f), Tooltip("2つ目からの遅れ（秒）")] float _riseStagger = 0.1f;
        [SerializeField, Min(0f), Tooltip("どれだけ下から上がってくるか（単位）")] float _riseDistance = 80f;

        [Header("ロゴ")]
        [SerializeField, Min(0f), Tooltip("上下に揺れる幅（単位）")] float _floatHeight = 14f;
        [SerializeField, Min(0.1f), Tooltip("上下に1往復する秒数")] float _floatSeconds = 3.2f;
        [SerializeField, Min(0.1f), Tooltip("脈打つ間隔（秒）")] float _pulseInterval = 4.5f;
        [SerializeField, Min(0f), Tooltip("1回の脈打ちの秒数")] float _pulseSeconds = 0.4f;
        [SerializeField, Range(0f, 0.5f), Tooltip("脈打つときに大きくなる割合")] float _pulseScale = 0.06f;

        [Header("押したとき")]
        [SerializeField, Min(0f), Tooltip("縮んで戻るまでの秒数")] float _pressSeconds = 0.2f;
        [SerializeField, Range(0f, 0.5f), Tooltip("一番縮んだときに小さくなる割合")] float _pressDepth = 0.12f;

        public float CoverSeconds => _coverSeconds;
        public float RiseDelay => _riseDelay;
        public float RiseSeconds => _riseSeconds;
        public float RiseStagger => _riseStagger;
        public float RiseDistance => _riseDistance;
        public float FloatHeight => _floatHeight;
        public float FloatSeconds => _floatSeconds;
        public float PulseInterval => _pulseInterval;
        public float PulseSeconds => _pulseSeconds;
        public float PulseScale => _pulseScale;
        public float PressSeconds => _pressSeconds;
        public float PressDepth => _pressDepth;
    }
}
