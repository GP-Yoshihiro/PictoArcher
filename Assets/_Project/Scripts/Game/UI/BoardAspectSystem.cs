using System;
using PictoArcher.Core;
using UnityEngine.Rendering.Universal;

namespace PictoArcher.Game
{
    /// <summary>
    /// 画面の比に合わせて、盤面の広げ方と左右の背景を切り替える。Root が持つ。
    /// iPad のような縦長で 9:16 より幅の広い画面だけ、カメラを Stretch Fill にして左右の背景を出す。
    /// ほかの画面では、カメラのプレハブの設定（Windowbox）のまま何も出さない。
    /// </summary>
    public sealed class BoardAspectSystem : IDisposable
    {
        readonly PixelPerfectCamera _camera;
        readonly SideBackdropView _sides;
        readonly PixelPerfectCamera.CropFrame _defaultCrop;
        int _screenWidth;
        int _screenHeight;

        public BoardAspectSystem(PixelPerfectCamera camera, SideBackdropView sides, int screenWidth, int screenHeight)
        {
            _camera = camera;
            _sides = sides;
            _defaultCrop = camera.cropFrame;
            _sides.Init();
            Apply(screenWidth, screenHeight);
        }

        /// <summary>毎フレーム Root の LateTick から呼ぶ。画面の大きさが変わったときだけ合わせ直す。</summary>
        public void LateTick(int screenWidth, int screenHeight)
        {
            if (screenWidth == _screenWidth && screenHeight == _screenHeight) return;
            Apply(screenWidth, screenHeight);
        }

        public void Dispose()
        {
            if (_camera != null) _camera.cropFrame = _defaultCrop;
            if (_sides != null) _sides.Hide();
        }

        void Apply(int screenWidth, int screenHeight)
        {
            _screenWidth = screenWidth;
            _screenHeight = screenHeight;
            int refWidth = _camera.refResolutionX;
            int refHeight = _camera.refResolutionY;
            if (BoardViewport.FillsHeight(screenWidth, screenHeight, refWidth, refHeight))
            {
                _camera.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
                _sides.Show(BoardViewport.Calculate(screenWidth, screenHeight, refWidth, refHeight), screenHeight);
            }
            else
            {
                _camera.cropFrame = _defaultCrop;
                _sides.Hide();
            }
        }
    }
}
