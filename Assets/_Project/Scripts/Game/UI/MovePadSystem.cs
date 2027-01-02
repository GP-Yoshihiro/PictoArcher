using System;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>パッドの操作方法を選んでいる間、コントロールパッドを画面に出す。動かす計算は PlayerMoveInput が行い、ここは出すだけ。</summary>
    public sealed class MovePadSystem : ITickable, IDisposable
    {
        readonly MovePadView _view;
        readonly IMovePadStatus _pad;

        public MovePadSystem(MovePadView view, UiIconVisual icons, IMovePadStatus pad)
        {
            _view = view;
            _pad = pad;
            _view.Init(icons);
            Refresh();   // 始まった最初のコマから出す
        }

        public void Tick(float deltaTime) => Refresh();

        void Refresh()
        {
            if (_pad.IsPadShown) _view.Show(_pad.PadKnobPixels, _pad.PadRadiusPixels);
            else _view.Hide();
        }

        public void Dispose()
        {
            if (_view != null) _view.Hide();   // ゲームごと終わるときは、絵が先に消えていることがある
        }
    }
}
