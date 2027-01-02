using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 触れた所に出るコントロールパッド。倒した向きだけを返し、倒した大きさでは速さを変えない。
    /// 指が円の外へ出たら円がついてくるので、どこまで動かしても、少し戻すだけで逆を向ける。長さは盤面のユニット。
    /// </summary>
    public sealed class MovePad
    {
        /// <summary>触れている間だけ true（画面に出す間）。</summary>
        public bool IsHeld { get; private set; }

        /// <summary>円の中心。</summary>
        public Vector2 Center { get; private set; }

        /// <summary>つまみの位置（中心から。円の半径まで）。</summary>
        public Vector2 Knob { get; private set; }

        /// <summary>動く向き（長さ 1）。遊びの中か、触れていなければ 0。</summary>
        public Vector2 Direction { get; private set; }

        public void Press(Vector2 position)
        {
            IsHeld = true;
            Center = position;
            Knob = Vector2.zero;
            Direction = Vector2.zero;
        }

        /// <param name="position">指の今の位置。</param>
        /// <param name="radius">円の半径。</param>
        /// <param name="deadZone">中心からこれより近いときは動かない（触れただけで動き出さないための遊び）。</param>
        public void Drag(Vector2 position, float radius, float deadZone)
        {
            if (!IsHeld) return;
            Knob = Vector2.ClampMagnitude(position - Center, radius);
            Center = position - Knob;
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
