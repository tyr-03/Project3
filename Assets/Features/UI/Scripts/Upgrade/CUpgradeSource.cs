#region 상세 설명
/*
[동료 강화와 총기 강화를 화면 하나로 그리는 방법]
동료 강화와 총기 강화는 조작이 같고, 이름, 능력치 종류와 데이터를 가져오는 곳만 다르다.
그래서 강화 파트(CUpgradePart)는 이 부모 타입만 알고, 데이터는 "제공자"가 팀원 코드에서 읽어 CUpgradeEntry와 CStatValues로 넘긴다.
목록, 정렬, 바뀜 알림은 부모 CListSource에 있고, 여기에는 강화에 필요한 것(사유, 실행, 능력치)만 있다.
  - CCompanionUpgradeSource: CPartyManager + CCompanionUpgradeService
  - CGunUpgradeSource: CEquipmentManager + CEquipmentUpgradeService
방어구 등 새 강화 대상이 생기면 제공자만 하나 더 만들어 화면에 연결하면 된다. (윤곽선 COutlineView와 같은 갈아 끼우는 구조)

- 강화 판정, 재화 차감, 저장 요청과 능력치 계산은 팀원 코드가 한다. 제공자는 결과를 화면 값으로 바꾸는 일만 한다.
- 그래프의 바깥 테두리(GetMaxStats)는 게임에 있는 모든 대상을 끝까지 강화했을 때의 가장 높은 값이다. 바뀌지 않으므로 처음 한 번만 구한다.
*/
#endregion
/// <summary>
/// 보유 목록(CListSource)에 더해 강화를 실행하는 제공자의 부모 클래스 (동료, 총기 등)
/// 사용 방법
///  - 직접 붙이지 않고 상속한 부품(CCompanionUpgradeSource, CGunUpgradeSource)을 UICampManage 프리팹에 붙여 CCampManageScreen의 구역에 연결한다.
///  - CanUpgrade로 버튼을 막고, TryStarUp / TryLevelUp으로 실행하고, GetStats로 능력치를 받는다.
/// </summary>
public abstract class CUpgradeSource : CListSource
{
    #region 내부 변수
    private CStatValues _maxStats;
    #endregion

    #region 프로퍼티
    // 이 대상에게 있는 능력치 (창에 보이는 순서)
    public abstract EStatKind[] StatKinds { get; }
    #endregion

    /// <summary>
    /// 지금 강화할 수 있는지 (레벨 상한, 재화 부족 등이면 false)
    /// </summary>
    public abstract bool CanUpgrade(string id, EUpgradeMode mode);

    /// <summary>
    /// 레벨을 count만큼 한 번에 올린다. 결과는 OnChanged로 다시 그려진다.
    /// </summary>
    public abstract void TryLevelUp(string id, int count);

    /// <summary>
    /// 성급을 한 단계 올린다. 결과는 OnChanged로 다시 그려진다.
    /// </summary>
    public abstract void TryStarUp(string id);

    /// <summary>
    /// 그 레벨과 성급일 때의 능력치. 데이터가 없으면 null
    /// </summary>
    public abstract CStatValues GetStats(string id, int level, int star);

    /// <summary>
    /// 모든 대상을 끝까지 강화했을 때 능력치마다 가장 높은 값
    /// </summary>
    public CStatValues GetMaxStats()
    {
        if (_maxStats == null)
        {
            _maxStats = new CStatValues();
            FillMaxStats(_maxStats);
        }

        return _maxStats;
    }

    protected abstract void FillMaxStats(CStatValues max);
}
