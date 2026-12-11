using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ⚙ 設定の重ねシーン。Home と ⏸ の ⚙ で開く。曲と効果音の音量を − ＋ で10段階に変え、押すとすぐ音に効く。
    /// ←（または Esc）で閉じて下のシーンへ戻り、そのときに保存する。
    /// </summary>
    public sealed class SettingsScene : SceneBase
    {
        [SerializeField] UiButtonRelay _musicDownButton;
        [SerializeField] UiButtonRelay _musicUpButton;
        [SerializeField] UiButtonRelay _effectsDownButton;
        [SerializeField] UiButtonRelay _effectsUpButton;
        [SerializeField] UiButtonRelay _closeButton;
        [SerializeField] UiIconVisual _icons;
        [SerializeField] SettingsView _view;

        GameContext _context;
        PauseKeyInput _closeKey;
        bool _leaving;

        public override void Init(GameContext context)
        {
            _context = context;
            _closeKey = new PauseKeyInput();
            _musicDownButton.Init();
            _musicUpButton.Init();
            _effectsDownButton.Init();
            _effectsUpButton.Init();
            _closeButton.Init();
            _view.Init(_icons);
            _view.Show(context.Volume);
        }

        public override void Tick(float deltaTime)
        {
            if (_leaving) return;
            if (_context.Audio.Clicked(_closeButton.ConsumeClicked() || _closeKey.WasPressed()))
            {
                _context.SaveVolume();
                _leaving = _context.CloseOverlay(0);
                return;
            }

            var volume = _context.Volume;
            int music = volume.MusicStep + Step(_musicDownButton, _musicUpButton);
            int effects = volume.EffectsStep + Step(_effectsDownButton, _effectsUpButton);
            if (music == volume.MusicStep && effects == volume.EffectsStep) return;

            // 音はこのフレームの終わりに新しい効果音の音量で鳴る（RootScene が先に音量を渡す）
            var next = volume.WithMusic(music).WithEffects(effects);
            _context.ChangeVolume(next);
            _view.Show(next);
            _context.Audio.Play(SoundId.Button);
        }

        public override void Dispose()
        {
            _closeButton.Dispose();
            _effectsUpButton.Dispose();
            _effectsDownButton.Dispose();
            _musicUpButton.Dispose();
            _musicDownButton.Dispose();
        }

        // − と ＋ の両方を読む（片方だけ読むと、もう片方の記録が次のフレームに残る）
        static int Step(UiButtonRelay down, UiButtonRelay up)
        {
            int step = 0;
            if (down.ConsumeClicked()) step--;
            if (up.ConsumeClicked()) step++;
            return step;
        }
    }
}
