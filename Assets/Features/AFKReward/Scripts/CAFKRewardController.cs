using System;
using UnityEngine;

#region 상세 설명
/*
[저장]
- 방치 보상 값은 따로 파일을 두지 않고 재화 컨테이너(CCurrencyContainer)의 AFK 칸에 넣는다.
  그래서 재화 파일(CurrencySaveData.json)과 함께 저장·불러오기·새 게임 삭제가 된다.
  AFKClaimTime : 마지막 수령 시각, AFKSegmentTime : 지금 구간의 시작 시각
  AFKMinutes / AFKMaterial / AFKCore : 캠프를 떠날 때 모아 둔 보상
- 시각은 DateTime.UtcNow.ToBinary()로 바꾼 long이다. (재화의 LastTime과 같은 방식)
- 값을 바꾼 뒤 저장 매니저로 재화 파일을 저장한다. CCurrencyManager의 종료 저장과 같은 방식이다.

[불러오기]
- 재화 컨트롤러가 Start에서 재화 파일을 먼저 불러와야 AFK 칸을 읽을 수 있다.
  그래서 [DefaultExecutionOrder(100)]으로 이 컴포넌트의 Start를 다른 컴포넌트보다 늦게 실행한다.
- 수령 시각이 없으면(처음 시작, 새 게임, 이 칸이 생기기 전 세이브) 시작 시각을 채우고 바로 저장한다.
  재화의 LastTime(마지막 종료 시각)이 있으면 그 시각, 없으면 지금 시각이다.

[층이 바뀌는 구간]
- 보상은 쌓이는 동안의 최고 클리어 층으로 계산한다. 층은 전투 씬에서만 오른다.
- 캠프를 떠날 때(OnDestroy) 그때까지 쌓인 몫을 지금 층으로 계산해 모아 두고, 그 뒤 시간은 새 구간으로 센다.
  1분이 안 되는 나머지 초는 버리지 않고 새 구간에 이어 센다.
- 새 구간은 캠프에 돌아왔을 때의 층으로 계산한다. 전투하는 동안의 시간도 깬 뒤의 층으로 쳐 준다.
- 누적 분은 모아 둔 분 + 지금 구간 분이고, 합이 최대 누적 시간을 넘지 않게 지금 구간을 자른다.
- 시계를 되돌려서 지난 시간이 음수가 되면 0분으로 본다.

[수령]
- 수령 시각을 지금으로 바꾸고 모아 둔 보상을 비운 뒤 재화를 더한다. 재화가 더해질 때 재화 파일이 함께 저장된다.
- 최고 클리어 층은 CStageProgressManager에서 읽기만 한다. 매니저가 없는 씬에서는 0층으로 계산한다.
*/
#endregion
/// <summary>
/// 방치 보상 계산·수령 컨트롤러. 캠프의 SaveLoadControllerCamp 프리팹에 있다.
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
    [Tooltip("방치 보상 규칙 (AFKReward 에셋)")]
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

    public int GetCore()
    {
        CCurrencyContainer container = GetContainer();

        if (!IsLoaded || container == null)
        {
            return 0;
        }

        float amount = container.AFKCore + _rule.GetCoreAmount(GetSegmentMinutes(container), GetFloor());
        return _rule.GetCore(GetMinutes(), GetFloor(), amount);
    }

    /// <summary>
    /// 지금 받을 수 있는지 (불러오기 완료, 최소 시간 이상, 재화 매니저 있음)
    /// </summary>
    public bool CanClaim()
    {
        return IsLoaded && GetContainer() != null && GetMinutes() >= _rule.MinClaimMinutes;
    }

    /// <summary>
    /// 보상을 받는다. 수령 시각을 지금으로 바꾼 뒤 재화를 더한다. 받을 수 없으면 false
    /// </summary>
    public bool TryClaim()
    {
        if (!CanClaim())
        {
            return false;
        }

        int minutes = GetMinutes();
        int material = GetMaterial();
        int core = GetCore();

        Claim(GetContainer(), DateTime.UtcNow.ToBinary());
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
        container.AFKCore += _rule.GetCoreAmount(minutes, floor);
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
