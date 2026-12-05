using System;
using System.Linq;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>本物の SoundTable.asset の中身（枠の数、値の範囲、曲の区切り）。空の枠は VisualTableTests が確かめる。</summary>
    public class SoundTableTests
    {
        const string TablePath = "Assets/_Project/Data/Visuals/SoundTable.asset";

        static SoundTable Load()
        {
            var table = AssetDatabase.LoadAssetAtPath<SoundTable>(TablePath);
            Assert.IsNotNull(table, TablePath + " がない");
            return table;
        }

        [Test] public void EverySoundId_HasExactlyOneEntry()
        {
            var table = Load();
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                int count = table.Sounds.Count(entry => entry.Id == id);
                Assert.AreEqual(1, count, id + " の枠はちょうど1つ");
            }
        }

        [Test] public void Values_AreInRange()
        {
            var table = Load();
            foreach (var entry in table.Sounds)
            {
                Assert.That(entry.Volume, Is.InRange(0f, 1f), entry.Id + " の音量は 0〜1");
                Assert.GreaterOrEqual(entry.MinInterval, 0f, entry.Id + " の間隔は 0 以上");
            }
            Assert.That(table.MusicVolume, Is.InRange(0f, 1f));
            Assert.GreaterOrEqual(table.CrossfadeSeconds, 0f);
        }

        [Test] public void BattleMusic_ChangesAt21And41_LikeTheLighting()
        {
            var table = Load();
            var early = table.BattleMusicFor(1);
            Assert.AreSame(early, table.BattleMusicFor(0), "チュートリアルも 1〜20 と同じ曲");
            Assert.AreSame(early, table.BattleMusicFor(20));
            var middle = table.BattleMusicFor(21);
            Assert.AreNotSame(early, middle, "21 で曲が変わる");
            Assert.AreSame(middle, table.BattleMusicFor(40));
            var last = table.BattleMusicFor(41);
            Assert.AreNotSame(middle, last, "41 で曲が変わる");
            Assert.AreSame(last, table.BattleMusicFor(50));
            Assert.AreNotSame(table.HomeMusic, early, "Home と戦いは別の曲");
        }

        [Test] public void MusicFor_PicksByCue()
        {
            var table = Load();
            Assert.AreSame(table.HomeMusic, table.MusicFor(MusicCue.Home, 0));
            Assert.AreSame(table.BattleMusicFor(33), table.MusicFor(MusicCue.Battle, 33));
            Assert.IsNull(table.MusicFor(MusicCue.Silence, 0));
        }
    }
}
