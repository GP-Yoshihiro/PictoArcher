using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 場所の決まったコントロールパッド。倒した向きだけを返し、倒した大きさでは速さを変えない。
    /// パッドに触れてから離すまでは、指が円の外へ出ても動き続ける。位置は円の中心からで、長さは盤面のユニット。
    /// </summary>
    public sealed class MovePad
    {
        /// <summary>指がパッドをつかんでいるか。</summary>
        public bool IsHeld { get; private set; }

        /// <summary>つまみの位置（円の半径まで）。</summary>
        public Vector2 Knob { get; private set; }

        /// <summary>動く向き（長さ 1）。遊びの中か、つかんでいなければ 0。</summary>
        public Vector2 Direction { get; private set; }

        /// <summary>触れている間、毎フレーム呼ぶ。</summary>
        /// <param name="finger">指の今の位置。</param>
        /// <param name="radius">円の半径。</param>
        /// <param name="grabRadius">ここまで近づいたらつかむ（円より少し広くして、外しにくくする）。</param>
        /// <param name="deadZone">これより近いときは動かない（真ん中に触れただけで動き出さないための遊び）。</param>
        public void Touch(Vector2 finger, float radius, float grabRadius, float deadZone)
        {
            if (!IsHeld && finger.magnitude > grabRadius) return;
            IsHeld = true;
            Knob = Vector2.ClampMagnitude(finger, radius);
            Direction = Knob.magnitude > deadZone ? Knob.normalized : Vector2.zero;
        }

        public void Release()
        {
            IsHeld = false;
            Knob = Vector2.zero;
            Direction = Vector2.zero;
        }
    }
}
