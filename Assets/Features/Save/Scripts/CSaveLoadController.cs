using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 세이브가 필요한 클래스마다 개별적으로 상속하여 사용한다
/// 기본적으로 게임이 끝날 때, 일시정지 됐을 때 저장한다
/// </summary> 
public class CSaveLoadController<TGameData, TSaveData> : MonoBehaviour
    where TSaveData : CDataStorage<TGameData, TSaveData>
{ 
    #region 내부 변수
    protected TSaveData _saveData;
    protected bool _isSaved;
    #endregion

    protected virtual void OnApplicationPause(bool pause)
    {  
        if(!pause || _saveData == null || CSaveLoadManager.Instance == null)
        {
            return;
        }
        SaveData();
    }

    protected virtual void OnApplicationQuit()
    {
        if (_saveData == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        SaveData();
    }

    /// <summary>
    /// 데이터 불러오기, 참조 가져오기, 게임 데이터 덮어씌우기
    /// / 싱글톤을 쓴다면 참조를 가져올 필요 없다
    /// </summary>
    /// <param name="data">불러올 데이터</param>
    /// <param name="gamedata">참조할 데이터 / 싱글톤을 참조할 경우 default</param>
    /// <param name="saveData">덮어씌울 데이터</param>
    protected void InitData(CDataStorage<TGameData, TSaveData> data, TGameData gamedata = default, TSaveData saveData = default)
    {
        if (data == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        CSaveLoadManager.Instance.LoadData(data);
        data.InjectReference(gamedata); 
        data.InjectData(saveData);
    } 

    protected void SaveData()
    {
        if(_saveData == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        _saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(_saveData);
    }
    
    protected void LateSaveData()
    {
        if(_isSaved)
        {
            return;
        }

        _isSaved = true;

        Save().Forget();
          
    }

    private async UniTask Save()
    {
        try
        {
            await UniTask.WaitForEndOfFrame(this);

            SaveData();
        }

        finally
        {
            _isSaved = false;
        } 
    }
}
