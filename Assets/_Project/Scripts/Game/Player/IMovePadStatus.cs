using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>コントロールパッドの今の形。画面に出す側（MovePadSystem）が読む。</summary>
    public interface IMovePadStatus
    {
        /// <summary>パッドを画面に出すか（パッドの操作方法で、触れている間だけ true）。</summary>
        bool IsPadHeld { get; }

        /// <summary>円の中心（画面のピクセル）。</summary>
        Vector2 PadCenterPixels { get; }

        /// <summary>つまみの位置（中心から。画面のピクセル）。</summary>
        Vector2 PadKnobPixels { get; }

        /// <summary>円の半径（画面のピクセル）。</summary>
        float PadRadiusPixels { get; }
    }
}
