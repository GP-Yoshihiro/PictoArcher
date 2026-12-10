using PictoArcher.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// ランキングの1行。1〜3位はメダル、4位からは順位の数字。クリアした記録は 🏆 と ⏱ の時間、
    /// クリアしていない記録はウェーブの数字。最後に武器の絵。記録がない行は順位だけを薄く出す。
    /// </summary>
    public sealed class RankingRowView : MonoBehaviour
    {
        [SerializeField] CanvasGroup _group;
        [SerializeField] Image _medal;
        [SerializeField] TMP_Text _rankText;
        [SerializeField] Image _clearIcon;
        [SerializeField] Image _timerIcon;
        [SerializeField] TMP_Text _valueText;
        [SerializeField] Image _weapon;
        [SerializeField, Range(0f, 1f), Tooltip("記録がない行の不透明度")] float _emptyAlpha = 0.25f;

        bool _isEmpty;

        public void Show(RankingLine line, UiIconVisual icons)
        {
            _group.alpha = 1f;
            _isEmpty = false;
            ShowRank(line.Rank, icons);
            _clearIcon.gameObject.SetActive(line.IsCleared);
            _timerIcon.gameObject.SetActive(line.IsCleared);
            if (line.IsCleared)
            {
                _clearIcon.sprite = icons.Trophy;
                _timerIcon.sprite = icons.Timer;
            }
            _valueText.gameObject.SetActive(true);
            _valueText.text = line.ValueText;
            bool hasWeapon = WeaponIdNames.TryParse(line.Weapon, out WeaponId weapon);
            _weapon.gameObject.SetActive(hasWeapon);
            if (hasWeapon) _weapon.sprite = icons.WeaponIconOf(weapon);
        }

        /// <summary>まだ記録がない順位。順位だけを薄く出す。</summary>
        public void ShowEmpty(int rank, UiIconVisual icons)
        {
            _group.alpha = _emptyAlpha;
            _isEmpty = true;
            ShowRank(rank, icons);
            _clearIcon.gameObject.SetActive(false);
            _timerIcon.gameObject.SetActive(false);
            _valueText.gameObject.SetActive(false);
            _weapon.gameObject.SetActive(false);
        }

        public bool IsEmpty => _isEmpty;

        void ShowRank(int rank, UiIconVisual icons)
        {
            var medal = icons.MedalOf(rank);
            _medal.gameObject.SetActive(medal != null);
            _medal.sprite = medal;
            _rankText.gameObject.SetActive(medal == null);
            _rankText.text = DigitText.Count(rank);
        }
    }
}
