using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ランキングの重ねシーン。Home の 🏆 で開く。この PC の上位10件と、遊んだ記録の統計を出す。
    /// 🏠（または Esc）で閉じて Home に戻る。
    /// </summary>
    public sealed class RankingScene : SceneBase
    {
        [SerializeField] UiButtonRelay _closeButton;
        [SerializeField] UiIconVisual _icons;
        [SerializeField] RankingView _view;

        GameContext _context;
        PauseKeyInput _closeKey;
        bool _leaving;

        public override void Init(GameContext context)
        {
            _context = context;
            _closeKey = new PauseKeyInput();
            _closeButton.Init();
            _view.Show(context.Ranking, context.Stats, _icons);
        }

        public override void Tick(float deltaTime)
        {
            if (_leaving) return;
            if (_context.Audio.Clicked(_closeButton.ConsumeClicked() || _closeKey.WasPressed())) _leaving = _context.CloseOverlay(0);
        }

        public override void Dispose() => _closeButton.Dispose();
    }
}
