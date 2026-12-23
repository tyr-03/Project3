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
    public int trend;       // 두 대상 비교: 오른쪽이 크면 1, 작으면 -1, 같거나 비교하지 않으면 0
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

    /// <summary>
    /// 두 대상을 비교하는 줄. 화면 글자가 같으면(반올림) 같은 것으로 본다.
    /// </summary>
    /// <param name="difference">오른쪽 값 - 왼쪽 값 (글자로 바꾸기 전 숫자)</param>
    public CStatRow(string label, string left, string right, float difference) : this(label, left, right)
    {
        if (left == right)
        {
            return;
        }

        if (difference > 0f)
        {
            trend = 1;
        }
        else if (difference < 0f)
        {
            trend = -1;
        }
    }
}
