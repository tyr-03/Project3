using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

#region 상세 설명
/*
타이틀은 저장 폴더의 진행 기록 파일을 직접 보고 [이어하기] 버튼을 보일지 정한다.
진행 기록 파일은 동료(파티), 장비, 재화, 스테이지, 플레이어 5개다. 설정 파일은 진행 기록이 아니라서 보지 않는다.
파일 이름은 각 저장 클래스의 Name과 같다.

- 파일이 없거나 비어 있으면 건너뛴다. 하나라도 내용이 있으면 Ready다.
- JSON 형식이 깨진 파일이 하나라도 있으면 Invalid다. 깨진 JSON은 JsonUtility가 읽다가 예외를 내고, Check가 그 예외를 받는다.
- 스테이지 기록의 최고 층이 -1보다 작으면(아직 아무 층도 깨지 않은 값이 -1) Invalid다.
- Archive는 진행 기록 파일을 저장 폴더 안 Backups/시각 폴더로 옮긴다.
  옮기는 도중 실패하면 이미 옮긴 파일을 원래 자리로 되돌리고 false를 돌려준다.
*/
#endregion
// TODO: 저장 파일을 읽고 옮기는 일은 저장 매니저(CSaveLoadManager) 담당이다. 진행 기록 확인·백업 함수를 요청하고, 생기면 그 함수를 부르도록 바꾼다.
/// <summary>
/// 진행 기록(저장 파일)이 있는지 확인하고, 새 게임을 시작할 때 진행 기록을 백업 폴더로 옮긴다. 씬에 둘 필요 없는 static 클래스.
/// 사용 방법
///  - Check(저장 폴더)로 ETitleSaveState(없음 / 있음 / 읽을 수 없음)를 받는다.
///  - Archive(저장 폴더)는 진행 기록을 백업 폴더로 옮기고, 성공하면 true를 돌려준다.
/// </summary>
public static class CTitleProgress
{
    #region 상수
    private const string Extension = ".json";
    private const string BackupFolder = "Backups";
    private const string BackupTimeFormat = "yyyyMMdd-HHmmss-fffffff";
    private const string ReadFailedFormat = "[TitleProgress] 진행 기록을 읽을 수 없습니다: {0}";
    private const string ArchiveDoneFormat = "[TitleProgress] 진행 기록을 백업 폴더로 옮겼습니다: {0}";
    private const string ArchiveFailedFormat = "[TitleProgress] 진행 기록을 옮기지 못했습니다: {0}";
    private const string RestoreFailedFormat = "[TitleProgress] 옮긴 파일을 되돌리지 못했습니다: {0}";
    #endregion

    /// <summary>
    /// 저장 폴더(root)의 진행 기록 상태를 돌려준다.
    /// </summary>
    public static ETitleSaveState Check(string root)
    {
        CPartySaveStorage party = new CPartySaveStorage();
        CEquipmentSaveStorage equipment = new CEquipmentSaveStorage();
        CCurrencySaveData currency = new CCurrencySaveData();
        CStageSaveData stage = new CStageSaveData();
        CPlayerSaveData player = new CPlayerSaveData();

        try
        {
            // 파일마다 내용이 있었는지
            bool[] found =
            {
                ReadSave(root, party.Name, party),
                ReadSave(root, equipment.Name, equipment),
                ReadSave(root, currency.Name, currency),
                ReadSave(root, stage.Name, stage),
                ReadSave(root, player.Name, player)
            };

            if (stage.HighestClearedFloor < -1)
            {
                return ETitleSaveState.Invalid;
            }

            return Array.IndexOf(found, true) >= 0 ? ETitleSaveState.Ready : ETitleSaveState.Empty;
        }
        catch (Exception e)
        {
            Debug.LogWarning(string.Format(ReadFailedFormat, e.Message));
            return ETitleSaveState.Invalid;
        }
    }

    /// <summary>
    /// 진행 기록 파일을 저장 폴더(root) 안 백업 폴더로 옮긴다. 실패하면 옮긴 파일을 되돌리고 false를 돌려준다.
    /// </summary>
    public static bool Archive(string root)
    {
        string backup = Path.Combine(root, BackupFolder, DateTime.UtcNow.ToString(BackupTimeFormat));
        List<string> moved = new List<string>();

        try
        {
            Directory.CreateDirectory(backup);

            foreach (string name in GetSaveNames())
            {
                string file = name + Extension;
                string source = Path.Combine(root, file);

                if (!File.Exists(source))
                {
                    continue;
                }

                File.Move(source, Path.Combine(backup, file));
                moved.Add(file);
            }

            Debug.Log(string.Format(ArchiveDoneFormat, backup));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(string.Format(ArchiveFailedFormat, e.Message));
            RestoreMoved(root, backup, moved);
            return false;
        }
    }

    // 진행 기록 파일 이름 (Check가 읽는 5개와 같은 목록)
    private static string[] GetSaveNames()
    {
        return new string[]
        {
            new CPartySaveStorage().Name,
            new CEquipmentSaveStorage().Name,
            new CCurrencySaveData().Name,
            new CStageSaveData().Name,
            new CPlayerSaveData().Name
        };
    }

    /// <summary>
    /// 파일 하나를 읽어 save에 덮어쓴다. 파일이 없거나 비었으면 false. 형식이 깨졌으면 예외가 난다.
    /// save가 object인 것은 저장 클래스 5개가 서로 다른 타입이라 하나의 매개변수로 받기 위해서다.
    /// </summary>
    private static bool ReadSave(string root, string name, object save)
    {
        string path = Path.Combine(root, name + Extension);

        if (!File.Exists(path))
        {
            return false;
        }

        string json = File.ReadAllText(path);

        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        JsonUtility.FromJsonOverwrite(json, save);
        return true;
    }

    // 백업 폴더로 옮긴 파일을 원래 자리로 되돌린다. 하나가 실패해도 나머지는 계속 되돌린다.
    private static void RestoreMoved(string root, string backup, List<string> moved)
    {
        foreach (string file in moved)
        {
            try
            {
                File.Move(Path.Combine(backup, file), Path.Combine(root, file));
            }
            catch (Exception e)
            {
                Debug.LogError(string.Format(RestoreFailedFormat, e.Message));
            }
        }
    }
}
