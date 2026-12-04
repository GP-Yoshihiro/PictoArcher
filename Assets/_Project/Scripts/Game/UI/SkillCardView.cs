using PictoArcher.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 縦長のカード1枚（設計書 §9）。上に強化のアイコン、真ん中に ★ の段階、下に実演アニメ（CardDemoView）。
    /// ★ は上限の数だけ並べ、選んだら届く段階までを明るくする。文字は出さない。
    /// </summary>
    public sealed class SkillCardView : MonoBehaviour
    {
        [SerializeField] UiButtonRelay _button;
        [SerializeField] Image _icon;
        [SerializeField, Tooltip("左から順に使う。上限の最大（5）だけ置く")] Image[] _stars = new Image[0];
        [SerializeField] Color _starOn = Color.white;
        [SerializeField] Color _starOff = new Color(1f, 1f, 1f, 0.25f);
        [SerializeField] CardDemoView _demo;

        public void Init(CardDemoSettings demoSettings)
        {
            _button.Init();
            _demo.Init(demoSettings);
            Hide();
        }

        public void Show(Sprite icon, int filledStars, int maxStars, CardDemoPattern demo)
        {
            gameObject.SetActive(true);
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].gameObject.SetActive(i < maxStars);
                _stars[i].color = i < filledStars ? _starOn : _starOff;
            }
            _demo.Show(demo);
            // 前に出ていたときの押した記録を捨てる
            _button.ConsumeClicked();
        }

        /// <summary>実演を進める。カードを選んでいる間はゲームの時間が止まるので、止まらない時間を渡す。</summary>
        public void Tick(float unscaledDeltaTime)
        {
            if (gameObject.activeSelf) _demo.Tick(unscaledDeltaTime);
        }

        public void Hide() => gameObject.SetActive(false);

        public bool ConsumeClicked() => _button.ConsumeClicked();

        public void Dispose() => _button.Dispose();
    }
}
