using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 盤面（Pixel Perfect Camera が描く範囲）が画面のどこに出るか。比はいつも基準（9:16）のまま。
    /// ふつうは基準の大きさを整数倍に拡大して真ん中に置き、余りは黒い帯になる（Windowbox）。
    /// iPad のような縦長で基準より幅の広い画面では、高さいっぱいに拡大して左右だけを余らせる（Stretch Fill）。
    /// </summary>
    public static class BoardViewport
    {
        /// <summary>盤面を高さいっぱいに広げる画面か（縦長か正方形で、基準の比より幅が広い）。</summary>
        public static bool FillsHeight(int screenWidth, int screenHeight, int refWidth, int refHeight)
        {
            if (refWidth <= 0) throw new ArgumentOutOfRangeException(nameof(refWidth));
            if (refHeight <= 0) throw new ArgumentOutOfRangeException(nameof(refHeight));

            return screenWidth <= screenHeight && (long)screenWidth * refHeight > (long)screenHeight * refWidth;
        }

        public static Rect Calculate(int screenWidth, int screenHeight, int refWidth, int refHeight)
        {
            if (FillsHeight(screenWidth, screenHeight, refWidth, refHeight))
            {
                // Pixel Perfect Camera の Stretch Fill と同じ式（幅は端数のまま、左の余りは整数の割り算）
                float fillWidth = screenHeight * ((float)refWidth / refHeight);
                return new Rect((screenWidth - (int)fillWidth) / 2, 0, fillWidth, screenHeight);
            }

            int zoom = Math.Max(1, Math.Min(screenWidth / refWidth, screenHeight / refHeight));
            int width = zoom * refWidth;
            int height = zoom * refHeight;
            return new Rect((screenWidth - width) / 2, (screenHeight - height) / 2, width, height);
        }
    }
}
