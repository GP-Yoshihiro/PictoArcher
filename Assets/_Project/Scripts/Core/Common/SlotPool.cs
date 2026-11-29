using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 使い回す入れ物の番号の管理。決まった数の番号を借りて返す。全部借りているときに借りたら、いちばん古く借りたものを取り上げて渡す。
    /// </summary>
    public sealed class SlotPool
    {
        readonly bool[] _inUse;
        readonly long[] _stamp;
        long _counter;

        public SlotPool(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _inUse = new bool[capacity];
            _stamp = new long[capacity];
        }

        public int Capacity => _inUse.Length;
        public int InUseCount { get; private set; }

        public bool IsInUse(int slot) => _inUse[slot];

        /// <summary>空きの番号を借りる。空きがなければ、いちばん古い番号を取り上げて渡す。</summary>
        public int Rent()
        {
            int slot = -1;
            for (int i = 0; i < _inUse.Length; i++)
            {
                if (!_inUse[i]) { slot = i; break; }
            }
            if (slot < 0)
            {
                slot = 0;
                for (int i = 1; i < _inUse.Length; i++)
                {
                    if (_stamp[i] < _stamp[slot]) slot = i;
                }
            }
            else
            {
                _inUse[slot] = true;
                InUseCount++;
            }
            _stamp[slot] = ++_counter;
            return slot;
        }

        /// <summary>借りた番号を返す。借りていない番号なら何もしない。</summary>
        public void Return(int slot)
        {
            if (!_inUse[slot]) return;
            _inUse[slot] = false;
            InUseCount--;
        }
    }
}
