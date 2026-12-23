using System;
using UnityEngine;

/// <summary>
/// 재화관리를 위한 매니저 클래스 싱글톤,DontDestroy를 사용
/// </summary>
public class CCurrencyManager : MonoBehaviour
{ 
    public static CCurrencyManager Instance { get; private set; }
     
    private CCurrencyContainer _container = new(); 
    public CCurrencyContainer Container => _container;

    #region 이벤트
    /// <summary>
    /// 재화(물질 / 코어 / 조각 / 가챠권)가 실제로 바뀌었을 때 호출. 저장 파트에서 구독해 자동 저장한다.
    /// 동료 / 총기 / 플레이어 강화 등 재화를 쓰는 곳이 늘어나도 따로 저장을 부를 필요가 없다. (ApplyData로 불러올 때는 호출하지 않음)
    /// </summary>
    public event Action OnSaveRequested;
    #endregion

    #region 이벤트 함수 
    protected virtual void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject); 
    }
     
    private void OnDestroy()
    {
        if(Instance != null && Instance == this)
        {
            Instance = null; 
        }
    }

    private void OnApplicationQuit()
    {
        if (CSaveLoadDatas.Instance == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        CCurrencySaveData saveData = CSaveLoadDatas.Instance.CurrencySaveData;

        //불러온 적 없는 씬에서 빈 값으로 덮어쓰지 않게 같은 컨테이너일 때만 저장
        if (saveData.Container != _container)
        {
            return;
        }

        //갱신
        TimeSave(); 

        //저장
        saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(saveData);
    }
    #endregion

    //데이터 동기화
    public void ApplyData(CCurrencyContainer data)
    {
        _container = data;
    }

    #region 기본재화 

    public int GetMaterial()
    {
        return _container.RepliMaterial;
    }
    public int GetCore()
    {
        return _container.RepliCore;
    }

    /// <summary>
    /// 물질 획득할 때 씀
    /// </summary>
    /// <param name="Material">획득 수량</param>
    /// <returns>성공 여부</returns>
    public bool AddMaterial(int Material)
    {
        if(Material < 0f)
        {
            return false;
        }
         
        _container.RepliMaterial += Material;
        
        if(_container.RepliMaterial < 0)
        {
            _container.RepliMaterial = int.MaxValue;
        }

        RequestSave();

        return true; 
    }

    /// <summary>
    /// 코어 획득할 때 씀
    /// </summary>
    /// <param name="Core">획득 수량</param>
    /// <returns>성공 여부</returns>
    public bool AddCore(int Core)
    {
        if (Core < 0f)
        {
            return false;
        }

        _container.RepliCore += Core;

        if (_container.RepliCore < 0)
        {
            _container.RepliCore = int.MaxValue;
        }

        RequestSave();

        return true;
    }
    /// <summary>
    /// 물질 사용할 때 씀
    /// </summary>
    /// <param name="Material">소비 수량</param>
    /// <returns>성공 여부</returns>
    public bool SpendMaterial(int Material)
    {
        if (_container.RepliMaterial - Material < 0f || Material == 0)
        {
            return false;
        }

        _container.RepliMaterial -= Material;

        RequestSave();

        return true;
    }
    /// <summary>
    /// 코어 사용할 때 씀
    /// </summary>
    /// <param name="Core">소비 수량</param>
    /// <returns>성공 여부</returns>
    public bool SpendCore(int Core)
    {
        if (_container.RepliCore - Core < 0f || Core == 0)
        {
            return false;
        }

        _container.RepliCore -= Core;

        RequestSave();

        return true;
    }
    #endregion

    #region 중복시 재화 
    /// <summary>
    /// 무기 Piece 사용할 때 씀
    /// </summary>
    /// <param name="grade">등급</param>
    /// <param name="amount">소비 수량</param> 
    /// <returns>성공 여부</returns>
    //Spend
    public bool TrySpendWeaponPieces(Grade grade, int amount)
    {
         
        if (_container.WeaponPieceData[grade] - amount < 0 || amount == 0)
        {
            return false;
        }
         
        _container.WeaponPieceData[grade] -= amount;

        RequestSave();

        return true;
    }
    /// <summary>
    /// 동료 Piece 사용할 때 씀
    /// </summary>
    /// <param name="grade">등급</param>
    /// <param name="amount">소비 수량</param> 
    /// <returns>성공 여부</returns>
    public bool TrySpendCompanionPieces(Grade grade, int amount)
    {

        if (_container.CompanionPieceData[grade] - amount < 0 || amount == 0)
        {
            return false;
        }

        _container.CompanionPieceData[grade] -= amount;

        RequestSave();

        return true;
    }
    /// <summary>
    /// 무기 Piece 재화 얻을 때 씀
    /// </summary>
    /// <param name="grade">등급</param>
    /// <param name="amount">획득 수량</param>
    /// <returns>성공 여부</returns>
    //Add 
    public bool TryAddWeaponPieces(Grade grade, int amount)
    {
        if (amount < 0)
        {
            return false;
        }

        _container.WeaponPieceData[grade] += amount;

        if(_container.WeaponPieceData[grade] < 0)
        {
            _container.WeaponPieceData[grade] = int.MaxValue;
        }
          
        RequestSave();

        return true;
    }
    /// <summary>
    /// 동료 Piece 재화 얻을 때 씀
    /// </summary>
    /// <param name="grade">등급</param>
    /// <param name="amount">획득 수량</param>
    /// <returns>성공 여부</returns>
    public bool TryAddCompanionPieces(Grade grade, int amount)
    {
        if (amount < 0)
        {
            return false;
        }

        _container.CompanionPieceData[grade] += amount;

        if (_container.CompanionPieceData[grade] < 0)
        {
            _container.CompanionPieceData[grade] = int.MaxValue;
        }

        RequestSave();

        return true;
    }
    /// <summary>
    /// 현재 무기 Piece의 상태 확인용
    /// </summary>
    /// <param name="grade">등급</param>
    /// <returns>소지한 Piece</returns>
    //Get 
    public int TryGetWeaponPieces(Grade grade)
    {
         return _container.WeaponPieceData[grade];
    }
    /// <summary>
    /// 현재 동료 Piece의 상태 확인용
    /// </summary>
    /// <param name="grade">등급</param>
    /// <returns>소지한 Piece</returns>
    public int TryGetCompanionPieces(Grade grade)
    {
         return _container.CompanionPieceData[grade];
    }
    #endregion

    #region 가챠 티켓
    /// <summary>
    /// 가챠권 쓸 때 사용
    /// </summary>
    /// <param name="amount">소비 수량</param>
    /// <returns>성공 여부</returns>
    public bool TrySpendTicket(int amount)
    {

        if (_container.Ticket - amount < 0 || amount == 0)
        {
            return false;
        }

        _container.Ticket -= amount;

        RequestSave();

        return true;
    }
    /// <summary>
    /// 가챠권 얻을 때 사용
    /// </summary>
    /// <param name="amount">획득 수량</param>
    /// <returns>성공 여부</returns>
    public bool TryAddTicket(int amount)
    {
        if (amount < 0)
        {
            return false;
        }

        _container.Ticket += amount;

        if (_container.Ticket < 0)
        {
            _container.Ticket = int.MaxValue;
        }

        RequestSave();

        return true;
    }
    /// <summary>
    /// 가챠권 수량 확인
    /// </summary>
    /// <returns></returns>
    public int TryGetTicket()
    {
        return _container.Ticket;
    }
    #endregion

    #region 저장 요청
    private void RequestSave()
    {
        OnSaveRequested?.Invoke();
    }
    #endregion

    #region 시간
    public void TimeSave()
    {
        _container.LastTime = DateTime.UtcNow.ToBinary(); 
    }
    public int TimeSpan()
    {
        if(_container.LastTime == 0)
        {
            return 0;
        }

        TimeSpan time = DateTime.UtcNow - DateTime.FromBinary(_container.LastTime);
          
        return Mathf.Max(0,(int)time.TotalMinutes);
    }
    #endregion
}


