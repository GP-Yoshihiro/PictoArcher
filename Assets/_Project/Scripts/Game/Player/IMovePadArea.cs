using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>コントロールパッドを置いた場所。指の位置をパッドの中心からの位置に直すときに読む。</summary>
    public interface IMovePadArea
    {
        /// <summary>円の中心（画面のピクセル）。</summary>
        Vector2 CenterPixels { get; }
    }
}
