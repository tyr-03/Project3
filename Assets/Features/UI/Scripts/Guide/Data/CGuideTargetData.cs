using UnityEngine;

/// <summary>
/// 안내가 가리키는 버튼이나 구역의 이름표
/// 사용 방법
///  - 에셋을 만들어 화면의 CGuideTarget과 안내의 조건, 단계에 같은 것을 연결한다. 값은 없고 같은 에셋인지로 짝을 찾는다.
/// </summary>
[CreateAssetMenu(fileName = "Target_", menuName = "UI/Guide/Target")]
public class CGuideTargetData : ScriptableObject
{
    #region 인스펙터
    [Tooltip("어느 화면의 무엇인지 적어 두는 메모. 게임에는 나오지 않는다")]
    [SerializeField, TextArea(1, 3)] private string _memo;
    #endregion

    #region 프로퍼티
    public string Memo => _memo;
    #endregion
}
