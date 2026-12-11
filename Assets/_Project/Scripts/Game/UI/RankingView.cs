using System.Collections.Generic;
using PictoArcher.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// ランキングの画面。上に 🏆、上位10件の行、下に統計（▶ 遊んだ回数、🏆 クリアした回数、💀 倒した数、⏱ 遊んだ時間）と 🏠。
    /// </summary>
    public sealed class RankingView : MonoBehaviour
    {
        [SerializeField] Image _headerIcon;
        [SerializeField, Tooltip("上から1位、2位…の順")] RankingRowView[] _rows = new RankingRowView[0];
        [SerializeField] Image _playsIcon;
        [SerializeField] TMP_Text _playsText;
        [SerializeField] Image _clearsIcon;
        [SerializeField] TMP_Text _clearsText;
        [SerializeField] Image _killsIcon;
        [SerializeField] TMP_Text _killsText;
        [SerializeField] Image _playTimeIcon;
        [SerializeField] TMP_Text _playTimeText;
        [SerializeField] Image _closeIcon;

        public int RowCount => _rows.Length;
        public RankingRowView RowAt(int index) => _rows[index];

        /// <summary>開いたときに1回だけ呼ぶ。</summary>
        public void Show(IReadOnlyList<RankingEntry> ranking, PlayStats stats, UiIconVisual icons)
        {
            _headerIcon.sprite = icons.Trophy;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (i < ranking.Count) _rows[i].Show(RankingLine.From(i + 1, ranking[i]), icons);
                else _rows[i].ShowEmpty(i + 1, icons);
            }
            _playsIcon.sprite = icons.Play;
            _playsText.text = DigitText.Count(stats.Plays);
            _clearsIcon.sprite = icons.Trophy;
            _clearsText.text = DigitText.Count(stats.Clears);
            _killsIcon.sprite = icons.Defeat;
            _killsText.text = DigitText.Count(stats.Kills);
            _playTimeIcon.sprite = icons.Timer;
            _playTimeText.text = DigitText.Duration(stats.PlaySeconds);
            _closeIcon.sprite = icons.Home;
        }
    }
}
