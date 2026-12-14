using TMPro;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 時間制限型の表示（プレハブに付く部品。自分では動かない）。頭の上に ⏱ の絵と残り秒数の数字（ワールド）、
    /// 最後の3秒に画面の縁を赤く点滅させる4本の帯（画面の上に重ねる Canvas。ポーズなどの重ねシーンより下）。文字は出さない。
    /// プレハブの形：根に絵（SpriteRenderer）と数字（TextMeshPro）。子の Canvas（CanvasGroup、Canvas Scaler、BoardFrameView）の下に
    /// 盤面の枠（Board）、その下に縁の帯4本（Image、Raycast Target は切る）。全画面で黒い帯が出ても、盤面の縁に出る（#142）。
    /// </summary>
    public sealed class CountdownView : MonoBehaviour
    {
        [SerializeField] TextMeshPro _number;
        [SerializeField, Tooltip("縁の赤い点滅を出す Canvas の CanvasGroup（濃さは Alpha）")] CanvasGroup _flash;
        [SerializeField, Tooltip("縁の点滅の Canvas に付いた盤面の枠（全画面でも盤面の縁に出す）")] BoardFrameView _frame;
        [SerializeField, Tooltip("敵の足元からの位置")] Vector2 _headOffset = new Vector2(0f, 1.9f);

        Transform _transform;
        int _shownSeconds = -1;
        float _shownAlpha = -1f;

        public void Init()
        {
            _transform = transform;
            _shownSeconds = -1;
            _shownAlpha = -1f;
            _number.text = string.Empty;
            _flash.alpha = 0f;
            _flash.gameObject.SetActive(false);
        }

        /// <summary>毎 Tick。数字と点滅は、変わったときだけ書き換える。</summary>
        public void Show(Vector2 enemyPosition, int seconds, float flashAlpha)
        {
            gameObject.SetActive(true);
            _transform.position = enemyPosition + _headOffset;
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _number.SetText("{0}", seconds);
            }
            if (Mathf.Approximately(flashAlpha, _shownAlpha)) return;
            _shownAlpha = flashAlpha;
            _flash.alpha = flashAlpha;
            _flash.gameObject.SetActive(flashAlpha > 0f);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>縁の点滅の枠。作った人が GameContext.BoardFrames に頼む。</summary>
        public BoardFrameView Frame => _frame;
    }
}
