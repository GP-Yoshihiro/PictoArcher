using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ホームのシーン。上から、選んだ武器の攻撃を繰り返し見せる実演（WeaponPreviewSystem）、武器3枚、▶、最高記録を出す。
    /// 開いたときは前回の武器（はじめては銃）を選んでいる。武器を押すと選び替えて実演が替わり、▶ でその武器のまま Battle へ進む。
    /// 🏆 でランキング、⚙ で設定を重ねて開く。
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
        [SerializeField] UiButtonRelay _rankingButton;
        [SerializeField] UiButtonRelay _settingsButton;
        [SerializeField] MenuBackdropView _backdrop;
        [SerializeField] MenuMotionView _motion;
        [SerializeField, Tooltip("武器の定義。実演は戦いと同じ定義で撃つ")] WeaponCatalog _weapons;
        [SerializeField, Tooltip("武器ごとのプレイヤーの見た目")] PlayerVisual _playerVisual;
        [SerializeField] WeaponPreviewView _preview;
        [SerializeField] WeaponPreviewSettings _previewSettings;

        GameContext _context;
        WeaponPreviewSystem _previewSystem;
        WeaponId _selected;
        bool _startNext;   // ▶ が押された。縮んだボタンを1フレーム見せてから Battle を頼む
        bool _starting;

        public override void Init(GameContext context)
        {
            _context = context;
            _startButton.Init();
            _gunButton.Init();
            _laserButton.Init();
            _launcherButton.Init();
            _rankingButton.Init();
            _settingsButton.Init();
            _view.Show(context.Records, _icons);
            _weaponSelect.Init(_icons);
            _backdrop.Init();
            _motion.Init();
            _preview.Init(_previewSettings);
            _previewSystem = new WeaponPreviewSystem(_previewSettings, _preview);
            Select(context.Weapon);
            context.Audio.PlayHomeMusic();
        }

        public override void Tick(float deltaTime)
        {
            _backdrop.Tick(deltaTime);
            _motion.Tick(deltaTime);
            _previewSystem.Tick(deltaTime);
            // ▶ のあと Battle が読み込まれるまでに押したボタンでは、選び直さない
            if (_starting) return;
            if (_startNext)
            {
                _startNext = false;
                _starting = _context.RequestScene(SceneId.Battle);
                if (!_starting) ConsumeClicks();   // 断られたら、待つ間に押された記録は捨てて、押し直せるようにする
                return;
            }
            if (_context.Audio.Clicked(_startButton.ConsumeClicked())) Begin();
            else if (_gunButton.ConsumeClicked()) Choose(WeaponId.Gun, _gunButton);
            else if (_laserButton.ConsumeClicked()) Choose(WeaponId.Laser, _laserButton);
            else if (_launcherButton.ConsumeClicked()) Choose(WeaponId.Launcher, _launcherButton);
            else if (_rankingButton.ConsumeClicked() && _context.OpenOverlay(OverlayId.Ranking)) Pressed(_rankingButton);
            else if (_settingsButton.ConsumeClicked() && _context.OpenOverlay(OverlayId.Settings)) Pressed(_settingsButton);
        }

        public override void OnOverlayClosed(OverlayId id, int result)
        {
            // 重ねシーンを読み込んでいる間に押したボタンの記録は捨てる（閉じた直後に開き直したり、Battle へ進んだりしないように）
            ConsumeClicks();
        }

        void ConsumeClicks()
        {
            _startButton.ConsumeClicked();
            _gunButton.ConsumeClicked();
            _laserButton.ConsumeClicked();
            _launcherButton.ConsumeClicked();
            _rankingButton.ConsumeClicked();
            _settingsButton.ConsumeClicked();
        }

        // 重ねシーンは閉じるまでこのシーンの Tick を止めるので、縮んだボタンは開いている間は縮んだまま見え、閉じたあとに戻りきる
        void Pressed(UiButtonRelay button)
        {
            _context.Audio.Play(SoundId.Button);
            _motion.Press(button.transform);
        }

        void Choose(WeaponId weapon, UiButtonRelay button)
        {
            Pressed(button);
            if (weapon != _selected) Select(weapon);
        }

        void Select(WeaponId weapon)
        {
            _selected = weapon;
            _weaponSelect.Select(weapon);
            _previewSystem.Show(_weapons.DefinitionOf(weapon), _playerVisual.For(weapon));
        }

        void Begin()
        {
            _motion.Press(_startButton.transform);   // 音は Audio.Clicked が鳴らした
            _context.SelectWeapon(_selected);
            ConsumeClicks();   // ▶ と同じフレームに押されたほかのボタンは、Battle を断られたあとに効かないよう捨てる
            _startNext = true;   // すぐ頼むと、縮んだボタンが描かれる前に Home が外される
        }

        public override void Dispose()
        {
            _previewSystem.Dispose();
            _settingsButton.Dispose();
            _rankingButton.Dispose();
            _launcherButton.Dispose();
            _laserButton.Dispose();
            _gunButton.Dispose();
            _startButton.Dispose();
        }
    }
}
