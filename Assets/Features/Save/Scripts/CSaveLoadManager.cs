using System.IO;
using UnityEngine;

public class CSaveLoadManager : MonoBehaviour 
{
    //타이틀 씬에서 생성

    private static CSaveLoadManager _instance;

    private string _extension = ".json";

    public static CSaveLoadManager Instance => _instance;
     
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

        string path = Path.Combine(Application.persistentDataPath, SaveData.Name+ _extension); 

        File.WriteAllText(path, json);

        Debug.Log("저장완료");

    }
     
    public void LoadData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData) 
    {
        if(!SearchingFile(SaveData))
        {
            Debug.Log($"{SaveData}파일이 없습니다");

            string empty = Path.Combine(Application.persistentDataPath, SaveData.Name + _extension);

            // 핸들을 바로 닫아야 이후 저장(File.WriteAllText)이 '파일 사용 중' 오류 없이 된다
            File.Create(empty).Dispose();

            Debug.Log($"파일 생성 완료"); 
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, SaveData.Name + _extension);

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
    private bool SearchingFile<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData) 
    {
        string path = Path.Combine(Application.persistentDataPath, SaveData.Name + _extension);
         
        return File.Exists(path);
         
    }
  
}

