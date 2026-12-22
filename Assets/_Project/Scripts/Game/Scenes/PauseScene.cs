using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 一時停止の重ねシーン。開いている間は下のシーンが止まる。
    /// ▶（または Esc）で閉じて戻り、⚙ で設定を重ねて開く。
    /// ↻ と 🏠 は閉じて下の Battle に返す（50 をクリアしていなければ Battle が、やり直しか Home へ。クリアしていればそこで終えて Result へ）。
    /// </summary>
    public sealed class PauseScene : SceneBase
    {
        /// <summary>🏠 で閉じたときに下のシーンへ渡す数字。</summary>
        public const int HomeResult = 1;
        /// <summary>↻ で閉じたときに下のシーンへ渡す数字。</summary>
        public const int RestartResult = 2;

        [SerializeField] UiButtonRelay _resumeButton;
        [SerializeField] UiButtonRelay _restartButton;
        [SerializeField] UiButtonRelay _homeButton;
        [SerializeField] UiButtonRelay _settingsButton;
        [SerializeField] UiIconVisual _icons;
        [SerializeField] Image _resumeIcon;
        [SerializeField] Image _restartIcon;
        [SerializeField] Image _homeIcon;
        [SerializeField] Image _settingsIcon;

        GameContext _context;
        PauseKeyInput _pauseKey;
        bool _leaving;

        public override void Init(GameContext context)
        {
            _context = context;
            _pauseKey = new PauseKeyInput();
            _resumeButton.Init();
            _restartButton.Init();
            _homeButton.Init();
            _settingsButton.Init();
            _resumeIcon.sprite = _icons.Play;
            _restartIcon.sprite = _icons.Retry;
            _homeIcon.sprite = _icons.Home;
            _settingsIcon.sprite = _icons.Settings;
        }

        public override void Tick(float deltaTime)
        {
            // 依頼は1フレームに1つ。受け付けられたら、閉じるまでほかのボタンを受けない
            if (_leaving) return;
            if (_context.Audio.Clicked(_resumeButton.ConsumeClicked() || _pauseKey.WasPressed())) _leaving = _context.CloseOverlay(0);
            else if (_context.Audio.Clicked(_restartButton.ConsumeClicked())) _leaving = _context.CloseOverlay(RestartResult);
            else if (_context.Audio.Clicked(_homeButton.ConsumeClicked())) _leaving = _context.CloseOverlay(HomeResult);
            else if (_settingsButton.ConsumeClicked() && _context.OpenOverlay(OverlayId.Settings)) _context.Audio.Play(SoundId.Button);
        }

        public override void OnOverlayClosed(OverlayId id, int result)
        {
            // 設定を読み込んでいる間に押したボタンの記録は捨てる（閉じた直後に戻ったり、開き直したりしないように）
            _resumeButton.ConsumeClicked();
            _restartButton.ConsumeClicked();
            _homeButton.ConsumeClicked();
            _settingsButton.ConsumeClicked();
        }

        public override void Dispose()
        {
            _settingsButton.Dispose();
            _homeButton.Dispose();
            _restartButton.Dispose();
            _resumeButton.Dispose();
        }
    }
}
