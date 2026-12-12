using System;
using System.Collections.Generic;

namespace PictoArcher.Core
{
    /// <summary>
    /// この PC だけのランキング（上位 Capacity 件）。並びは RankingEntry.RanksAbove の順で、同じ記録なら先に入ったほうが上。
    /// 保存は SaveData を通す。
    /// </summary>
    public sealed class RankingTable : IReadOnlyList<RankingEntry>
    {
        public const int Capacity = 10;

        readonly List<RankingEntry> _entries = new List<RankingEntry>(Capacity + 1);

        public RankingTable() { }

        /// <summary>保存した行から作り直す。並べ直し、null を飛ばし、Capacity 件を超えた分は捨てる。</summary>
        public RankingTable(IReadOnlyList<RankingEntry> entries)
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null) Add(entries[i]);
            }
        }

        public int Count => _entries.Count;
        public RankingEntry this[int index] => _entries[index];

        /// <summary>記録を足して、何位に入ったか（1 から）を返す。入らなければ -1。</summary>
        public int Add(RankingEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            int index = 0;
            while (index < _entries.Count && !entry.RanksAbove(_entries[index])) index++;
            if (index >= Capacity) return -1;
            _entries.Insert(index, entry);
            if (_entries.Count > Capacity) _entries.RemoveAt(_entries.Count - 1);
            return index + 1;
        }

        /// <summary>今の行を写す（保存するときに使う）。</summary>
        public RankingEntry[] ToArray() => _entries.ToArray();

        public IEnumerator<RankingEntry> GetEnumerator() => _entries.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
