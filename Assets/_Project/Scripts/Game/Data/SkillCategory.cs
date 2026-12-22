namespace PictoArcher.Game
{
    // 強化の分類（設計書 §10）。HUD の強化のマスの下地と縁の色を分ける。None は「入れ忘れ」を見つけるための値で、どの強化にも使わない。
    // 並びを変えるとアセットの値がずれるので、足すときは末尾に足す
    public enum SkillCategory
    {
        None,
        Recovery,     // 回復（緑）
        Power,        // 自機の力（灰）
        ShotCount,    // 弾の数（橙）
        ShotTrait,    // 弾の性質（桃）
        Element,      // 属性（茶）
        ExtraAttack,  // 追加の攻撃（白）
        Special,      // 特別（紫）
    }
}
