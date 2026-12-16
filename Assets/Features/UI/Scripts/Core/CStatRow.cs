/// <summary>
/// 스탯 표의 한 줄 (항목, 왼쪽 값, 오른쪽 값). 값은 화면에 쓸 문자열로 이미 바꿔서 담는다.
/// 사용 방법
///  - 표를 여는 쪽이 채우고, 스탯 표 창(CStatTablePopup)이 그린다.
///    예: 강화 미리보기(현재 / 강화 후), 총기 비교(현재 총기 / 후보 총기), 최종 스탯(오른쪽 값만)
/// </summary>
public class CStatRow
{
    #region 필드
    public string label;
    public string left;
    public string right;
    #endregion

    #region 프로퍼티
    // 왼쪽과 오른쪽 값이 다른 줄 (오른쪽 값을 강조 색으로 표시). 오른쪽 값이 비어 있으면 강조하지 않음
    public bool IsChanged => !string.IsNullOrEmpty(right) && left != right;
    #endregion

    public CStatRow(string label, string left, string right)
    {
        this.label = label;
        this.left = left;
        this.right = right;
    }
}
