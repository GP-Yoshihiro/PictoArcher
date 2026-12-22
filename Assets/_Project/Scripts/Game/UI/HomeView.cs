using PictoArcher.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// ホームの画面。▶ と 🏆（ランキング）と ⚙（設定）の絵と、これまでの最高記録（クリア済みなら ⏱ 最短タイム、まだなら 23/50）を出す。
    /// クリア済みでエンドレス（51 から先）まで進んだことがあれば、∞ と最高のウェーブも出す。
    /// </summary>
    public sealed class HomeView : MonoBehaviour
    {
        [SerializeField] Image _startIcon;
        [SerializeField] Image _rankingIcon;
        [SerializeField] Image _settingsIcon;
        [SerializeField] GameObject _recordRow;
        [SerializeField] TMP_Text _bestWaveText;
        [SerializeField] GameObject _bestTimeGroup;
        [SerializeField] Image _timerIcon;
        [SerializeField] TMP_Text _bestTimeText;
        [SerializeField, Tooltip("∞ と最高のウェーブ（エンドレスまで進んだことがあるときだけ出す）")] GameObject _endlessGroup;
        [SerializeField] Image _endlessIcon;
        [SerializeField] TMP_Text _endlessWaveText;
        [SerializeField, Tooltip("∞ を出すときに ⏱ の組を右へずらす量（下の行に空きがないので同じ行に並べる）")] float _endlessTimeShift = 120f;

        /// <summary>画面を開いたときに1回だけ呼ぶ。</summary>
        public void Show(BestRecord record, UiIconVisual icons)
        {
            _startIcon.sprite = icons.Play;
            _rankingIcon.sprite = icons.Trophy;
            _settingsIcon.sprite = icons.Settings;
            _timerIcon.sprite = icons.Timer;
            _endlessIcon.sprite = icons.Endless;
            _recordRow.SetActive(record.HasPlayed);
            bool endless = record.HasCleared && WaveLayout.IsEndless(record.BestWave);
            _endlessGroup.SetActive(endless);
            if (endless) _endlessWaveText.text = DigitText.Count(record.BestWave);
            ((RectTransform)_bestTimeGroup.transform).anchoredPosition = new Vector2(endless ? _endlessTimeShift : 0f, 0f);
            if (!record.HasPlayed) return;
            _bestTimeGroup.SetActive(record.HasCleared);
            _bestWaveText.gameObject.SetActive(!record.HasCleared);
            if (record.HasCleared) _bestTimeText.text = DigitText.Duration(record.BestClearSeconds);
            else _bestWaveText.text = DigitText.Progress(record.BestWave, WaveLayout.TotalWaves);
        }
    }
}
