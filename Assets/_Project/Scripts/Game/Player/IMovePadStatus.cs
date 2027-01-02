using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>コントロールパッドの今の形。画面に出す側（MovePadSystem）が読む。</summary>
    public interface IMovePadStatus
    {
        /// <summary>パッドを画面に出すか（パッドの操作方法を選んでいる間はいつも true）。</summary>
        bool IsPadShown { get; }

        /// <summary>つまみの位置（中心から。画面のピクセル）。</summary>
        Vector2 PadKnobPixels { get; }

        /// <summary>円の半径（画面のピクセル）。</summary>
        float PadRadiusPixels { get; }
    }
}
