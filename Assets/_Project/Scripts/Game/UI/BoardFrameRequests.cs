using System.Collections.Generic;

namespace PictoArcher.Game
{
    /// <summary>
    /// UI の枠を盤面に合わせる頼み（全体で1つ。GameContext.BoardFrames）。
    /// 戦いの途中で作る UI（時間制限型の敵の縁の点滅など）の枠をためるだけで、RootScene の BoardFrameSystem が取り出して合わせる。
    /// シーンに最初からある枠は SceneTransform が渡すので、ここに頼まなくてよい。
    /// </summary>
    public sealed class BoardFrameRequests
    {
        readonly List<BoardFrameView> _frames = new List<BoardFrameView>();

        public int Count => _frames.Count;

        public void Add(BoardFrameView frame)
        {
            // 取り出す人がいないとき（Root に枠の System がない）にたまり続けないよう、消えた枠をここで捨てる
            for (int i = _frames.Count - 1; i >= 0; i--)
            {
                if (_frames[i] == null) _frames.RemoveAt(i);
            }
            if (frame != null) _frames.Add(frame);
        }

        /// <summary>ためた枠を into へ足し、空にする。</summary>
        public void DrainTo(List<BoardFrameView> into)
        {
            into.AddRange(_frames);
            _frames.Clear();
        }

        public void Clear() => _frames.Clear();
    }
}
