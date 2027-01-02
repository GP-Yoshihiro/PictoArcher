using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 1回のプレイのシーン。ここがお手本の形：
    /// Init で System を作る → Tick で作った順に1行ずつ呼ぶ → Dispose で逆の順に片付ける。
    /// ウェーブを順に戦い、死ぬか 50 ウェーブを全部クリアしたら結果の画面へ移る。⏸（または Esc）で Pause を重ねる。
    /// レベルが上がったらカード選びの間だけ時間を止め、戦いの System を回さない。
    /// 初めて遊ぶとき（チュートリアルが済んでいない）はウェーブ0（チュートリアル）から始め、操作案内を出す。
    /// </summary>
    public sealed class BattleScene : SceneBase
    {
        [SerializeField] UiButtonRelay _pauseButton;
        [SerializeField, Tooltip("⏸ ボタンの絵")] Image _pauseIcon;
        [SerializeField] RunDefinition _run;
        [SerializeField] PlayerView _playerPrefab;
        [SerializeField] PlayerProjectileView _shotPrefab;
        [SerializeField] PlayerStats _playerStats;
        [SerializeField] PlayerVisual _playerVisual;
        [SerializeField] WeaponCatalog _weapons;
        [SerializeField] ShotEffectView _shotEffectPrefab;
        [SerializeField] SpawnTelegraphView _telegraphPrefab;
        [SerializeField] SpawnTelegraphSettings _telegraphSettings;
        [SerializeField] AttackTelegraphView _attackTelegraphPrefab;
        [SerializeField] HudView _hud;
        [SerializeField] HudStatusView _hudStatus;
        [SerializeField] HeadHpView _headHpPrefab;
        [SerializeField] ObstacleView _obstaclePrefab;
        [SerializeField] ObstacleSwitchSettings _obstacleSettings;
        [SerializeField] EnemyPathSettings _enemyPathSettings;
        [SerializeField, Tooltip("フィールドの Obstacles の子")] Transform _obstacleRoot;
        [SerializeField, Tooltip("フィールド全体の照明（Global Light 2D）。10 ウェーブごとに色と強さを変える")] Light2D _fieldLight;
        [SerializeField, Tooltip("照明の色・明滅の表")] FieldVisual _fieldVisual;
        [SerializeField] PickupView _pickupPrefab;
        [SerializeField] PickupSettings _pickupSettings;
        [SerializeField] LevelUpSettings _levelUpSettings;
        [SerializeField] SkillCatalog _skills;
        [SerializeField] CardSelectView _cardSelect;
        [SerializeField] UiIconVisual _icons;
        [SerializeField] ControlGuideView _controlGuideView;
        [SerializeField, Tooltip("画面の下に固定したコントロールパッド（設定で選んだときだけ出す）")] MovePadView _movePadView;
        [SerializeField] DamageNumberSettings _damageNumberSettings;
        [SerializeField, Tooltip("ヒットストップと画面の揺れの調整値")] HitFeelSettings _hitFeelSettings;
        [SerializeField, Tooltip("デバッグ用の始め方。空か無効なら使わない")] DebugRunSettings _debugSettings;

        // チュートリアルは、ふつうにこのウェーブから始めるときだけ流す
        const int FirstWave = 1;

        GameContext _context;
        PauseKeyInput _pauseKey;
        EnemyRegistry _enemies;
        PlayerProjectileSystem _shots;
        PlayerMoveInput _moveInput;
        PlayerSystem _player;
        ObstacleSystem _obstacles;
        FieldLightingSystem _lighting;
        EnemyPathSystem _enemyPath;
        EnemyProjectileSystem _enemyShots;
        EnemySystem _enemySystem;
        WaveSpawnSystem _waves;
        PickupSystem _pickups;
        LevelUpSystem _levelUp;
        SkillEffectSystem _skillEffects;
        ElementEffectSystem _elements;
        DeathEffectSystem _deathEffects;
        OrbiterSystem _orbiter;
        TutorialSystem _tutorial;
        RunSystem _runSystem;
        HudSystem _hudSystem;
        ControlGuideSystem _controlGuide;
        MovePadSystem _movePad;
        DamageNumberSystem _damageNumbers;
        HitFeelSystem _hitFeel;
        BattleSoundSystem _sounds;
        bool _leaving;
        int _kills;
        // Pause の 🏠（1）か ↻（2）で閉じられたら、その数字を次の Tick の頭で受けて出ていく（0 なら何もない）
        int _quitRequest;

        public override void Init(GameContext context)
        {
            _context = context;
            _pauseButton.Init();
            _pauseIcon.sprite = _icons.Pause;
            _pauseKey = new PauseKeyInput();
            _enemies = new EnemyRegistry();
            // 武器はプレイの前に選んだもの（GameContext.Weapon）
            var weapon = _weapons.DefinitionOf(_context.Weapon);
            _shots = new PlayerProjectileSystem(_enemies, _shotPrefab, _shotEffectPrefab);
            _moveInput = new PlayerMoveInput(context.BoardScale, _playerStats, context.Control, _movePadView);
            _player = new PlayerSystem(_playerPrefab, _run.PlayerStart, _playerStats, _playerVisual.For(weapon.Id), weapon.Create(), _moveInput, _enemies, _shots);
            _obstacles = new ObstacleSystem(_obstaclePrefab, _obstacleRoot, _obstacleSettings, _player);
            _lighting = new FieldLightingSystem(_fieldLight, _fieldVisual);
            _enemyShots = new EnemyProjectileSystem(_player);
            _enemyPath = new EnemyPathSystem(_enemyPathSettings, _obstacles, _player);
            _enemySystem = new EnemySystem(_enemies, _telegraphPrefab, _telegraphSettings, _attackTelegraphPrefab, _enemyShots, _player, _player, _enemyPath, _context.BoardFrames);
            _enemySystem.Died += HandleEnemyDied;
            _waves = new WaveSpawnSystem(_enemySystem);
            _pickups = new PickupSystem(_pickupPrefab, _pickupSettings, _enemySystem, _player);
            _waves.Cleared += HandleWaveCleared;
            _levelUp = new LevelUpSystem(_levelUpSettings, _skills, _cardSelect, _player, new System.Random(), weapon.ExcludedSkills);
            _skillEffects = new SkillEffectSystem(_skills, _levelUp, _player, _shots.Traits);
            _elements = new ElementEffectSystem(_shots, _enemies, _skills);
            _deathEffects = new DeathEffectSystem(_skills, _levelUp, _enemySystem, _enemies, _shots);
            _orbiter = new OrbiterSystem(_skills, _levelUp, _player, _enemies, _shots, _shotEffectPrefab);
            _pickups.Collected += HandleCollected;
            // デバッグ設定は有効で、開発ビルドかエディタのときだけ（本番では無視）
            var debug = _debugSettings != null && _debugSettings.IsActive ? _debugSettings : null;
            int startWave = debug != null ? debug.StartWave : _run.StartWave;
            // チュートリアルは、初めて遊ぶときで、ふつうにウェーブ1から始めるときだけ（デバッグの始め方では飛ばす）
            bool playTutorial = debug == null && !_context.TutorialDone && _run.Tutorial != null && _run.StartWave == FirstWave;
            _tutorial = playTutorial ? new TutorialSystem(_run.Tutorial, _enemySystem, _levelUp) : null;
            if (_tutorial != null)
            {
                _tutorial.Cleared += HandleWaveCleared;
                _tutorial.Cleared += HandleTutorialCleared;
            }
            _runSystem = new RunSystem(_run, _waves, _player, startWave, _tutorial);
            _hudSystem = new HudSystem(_hud, _hudStatus, _headHpPrefab, _player, _player, _runSystem, _enemySystem, _levelUp, _skills, _icons, _context.Weapon);
            _controlGuide = new ControlGuideSystem(_controlGuideView, _icons, _player, playTutorial, context.Control, _movePadView);
            _movePad = new MovePadSystem(_movePadView, _icons, _moveInput);
            _damageNumbers = new DamageNumberSystem(_enemySystem, _damageNumberSettings);
            _hitFeel = new HitFeelSystem(_enemySystem, _player, _context.Clock, _context.Shake, _hitFeelSettings);
            _sounds = new BattleSoundSystem(_enemySystem, _player, _pickups, _levelUp, _runSystem, _context.Weapon, _context.Audio);
            _context.Audio.PlayBattleMusic(System.Math.Max(startWave, FirstWave));
            _runSystem.RestStarted += HandleRestStarted;
            _runSystem.FinalCleared += HandleFinalCleared;
            // ウェーブ0（チュートリアル）はウェーブ1の並びで戦う
            _obstacles.ShowImmediately(_run.WaveFor(System.Math.Max(startWave, FirstWave)).ObstacleLayout);
            _lighting.ShowImmediately(System.Math.Max(startWave, FirstWave));
            if (debug != null) GrantDebugSkills(debug);
            _runSystem.Begin();
        }

        public override void Tick(float deltaTime)
        {
            // Pause の 🏠・↻ で出ていくときは、戦いを進めない（受け付けられなければ次の Tick でもう一度頼む）
            if (_quitRequest != 0)
            {
                if (!_leaving) _leaving = Quit(_quitRequest);
                return;
            }
            // カードを選んでいる間は ⏸ を受けず、戦いを進めない（時間は下で止める）
            bool choosing = _levelUp.IsChoosing;
            // ボタンの記録はいつも取り出して捨てるので、|（両方を必ず読む）でつなぐ
            bool pausePressed = _pauseButton.ConsumeClicked() | _pauseKey.WasPressed();
            // Pause の間に揺れたまま止まって見えないよう、開くときは揺れを止める
            bool pausing = pausePressed && !choosing && !_leaving && _context.OpenOverlay(OverlayId.Pause);
            if (pausing)
            {
                _hitFeel.ClearShake();
                _context.Audio.Play(SoundId.Button);
            }
            // 作った順に1行ずつ呼ぶ。順番がそのまま実行順になる。
            if (!choosing)
            {
                _player.Tick(deltaTime);
                _obstacles.Tick(deltaTime);
                _lighting.Tick(deltaTime);
                _enemyPath.Tick(deltaTime);
                _enemySystem.Tick(deltaTime);
                _waves.Tick(deltaTime);
                _tutorial?.Tick(deltaTime);
                _pickups.Tick(deltaTime);
                _shots.Tick(deltaTime);
                _orbiter.Tick(deltaTime);
                _deathEffects.Tick(deltaTime);
                _enemyShots.Tick(deltaTime);
                _runSystem.Tick(deltaTime);
            }
            _levelUp.Tick(deltaTime);
            _context.Clock.Paused = _levelUp.IsChoosing;
            _cardSelect.Animate(_context.Clock.UnscaledDeltaTime);
            _hudSystem.Tick(deltaTime);
            _controlGuide.Tick(deltaTime);
            // 入力を読まなくなる間（カード選び・Pause・倒れたあと）は指を離したことにする（パッドは出したまま、つまみを真ん中へ戻す）
            if (pausing || _levelUp.IsChoosing || !_player.IsAlive) _moveInput.Restart(_context.Control);
            _movePad.Tick(deltaTime);
            _damageNumbers.Tick(deltaTime);
            _hitFeel.Tick(deltaTime);
            _sounds.Tick(deltaTime);
            // カードを選んでいる間は揺らさない
            if (_levelUp.IsChoosing) _hitFeel.ClearShake();
            if (_runSystem.IsOver && !_leaving) _leaving = _context.FinishRun(NewResult());
        }

        // 50 をクリアしていなければ記録せずに Home かやり直しへ。クリアしていれば、そこで終えたことにして記録し Result へ（🏠 も ↻ も）
        bool Quit(int request)
        {
            if (_runSystem.IsCleared) return _context.FinishRun(NewResult());
            return _context.RequestScene(request == PauseScene.HomeResult ? SceneId.Home : SceneId.Battle);
        }

        void GrantDebugSkills(DebugRunSettings debug)
        {
            for (int i = 0; i < debug.Skills.Count; i++) _levelUp.Grant(debug.Skills[i].Skill, debug.Skills[i].Stacks);
        }

        // クリアしたときは、全滅で吸い寄せ中のコインも足す（拾い終わる前に結果へ移るため）。
        // 記録の時間は、クリアしたなら 50 をクリアしたときのタイム。統計にはエンドレスの間も含めたプレイの時間を足す。
        RunResult NewResult() => new RunResult(
            _runSystem.IsCleared ? RunOutcome.Cleared : RunOutcome.Died,
            _runSystem.CurrentWave,
            _runSystem.IsCleared ? _runSystem.ClearSeconds : _runSystem.ElapsedSeconds,
            _levelUp.Coins + (_runSystem.IsCleared ? _pickups.PendingCoins : 0),
            _context.Weapon,
            _levelUp.TakenSkills,
            _kills,
            _runSystem.ElapsedSeconds);

        // ウェーブを全滅させたら、落ちている経験値とコインを全部吸い寄せる。
        void HandleWaveCleared() => _pickups.AttractAll();

        // チュートリアルを最後まで終えたら「済み」を保存する（途中で死んだら済みにしない。死んだあとに燃えて倒れた敵も数えない）。
        void HandleTutorialCleared()
        {
            if (_player.IsDead) return;
            _context.CompleteTutorial();
        }

        // 統計に残す倒した数（分かれた敵や呼ばれた敵も1体ずつ）
        void HandleEnemyDied(EnemyDeath death) => _kills++;

        void HandleCollected(PickupKind kind, int amount) => _levelUp.Collect(kind, amount);

        // 50 をクリアしたら、エンドレスの途中で落ちてもクリアが残るよう、クリアとそのタイムをすぐ保存する
        void HandleFinalCleared() => _context.RecordFinalClear(_runSystem.ClearSeconds);

        // 休みに入ったら、障害物の並び（空なら今のまま）と照明を次のウェーブのものへ切り替える
        void HandleRestStarted(int nextWave)
        {
            _obstacles.SwitchTo(_run.WaveFor(nextWave).ObstacleLayout);
            _lighting.ChangeTo(nextWave);
        }

        public override void OnOverlayClosed(OverlayId id, int result)
        {
            // 止まっている間（Pause の読み込み中）に ⏸ をもう一度押していても、閉じた直後に開き直さないよう捨てる。
            _pauseButton.ConsumeClicked();
            // ⏸ の ⚙ で操作方法を変えていたら、ここから新しいほうで動かす
            _moveInput.Restart(_context.Control);
            _controlGuide.Use(_context.Control);
            // 🏠・↻ は次の Tick の頭で受ける（閉じたのと同じフレームでは、ほかの依頼が受け付けられないことがあるため）
            if (id == OverlayId.Pause && (result == PauseScene.HomeResult || result == PauseScene.RestartResult)) _quitRequest = result;
        }

        public override void Dispose()
        {
            // 作った順の逆に片付ける。
            _sounds.Dispose();
            _hitFeel.Dispose();
            _damageNumbers.Dispose();
            _movePad.Dispose();
            _hudSystem.Dispose();
            _runSystem.FinalCleared -= HandleFinalCleared;
            _runSystem.RestStarted -= HandleRestStarted;
            _runSystem.Dispose();
            if (_tutorial != null)
            {
                _tutorial.Cleared -= HandleTutorialCleared;
                _tutorial.Cleared -= HandleWaveCleared;
                _tutorial.Dispose();
            }
            _pickups.Collected -= HandleCollected;
            _orbiter.Dispose();
            _deathEffects.Dispose();
            _elements.Dispose();
            _skillEffects.Dispose();
            _levelUp.Dispose();
            _context.Clock.Paused = false;
            _waves.Cleared -= HandleWaveCleared;
            _pickups.Dispose();
            _waves.Dispose();
            _enemySystem.Died -= HandleEnemyDied;
            _enemySystem.Dispose();
            _enemyPath.Dispose();
            _enemyShots.Dispose();
            _obstacles.Dispose();
            _player.Dispose();
            _shots.Dispose();
            _enemies.Clear();
            _pauseButton.Dispose();
        }
    }
}
