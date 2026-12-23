using System;
using System.IO;
using UnityEngine; 

public class CSaveLoadManager : MonoBehaviour 
{
    //타이틀 씬에서 생성

    private static CSaveLoadManager _instance;

    private string _extension = ".json";
       
    //슬롯이 여러개 필요하다면 변수를 배열이나 리스트로 만들고 슬롯 컨트롤러를 만든다 
    private string _slot = "_001";

    public static CSaveLoadManager Instance => _instance;

    #region 이벤트 함수 
    private void Awake()
    {
        if(_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        DontDestroyOnLoad(gameObject);   
    }

    private void OnDestroy()
    {
        if (_instance != null && _instance == this)
        {
            _instance = null; 
        }
    }
    #endregion

    #region 퍼블릭 함수 
    public void RefreshData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData) 
    {
        SaveData.RefreshData();
    }
    public void SaveData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData) 
    {  
          
        if(string.IsNullOrWhiteSpace(SaveData.Name))
        {
            Debug.Log($"{SaveData.Name}의 이름 다시 확인");

            if(SaveData.Name != null)
            { 
                SaveData.Name.Replace(" ", "");
            }

            return;
        }

        string json = JsonUtility.ToJson(SaveData, true);

        string path = Path.Combine(Application.persistentDataPath, _slot, SaveData.Name+ _extension); 

        try
        {
            WriteSafely(path, json);

            Debug.Log("저장완료");
        }
        catch (Exception e)
        {
            Debug.LogError($"{SaveData.Name} 저장 실패 : {e.Message}");
        }
    }
     
    public void LoadData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData) 
    {
        if (!SearchingDirectory())
        {
            Debug.Log($"폴더가 없습니다");

            string emptyDi = Path.Combine(Application.persistentDataPath, _slot);

            Directory.CreateDirectory(emptyDi);

            Debug.Log($"폴더 생성 완료");
        }

        if (!SearchingFile(SaveData))
        {
            Debug.Log($"{SaveData}파일이 없습니다");

            
            string empty = Path.Combine(Application.persistentDataPath, _slot, SaveData.Name + _extension);
            
            // 핸들을 바로 닫아야 이후 저장(File.WriteAllText)이 '파일 사용 중' 오류 없이 된다
            File.Create(empty).Dispose();

            Debug.Log($"파일 생성 완료"); 
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, _slot, SaveData.Name + _extension);

        string read = File.ReadAllText(path);

        // 빈 파일(생성만 되고 저장 전에 종료된 경우)은 파싱 오류가 나므로 건너뛴다
        if (string.IsNullOrWhiteSpace(read))
        {
            Debug.Log($"{SaveData.Name} 파일이 비어 있습니다");
            return;
        }

        if (!TryOverwrite(read, SaveData))
        {
            ReadBackup(path, SaveData);
            return;
        }

        Debug.Log("로드 완료");
        Debug.Log($"로드 데이터{read}");
    }
    public void LoadInitalData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData)
    { 
        string path = Path.Combine(Application.streamingAssetsPath,"InitialData", SaveData.Name + "Initial" + _extension);
        
        if (!File.Exists(path))
        {
            Debug.Log($"{SaveData.Name + "Initial" + _extension}파일이 없습니다");
            return;
        }    
        
        string read = File.ReadAllText(path);

        JsonUtility.FromJsonOverwrite(read, SaveData);

        Debug.Log("초기화 완료"); 
    }
    
    /// <summary>
    /// 폴더를 삭제하여 모든 데이터 삭제
    /// / 새 게임 버튼에 연결
    /// </summary>
    public void DeleteData()
    {
        if(!SearchingDirectory())
        {
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, _slot);
         
        Directory.Delete(path,true);
    }

    /// <summary>
    /// 기존 저장된 데이터가 존재하는지 여부
    /// </summary> 
    public bool SearchingDirectory()
    {
        string path = Path.Combine(Application.persistentDataPath, _slot);

        return Directory.Exists(path);
    } 
    #endregion

    #region 내부 함수 
    private bool SearchingFile<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData)
    {
        string path = Path.Combine(Application.persistentDataPath, _slot, SaveData.Name + _extension);

        return File.Exists(path);

    } 
    #endregion

    #region 안전 저장
    private const string TempExtension = ".tmp";
    private const string BackupExtension = ".bak";

    // 임시 파일에 다 쓴 뒤 원본과 바꾼다. 원본이 없으면 임시 파일 이름만 바꾼다.
    private void WriteSafely(string path, string text)
    {
        string temp = path + TempExtension;
        File.WriteAllText(temp, text);

        if (File.Exists(path))
        {
            // File.Replace(새 파일, 바꿀 원본, 원본을 남길 이름)
            File.Replace(temp, path, path + BackupExtension);
        }
        else
        {
            File.Move(temp, path);
        }
    }

    // 원본이 깨졌을 때 .bak을 읽는다
    private void ReadBackup(string path, object save)
    {
        if (TryRead(path + BackupExtension, save))
        {
            Debug.LogWarning("[SaveLoadManager] 원본을 읽을 수 없어 백업(.bak)에서 불러왔습니다: " + path);
            return;
        }

        Debug.LogWarning("[SaveLoadManager] 원본과 백업을 모두 읽을 수 없습니다: " + path);
    }

    /// <summary>
    /// 파일 하나를 읽어 save에 덮어쓴다. 파일이 없거나, 비었거나, JSON 형식이 깨졌으면 false.
    /// save가 object인 것은 서로 다른 저장 데이터 타입을 하나의 매개변수로 받기 위해서다.
    /// </summary>
    private bool TryRead(string path, object save)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        string json = File.ReadAllText(path);

        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        return TryOverwrite(json, save);
    }

    // JSON을 save에 덮어쓴다. 깨진 JSON은 JsonUtility가 읽다가 ArgumentException을 내므로 false.
    private bool TryOverwrite(string json, object save)
    {
        try
        {
            JsonUtility.FromJsonOverwrite(json, save);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
    #endregion

    #region 진행 확인
    /// <summary>
    /// 진행 기록이 있는지 (재화 파일에 저장된 내용이 있으면 true). 타이틀의 [이어하기]가 쓴다.
    /// </summary>
    public bool HasProgress()
    {
        string path = Path.Combine(Application.persistentDataPath, _slot, new CCurrencySaveData().Name + _extension);

        return HasText(path) || HasText(path + BackupExtension);
    }

    // 파일이 있고 내용이 비어 있지 않은지
    private bool HasText(string path)
    {
        return File.Exists(path) && !string.IsNullOrWhiteSpace(File.ReadAllText(path));
    }
    #endregion
}
