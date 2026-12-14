using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 盤面（Pixel Perfect Camera の Windowbox）が画面のどこに描かれるか。
    /// 基準の大きさを整数倍に拡大して真ん中に置き、余りは黒い帯になる。
    /// </summary>
    public static class BoardViewport
    {
        public static Rect Calculate(int screenWidth, int screenHeight, int refWidth, int refHeight)
        {
            if (refWidth <= 0) throw new ArgumentOutOfRangeException(nameof(refWidth));
            if (refHeight <= 0) throw new ArgumentOutOfRangeException(nameof(refHeight));

            int zoom = Math.Max(1, Math.Min(screenWidth / refWidth, screenHeight / refHeight));
            int width = zoom * refWidth;
            int height = zoom * refHeight;
            return new Rect((screenWidth - width) / 2, (screenHeight - height) / 2, width, height);
        }
    }
}
