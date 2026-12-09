using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Playables;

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
        if (_instance != null)
        {
            _instance = null; 
        }
    }
     
    public void RefreshData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData) 
        where TGameData : class where TSaveData : class
    {
        SaveData.RefreshData();
    }
    public void SaveData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData) 
        where TGameData : class where TSaveData : class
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
        where TGameData : class where TSaveData : class
    {
        if(!SearchingFile(SaveData))
        {
            Debug.Log($"{SaveData}파일이 없습니다");

            string empty = Path.Combine(Application.persistentDataPath, SaveData.Name + _extension);

            File.Create(empty);

            Debug.Log($"파일 생성 완료"); 
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, SaveData.Name + _extension);

        string read = File.ReadAllText(path);

        JsonUtility.FromJsonOverwrite(read, SaveData);

        Debug.Log("로드 완료");
        Debug.Log($"로드 데이터{read}");
    }
    public void LoadInitalData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> SaveData)
        where TGameData : class where TSaveData : class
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
        where TGameData : class where TSaveData : class
    {
        string path = Path.Combine(Application.persistentDataPath, SaveData.Name + _extension);
         
        return File.Exists(path);
         
    }
  
}

