using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 왼쪽 메뉴 열. 지금 들어간 줄을 표시하고, 뒤로가기 때 그 줄로 선택을 되돌린다. (전투 메뉴, 캠프, 타이틀 설정에서 같이 사용)
/// 사용 방법
///  - 열 루트에 붙이고 _rows에 버튼과 줄 표시(CUIRowStateView)를 연결한다.
///  - 화면을 열 때 SetCurrent(누른 버튼), 메뉴로 돌아올 때 SetCurrent(null), 뒤로가기 때 StepBack()을 부른다.
/// </summary>
public class CMenuColumn : MonoBehaviour
{
    [Serializable]
    private struct MenuRow
    {
        public Button button;
        public CUIRowStateView view;
    }

    #region 인스펙터
    [SerializeField] private MenuRow[] _rows;
    #endregion

    #region 내부 변수
    private Button _current;    // 지금 들어간 줄 (없으면 null)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        for (int i = 0; i < _rows.Length; i++)
        {
            if (_rows[i].button == null || _rows[i].view == null)
            {
                Debug.LogError("[MenuColumn] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
                enabled = false;
                return;
            }
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 들어간 줄을 정한다. 메뉴로 돌아오면 null.
    /// </summary>
    public void SetCurrent(Button button)
    {
        _current = button;

        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].view.SetNotice(button != null && _rows[i].button == button);
        }
    }

    /// <summary>
    /// 뒤로가기 한 단계. 항목을 고르고 있었으면 들어간 줄로 선택을 옮기고 true. 화면을 닫을 차례면 false.
    /// </summary>
    public bool StepBack()
    {
        CMenuInputHandler input = CMenuInputHandler.Instance;

        if (input != null && input.IsMouseBack)
        {
            return false;
        }

        return SelectCurrent();
    }

    /// <summary>
    /// 선택이 열 밖에 있으면 들어간 줄로 옮기고 true. 이미 열 안이거나 들어간 줄이 없으면 false.
    /// </summary>
    public bool SelectCurrent()
    {
        if (_current == null || EventSystem.current == null)
        {
            return false;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;

        if (selected != null && selected.transform.IsChildOf(transform))
        {
            return false;
        }

        _current.Select();
        return true;
    }
}
