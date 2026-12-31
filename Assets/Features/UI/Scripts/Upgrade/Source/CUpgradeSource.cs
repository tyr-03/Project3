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
