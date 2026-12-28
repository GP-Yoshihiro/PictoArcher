using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>プレイヤーの移動の入力。PlayerSystem が Tick の中で1回読む（テストでは決まった値を返す偽物に差し替える）。</summary>
    public interface IMoveInput
    {
        /// <summary>
        /// 動く向きと強さ（長さ 0〜1。1 で maxSpeed）。指は動かした分だけ自キャラも動き、maxSpeed × deltaTime を超える分は捨てる。
        /// sensitivity は指の移動に掛ける倍率、maxSpeed は今の速さの上限（ユニット/秒）。
        /// </summary>
        Vector2 ReadMove(float sensitivity, float maxSpeed, float deltaTime);
    }
}
