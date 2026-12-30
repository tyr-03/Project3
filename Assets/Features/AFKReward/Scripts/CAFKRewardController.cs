using System;
using UnityEngine;

/// <summary>
/// 방치 보상 계산, 수령 컨트롤러. 캠프의 SaveLoadControllerCamp 프리팹에 있다.
/// 사용 방법
///  - 방치 보상 칸(CAFKRewardView)이 Instance로 찾는다. IsLoaded가 true가 된 뒤 값을 읽는다.
///  - GetMinutes / GetMaterial / GetCore로 보상을 읽고, CanClaim이면 TryClaim으로 받는다.
/// </summary>
[DefaultExecutionOrder(100)]
public class CAFKRewardController : MonoBehaviour
{
    #region 싱글톤
    public static CAFKRewardController Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Tooltip("방치 보상 규칙")]
    [SerializeField] private CAFKRewardSO _rule;
    #endregion

    #region 프로퍼티
    // 재화를 불러와 수령 시각이 정해졌는지
    public bool IsLoaded { get; private set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_rule == null)
        {
            Debug.LogError("[AFKRewardController] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        Instance = this;
    }

    private void Start()
    {
        CCurrencyContainer container = GetContainer();

        if (container == null)
        {
            Debug.LogWarning("[AFKRewardController] CCurrencyManager가 없어 방치 보상을 계산하지 않습니다.", this);
            return;
        }

        if (container.AFKClaimTime == 0)
        {
            Claim(container, GetStartTime(container));
            SaveCurrency();
        }

        IsLoaded = true;
    }

    private void OnDestroy()
    {
        // 캠프를 떠나면 지금 층으로 쌓인 몫을 모아 둔다 (전투에서 층이 오르기 전)
        BankSegment();

        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    /// <summary>
    /// 쌓인 시간(분) = 모아 둔 분 + 지금 구간 분. 최대 누적 시간까지만
    /// </summary>
    public int GetMinutes()
    {
        CCurrencyContainer container = GetContainer();

        if (!IsLoaded || container == null)
        {
            return 0;
        }

        return Mathf.Min(container.AFKMinutes + GetElapsedMinutes(container), _rule.MaxMinutes);
    }

    public int GetMaterial()
    {
        CCurrencyContainer container = GetContainer();

        if (!IsLoaded || container == null)
        {
            return 0;
        }

        return container.AFKMaterial + _rule.GetMaterial(GetSegmentMinutes(container), GetFloor());
    }

    /// <summary>
    /// 받을 복제 코어. 소수로 모은 코어를 내림한다
    /// </summary>
    public int GetCore()
    {
        CCurrencyContainer container = GetContainer();

        if (!IsLoaded || container == null)
        {
            return 0;
        }

        return Mathf.FloorToInt(GetCoreAmount(container) + 0.001f);
    }

    /// <summary>
    /// 지금 받을 수 있는지 (불러오기 완료, 최소 시간 이상, 재화 매니저 있음)
    /// </summary>
    public bool CanClaim()
    {
        return IsLoaded && GetContainer() != null && GetMinutes() >= _rule.MinClaimMinutes;
    }

    /// <summary>
    /// 보상을 받는다. 수령 시각을 지금으로 바꾼 뒤 재화를 더한다. 1개가 안 되는 코어는 다음 수령으로 넘긴다. 받을 수 없으면 false
    /// </summary>
    public bool TryClaim()
    {
        if (!CanClaim())
        {
            return false;
        }

        CCurrencyContainer container = GetContainer();
        int minutes = GetMinutes();
        int material = GetMaterial();
        int core = GetCore();
        float remainCore = Mathf.Max(0f, GetCoreAmount(container) - core);

        Claim(container, DateTime.UtcNow.ToBinary());
        container.AFKCore = remainCore;
        SaveCurrency();

        CCurrencyManager.Instance.AddMaterial(material);

        if (core > 0)
        {
            CCurrencyManager.Instance.AddCore(core);
        }

        Debug.Log("[AFKReward] 방치 보상 수령: " + minutes + "분, 물질 +" + material + ", 코어 +" + core);
        return true;
    }

    // 재화 매니저의 컨테이너 (매니저가 없으면 null)
    private CCurrencyContainer GetContainer()
    {
        if (CCurrencyManager.Instance == null)
        {
            return null;
        }

        return CCurrencyManager.Instance.Container;
    }

    // 모아 둔 코어 + 지금 구간 코어 (소수)
    private float GetCoreAmount(CCurrencyContainer container)
    {
        return container.AFKCore + _rule.GetCore(GetSegmentMinutes(container), GetFloor());
    }

    // 수령 시각을 time으로 정하고 모아 둔 보상을 비운다
    private void Claim(CCurrencyContainer container, long time)
    {
        container.AFKClaimTime = time;
        container.AFKSegmentTime = time;
        container.AFKMinutes = 0;
        container.AFKMaterial = 0;
        container.AFKCore = 0f;
    }

    // 지금 구간이 시작된 뒤 지난 분. 시각이 없거나 음수면 0
    private int GetElapsedMinutes(CCurrencyContainer container)
    {
        long start = GetSegmentStart(container);

        if (start == 0)
        {
            return 0;
        }

        TimeSpan elapsed = DateTime.UtcNow - DateTime.FromBinary(start);
        return Mathf.Max(0, (int)elapsed.TotalMinutes);
    }

    // 지금 구간의 시작 시각. 구간 시각이 없으면 마지막 수령 시각
    private long GetSegmentStart(CCurrencyContainer container)
    {
        return container.AFKSegmentTime != 0 ? container.AFKSegmentTime : container.AFKClaimTime;
    }

    // 지금 구간의 분 (최대 누적 시간까지)
    private int GetSegmentMinutes(CCurrencyContainer container)
    {
        return LimitMinutes(container, GetElapsedMinutes(container));
    }

    // 모아 둔 분과 합쳐 최대 누적 시간을 넘지 않게 자른다
    private int LimitMinutes(CCurrencyContainer container, int minutes)
    {
        int room = Mathf.Max(0, _rule.MaxMinutes - container.AFKMinutes);
        return Mathf.Min(minutes, room);
    }

    // 지금 구간을 지금 층으로 계산해 모아 두고 저장한다
    private void BankSegment()
    {
        CCurrencyContainer container = GetContainer();

        if (!IsLoaded || container == null)
        {
            return;
        }

        int elapsed = GetElapsedMinutes(container);
        int minutes = LimitMinutes(container, elapsed);
        int floor = GetFloor();

        container.AFKMinutes += minutes;
        container.AFKMaterial += _rule.GetMaterial(minutes, floor);
        container.AFKCore += _rule.GetCore(minutes, floor);
        container.AFKSegmentTime = GetNextSegmentTime(container, elapsed);
        SaveCurrency();
    }

    // 다음 구간의 시작 시각. 지난 분만큼만 옮겨서 1분이 안 되는 나머지 초는 다음 구간에 이어 센다
    private long GetNextSegmentTime(CCurrencyContainer container, int elapsed)
    {
        DateTime now = DateTime.UtcNow;
        long start = GetSegmentStart(container);

        if (start == 0)
        {
            return now.ToBinary();
        }

        DateTime next = DateTime.FromBinary(start).AddMinutes(elapsed);

        // 시계를 되돌려 시작 시각이 지금보다 뒤면 지금부터 센다
        return next > now ? now.ToBinary() : next.ToBinary();
    }

    // 재화 파일을 저장한다. 불러온 컨테이너와 같을 때만 (빈 값으로 덮어쓰지 않게)
    private void SaveCurrency()
    {
        if (CSaveLoadDatas.Instance == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        CCurrencySaveData saveData = CSaveLoadDatas.Instance.CurrencySaveData;

        if (saveData.Container != GetContainer())
        {
            return;
        }

        saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(saveData);
    }

    // 처음 수령 시각: 재화의 마지막 종료 시각이 있으면 그 시각, 없으면 지금
    private long GetStartTime(CCurrencyContainer container)
    {
        if (container.LastTime != 0)
        {
            return container.LastTime;
        }

        return DateTime.UtcNow.ToBinary();
    }

    // 최고 클리어 층 (깬 층이 없거나 매니저가 없으면 0)
    private int GetFloor()
    {
        if (CStageProgressManager.Instance == null)
        {
            return 0;
        }

        return Mathf.Max(0, CStageProgressManager.Instance.HighestClearedFloor);
    }
}
