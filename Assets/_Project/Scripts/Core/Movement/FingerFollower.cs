using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 指の追従。指が動いた分だけ自キャラも動き、速さの上限を超えた分はためておいて、同じ速さで追いつく。
    /// 指を逆へ動かしたら、ためた分は捨ててすぐ向きを変える。離したとき・押し直したときは Reset を呼ぶ。
    /// 長さはすべて盤面のユニット。
    /// </summary>
    public sealed class FingerFollower
    {
        Vector2 _lag;    // まだ追いついていない移動
        Vector2 _back;   // 追いつく向きから見て、逆へ戻り始めてからの指の移動（_lag にも入っている）

        /// <summary>ためた分を捨てる（離したとき、押し直したとき、入力を読まない時間のあと）。</summary>
        public void Reset()
        {
            _lag = Vector2.zero;
            _back = Vector2.zero;
        }

        /// <summary>このフレームの移動の向きと強さ（長さ 0〜1。1 で maxSpeed）。</summary>
        /// <param name="fingerDelta">前のフレームからの指の移動（感度を掛けたもの）。</param>
        /// <param name="maxSpeed">自キャラの速さの上限（ユニット/秒）。</param>
        /// <param name="deltaTime">このフレームの経過時間（秒）。0 のフレームは動かず、指の移動だけをためる。</param>
        /// <param name="reverseSlack">指がこれより大きく逆へ戻ったら向きを変える。止めた指の震えで捨てないための遊び。</param>
        public Vector2 Follow(Vector2 fingerDelta, float maxSpeed, float deltaTime, float reverseSlack)
        {
            Track(fingerDelta, reverseSlack);
            float reach = maxSpeed * deltaTime;
            if (reach <= 0f) return Vector2.zero;
            var step = Vector2.ClampMagnitude(_lag, reach);
            _lag -= step;
            return step / reach;
        }

        void Track(Vector2 fingerDelta, float reverseSlack)
        {
            var heading = _lag.normalized;
            _lag += fingerDelta;
            _back += fingerDelta;
            float ahead = Vector2.Dot(_back, heading);
            if (ahead >= 0f)
            {
                _back = Vector2.zero;
                return;
            }
            if (-ahead <= reverseSlack) return;
            _lag = _back;
            _back = Vector2.zero;
        }
    }
}
