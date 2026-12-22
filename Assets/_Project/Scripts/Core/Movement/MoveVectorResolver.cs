using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 移動の向きと強さ（長さ 0〜1）を決める。キーボードを優先する。
    /// 指（マウス）は「前のフレームから動いた分だけ自キャラも動く」。速さの上限を超える分は捨てる（ためない）。
    /// </summary>
    public static class MoveVectorResolver
    {
        /// <summary>キーボードが押されていればキーボード、なければ指の値。どちらも長さ 1 まで。</summary>
        public static Vector2 Resolve(Vector2 keyboard, Vector2 finger)
            => Vector2.ClampMagnitude(keyboard != Vector2.zero ? keyboard : finger, 1f);

        /// <summary>
        /// 指の移動（画面のピクセル）を、このフレームの移動の向きと強さにする。
        /// 自キャラは 感度 × 指の移動（盤面のユニット）だけ動こうとし、1フレームの移動は 上限 × 経過時間 までに切る。
        /// </summary>
        /// <param name="fingerDeltaPixels">前のフレームからの指の移動（画面のピクセル）。押し始めのフレームは 0 を渡す。</param>
        /// <param name="worldUnitsPerPixel">画面の 1 ピクセルが盤面の何ユニットか。</param>
        /// <param name="sensitivity">指の移動に掛ける倍率（1 で指と同じ距離）。</param>
        /// <param name="maxSpeed">自キャラの速さの上限（ユニット/秒）。</param>
        /// <param name="deltaTime">このフレームの経過時間（秒）。</param>
        public static Vector2 FollowFinger(Vector2 fingerDeltaPixels, float worldUnitsPerPixel, float sensitivity, float maxSpeed, float deltaTime)
        {
            float reach = maxSpeed * deltaTime;
            if (reach <= 0f) return Vector2.zero;
            var wanted = fingerDeltaPixels * (worldUnitsPerPixel * sensitivity);
            return Vector2.ClampMagnitude(wanted / reach, 1f);
        }
    }
}
