using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ⚙ 設定の重ねシーン。Home と ⏸ の ⚙ で開く。曲と効果音の音量を − ＋ で10段階に変え、押すとすぐ音に効く。
    /// その下で操作方法（指の追従・コントロールパッド）を選ぶ。
    /// ←（または Esc）で閉じて下のシーンへ戻り、そのときに保存する。
    /// </summary>
    public sealed class SettingsScene : SceneBase
    {
        [SerializeField] UiButtonRelay _musicDownButton;
        [SerializeField] UiButtonRelay _musicUpButton;
        [SerializeField] UiButtonRelay _effectsDownButton;
        [SerializeField] UiButtonRelay _effectsUpButton;
        [SerializeField] UiButtonRelay _followButton;
        [SerializeField] UiButtonRelay _padButton;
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
            _followButton.Init();
            _padButton.Init();
            _closeButton.Init();
            _view.Init(_icons);
            _view.Show(context.Volume);
            _view.Show(context.Control);
        }

        public override void Tick(float deltaTime)
        {
            if (_leaving) return;
            if (_context.Audio.Clicked(_closeButton.ConsumeClicked() || _closeKey.WasPressed()))
            {
                _context.SaveSettings();
                _leaving = _context.CloseOverlay(0);
                return;
            }

            TickVolume();
            TickControl();
        }

        void TickVolume()
        {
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

        void TickControl()
        {
            // 両方の記録をいつも取り出す
            bool follow = _followButton.ConsumeClicked();
            bool pad = _padButton.ConsumeClicked();
            if (!follow && !pad) return;
            _context.ChangeControl(pad ? ControlMode.Pad : ControlMode.FingerFollow);
            _view.Show(_context.Control);
            _context.Audio.Play(SoundId.Button);
        }

        public override void Dispose()
        {
            _closeButton.Dispose();
            _padButton.Dispose();
            _followButton.Dispose();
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
