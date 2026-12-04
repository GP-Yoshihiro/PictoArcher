namespace PictoArcher.Core
{
    /// <summary>
    /// カードの実演アニメの種類（設計書 §9）。強化の 26 枚と同じ名前・同じ並び（SkillId を数字のまま読み替える）に、
    /// 強化が尽きたときのコインのカードを最後に足したもの。強化を足したら、ここにも同じ位置に足す。
    /// </summary>
    public enum CardDemoPattern
    {
        Heal, MaxHpUp, AttackUp, MoveSpeedUp, AttackSpeedUp,
        FrontShot, DiagonalShot, SideShot, RearShot, MultiShot,
        WallBounce, EnemyBounce, Pierce,
        Fire, Ice, Lightning, Poison,
        AreaUp, Shrink,
        DeathBlastVertical, DeathBlastHorizontal, DeathBlastRing,
        DeathPull, ExpGainUp, Orbiter, Wildcard,
        Coin,
    }
}
