using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// コントロールパッドの絵（土台の円とつまみ）。自分では動かず、MovePadSystem が Show／Hide を呼ぶ。
    /// 場所はプレハブの土台の円で決める（画面の下の真ん中。ボスの HP バーと重ならない高さ）。
    /// ボタンを邪魔しないよう、絵は Raycast Target を切っておく。
    /// </summary>
    public sealed class MovePadView : MonoBehaviour, IMovePadArea
    {
        [SerializeField, Tooltip("土台の円")] Image _base;
        [SerializeField, Tooltip("つまみ")] Image _knob;
        [SerializeField, Range(0f, 1f), Tooltip("つまみの大きさ（土台の円に対する割合）")] float _knobScale = 0.45f;

        public bool IsShown => gameObject.activeSelf;
        /// <summary>土台の円の中心（画面のピクセル。Canvas は Screen Space - Overlay なので、そのまま読める）。</summary>
        public Vector2 CenterPixels => _base.rectTransform.position;
        /// <summary>つまみの中心（画面のピクセル）。</summary>
        public Vector2 KnobCenter => _knob.rectTransform.position;

        public void Init(UiIconVisual icons)
        {
            _base.sprite = icons.PadBase;
            _knob.sprite = icons.PadKnob;
            Hide();
        }

        /// <summary>knob はつまみの位置（円の中心から）、radius は円の半径。どちらも画面のピクセル。</summary>
        public void Show(Vector2 knob, float radius)
        {
            float diameter = radius * 2f / transform.lossyScale.x;   // Canvas の倍率を戻す
            _base.rectTransform.sizeDelta = new Vector2(diameter, diameter);
            _knob.rectTransform.sizeDelta = _base.rectTransform.sizeDelta * _knobScale;
            _knob.rectTransform.position = CenterPixels + knob;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
