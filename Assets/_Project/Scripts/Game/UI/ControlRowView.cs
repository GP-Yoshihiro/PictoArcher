using PictoArcher.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>設定画面の操作方法の1行。指の追従とコントロールパッドの絵を並べ、選んだほうを明るくする。</summary>
    public sealed class ControlRowView : MonoBehaviour
    {
        [SerializeField, Tooltip("指の追従の絵")] Image _followIcon;
        [SerializeField, Tooltip("コントロールパッドの絵")] Image _padIcon;
        [SerializeField, Tooltip("選んだほうの絵の色")] Color _onColor = Color.white;
        [SerializeField, Tooltip("選んでいないほうの絵の色")] Color _offColor = new Color(1f, 1f, 1f, 0.35f);

        /// <summary>明るくしているほう（テストで見る）。</summary>
        public ControlMode Selected => _padIcon.color == _onColor ? ControlMode.Pad : ControlMode.FingerFollow;

        /// <summary>画面を開いたときに1回だけ呼ぶ。</summary>
        public void Init(UiIconVisual icons)
        {
            _followIcon.sprite = icons.ControlFollow;
            _padIcon.sprite = icons.ControlPad;
        }

        public void Show(ControlMode control)
        {
            bool pad = control == ControlMode.Pad;
            _followIcon.color = pad ? _offColor : _onColor;
            _padIcon.color = pad ? _onColor : _offColor;
        }
    }
}
