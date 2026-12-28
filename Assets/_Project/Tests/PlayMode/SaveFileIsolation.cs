using System;
using System.IO;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEngine;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>
    /// PlayMode のテストは本物の Main を動かすので、テストの間だけ保存先をこのワークツリーの Temp に替える。
    /// 本物の保存（persistentDataPath の save.json）は全部のワークツリーで同じ場所なので、移さず、消さず、書かない。
    /// Root を読み込むテストは [SetUp] で Clear を呼び、前のテストの記録や武器を持ち越さない。
    /// </summary>
    [SetUpFixture]
    public sealed class SaveFileIsolation
    {
        static string SavePath => JsonFileSaveStore.DefaultPath();

        [OneTimeSetUp]
        public void UseTestFolder()
        {
            var project = Path.GetDirectoryName(Application.dataPath);
            Environment.SetEnvironmentVariable(JsonFileSaveStore.EditorFolderVariable, Path.Combine(project, "Temp", "PlayModeTestSave"));
            // テストを途中で止めると OneTimeTearDown が呼ばれないことがあるので、再生が終わるときにも戻す
            Application.quitting += UseRealFolder;
            Clear();
        }

        [OneTimeTearDown]
        public void RestoreFolder()
        {
            Clear();
            UseRealFolder();
        }

        static void UseRealFolder()
        {
            Application.quitting -= UseRealFolder;
            Environment.SetEnvironmentVariable(JsonFileSaveStore.EditorFolderVariable, null);
        }

        /// <summary>テストが作った保存を消す（初めての起動と同じ状態にする）。</summary>
        public static void Clear()
        {
            // 消す先が本物の保存なら、何も消さずに止める（保存先が替わっていないときも、替える仕組みが壊れたときも）
            var real = Path.Combine(Application.persistentDataPath, JsonFileSaveStore.FileName);
            if (Path.GetFullPath(SavePath) == Path.GetFullPath(real))
                throw new InvalidOperationException("テストの保存先に替わっていません。本物の保存を消さないように止めます。");
            Delete(SavePath);
            Delete(SavePath + ".tmp");
            Delete(SavePath + ".broken");
        }

        /// <summary>保存を消し、チュートリアルだけ済ませた状態にする（2回目以降のプレイ。ウェーブ1から始まる流れを確かめるテスト用）。</summary>
        public static void ClearWithTutorialDone()
        {
            Clear();
            new JsonFileSaveStore(SavePath).Save(new SaveData(0, false, 0f, 0, "Gun", true));
        }

        static void Delete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
