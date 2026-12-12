using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ホームのシーン。▶ と最高記録を出す。▶ が押されたら武器を選ぶ画面を出し、武器が選ばれたらその武器で Battle へ進む。
    /// 武器を選ぶ画面の 🏠 で、選ばずにホームへ戻る。🏆 でランキングを重ねて開く。
    /// 背景では人とロボットの影が歩き（MenuBackdropView）、入ったときは黒から明るくなってボタンが下から上がって出る。
    /// 押したボタンは少し縮んで戻る（MenuMotionView）。
    /// </summary>
    public sealed class HomeScene : SceneBase
    {
        [SerializeField] UiButtonRelay _startButton;
        [SerializeField] UiIconVisual _icons;
        [SerializeField] HomeView _view;
        [SerializeField] WeaponSelectView _weaponSelect;
        [SerializeField] UiButtonRelay _gunButton;
        [SerializeField] UiButtonRelay _laserButton;
        [SerializeField] UiButtonRelay _launcherButton;
        [SerializeField] UiButtonRelay _backButton;
        [SerializeField] UiButtonRelay _rankingButton;
        [SerializeField] UiButtonRelay _settingsButton;
        [SerializeField] MenuBackdropView _backdrop;
        [SerializeField] MenuMotionView _motion;

        GameContext _context;
        bool _startNext;   // 武器が選ばれた。縮んだボタンを1フレーム見せてから Battle を頼む
        bool _starting;

        public override void Init(GameContext context)
        {
            _context = context;
            _startButton.Init();
            _gunButton.Init();
            _laserButton.Init();
            _launcherButton.Init();
            _backButton.Init();
            _rankingButton.Init();
            _settingsButton.Init();
            _view.Show(context.Records, _icons);
            _weaponSelect.Init(_icons);
            _backdrop.Init();
            _motion.Init();
            context.Audio.PlayHomeMusic();
        }

        public override void Tick(float deltaTime)
        {
            _backdrop.Tick(deltaTime);
            _motion.Tick(deltaTime);
            // 選んだあと Battle が読み込まれるまでに別の武器を押しても、選び直さない
            if (_starting) return;
            if (_startNext)
            {
                _startNext = false;
                _starting = _context.RequestScene(SceneId.Battle);
                if (!_starting) ConsumeWeaponClicks();   // 断られたら、待つ間に押された武器は捨てて、選び直せるようにする
                return;
            }
            if (!_weaponSelect.IsOpen)
            {
                if (_context.Audio.Clicked(_startButton.ConsumeClicked())) OpenWeaponSelect();
                else if (_rankingButton.ConsumeClicked() && _context.OpenOverlay(OverlayId.Ranking)) Pressed(_rankingButton);
                else if (_settingsButton.ConsumeClicked() && _context.OpenOverlay(OverlayId.Settings)) Pressed(_settingsButton);
                return;
            }
            if (_context.Audio.Clicked(_backButton.ConsumeClicked()))
            {
                _weaponSelect.Close();
                _startButton.ConsumeClicked();   // 開いている間の ▶ と 🏆 と ⚙ の記録は捨てる
                _rankingButton.ConsumeClicked();
                _settingsButton.ConsumeClicked();
                return;
            }
            if (_gunButton.ConsumeClicked()) Begin(WeaponId.Gun, _gunButton);
            else if (_laserButton.ConsumeClicked()) Begin(WeaponId.Laser, _laserButton);
            else if (_launcherButton.ConsumeClicked()) Begin(WeaponId.Launcher, _launcherButton);
        }

        public override void OnOverlayClosed(OverlayId id, int result)
        {
            // 重ねシーンを読み込んでいる間に押したボタンの記録は捨てる（閉じた直後に開き直したり、武器選びが開いたりしないように）
            _rankingButton.ConsumeClicked();
            _settingsButton.ConsumeClicked();
            _startButton.ConsumeClicked();
        }

        void OpenWeaponSelect()
        {
            ConsumeWeaponClicks();   // 隠れている間の記録が残っていても、開いた直後に選ばれないよう捨てる
            _rankingButton.ConsumeClicked();   // ▶ と同じフレームに押された 🏆 と ⚙ を、閉じたあとに開かない
            _settingsButton.ConsumeClicked();
            _motion.Press(_startButton.transform);
            _weaponSelect.Open(_context.Weapon);
        }

        void ConsumeWeaponClicks()
        {
            _gunButton.ConsumeClicked();
            _laserButton.ConsumeClicked();
            _launcherButton.ConsumeClicked();
            _backButton.ConsumeClicked();
        }

        // 重ねシーンは閉じるまでこのシーンの Tick を止めるので、縮んだボタンは開いている間は縮んだまま見え、閉じたあとに戻りきる
        void Pressed(UiButtonRelay button)
        {
            _context.Audio.Play(SoundId.Button);
            _motion.Press(button.transform);
        }

        void Begin(WeaponId weapon, UiButtonRelay button)
        {
            Pressed(button);
            _context.SelectWeapon(weapon);
            _startNext = true;   // すぐ頼むと、縮んだボタンが描かれる前に Home が外される
        }

        public override void Dispose()
        {
            _settingsButton.Dispose();
            _rankingButton.Dispose();
            _backButton.Dispose();
            _launcherButton.Dispose();
            _laserButton.Dispose();
            _gunButton.Dispose();
            _startButton.Dispose();
        }
    }
}
