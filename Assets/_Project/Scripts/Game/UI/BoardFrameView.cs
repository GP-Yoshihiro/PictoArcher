using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// シーンの一番上の Canvas に付ける。UI は全部 _board（基準の大きさ）の子に置き、
    /// 全画面で黒い帯が出ても、盤面（Pixel Perfect Camera が描く範囲）の中に収める。
    /// 自分では動かず、Root の BoardFrameSystem が Fit を呼ぶ。
    /// </summary>
    public sealed class BoardFrameView : MonoBehaviour
    {
        [SerializeField, Tooltip("この Canvas の Canvas Scaler。Constant Pixel Size にし、Reference Resolution（1080×1920）を盤面の大きさとして読む")] CanvasScaler _scaler;
        [SerializeField, Tooltip("UI を全部入れる枠。アンカーとピボットは左下 (0,0)")] RectTransform _board;

        public RectTransform Board => _board;

        /// <summary>盤面の範囲（画面のピクセル。左下が原点）に、枠の位置と UI の倍率を合わせる。</summary>
        public void Fit(Rect boardPixels)
        {
            var size = _scaler.referenceResolution;
            float scale = boardPixels.height / size.y;
            _scaler.scaleFactor = scale;
            _board.sizeDelta = size;
            _board.anchoredPosition = boardPixels.position / scale;
        }
    }
}
