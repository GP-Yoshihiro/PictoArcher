namespace PictoArcher.Game
{
    /// <summary>
    /// ウェーブの組の雑魚 A・B（5ウェーブで1組）。ボスは組の攻撃を借りたギミックと、呼ぶ雑魚に使う。
    /// 組のないウェーブ（チュートリアル、試し用、呼ばれた雑魚）は空。
    /// </summary>
    public readonly struct EnemyPair
    {
        public EnemyPair(EnemyDefinition a, EnemyDefinition b)
        {
            A = a;
            B = b;
        }

        public EnemyDefinition A { get; }
        public EnemyDefinition B { get; }

        /// <summary>A か B がない（ボスはギミックを出さず、呼ぶ雑魚もいつものまま）。</summary>
        public bool IsEmpty => A == null || B == null;

        /// <summary>0 なら A、1 なら B。交互に並べるときに使う。</summary>
        public EnemyDefinition At(int index) => index % 2 == 0 ? A : B;
    }
}
