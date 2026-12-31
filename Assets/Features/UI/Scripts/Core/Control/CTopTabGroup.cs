using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
