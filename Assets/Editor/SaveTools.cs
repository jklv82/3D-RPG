using System.IO;
using UnityEditor;
using UnityEngine;

namespace SquadLegends.Editor
{
    /// <summary>저장 파일 확인·초기화 (처음 실행 흐름을 다시 테스트할 때).</summary>
    public static class SaveTools
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

        [MenuItem("Squad Legends/저장 파일 지우기 (새 게임)")]
        public static void DeleteSave()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Save] 플레이 중에는 지우지 않는다 (종료할 때 다시 저장되므로). 플레이를 멈추고 실행한다.");
                return;
            }

            if (!File.Exists(SavePath))
            {
                Debug.Log("[Save] 지울 저장 파일이 없다.");
                return;
            }

            File.Delete(SavePath);
            Debug.Log($"[Save] {SavePath} 삭제");
        }

        [MenuItem("Squad Legends/저장 폴더 열기")]
        public static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
