using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// ほぼ同時に近い所へ出た数字（ダメージ数字など）を、重ならないようにずらす位置を決める。
    /// 1つ目はずらさず、2つ目から右・左と交互に広げながら少しずつ上へ積む。
    /// 段は、ずらしたあとの表示の位置が、近くに出ている数字の表示の位置と重ならない、いちばん低い段を選ぶ。
    /// 数字は出てから上へ浮く（<see cref="FloatingNumber"/>）ので、先に出た数字は後の数字より少し上にいる。
    /// その差も入れて、両方が出ている間ずっと重ならない段を選ぶ。
    /// 数字の置き場（スロット）ごとに、元の位置・出た瞬間の表示の位置・出てからの時間を覚えておく。表示の方法は持たない。
    /// </summary>
    public sealed class NumberStack
    {
        // 表示の位置が、左右に1段・上に1段の斜めの間隔より近いと重なるとみなす（同じ所に積んだ隣の段どうしがちょうどこの間隔）
        const float ApartSquared = 2f;
        const float Tolerance = 0.001f;
        const float MinStep = 0.0001f;

        readonly float _window;
        readonly float _radiusSquared;
        readonly Vector2 _step;
        readonly int _maxStack;
        readonly float _duration;
        readonly float _riseDistance;
        readonly Vector2[] _bases;
        readonly Vector2[] _shown;
        readonly float[] _ages;
        readonly bool[] _inUse;

        /// <param name="size">スロットの数（数字の使い回しの数と同じ）。</param>
        /// <param name="window">ほぼ同時とみなす秒数。これより前に出た数字とはぶつからないとみなす。</param>
        /// <param name="radius">近いとみなす距離（ユニット）。</param>
        /// <param name="step">1段ずらす量（x は左右、y は上）。</param>
        /// <param name="maxStack">積む段の上限。これより多いときは、空いた段か下の段に戻って重ねる。</param>
        /// <param name="duration">数字が出てから消えるまでの秒数（<see cref="FloatingNumber"/> と同じ値）。</param>
        /// <param name="riseDistance">数字が消えるまでに上へ浮く距離（<see cref="FloatingNumber"/> と同じ値）。</param>
        public NumberStack(int size, float window, float radius, Vector2 step, int maxStack, float duration, float riseDistance)
        {
            if (size < 1) throw new ArgumentOutOfRangeException(nameof(size));
            if (maxStack < 1) throw new ArgumentOutOfRangeException(nameof(maxStack));
            if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
            _window = window;
            _radiusSquared = radius * radius;
            _step = step;
            _maxStack = maxStack;
            _duration = duration;
            _riseDistance = riseDistance;
            _bases = new Vector2[size];
            _shown = new Vector2[size];
            _ages = new float[size];
            _inUse = new bool[size];
        }

        /// <summary>
        /// スロットに新しい数字を置き、元の位置からずらす量を返す。
        /// ずらしたあとの表示の位置が、ほぼ同時に近くへ出ている数字と重ならない、いちばん低い段に置く。
        /// </summary>
        public Vector2 Place(int slot, Vector2 basePosition)
        {
            _inUse[slot] = false;   // 使い回すスロットは、自分の古い位置とぶつからない
            int crowd = 0;
            for (int i = 0; i < _inUse.Length; i++)
            {
                if (IsNearby(i, basePosition)) crowd++;
            }

            int level = crowd % _maxStack;   // 全部の段が重なるときは、下の段から重ねていく
            for (int l = 0; l < _maxStack; l++)
            {
                if (Overlaps(basePosition + OffsetOf(l), basePosition)) continue;
                level = l;
                break;
            }

            var offset = OffsetOf(level);
            _bases[slot] = basePosition;
            _shown[slot] = basePosition + offset;
            _ages[slot] = 0f;
            _inUse[slot] = true;
            return offset;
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

        /// <summary>ほぼ同時に、近い所へ出ている数字か。</summary>
        bool IsNearby(int i, Vector2 basePosition)
            => _inUse[i] && _ages[i] <= _window && (_bases[i] - basePosition).sqrMagnitude <= _radiusSquared;

        /// <summary>この位置に今出す数字が、近くに出ている数字のどれかと、両方が出ている間に重なるか。</summary>
        bool Overlaps(Vector2 shown, Vector2 basePosition)
        {
            float stepX = Mathf.Max(Mathf.Abs(_step.x), MinStep);
            float stepY = Mathf.Max(Mathf.Abs(_step.y), MinStep);
            for (int i = 0; i < _inUse.Length; i++)
            {
                if (!IsNearby(i, basePosition)) continue;
                float dx = (_shown[i].x - shown.x) / stepX;
                float dy = ClosestRiseGap(_shown[i].y - shown.y, _ages[i]) / stepY;
                if (dx * dx + dy * dy < ApartSquared - Tolerance) return true;
            }
            return false;
        }

        /// <summary>
        /// 先に出た数字（age 秒前）と今の数字の上下の差（出た瞬間の差 gap）が、両方が出ている間にいちばん 0 に近づく値。
        /// 先の数字が余分に浮いている量は、浮き方がだんだんゆっくりになるので、今が最大で、先の数字が消えるときが最小。
        /// </summary>
        float ClosestRiseGap(float gap, float age)
        {
            float most = FloatingNumber.RiseAt(age, _duration, _riseDistance);
            float least = _riseDistance - FloatingNumber.RiseAt(_duration - age, _duration, _riseDistance);
            if (gap + least > 0f) return gap + least;
            if (gap + most < 0f) return gap + most;
            return 0f;
        }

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
