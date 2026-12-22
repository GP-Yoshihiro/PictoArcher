namespace PictoArcher.Core
{
    /// <summary>
    /// 画面の 1 ピクセルが盤面の何ユニットか（全体で1つ）。RootScene が画面の大きさに合わせて直し、
    /// 指の移動を盤面の距離に直すときに読む。黒い帯を除いた盤面の高さで決めるので、画面の大きさによらない。
    /// </summary>
    public sealed class BoardScale
    {
        /// <summary>画面の 1 ピクセルが盤面の何ユニットか。まだ合わせていなければ 0。</summary>
        public float WorldUnitsPerPixel { get; private set; }

        /// <summary>boardHeightPixels は画面の上の盤面の高さ（ピクセル）、boardHeightUnits は盤面の高さ（ユニット）。</summary>
        public void Fit(float boardHeightPixels, float boardHeightUnits)
            => WorldUnitsPerPixel = boardHeightPixels > 0f ? boardHeightUnits / boardHeightPixels : 0f;
    }
}
