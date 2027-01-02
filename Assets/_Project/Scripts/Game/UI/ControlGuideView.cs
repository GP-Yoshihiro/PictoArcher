using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 操作案内の最小版（矢印キー4つ、マウス、手の絵）。自分では動かず、ControlGuideSystem が Show／Hide を呼ぶ。
    /// 文字は出さない。キーの絵は上向きの矢印1枚を回して4方向にする（プレハブで回してある）。
    /// </summary>
    public sealed class ControlGuideView : MonoBehaviour
    {
        [SerializeField, Tooltip("矢印キーの絵。上・右・下・左の順")] Image[] _keys;
        [SerializeField] Image _mouse;
        [SerializeField, Tooltip("キーとマウスの後ろの下地")] Image _plate;
        [SerializeField] Image _hand;
        [SerializeField, Tooltip("手が真ん中から動く距離（Canvas の基準 1080×1920 での長さ）")] float _handTravel = 60f;
        [SerializeField, Tooltip("矢印キー1つを光らせる長さ（秒）")] float _stepSeconds = 0.6f;
        [SerializeField, Tooltip("プレイヤーが始めの位置からこれだけ動いたら消す（ユニット）")] float _dismissDistance = 0.5f;
        [SerializeField, Range(0f, 1f), Tooltip("光っていないキーの不透明度")] float _dimAlpha = 0.35f;
        [SerializeField, Range(0f, 1f), Tooltip("指を上げて戻る間の手の不透明度（押している間は 1）")] float _liftedHandAlpha = 0.45f;

        RectTransform _handTransform;
        Vector2 _handHome;
        Vector2 _fingertipOffset;
        IMovePadArea _pad;
        int _shownKey = -1;

        public float StepSeconds => _stepSeconds;
        public float DismissDistance => _dismissDistance;

        public void Init(UiIconVisual icons)
        {
            for (int i = 0; i < _keys.Length; i++) _keys[i].sprite = icons.GuideArrowKey;
            _mouse.sprite = icons.GuideMouse;
            _hand.sprite = icons.GuideHand;
            _handTransform = _hand.rectTransform;
            _handHome = _handTransform.anchoredPosition;
            _fingertipOffset = _handHome - _mouse.rectTransform.anchoredPosition;   // 指先がマウスの真ん中に来る置き方
            _shownKey = -1;
            gameObject.SetActive(true);
        }

        /// <summary>
        /// pad を渡すと、キーとマウスを隠して、手をコントロールパッドの上で動かす。null なら元の見せ方（キーとマウス）。
        /// </summary>
        public void PointAt(IMovePadArea pad)
        {
            _pad = pad;
            bool keysAndMouse = pad == null;
            for (int i = 0; i < _keys.Length; i++) _keys[i].enabled = keysAndMouse;
            _mouse.enabled = keysAndMouse;
            _plate.enabled = keysAndMouse;
        }

        public void Show(int highlightedKey, Vector2 dragOffset, bool handPressed)
        {
            if (highlightedKey != _shownKey)
            {
                _shownKey = highlightedKey;
                for (int i = 0; i < _keys.Length; i++)
                {
                    var color = _keys[i].color;
                    color.a = i == highlightedKey ? 1f : _dimAlpha;
                    _keys[i].color = color;
                }
            }
            _handTransform.anchoredPosition = HandHome() + dragOffset * _handTravel;
            var handColor = _hand.color;
            float handAlpha = handPressed ? 1f : _liftedHandAlpha;
            if (handColor.a != handAlpha)
            {
                handColor.a = handAlpha;
                _hand.color = handColor;
            }
        }

        // パッドの真ん中を、手の親（案内の枠）の真ん中からの位置に直す
        Vector2 HandHome()
        {
            if (_pad == null) return _handHome;
            var frame = (RectTransform)transform;
            return (Vector2)frame.InverseTransformPoint(_pad.CenterPixels) - frame.rect.center + _fingertipOffset;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
