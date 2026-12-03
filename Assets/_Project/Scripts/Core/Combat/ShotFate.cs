namespace PictoArcher.Core
{
    /// <summary>敵に当たった弾がどうなるか。</summary>
    public enum ShotFate
    {
        /// <summary>消える。</summary>
        Stop,
        /// <summary>そのまますり抜けて飛び続ける。</summary>
        Pass,
        /// <summary>近くの別の敵へ向きを変える。</summary>
        Bounce,
    }
}
