using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// タイトルのシーン。起動するたびに最初に出す。ゲームの名前の絵（文字はここだけ。設計書 v3 §5）、人のロゴと、ゆっくり明るさの変わる ▶ を出し、
    /// 画面のどこを押しても Home へ進む。曲は Home の曲をそのまま流す。背景では人とロボットの影が歩き（MenuBackdropView）、
    /// 入ったときは黒から明るくなってロゴが下から上がって出る（MenuMotionView）。
    /// </summary>
    public sealed class TitleScene : SceneBase
    {
        [SerializeField, Tooltip("画面いっぱいの透明なボタン。どこを押しても始まる")] UiButtonRelay _startButton;
        [SerializeField] UiIconVisual _icons;
        [SerializeField] TitleView _view;
        [SerializeField] MenuBackdropView _backdrop;
        [SerializeField] MenuMotionView _motion;

        GameContext _context;
        bool _leaving;

        public override void Init(GameContext context)
        {
            _context = context;
            _startButton.Init();
            _view.Init(_icons);
            _backdrop.Init();
            _motion.Init();
            context.Audio.PlayHomeMusic();
        }

        public override void Tick(float deltaTime)
        {
            _backdrop.Tick(deltaTime);
            _view.Tick(deltaTime);
            _motion.Tick(deltaTime);
            if (_leaving) return;
            if (_context.Audio.Clicked(_startButton.ConsumeClicked())) _leaving = _context.RequestScene(SceneId.Home);
        }

        public override void Dispose() => _startButton.Dispose();
    }
}
