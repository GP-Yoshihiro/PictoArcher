namespace PictoArcher.Game
{
    /// <summary>HUD が読むウェーブの進み（上の帯の n/50）。RunSystem が実装し、HUD は毎フレーム読むだけ。</summary>
    public interface IWaveStatus
    {
        int CurrentWave { get; }
        int TotalWaves { get; }
        /// <summary>戦っている今のウェーブの段階の数。休みの間とウェーブ0（チュートリアル）は 0。</summary>
        int StageCount { get; }
        /// <summary>何段階目まで出たか（0 から）。</summary>
        int ReachedStage { get; }
    }
}
