using System;
using System.IO;
using UnityEngine;

namespace SquadLegends.Meta
{
    /// <summary>저장 위치. 실제 게임은 파일, 테스트는 메모리를 쓴다.</summary>
    public interface ISaveStorage
    {
        bool TryRead(out string json);
        void Write(string json);
        /// <summary>읽을 수 없는 저장을 지우지 않고 옆으로 치워 둔다 (원인 조사·수동 복구용).</summary>
        void Quarantine();
    }

    /// <summary>
    /// JSON 저장·불러오기와 버전 이전.
    /// - 저장에는 버전 번호가 들어간다. 옛 버전은 <see cref="Migrate"/>에서 현재 형식으로 올린다.
    /// - 깨진 파일이나 이 빌드보다 새 버전 파일은 새 게임으로 시작하되, 원본은 지우지 않고 치워 둔다.
    /// </summary>
    public sealed class SaveSystem
    {
        /// <summary>
        /// 1: 4단계 첫 형식 (골드, 스테이지, 영웅 레벨·장착, 장비, 편성, 접속 시각, 방치 보상 대기)
        /// 2: 소리 끄기 설정 추가
        /// </summary>
        public const int CurrentVersion = 2;

        private readonly ISaveStorage storage;

        public SaveSystem(ISaveStorage storage)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public void Save(PlayerProgress progress)
        {
            SaveData data = progress.Data;
            data.version = CurrentVersion;
            storage.Write(JsonUtility.ToJson(data));
        }

        /// <summary>저장이 없거나 읽을 수 없으면 새 진행 상태를 준다.</summary>
        public PlayerProgress Load()
        {
            if (!storage.TryRead(out string json) || string.IsNullOrWhiteSpace(json)) return new PlayerProgress();

            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"[Save] 저장 파일을 읽지 못해 새로 시작한다: {exception.Message}");
                storage.Quarantine();
                return new PlayerProgress();
            }

            if (data == null)
            {
                storage.Quarantine();
                return new PlayerProgress();
            }

            if (data.version > CurrentVersion)
            {
                // 더 새 빌드에서 만든 저장: 아는 필드만 읽으면 정보가 사라지므로 손대지 않는다.
                Debug.LogWarning($"[Save] 이 빌드({CurrentVersion})보다 새 저장({data.version})이라 새로 시작한다.");
                storage.Quarantine();
                return new PlayerProgress();
            }

            Migrate(data);
            return new PlayerProgress(data);
        }

        /// <summary>옛 형식을 한 단계씩 현재 형식으로 올린다. 버전을 올릴 때 case를 추가한다.</summary>
        private static void Migrate(SaveData data)
        {
            // 버전 0: 버전 필드가 생기기 전(또는 비어 있는) 저장. 필드 구성은 1과 같다.
            if (data.version < 1) data.version = 1;

            // 1 → 2: 소리 설정이 없던 저장. 읽으면 기본값(소리 켜짐)이 되므로 번호만 올린다.
            if (data.version < 2) data.version = 2;
        }
    }

    /// <summary>Application.persistentDataPath의 JSON 파일. 임시 파일에 쓴 뒤 바꿔치기해서, 쓰다 꺼져도 이전 저장이 남는다.</summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string path;

        public FileSaveStorage(string path)
        {
            this.path = path;
        }

        public static FileSaveStorage Default() => new FileSaveStorage(Path.Combine(Application.persistentDataPath, "save.json"));

        public bool TryRead(out string json)
        {
            json = null;
            if (!File.Exists(path)) return false;

            json = File.ReadAllText(path);
            return true;
        }

        public void Write(string json)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public void Quarantine()
        {
            if (!File.Exists(path)) return;

            string backup = $"{path}.broken-{DateTime.UtcNow:yyyyMMddHHmmss}";
            File.Move(path, backup);
            Debug.LogWarning($"[Save] 읽지 못한 저장을 {backup}로 옮겼다.");
        }
    }

    /// <summary>테스트용 메모리 저장소.</summary>
    public sealed class MemorySaveStorage : ISaveStorage
    {
        public string Json { get; set; }
        public int QuarantineCount { get; private set; }

        public bool TryRead(out string json)
        {
            json = Json;
            return json != null;
        }

        public void Write(string json) => Json = json;

        public void Quarantine()
        {
            QuarantineCount++;
            Json = null;
        }
    }
}
