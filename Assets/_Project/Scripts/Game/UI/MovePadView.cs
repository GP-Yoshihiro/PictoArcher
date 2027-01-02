using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 触れた所に出るコントロールパッドの絵（土台の円とつまみ）。自分では動かず、MovePadSystem が Show／Hide を呼ぶ。
    /// ボタンを邪魔しないよう、絵は Raycast Target を切っておく。
    /// </summary>
    public sealed class MovePadView : MonoBehaviour
    {
        [SerializeField, Tooltip("土台の円")] Image _base;
        [SerializeField, Tooltip("つまみ")] Image _knob;
        [SerializeField, Range(0f, 1f), Tooltip("つまみの大きさ（土台の円に対する割合）")] float _knobScale = 0.45f;

        RectTransform _baseTransform;
        RectTransform _knobTransform;

        public bool IsShown => gameObject.activeSelf;
        /// <summary>土台の円の中心（画面のピクセル）。</summary>
        public Vector2 Center => _baseTransform.position;
        /// <summary>つまみの中心（画面のピクセル）。</summary>
        public Vector2 KnobCenter => _knobTransform.position;

        public void Init(UiIconVisual icons)
        {
            _base.sprite = icons.PadBase;
            _knob.sprite = icons.PadKnob;
            _baseTransform = _base.rectTransform;
            _knobTransform = _knob.rectTransform;
            Hide();
        }

        /// <summary>位置と長さはすべて画面のピクセル（Canvas は Screen Space - Overlay なので、そのまま置ける）。</summary>
        public void Show(Vector2 center, Vector2 knob, float radius)
        {
            float diameter = radius * 2f / transform.lossyScale.x;   // Canvas の倍率を戻す
            _baseTransform.sizeDelta = new Vector2(diameter, diameter);
            _knobTransform.sizeDelta = _baseTransform.sizeDelta * _knobScale;
            _baseTransform.position = center;
            _knobTransform.position = center + knob;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
