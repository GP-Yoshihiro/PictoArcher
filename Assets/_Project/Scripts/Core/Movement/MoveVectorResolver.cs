using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 移動の向きと強さ（長さ 0〜1）を決める。キーボードを優先する。
    /// 指（マウス）の値は、操作方法ごとに FingerFollower か MovePad が作る。
    /// </summary>
    public static class MoveVectorResolver
    {
        /// <summary>キーボードが押されていればキーボード、なければ指の値。どちらも長さ 1 まで。</summary>
        public static Vector2 Resolve(Vector2 keyboard, Vector2 finger)
            => Vector2.ClampMagnitude(keyboard != Vector2.zero ? keyboard : finger, 1f);
    }
}
