using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PictoArcher.Game
{
    /// <summary>
    /// 初期化用のシーン。どこから再生しても、ほかのどのシーンより先に Init される。
    /// ゲーム全体の準備（設定やセーブの読み込みなど）はここに書く。Root と一緒にずっと動き、最後に Dispose される。
    /// </summary>
    public sealed class RootScene : SceneBase
    {
        [SerializeField] SceneId _firstScene = SceneId.Title;
        [SerializeField, Tooltip("Root の MainCamera。揺れの間だけずらし、終われば必ず元の位置 (0,0,-10) に戻す")] Transform _camera;
        [SerializeField, Tooltip("効果音と曲の表（Data/Visuals/SoundTable）")] SoundTable _sounds;
        [SerializeField, Tooltip("iPad のような幅の広い縦長の画面で、盤面の左右に出す背景（Prefabs/UI/SideBackdrop）")] SideBackdropView _sideBackdrop;

        GameContext _context;
        Vector3 _cameraHome;
        AudioSystem _audio;
        BoardFrameSystem _boardFrames;
        float _boardHeightUnits;
        BoardAspectSystem _boardAspect;

        /// <summary>Root から再生したとき（ビルドも同じ）に最初に開く中身のシーン。</summary>
        public SceneId FirstScene => _firstScene;

        /// <summary>Init が済んだら true。テストで「Root が先に始まる」ことを確かめるためのもの。</summary>
        public bool IsInitialized { get; private set; }

        public override void Init(GameContext context)
        {
            // 起動したときだけのこと（セーブの読み込みなど）はここに足す。
            _context = context;
            _cameraHome = _camera.position;
            _audio = new AudioSystem(_sounds, transform, context.Audio);
            // 盤面の基準の大きさ（270×480）は Pixel Perfect Camera の値を読む。数字をコードに書かない
            var pixelPerfect = _camera.GetComponent<PixelPerfectCamera>();
            if (pixelPerfect != null)
            {
                _boardFrames = new BoardFrameSystem(pixelPerfect.refResolutionX, pixelPerfect.refResolutionY, Screen.width, Screen.height, context.BoardFrames);
                _boardHeightUnits = (float)pixelPerfect.refResolutionY / pixelPerfect.assetsPPU;
                FitBoardScale();
                if (_sideBackdrop != null)
                    _boardAspect = new BoardAspectSystem(pixelPerfect, _sideBackdrop, Screen.width, Screen.height);
                else
                    Debug.LogError("RootScene: SideBackdropView（左右の背景）がつながっていないので、iPad の比の画面で盤面を高さいっぱいにできません");
            }
            else
                Debug.LogError("RootScene: カメラに PixelPerfectCamera がないので、UI を盤面に合わせられません");
            IsInitialized = true;
        }

        /// <summary>今の盤面の範囲（画面のピクセル。左下が原点）。全画面では黒い帯や左右の背景を除いた所。</summary>
        public Rect BoardPixels => _boardFrames?.Board ?? default;

        /// <summary>SceneTransform がシーンを始める直前に呼ぶ。そのシーンの UI の枠を盤面に合わせ、画面の大きさが変わるたびに合わせ直す。</summary>
        public void AttachBoardFrames(Scene scene) => _boardFrames?.Attach(scene);

        public override void Tick(float deltaTime) { }

        // Root にはいつもスケールなしの時間が渡る（ヒットストップや Pause の間も揺れが進み、終われば戻る）
        public override void LateTick(float deltaTime)
        {
            _context.Shake.Tick(deltaTime);
            var position = _cameraHome + (Vector3)_context.Shake.Offset;
            if (_camera.position != position) _camera.position = position;
            _audio.SetVolume(_context.Volume.Music, _context.Volume.Effects);
            _audio.LateTick(deltaTime);
            if (_boardFrames != null)
            {
                _boardFrames.LateTick(Screen.width, Screen.height);
                FitBoardScale();
            }
            _boardAspect?.LateTick(Screen.width, Screen.height);
        }

        // 指の移動を盤面の距離に直す比を、黒い帯を除いた盤面の高さに合わせる
        void FitBoardScale() => _context.BoardScale.Fit(_boardFrames.Board.height, _boardHeightUnits);

        public override void Dispose()
        {
            _boardAspect?.Dispose();
            _boardAspect = null;
            _audio?.Dispose();
            _audio = null;
            _boardFrames?.Dispose();
            _boardFrames = null;
            _context?.Audio.Clear();
            _context?.BoardFrames.Clear();
            _context?.Shake.Clear();
            if (IsInitialized && _camera != null) _camera.position = _cameraHome;   // Init 前の (0,0,0) を入れない
            IsInitialized = false;
        }
    }
}
