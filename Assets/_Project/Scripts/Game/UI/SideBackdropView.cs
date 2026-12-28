using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 盤面の左右の余りを埋める背景の絵。Root に1つだけ置き、どの画面でも同じ絵を出す。
    /// 絵は _picture の1枚だけで、右側は左右を裏返して使う。絵の右端が盤面に接する。
    /// Canvas は倍率なし（1単位＝1ピクセル）。自分では動かず、BoardAspectSystem が Show と Hide を呼ぶ。
    /// </summary>
    public sealed class SideBackdropView : MonoBehaviour
    {
        [SerializeField, Tooltip("左右の背景の絵。差し替えるのはここだけ（縦横の比 432:1920、右端が盤面側）")] Sprite _picture;
        [SerializeField, Tooltip("左の余り。アンカーは左下、ピボットは右下 (1,0)")] Image _left;
        [SerializeField, Tooltip("右の余り。アンカーは左下、ピボットは右下 (1,0)、横の倍率は -1（裏返し）")] Image _right;

        public void Init()
        {
            _left.sprite = _picture;
            _right.sprite = _picture;
            Hide();
        }

        /// <summary>盤面（画面のピクセル）の左右に、画面の高さに合わせた絵を接して置く。外側は画面の端で切れる。</summary>
        public void Show(Rect board, int screenHeight)
        {
            var size = new Vector2(screenHeight * _picture.rect.width / _picture.rect.height, screenHeight);
            Place(_left.rectTransform, board.xMin, size);
            Place(_right.rectTransform, board.xMax, size);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        static void Place(RectTransform side, float edge, Vector2 size)
        {
            side.sizeDelta = size;
            side.anchoredPosition = new Vector2(edge, 0f);
        }
    }
}
