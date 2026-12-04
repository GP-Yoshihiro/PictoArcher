using System;

namespace PictoArcher.Game
{
    /// <summary>プレイヤーの被弾のイベント。PlayerSystem が実装し、手触り（HitFeelSystem）などが受ける。</summary>
    public interface IPlayerEvents
    {
        /// <summary>被弾して HP が減ったとき（減った量）。</summary>
        event Action<int> Damaged;
    }
}
