using System;

namespace PictoArcher.Game
{
    /// <summary>プレイヤーの出来事（撃つ、被弾、死亡）。PlayerSystem が実装し、手触り（HitFeelSystem）や音（BattleSoundSystem）が受ける。</summary>
    public interface IPlayerEvents
    {
        /// <summary>弾を撃ったとき（その場で撃った斉射に1回、マルチショットで続けて撃った弾にも1回。音は AudioSystem が間引く）。</summary>
        event Action Fired;
        /// <summary>被弾して HP が減ったとき（減った量）。</summary>
        event Action<int> Damaged;
        /// <summary>HP が 0 になったとき（1回だけ）。</summary>
        event Action Died;
    }
}
