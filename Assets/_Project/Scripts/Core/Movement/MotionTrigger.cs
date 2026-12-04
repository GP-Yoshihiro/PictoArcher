namespace PictoArcher.Core
{
    /// <summary>プログラムで出す動き（揺れ・回転・点滅）を、いつ動かすか。</summary>
    public enum MotionTrigger
    {
        /// <summary>いつも動かす。</summary>
        Always,
        /// <summary>予兆（赤い線・円）を出している間だけ動かす。</summary>
        WhileTelegraphing,
        /// <summary>攻撃している間だけ動かす（予兆の進みが 1 のとき）。</summary>
        WhileStriking,
    }
}
