using PictoArcher.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>クリアの板。🏆、⏱ クリアタイム、獲得コインを出す。51 から先まで進んだなら、∞ と到達ウェーブの行も出す。</summary>
    public sealed class ClearView : MonoBehaviour
    {
        [SerializeField] Image _trophy;
        [SerializeField] Image _timerIcon;
        [SerializeField] TMP_Text _timeText;
        [SerializeField] Image _coinIcon;
        [SerializeField] TMP_Text _coinText;
        [SerializeField, Tooltip("∞ と到達ウェーブの行（エンドレスまで進んだときだけ出す）")] GameObject _endlessRow;
        [SerializeField] Image _endlessIcon;
        [SerializeField] TMP_Text _endlessWaveText;

        /// <summary>画面を開いたときに1回だけ呼ぶ。</summary>
        public void Show(RunResult result, UiIconVisual icons)
        {
            _trophy.sprite = icons.Trophy;
            _timerIcon.sprite = icons.Timer;
            _coinIcon.sprite = icons.Coin;
            _timeText.text = DigitText.Duration(result.ClearSeconds);
            _coinText.text = DigitText.Count(result.Coins);
            _endlessRow.SetActive(result.IsEndless);
            if (result.IsEndless)
            {
                _endlessIcon.sprite = icons.Endless;
                _endlessWaveText.text = DigitText.Count(result.ReachedWave);
            }
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
