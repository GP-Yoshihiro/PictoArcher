namespace PictoArcher.Core
{
    /// <summary>
    /// 大きな絵を 1 マスずつの切れ端に分けて床や壁に敷くとき、マスの位置からどの切れ端を使うかを決める。
    /// 切れ端は左下から右へ、下から上へ並ぶ。マスが負の位置でも同じ模様が続く。
    /// </summary>
    public static class TilePattern
    {
        /// <summary>切れ端の番号（0 .. columns*rows-1）。列か行が 0 以下なら -1（絵なし）。</summary>
        public static int IndexOf(int x, int y, int columns, int rows)
        {
            if (columns <= 0 || rows <= 0) return -1;
            int column = ((x % columns) + columns) % columns;
            int row = ((y % rows) + rows) % rows;
            return row * columns + column;
        }
    }
}
