using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 設定画面の音量の1行。「絵 − ■■■■□□ ＋」で、段階の数だけ目盛りを明るくする。
    /// 0 のときは絵を消した印（× の付いた絵）に替える。
    /// </summary>
    public sealed class VolumeRowView : MonoBehaviour
    {
        [SerializeField] Image _icon;
        [SerializeField] Image _minusIcon;
        [SerializeField] Image _plusIcon;
        [SerializeField, Tooltip("目盛り（左から VolumeSettings.Steps 個）")] Image[] _steps;
        [SerializeField, Tooltip("入っている目盛りの色")] Color _onColor = Color.white;
        [SerializeField, Tooltip("入っていない目盛りの色")] Color _offColor = new Color(1f, 1f, 1f, 0.18f);

        Sprite _sound;
        Sprite _muted;

        public int StepCount => _steps.Length;

        /// <summary>画面を開いたときに1回だけ呼ぶ。sound はふだんの絵、muted は 0 のときの絵。</summary>
        public void Init(Sprite sound, Sprite muted, UiIconVisual icons)
        {
            _sound = sound;
            _muted = muted;
            _minusIcon.sprite = icons.Minus;
            _plusIcon.sprite = icons.Plus;
        }

        /// <summary>今の段階（0〜VolumeSettings.Steps）を出す。</summary>
        public void Show(int step)
        {
            _icon.sprite = step == 0 ? _muted : _sound;
            for (int i = 0; i < _steps.Length; i++) _steps[i].color = i < step ? _onColor : _offColor;
        }

        /// <summary>入っている目盛りの数（テストで見る）。</summary>
        public int LitSteps
        {
            get
            {
                int lit = 0;
                for (int i = 0; i < _steps.Length; i++) if (_steps[i].color == _onColor) lit++;
                return lit;
            }
        }

        public bool ShowsMuted => _icon.sprite == _muted;
    }
}
