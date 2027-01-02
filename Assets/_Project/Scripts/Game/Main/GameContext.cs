using System;
using System.Collections.Generic;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>Main が作ってシーンに渡す、全体で使うもの。必要になったら足す。</summary>
    public sealed class GameContext
    {
        readonly SceneFlow<SceneId, OverlayId> _flow;
        readonly ISaveStore _saves;
        readonly RankingTable _ranking;
        VolumeSettings _savedVolume;
        ControlMode _savedControl;

        /// <summary>saved は起動のときに読み込んだ保存。saves が null なら保存しない（テスト用）。</summary>
        public GameContext(SceneFlow<SceneId, OverlayId> flow, GameClock clock, SaveData saved, ISaveStore saves = null)
        {
            if (saved == null) throw new ArgumentNullException(nameof(saved));
            _flow = flow;
            _saves = saves;
            Clock = clock;
            Records = saved.ToRecord();
            Coins = saved.Coins;
            Weapon = WeaponFromName(saved.Weapon);
            TutorialDone = saved.TutorialDone;
            _ranking = saved.ToRanking();
            Stats = saved.Stats;
            Volume = saved.Volume;
            _savedVolume = saved.Volume;
            Control = saved.Control;
            _savedControl = saved.Control;
        }

        public GameClock Clock { get; }

        /// <summary>画面の揺れ（全体で1つ）。戦いの System が頼み、RootScene がスケールなしの時間で進めてカメラに入れる。</summary>
        public ScreenShake Shake { get; } = new ScreenShake();

        /// <summary>UI の枠を盤面に合わせる頼み（全体で1つ）。戦いの途中で UI を作った System が頼み、RootScene の BoardFrameSystem が取り出して合わせる。</summary>
        public BoardFrameRequests BoardFrames { get; } = new BoardFrameRequests();

        /// <summary>画面の 1 ピクセルが盤面の何ユニットか（全体で1つ）。RootScene が画面の大きさに合わせて直し、プレイヤーの移動の入力が読む。</summary>
        public BoardScale BoardScale { get; } = new BoardScale();

        /// <summary>音の頼み（全体で1つ）。シーンや System が頼み、RootScene の AudioSystem が取り出して鳴らす。</summary>
        public AudioRequests Audio { get; } = new AudioRequests();

        /// <summary>最高記録。Home が表示し、FinishRun で更新する。</summary>
        public BestRecord Records { get; }

        /// <summary>これまでに拾ったコインの合計。FinishRun で足す。</summary>
        public int Coins { get; private set; }

        /// <summary>次のプレイで使う武器。保存がなければ銃。ホームの ▶ が SelectWeapon で変える。</summary>
        public WeaponId Weapon { get; private set; }

        /// <summary>次のプレイで使う武器を決める。変わったら保存する（次に起動したときも選ばれている）。</summary>
        public void SelectWeapon(WeaponId id)
        {
            if (id == Weapon) return;
            Weapon = id;
            Save();
        }

        /// <summary>チュートリアル（ウェーブ0）を終えたか。終えていなければ、戦いはウェーブ0から始まる。</summary>
        public bool TutorialDone { get; private set; }

        /// <summary>チュートリアルを終えたことにして保存する（2回目からは出さない）。</summary>
        public void CompleteTutorial()
        {
            if (TutorialDone) return;
            TutorialDone = true;
            Save();
        }

        /// <summary>この PC だけのランキング（上位10件）。FinishRun で足す。</summary>
        public IReadOnlyList<RankingEntry> Ranking => _ranking;

        /// <summary>最後に終わったプレイがランキングの何位に入ったか（1 から）。入らなかった、まだ遊んでいないなら -1。</summary>
        public int LastRank { get; private set; } = -1;

        /// <summary>これまでのプレイの統計。FinishRun で足す。</summary>
        public PlayStats Stats { get; private set; }

        /// <summary>音量の設定。RootScene が毎フレーム AudioSystem に渡す。</summary>
        public VolumeSettings Volume { get; private set; }

        /// <summary>音量を変える（すぐ音に効く）。保存はしない。動かし終えたら SaveSettings を呼ぶ。</summary>
        public void ChangeVolume(VolumeSettings volume) => Volume = volume ?? throw new ArgumentNullException(nameof(volume));

        /// <summary>指（マウス）での動かし方。戦いの始めと、重ねシーンを閉じたあとに BattleScene が読む。</summary>
        public ControlMode Control { get; private set; }

        /// <summary>操作方法を変える。保存はしない。設定画面を閉じるときに SaveSettings を呼ぶ。</summary>
        public void ChangeControl(ControlMode control) => Control = control;

        /// <summary>音量か操作方法が最後に保存したときから変わっていれば保存する。</summary>
        public void SaveSettings()
        {
            if (Volume.Equals(_savedVolume) && Control == _savedControl) return;
            Save();
        }

        /// <summary>最後に終わったプレイの結果。まだなければ null。Result が表示する。</summary>
        public RunResult LastRun { get; private set; }

        /// <summary>プレイを終えて Result へ切り替え、結果と最高記録とコインとランキングと統計を残して保存する。切り替えを受け付けなかったら false で、何も残さない。</summary>
        public bool FinishRun(RunResult result)
        {
            if (result == null) throw new System.ArgumentNullException(nameof(result));
            if (!_flow.Request(SceneId.Result)) return false;
            LastRun = result;
            Records.Submit(result.ReachedWave, result.IsCleared, result.ClearSeconds);
            Coins = (int)Math.Min((long)Coins + Math.Max(result.Coins, 0), int.MaxValue);
            // チュートリアル（ウェーブ0）で終わったプレイは、ランキングに入れない（統計には数える）
            LastRank = result.ReachedWave > 0 || result.IsCleared
                ? _ranking.Add(new RankingEntry(result.ReachedWave, result.IsCleared, result.ClearSeconds, result.Weapon.ToString()))
                : -1;
            Stats = Stats.Add(result.IsCleared, result.Kills, result.PlaySeconds);
            Save();
            return true;
        }

        /// <summary>
        /// 50 をクリアした（エンドレスへ進む前）。最高記録の「クリアした」とクリアのタイムだけをすぐ保存する
        /// （エンドレスの途中でアプリを閉じたり落ちたりしても、クリアが残るように）。
        /// 順位・統計・コインはプレイが終わるとき（FinishRun）に1回だけ足す。
        /// </summary>
        public void RecordFinalClear(float clearSeconds)
        {
            Records.Submit(WaveLayout.TotalWaves, true, clearSeconds);
            Save();
        }

        /// <summary>中身のシーンを入れ替える。開いている重ねシーンは全部閉じる。受け付けなかったら false（同じフレームの2回目、読み込み中）。</summary>
        public bool RequestScene(SceneId id) => _flow.Request(id);

        /// <summary>重ねシーンを開く。受け付けなかったら false（同じものがもう開いている、同じフレームの2回目、読み込み中）。</summary>
        public bool OpenOverlay(OverlayId id) => _flow.RequestOpenOverlay(id);

        /// <summary>一番上の重ねシーンを閉じ、すぐ下のシーンの OnOverlayClosed に result を渡す。重ねシーンがなければ false。</summary>
        public bool CloseOverlay(int result = 0) => _flow.RequestCloseOverlay(result);

        void Save()
        {
            _savedVolume = Volume;
            _savedControl = Control;
            _saves?.Save(SaveData.From(Records, Coins, Weapon.ToString(), TutorialDone, _ranking, Stats, Volume, Control));
        }

        // 名前が武器の種類にない（空、古い名前、壊れている）なら銃
        static WeaponId WeaponFromName(string name) =>
            WeaponIdNames.TryParse(name, out WeaponId id) ? id : WeaponId.Gun;
    }
}
