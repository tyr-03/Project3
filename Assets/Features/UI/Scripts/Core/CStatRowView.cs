using TMPro;
using UnityEngine;

/// <summary>
/// 스탯 표의 한 줄 화면 (항목 / 왼쪽 값 / 오른쪽 값). 값이 다른 줄은 오른쪽 값을 강조 색으로 칠한다.
/// 사용 방법
///  - UIStatRow 프리팹에 있다. CStatTablePopup이 Setup으로 채운다.
/// </summary>
public class CStatRowView : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private TMP_Text _label;
    [SerializeField] private TMP_Text _current;     // 왼쪽 값
    [SerializeField] private TMP_Text _after;       // 오른쪽 값
    #endregion

    /// <summary>
    /// 줄을 채운다.
    /// </summary>
    /// <param name="row">그릴 값</param>
    /// <param name="changedColor">값이 다를 때 오른쪽 글자 색</param>
    /// <param name="normalColor">값이 같을 때 글자 색</param>
    public void Setup(CStatRow row, Color changedColor, Color normalColor)
    {
        _label.text = row.label;
        _current.text = row.left;
        _after.text = row.right;

        _after.color = row.IsChanged ? changedColor : normalColor;
        _after.fontStyle = row.IsChanged ? FontStyles.Bold : FontStyles.Normal;
    }
}
