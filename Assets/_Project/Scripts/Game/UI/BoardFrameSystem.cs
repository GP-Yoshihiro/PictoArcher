using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PictoArcher.Game
{
    /// <summary>
    /// 開いているシーンの BoardFrameView を盤面の範囲に合わせる。Root が持つ。
    /// 画面の大きさが変わったとき（全画面にした、ウィンドウに戻した）に全部を合わせ直す。
    /// </summary>
    public sealed class BoardFrameSystem : IDisposable
    {
        readonly int _refWidth;
        readonly int _refHeight;
        readonly List<BoardFrameView> _frames = new List<BoardFrameView>();
        readonly List<GameObject> _roots = new List<GameObject>();
        readonly BoardFrameRequests _requests;
        readonly List<BoardFrameView> _requested = new List<BoardFrameView>();
        Rect _board;

        /// <summary>requests は戦いの途中で作る UI の枠の頼み（GameContext.BoardFrames）。null なら頼みを見ない。</summary>
        public BoardFrameSystem(int refWidth, int refHeight, int screenWidth, int screenHeight, BoardFrameRequests requests = null)
        {
            _refWidth = refWidth;
            _refHeight = refHeight;
            _requests = requests;
            _board = BoardViewport.Calculate(screenWidth, screenHeight, _refWidth, _refHeight);
        }

        /// <summary>今の盤面の範囲（画面のピクセル）。</summary>
        public Rect Board => _board;

        /// <summary>シーンを始める前に呼ぶ。一番上の階層の BoardFrameView を覚えて、すぐ盤面に合わせる。</summary>
        public void Attach(Scene scene)
        {
            _roots.Clear();
            scene.GetRootGameObjects(_roots);
            for (int i = 0; i < _roots.Count; i++)
            {
                if (_roots[i].TryGetComponent(out BoardFrameView frame)) Attach(frame);
            }
            _roots.Clear();
        }

        /// <summary>枠を1つ覚えて、すぐ盤面に合わせる。同じ枠を2回渡しても1つだけ覚える。</summary>
        public void Attach(BoardFrameView frame)
        {
            if (!_frames.Contains(frame)) _frames.Add(frame);
            frame.Fit(_board);
        }

        /// <summary>毎フレーム Root の LateTick から呼ぶ。頼まれた枠を覚え、外したシーンの枠を忘れ、画面の大きさが変わったら合わせ直す。</summary>
        public void LateTick(int screenWidth, int screenHeight)
        {
            if (_requests != null)
            {
                _requests.DrainTo(_requested);
                for (int i = 0; i < _requested.Count; i++)
                {
                    if (_requested[i] != null) Attach(_requested[i]);   // 頼んだフレームのうちに消えたものは飛ばす
                }
                _requested.Clear();
            }

            for (int i = _frames.Count - 1; i >= 0; i--)
            {
                if (_frames[i] == null) _frames.RemoveAt(i);   // Destroy されたものは == null で確かめる
            }

            var board = BoardViewport.Calculate(screenWidth, screenHeight, _refWidth, _refHeight);
            if (board == _board) return;
            _board = board;
            for (int i = 0; i < _frames.Count; i++) _frames[i].Fit(_board);
        }

        public void Dispose() => _frames.Clear();
    }
}
