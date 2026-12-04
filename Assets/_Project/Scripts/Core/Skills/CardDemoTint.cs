namespace PictoArcher.Core
{
    /// <summary>
    /// 役者にかける色の種類。実際の色は Game の側（CardDemoSettings）が持つ。
    /// 回復＝緑、氷＝青、コイン・経験値＝黄、レア＝紫（文字ゼロのルールの意味の色）。炎と毒は StatusTint と同じ色。
    /// </summary>
    public enum CardDemoTint
    {
        None,
        Heal,
        Ice,
        Fire,
        Poison,
        Gold,
        Lightning,
        Bright,
        Rare,
    }
}
