namespace PictoArcher.Core
{
    /// <summary>指（マウス）での動かし方。設定画面で選び、保存する。番号は保存ファイルに入るので変えない。</summary>
    public enum ControlMode
    {
        /// <summary>指の追従：指を動かした分だけ自キャラも動く（はじめの設定）。</summary>
        FingerFollow = 0,
        /// <summary>コントロールパッド：画面の下の真ん中に固定したパッドを倒した向きへ、一定の速さで動く。</summary>
        Pad = 1,
    }
}
