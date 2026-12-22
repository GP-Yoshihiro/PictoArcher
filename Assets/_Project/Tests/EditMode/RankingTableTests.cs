using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class RankingTableTests
    {
        static RankingEntry Cleared(float seconds) => new RankingEntry(WaveLayout.TotalWaves, true, seconds, "Gun");
        static RankingEntry Reached(int wave, float seconds = 100f) => new RankingEntry(wave, false, seconds, "Gun");

        [Test] public void Empty_HasNoEntries() => Assert.AreEqual(0, new RankingTable().Count);

        [Test] public void Add_First_IsRankOne()
        {
            var table = new RankingTable();
            Assert.AreEqual(1, table.Add(Reached(5)));
            Assert.AreEqual(1, table.Count);
        }

        [Test] public void Add_ClearedRanksAboveAnyNotCleared()
        {
            var table = new RankingTable();
            table.Add(Reached(49, 1f));
            Assert.AreEqual(1, table.Add(Cleared(5000f)));
            Assert.IsTrue(table[0].Cleared);
        }

        [Test] public void Endless_HigherWaveRanksHigher_ThenFaster()
        {
            var table = new RankingTable();
            table.Add(Cleared(500f));
            Assert.AreEqual(1, table.Add(new RankingEntry(60, true, 900f, "Gun")));
            Assert.AreEqual(1, table.Add(new RankingEntry(63, true, 950f, "Gun")));
            Assert.AreEqual(2, table.Add(new RankingEntry(60, true, 800f, "Gun")));
            Assert.AreEqual(63, table[0].ReachedWave);
            Assert.AreEqual(800f, table[1].Seconds);
            Assert.AreEqual(WaveLayout.TotalWaves, table[3].ReachedWave);
        }

        [Test] public void Cleared_FasterRanksHigher()
        {
            var table = new RankingTable();
            table.Add(Cleared(900f));
            Assert.AreEqual(1, table.Add(Cleared(800f)));
            Assert.AreEqual(3, table.Add(Cleared(950f)));
            Assert.AreEqual(800f, table[0].Seconds);
            Assert.AreEqual(950f, table[2].Seconds);
        }

        [Test] public void NotCleared_HigherWaveRanksHigher_ThenFaster()
        {
            var table = new RankingTable();
            table.Add(Reached(10, 300f));
            Assert.AreEqual(1, table.Add(Reached(12, 999f)));
            Assert.AreEqual(2, table.Add(Reached(10, 200f)));
            Assert.AreEqual(300f, table[2].Seconds);
        }

        [Test] public void Tie_KeepsTheOlderAbove()
        {
            var table = new RankingTable();
            table.Add(new RankingEntry(7, false, 100f, "Gun"));
            Assert.AreEqual(2, table.Add(new RankingEntry(7, false, 100f, "Laser")));
            Assert.AreEqual("Gun", table[0].Weapon);
        }

        [Test] public void Full_KeepsOnlyTheTop()
        {
            var table = new RankingTable();
            for (int i = 1; i <= RankingTable.Capacity; i++) table.Add(Reached(i + 10));
            Assert.AreEqual(RankingTable.Capacity, table.Count);
            Assert.AreEqual(-1, table.Add(Reached(1)));
            Assert.AreEqual(RankingTable.Capacity, table.Count);
            Assert.AreEqual(1, table.Add(Reached(40)));
            Assert.AreEqual(RankingTable.Capacity, table.Count);
            Assert.AreEqual(12, table[RankingTable.Capacity - 1].ReachedWave);
        }

        [Test] public void Full_ATieWithTheLast_DoesNotEnter()
        {
            var table = new RankingTable();
            for (int i = 0; i < RankingTable.Capacity; i++) table.Add(Reached(5));
            Assert.AreEqual(-1, table.Add(Reached(5)));
        }

        [Test] public void Ctor_SortsAndCutsAndSkipsNull()
        {
            var entries = new RankingEntry[RankingTable.Capacity + 3];
            for (int i = 0; i < entries.Length - 1; i++) entries[i] = Reached(i + 1);
            var table = new RankingTable(entries);
            Assert.AreEqual(RankingTable.Capacity, table.Count);
            Assert.AreEqual(entries.Length - 1, table[0].ReachedWave);
        }

        [Test] public void Ctor_NullList_IsEmpty() => Assert.AreEqual(0, new RankingTable(null).Count);

        [Test] public void Add_Null_Throws() => Assert.Throws<System.ArgumentNullException>(() => new RankingTable().Add(null));
    }
}
