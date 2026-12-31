using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 안내 하나. 시작 조건이 맞으면 단계를 위에서부터 차례로 보여 준다.
/// 사용 방법
///  - Create > UI > Guide > Guide로 만들고, 조건과 단계를 추가한 뒤 GuideDatabase의 목록에 넣는다.
/// </summary>
[CreateAssetMenu(fileName = "Guide_", menuName = "UI/Guide/Guide")]
public class CGuideData : ScriptableObject
{
    #region 인스펙터
    [Tooltip("본 기록에 쓰는 이름. 다른 안내와 겹치지 않게 정한다")]
    [SerializeField] private string _id;
    [SerializeField] private EGuidePlace _place;
    [SerializeField] private EGuideShowMode _showMode;
    [SerializeField] private CGuideConditionList _startConditions = new CGuideConditionList();
    [SerializeReference] private List<CGuideStep> _steps = new List<CGuideStep>();
    #endregion

    #region 프로퍼티
    public string Id => _id;
    public EGuidePlace Place => _place;
    public EGuideShowMode ShowMode => _showMode;
    public CGuideConditionList StartConditions => _startConditions;
    public IReadOnlyList<CGuideStep> Steps => _steps;
    // 승리한 순간에 나오는 안내인지 (시작 조건에 전투 승리가 있는지)
    public bool IsForVictory => _startConditions.HasWinCondition();
    #endregion
}
