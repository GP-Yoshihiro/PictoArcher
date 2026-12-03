using System.IO;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Editor
{
    /// <summary>メニュー PictoArcher/Debug/Delete Save。保存のファイルを消して、初めから遊べるようにする（再生中は消さない）。</summary>
    public static class DeleteSaveMenu
    {
        [MenuItem("PictoArcher/Debug/Delete Save")]
        static void DeleteSave()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("再生中は保存を消せません。再生を止めてからもう一度。");
                return;
            }
            string path = JsonFileSaveStore.DefaultPath();
            if (!File.Exists(path))
            {
                Debug.Log($"消す保存はありません（{path}）");
                return;
            }
            File.Delete(path);
            Debug.Log($"保存を消しました（{path}）");
        }
    }
}
