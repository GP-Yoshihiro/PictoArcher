using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 状態異常にかかっている敵の体にかける色（仮）。体の色に掛け算するので、かかっていなければ白（変わらない）。
    /// 氷＝薄い青、炎＝橙、毒＝くすんだ黄土色（緑と紫は意味の色なので避ける）。
    /// </summary>
    public static class StatusTint
    {
        static readonly Color Ice = new Color(0.65f, 0.85f, 1f, 1f);
        static readonly Color Fire = new Color(1f, 0.7f, 0.45f, 1f);
        static readonly Color Poison = new Color(0.85f, 0.75f, 0.45f, 1f);

        public static Color Of(StatusTracker status)
        {
            var color = Color.white;
            if (status.IsFrozen) color *= Ice;
            if (status.IsBurning) color *= Fire;
            if (status.IsPoisoned) color *= Poison;
            return color;
        }
    }
}
