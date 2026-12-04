namespace PictoArcher.Core
{
    /// <summary>チュートリアル（ウェーブ0）の段階。</summary>
    public enum TutorialStep
    {
        NotStarted,
        /// <summary>1体目と戦っている（動かし方と、自動で撃つことを覚える）。</summary>
        FirstEnemy,
        /// <summary>1体目を倒して上がったレベルのカードを選んでいる。</summary>
        ChoosingCard,
        /// <summary>カードを選び終え、2体目が出るのを待っている。</summary>
        WaitingForSecond,
        /// <summary>2体目（弾を撃つ敵）と戦っている（赤い予兆線を見て避けることを覚える）。</summary>
        SecondEnemy,
        Done,
    }
}
