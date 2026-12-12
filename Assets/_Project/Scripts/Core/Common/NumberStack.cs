using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// ほぼ同時に近い所へ出た数字（ダメージ数字など）を、重ならないようにずらす位置を決める。
    /// 1つ目はずらさず、2つ目から右・左と交互に広げながら少しずつ上へ積む。
    /// 数字の置き場（スロット）ごとに、出た位置・積んだ段・出てからの時間を覚えておく。表示の方法は持たない。
    /// </summary>
    public sealed class NumberStack
    {
        readonly float _window;
        readonly float _radiusSquared;
        readonly Vector2 _step;
        readonly int _maxStack;
        readonly Vector2[] _bases;
        readonly int[] _levels;
        readonly float[] _ages;
        readonly bool[] _inUse;
        readonly bool[] _taken;

        /// <param name="size">スロットの数（数字の使い回しの数と同じ）。</param>
        /// <param name="window">ほぼ同時とみなす秒数。これより前に出た数字とはぶつからないとみなす。</param>
        /// <param name="radius">近いとみなす距離（ユニット）。</param>
        /// <param name="step">1段ずらす量（x は左右、y は上）。</param>
        /// <param name="maxStack">積む段の上限。これより多いときは、空いた段か下の段に戻って重ねる。</param>
        public NumberStack(int size, float window, float radius, Vector2 step, int maxStack)
        {
            if (size < 1) throw new ArgumentOutOfRangeException(nameof(size));
            if (maxStack < 1) throw new ArgumentOutOfRangeException(nameof(maxStack));
            _window = window;
            _radiusSquared = radius * radius;
            _step = step;
            _maxStack = maxStack;
            _bases = new Vector2[size];
            _levels = new int[size];
            _ages = new float[size];
            _inUse = new bool[size];
            _taken = new bool[maxStack];
        }

        /// <summary>
        /// スロットに新しい数字を置き、元の位置からずらす量を返す。
        /// ほぼ同時に近くへ出ている数字が使っていない、いちばん低い段に置く。
        /// </summary>
        public Vector2 Place(int slot, Vector2 basePosition)
        {
            _inUse[slot] = false;   // 使い回すスロットは、自分の古い位置とぶつからない
            Array.Clear(_taken, 0, _taken.Length);
            int crowd = 0;
            for (int i = 0; i < _inUse.Length; i++)
            {
                if (!_inUse[i] || _ages[i] > _window) continue;
                if ((_bases[i] - basePosition).sqrMagnitude > _radiusSquared) continue;
                _taken[_levels[i]] = true;
                crowd++;
            }

            int level = crowd % _maxStack;   // 全部の段がふさがっているときは、下の段から重ねていく
            for (int l = 0; l < _maxStack; l++)
            {
                if (_taken[l]) continue;
                level = l;
                break;
            }

            _bases[slot] = basePosition;
            _levels[slot] = level;
            _ages[slot] = 0f;
            _inUse[slot] = true;
            return OffsetOf(level);
        }

        /// <summary>時間を進める。</summary>
        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _ages.Length; i++)
            {
                if (_inUse[i]) _ages[i] += deltaTime;
            }
        }

        /// <summary>数字が消えたので、そのスロットの段を空ける。</summary>
        public void Release(int slot) => _inUse[slot] = false;

        /// <summary>段ごとのずらす量。0 段はそのまま、奇数の段は右、偶数の段は左へ広げ、段の数だけ上へ。</summary>
        Vector2 OffsetOf(int level)
        {
            if (level == 0) return Vector2.zero;
            int spread = (level + 1) / 2;
            float side = level % 2 == 1 ? 1f : -1f;
            return new Vector2(side * spread * _step.x, level * _step.y);
        }
    }
}
