using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 「経験値の取得率」強化（設計書 §9 の 13）。拾った量に倍率をかけ、四捨五入で消える端数は次に持ち越す
    /// （1 ずつ拾うときも、倍率の分だけ確かに増える）。倍率は 1 未満にならない。
    /// </summary>
    public sealed class ExperienceBoost
    {
        float _multiplier = 1f;
        float _carry;

        public float Multiplier
        {
            get => _multiplier;
            set => _multiplier = Math.Max(value, 1f);
        }

        public int Apply(int amount)
        {
            if (amount <= 0) return 0;
            float exact = amount * _multiplier + _carry;
            int whole = (int)Math.Floor(exact + 1e-4f);
            _carry = exact - whole;
            return whole;
        }
    }
}
