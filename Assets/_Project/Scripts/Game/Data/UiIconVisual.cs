using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// UI の絵の表（ボタン、HUD のピクトグラム、武器のアイコン、カードの枠）。ドット絵ではない（Bilinear）。
    /// 強化のアイコンは SkillDefinition が持つ。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/UiIconVisual")]
    public sealed class UiIconVisual : ScriptableObject
    {
        [Header("ボタン")]
        [SerializeField, Tooltip("▶ 開始")] Sprite _play;
        [SerializeField, Tooltip("⏸ 一時停止")] Sprite _pause;
        [SerializeField, Tooltip("↻ やり直し")] Sprite _retry;
        [SerializeField, Tooltip("🏠 ホーム")] Sprite _home;
        [SerializeField, Tooltip("⚙ 設定")] Sprite _settings;
        [SerializeField, Tooltip("🔒 ロック中")] Sprite _locked;
        [SerializeField, Tooltip("🔊 音量")] Sprite _volume;

        [Header("HUD")]
        [SerializeField, Tooltip("HP")] Sprite _health;
        [SerializeField, Tooltip("コイン")] Sprite _coin;
        [SerializeField, Tooltip("経験値")] Sprite _experience;
        [SerializeField, Tooltip("★ レベル")] Sprite _level;
        [SerializeField, Tooltip("⏱ 時間")] Sprite _timer;
        [SerializeField, Tooltip("∞ エンドレス（ウェーブ 50 のあと、51 から先）")] Sprite _endless;
        [SerializeField, Tooltip("💀 ボスの HP バー")] Sprite _boss;
        [SerializeField, Tooltip("⚠ 中ボス・危険")] Sprite _warning;
        [SerializeField, Tooltip("マスやバーの下地（9スライス、白。色をかけて使う）")] Sprite _hudPlate;
        [SerializeField, Tooltip("マスやバーの縁の線（9スライス、白。色をかけて使う）")] Sprite _hudFrame;

        [Header("HUD の強化のマスの色（設計書 §10）")]
        [SerializeField, Tooltip("回復")] Color _recoveryColor = new Color(0.25f, 0.75f, 0.35f, 1f);
        [SerializeField, Tooltip("自機の力")] Color _powerColor = new Color(0.6f, 0.63f, 0.65f, 1f);
        [SerializeField, Tooltip("弾の数")] Color _shotCountColor = new Color(0.94f, 0.54f, 0.14f, 1f);
        [SerializeField, Tooltip("弾の性質")] Color _shotTraitColor = new Color(0.94f, 0.48f, 0.69f, 1f);
        [SerializeField, Tooltip("属性")] Color _elementColor = new Color(0.63f, 0.4f, 0.23f, 1f);
        [SerializeField, Tooltip("追加の攻撃")] Color _extraAttackColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        [SerializeField, Tooltip("特別")] Color _specialColor = new Color(0.61f, 0.35f, 0.85f, 1f);
        [SerializeField, Range(0f, 1f), Tooltip("下地の濃さ（分類の色にかける）。縁は分類の色のまま")] float _slotPlateAlpha = 0.45f;
        [SerializeField, Tooltip("武器のマスの下地")] Color _weaponSlotPlateColor = new Color(0.16f, 0.18f, 0.2f, 1f);
        [SerializeField, Tooltip("武器のマスの縁")] Color _weaponSlotFrameColor = Color.white;

        [Header("武器")]
        [SerializeField] Sprite _weaponGun;
        [SerializeField] Sprite _weaponLaser;
        [SerializeField] Sprite _weaponLauncher;

        [Header("カード")]
        [SerializeField, Tooltip("カードの枠（9スライス）")] Sprite _cardFrame;

        [Header("結果")]
        [SerializeField, Tooltip("🏆 クリア")] Sprite _trophy;
        [SerializeField, Tooltip("💀 死亡")] Sprite _defeat;

        [Header("ランキング")]
        [SerializeField, Tooltip("🥇 1位")] Sprite _medalGold;
        [SerializeField, Tooltip("🥈 2位")] Sprite _medalSilver;
        [SerializeField, Tooltip("🥉 3位")] Sprite _medalBronze;

        [Header("設定")]
        [SerializeField, Tooltip("♪ 曲の音量")] Sprite _music;
        [SerializeField, Tooltip("曲を 0 にしたとき（♪ と ×）")] Sprite _musicMute;
        [SerializeField, Tooltip("効果音を 0 にしたとき（🔊 と ×）")] Sprite _volumeMute;
        [SerializeField, Tooltip("− 下げる")] Sprite _minus;
        [SerializeField, Tooltip("＋ 上げる")] Sprite _plus;
        [SerializeField, Tooltip("← 閉じて戻る")] Sprite _back;
        [SerializeField, Tooltip("操作方法：指の追従（手と左右の矢印）")] Sprite _controlFollow;
        [SerializeField, Tooltip("操作方法：コントロールパッド（円とつまみ）")] Sprite _controlPad;

        [Header("コントロールパッド")]
        [SerializeField, Tooltip("土台の円")] Sprite _padBase;
        [SerializeField, Tooltip("つまみ")] Sprite _padKnob;

        [Header("操作案内")]
        [SerializeField, Tooltip("矢印キー（上向き。回して4方向に使う。キーに英字を描かない）")] Sprite _guideArrowKey;
        [SerializeField, Tooltip("マウス（左ボタンを押した形）")] Sprite _guideMouse;
        [SerializeField, Tooltip("手（ドラッグを見せる）")] Sprite _guideHand;

        public Sprite Play => _play;
        public Sprite Pause => _pause;
        public Sprite Retry => _retry;
        public Sprite Home => _home;
        public Sprite Settings => _settings;
        public Sprite Locked => _locked;
        public Sprite Volume => _volume;
        public Sprite Health => _health;
        public Sprite Coin => _coin;
        public Sprite Experience => _experience;
        public Sprite Level => _level;
        public Sprite Timer => _timer;
        public Sprite Endless => _endless;
        public Sprite Boss => _boss;
        public Sprite Warning => _warning;
        public Sprite HudPlate => _hudPlate;
        public Sprite HudFrame => _hudFrame;
        public Sprite WeaponGun => _weaponGun;
        public Sprite WeaponLaser => _weaponLaser;
        public Sprite WeaponLauncher => _weaponLauncher;
        public Sprite CardFrame => _cardFrame;

        /// <summary>強化の分類の色（縁の色）。None は透明。</summary>
        public Color CategoryColorOf(SkillCategory category)
        {
            switch (category)
            {
                case SkillCategory.Recovery: return _recoveryColor;
                case SkillCategory.Power: return _powerColor;
                case SkillCategory.ShotCount: return _shotCountColor;
                case SkillCategory.ShotTrait: return _shotTraitColor;
                case SkillCategory.Element: return _elementColor;
                case SkillCategory.ExtraAttack: return _extraAttackColor;
                case SkillCategory.Special: return _specialColor;
                default: return Color.clear;
            }
        }

        /// <summary>強化のマスの下地の色（分類の色を薄くしたもの）。</summary>
        public Color SlotPlateColorOf(SkillCategory category)
        {
            var color = CategoryColorOf(category);
            color.a *= _slotPlateAlpha;
            return color;
        }

        public Color WeaponSlotPlateColor => _weaponSlotPlateColor;
        public Color WeaponSlotFrameColor => _weaponSlotFrameColor;

        /// <summary>武器の種類から、その武器の絵を引く。</summary>
        public Sprite WeaponIconOf(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Laser: return _weaponLaser;
                case WeaponId.Launcher: return _weaponLauncher;
                default: return _weaponGun;
            }
        }
        public Sprite Trophy => _trophy;
        public Sprite Defeat => _defeat;

        /// <summary>順位（1〜3）のメダルの絵。それ以外は null。</summary>
        public Sprite MedalOf(int place)
        {
            switch (place)
            {
                case 1: return _medalGold;
                case 2: return _medalSilver;
                case 3: return _medalBronze;
                default: return null;
            }
        }
        public Sprite Music => _music;
        public Sprite MusicMute => _musicMute;
        public Sprite VolumeMute => _volumeMute;
        public Sprite Minus => _minus;
        public Sprite Plus => _plus;
        public Sprite Back => _back;
        public Sprite ControlFollow => _controlFollow;
        public Sprite ControlPad => _controlPad;
        public Sprite PadBase => _padBase;
        public Sprite PadKnob => _padKnob;

        public Sprite GuideArrowKey => _guideArrowKey;
        public Sprite GuideMouse => _guideMouse;
        public Sprite GuideHand => _guideHand;
    }
}
