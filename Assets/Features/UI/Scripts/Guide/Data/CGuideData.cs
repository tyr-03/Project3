using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[안내 하나 = 에셋 하나]
언제 시작할지(시작 조건)와 무엇을 차례로 보여 줄지(단계)를 한 에셋에 담는다.
조건과 단계는 인스펙터의 추가 버튼에서 종류를 골라 붙인다. 종류마다 채우는 칸이 다르다.
SerializeReference는 부모 타입 목록 안에 자식 클래스를 그대로 저장하게 해 준다. (SerializeField만 쓰면 부모 부분만 저장된다)

- 한 번만: 끝까지 보면 기록하고 다시 나오지 않는다.
- 못 깬 층에서만: 전투는 지금 층을 깨기 전까지 전투마다 다시 나온다.
  캠프에는 지금 층이 없어서 시작 조건만 본다. 깬 층 조건을 같이 넣어 준다.
- 어느 쪽이든 건너뛴 안내는 다시 나오지 않는다.
- 새로 만든 에셋은 CGuideDatabase의 목록에 넣어야 게임에 나온다.
*/
#endregion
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
