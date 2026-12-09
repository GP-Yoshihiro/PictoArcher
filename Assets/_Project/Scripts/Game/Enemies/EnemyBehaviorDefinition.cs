namespace PictoArcher.Game
{
    /// <summary>敵の動きと攻撃の種類の定義の親。新しい動きは、これを継承した定義と動く部品（IEnemyBehavior）を1組足す。</summary>
    public abstract class EnemyBehaviorDefinition : DefinitionAsset<IEnemyBehavior>
    {
        /// <summary>ボスがこの攻撃を借りられるか（組のギミック）。体当たりや時間切れのように、自分の体で行う攻撃は借りられず、ボスはこの敵を呼ぶ。</summary>
        public virtual bool LendsAttack => true;
    }
}
