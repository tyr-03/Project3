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

        File.WriteAllText(path, json);

        Debug.Log("저장완료");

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

        JsonUtility.FromJsonOverwrite(read, SaveData);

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
}

