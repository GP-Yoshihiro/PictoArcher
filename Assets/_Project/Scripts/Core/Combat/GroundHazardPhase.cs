namespace PictoArcher.Core
{
    /// <summary>地面の範囲攻撃（着弾、炎）の段階。</summary>
    public enum GroundHazardPhase
    {
        /// <summary>赤い円で予告している間。ダメージはない。</summary>
        Telegraph,
        /// <summary>範囲の中にいるとダメージを受ける間。</summary>
        Active,
        /// <summary>終わった。</summary>
        Finished,
    }
}
