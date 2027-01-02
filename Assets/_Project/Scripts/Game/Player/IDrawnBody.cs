using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 体の絵が画面に描かれている位置を返す口。体に重ねて出す UI（頭上の HP バー）が使う。
    /// 物理の位置（ITarget.Position）は 0.02 秒ごとに進み、絵はその間をなめらかにつなぐので、動いている間は少しずれる。
    /// 狙う・撃つ・当てるときは ITarget.Position を使う。
    /// </summary>
    public interface IDrawnBody
    {
        /// <summary>絵が描かれている根の位置（Rigidbody2D の補間のあと）。</summary>
        Vector2 DrawnPosition { get; }
    }
}
