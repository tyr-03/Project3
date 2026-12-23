using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 스탯 표의 한 줄 화면 (항목 / 왼쪽 값 / 오른쪽 값). 값이 다른 줄은 오른쪽 값을 강조 색으로 칠한다.
/// 사용 방법
///  - UIStatRow 프리팹에 있다. CStatTablePopup이 Setup으로 채운다.
///  - 오른쪽 칸 배경과 화살표는 없어도 된다. (있으면 칸 색과 화살표 방향을 바꿈)
/// </summary>
public class CStatRowView : MonoBehaviour
{
    #region 상수
    // 화살표 그림은 오른쪽(>)을 본다. 위·아래는 돌려서 씀
    private const float ArrowUpAngle = 90f;
    private const float ArrowDownAngle = -90f;
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _label;
    [SerializeField] private TMP_Text _current;     // 왼쪽 값
    [SerializeField] private TMP_Text _after;       // 오른쪽 값

    [Header("오른쪽 칸 (없어도 됨)")]
    [SerializeField] private Image _afterCell;
    [SerializeField] private Image _arrow;
    [SerializeField] private Color _cellNormal = new Color(0.10f, 0.20f, 0.29f, 1f);
    [SerializeField] private Color _cellChanged = new Color(0.12f, 0.27f, 0.38f, 1f);
    [SerializeField] private Color _cellBetter = new Color(0.12f, 0.33f, 0.29f, 1f);
    [SerializeField] private Color _cellWorse = new Color(0.33f, 0.15f, 0.20f, 1f);
    [SerializeField] private Color _betterText = new Color(0.49f, 0.94f, 0.72f, 1f);
    [SerializeField] private Color _worseText = new Color(1f, 0.45f, 0.50f, 1f);
    [Tooltip("켜면 칸 색을 바꾸지 않고 값 앞에 ▲▼를 붙인다")]
    [SerializeField] private bool _arrowInText;
    #endregion

    #region 상수 (글자 화살표)
    private const string UpTextFormat = "<size=70%>▲</size>  {0}";
    private const string DownTextFormat = "<size=70%>▼</size>  {0}";
    #endregion

    /// <summary>
    /// 줄을 채운다.
    /// </summary>
    /// <param name="row">그릴 값</param>
    /// <param name="changedColor">값이 다를 때 오른쪽 글자 색</param>
    /// <param name="normalColor">값이 같을 때 글자 색</param>
    /// <param name="compare">두 대상 비교면 true (좋아짐 초록 ▲ / 나빠짐 빨강 ▼). 강화 미리보기면 false (바뀜만 하늘색 칸)</param>
    public void Setup(CStatRow row, Color changedColor, Color normalColor, bool compare = false)
    {
        _label.text = row.label;
        _current.text = row.left;
        _after.text = row.right;

        int trend = compare ? row.trend : 0;
        bool isChanged = compare ? trend != 0 : row.IsChanged;

        Color textColor = normalColor;
        Color cellColor = _cellNormal;

        if (trend > 0)
        {
            textColor = _betterText;
            cellColor = _cellBetter;
        }
        else if (trend < 0)
        {
            textColor = _worseText;
            cellColor = _cellWorse;
        }
        else if (isChanged)
        {
            textColor = changedColor;
            cellColor = _cellChanged;
        }

        _after.color = textColor;
        _after.fontStyle = isChanged ? FontStyles.Bold : FontStyles.Normal;

        // 칸 색은 그대로 두고 값 앞에 ▲▼
        // 강화 미리보기(비교 아님)는 바뀐 값이 오르는 값이라 ▲ 초록
        if (_arrowInText || compare)
        {
            // 최종 스탯(왼쪽 빈 칸)은 화살표 없음
            int shown = trend != 0 ? trend : (isChanged && !string.IsNullOrEmpty(row.left) ? 1 : 0);
            if (shown != 0)
            {
                _after.text = string.Format(shown > 0 ? UpTextFormat : DownTextFormat, row.right);
                _after.color = shown > 0 ? _betterText : _worseText;
            }
            if (_afterCell != null)
            {
                _afterCell.color = _cellNormal;
            }
            if (_arrow != null)
            {
                _arrow.gameObject.SetActive(false);
            }
            return;
        }

        if (_afterCell != null)
        {
            _afterCell.color = cellColor;
        }

        if (_arrow != null)
        {
            _arrow.gameObject.SetActive(isChanged);
            _arrow.color = textColor;
            float angle = trend > 0 ? ArrowUpAngle : trend < 0 ? ArrowDownAngle : 0f;
            _arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
        }
    }
}
