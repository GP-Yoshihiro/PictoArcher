using UnityEngine;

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

        GameContext _context;
        Vector3 _cameraHome;
        AudioSystem _audio;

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
            IsInitialized = true;
        }

        public override void Tick(float deltaTime) { }

        // Root にはいつもスケールなしの時間が渡る（ヒットストップや Pause の間も揺れが進み、終われば戻る）
        public override void LateTick(float deltaTime)
        {
            _context.Shake.Tick(deltaTime);
            var position = _cameraHome + (Vector3)_context.Shake.Offset;
            if (_camera.position != position) _camera.position = position;
            _audio.SetVolume(_context.Volume.Music, _context.Volume.Effects);
            _audio.LateTick(deltaTime);
        }

        public override void Dispose()
        {
            _audio?.Dispose();
            _audio = null;
            _context?.Audio.Clear();
            _context?.Shake.Clear();
            if (IsInitialized && _camera != null) _camera.position = _cameraHome;   // Init 前の (0,0,0) を入れない
            IsInitialized = false;
        }
    }
}
