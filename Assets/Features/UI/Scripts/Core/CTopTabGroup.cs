using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
화면 위쪽에서 구역, 탭, 종류를 나란히 놓고 고르는 버튼 묶음이다. (연구실 / 무기고, 알파 / 편성 / 강화, 동료 / 총기)
지금 보고 있는 이름을 고른 칸 색으로 보여 주고, 다른 이름을 누르면 번호를 알린다.
- 무엇을 바꿀지는 화면이 정한다. 화면이 바꾼 뒤 SetCurrent로 표시를 맞춘다.
- 왼쪽 칸의 키 아이콘은 표시만 한다. 단축키 입력은 화면이 받는다.
- 버튼은 방향 이동으로 고르지 않는다(Navigation None). 마우스와 단축키로 바꾼다.
*/
#endregion
/// <summary>
/// 화면 위쪽의 탭 버튼 묶음 (왼쪽 키 아이콘 + 나란한 이름)
/// 사용 방법
///  - UITopTabs2, UITopTabs3 프리팹을 화면에 놓고 화면 스크립트에 연결한다. 숫자는 탭 개수다.
///  - 화면은 SetName으로 이름을 정하고, OnSelected를 구독해 내용을 바꾼 뒤 SetCurrent를 부른다.
/// </summary>
public class CTopTabGroup : MonoBehaviour
{
    #region 인스펙터
    [Tooltip("왼쪽부터 차례대로")]
    [SerializeField] private Button[] _buttons;
    [SerializeField] private CUICellView[] _cells;
    [SerializeField] private TMP_Text[] _labels;
    #endregion

    #region 이벤트
    // 지금 보고 있지 않은 탭을 눌렀을 때 (왼쪽부터 0)
    public event Action<int> OnSelected;
    #endregion

    #region 내부 변수
    private int _current;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_buttons == null || _cells == null || _labels == null
            || _buttons.Length != _cells.Length || _buttons.Length != _labels.Length)
        {
            Debug.LogError("[TopTabGroup] 버튼, 칸, 글자의 개수가 다르거나 연결되지 않았습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        for (int i = 0; i < _buttons.Length; i++)
        {
            int index = i;
            _buttons[i].onClick.AddListener(() => OnClickTab(index));
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 탭 하나의 이름을 정한다.
    /// </summary>
    public void SetName(int index, string text)
    {
        _labels[index].text = text;
    }

    /// <summary>
    /// 지금 보고 있는 탭을 표시한다.
    /// </summary>
    public void SetCurrent(int index)
    {
        _current = index;

        for (int i = 0; i < _cells.Length; i++)
        {
            _cells[i].SetSelected(i == index);
        }
    }

    private void OnClickTab(int index)
    {
        if (index != _current)
        {
            OnSelected?.Invoke(index);
        }
    }
}
