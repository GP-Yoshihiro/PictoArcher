using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// HUD の絵の一覧の1マス（下地、武器か強化の絵、縁、重ね取りの <c>×2</c>）。下地と縁は分類の色で染める（設計書 §10）。
    /// 値が変わったときだけ作り直す。
    /// </summary>
    public sealed class HudSkillSlotView : MonoBehaviour
    {
        [SerializeField, Tooltip("下地（9スライス。分類の色を薄くかける）")] Image _plate;
        [SerializeField] Image _icon;
        [SerializeField, Tooltip("縁の線（9スライス。分類の色をかける）")] Image _frame;
        [SerializeField, Tooltip("重ね取りの数（×2 の形。数字と記号だけ）。1 のときは隠す")] TMP_Text _count;

        // 武器のマスの番号 -1 と重ならない値で始める（同じだと最初の Set で絵が入らない）
        int _shownId = int.MinValue;
        int _shownCount = -1;

        public Color PlateColor => _plate.color;
        public Color FrameColor => _frame.color;

        /// <summary>下地と縁の絵（白）を入れる。作った直後に1回呼ぶ。</summary>
        public void Init(Sprite plate, Sprite frame)
        {
            _plate.sprite = plate;
            _frame.sprite = frame;
        }

        /// <summary>id は強化の SkillId の番号（武器のマスは -1）。count が 2 以上のときだけ <c>×n</c> を出す。</summary>
        public void Set(int id, Sprite icon, Color plateColor, Color frameColor, int count)
        {
            if (id != _shownId)
            {
                _shownId = id;
                _icon.sprite = icon;
                _plate.color = plateColor;
                _frame.color = frameColor;
                _shownCount = -1;
            }
            if (count == _shownCount) return;
            _shownCount = count;
            _count.gameObject.SetActive(count >= 2);
            if (count >= 2) _count.SetText("×{0}", count);
        }
    }
}
