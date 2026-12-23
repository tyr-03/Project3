using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[키 설정 칸의 모양]
- 키가 있는 칸: 키 아이콘
- 빈 칸: 어두운 칸 + 얇은 테두리 + "+" (_mainEmpty / _subEmpty). 고르면 어두운 바탕을 숨겨 고른 칸 색이 보이게 한다.
- 입력 대기 칸: 하늘색 칸 + "입력 대기 중" (_mainWaiting / _subWaiting). CKeyBindingPanel이 SetWaiting으로 켠다.
*/
#endregion
/// <summary>
/// 키 설정 목록의 한 줄 (항목 이름 + 주 조작키 버튼 + 보조 조작키 버튼). 모양은 프리팹 UIKeyBindingRow에서 정한다.
/// 사용 방법
///  - CKeyBindingPanel이 Setup(이름, 액션, 주 번호, 보조 번호, 주 클릭 시 함수, 보조 클릭 시 함수)으로 채운다.
///  - 키 변경을 기다리는 동안 SetWaiting(0 = 주, 1 = 보조)으로 대기 칸을 켠다.
/// </summary>
public class CKeyBindingRow : MonoBehaviour
{
    #region 상수
    public const int MainSlot = 0;
    public const int SubSlot = 1;
    public const int NoSlot = -1;
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private Button _mainButton;
    [SerializeField] private CInputPromptIcon _mainIcon;
    [SerializeField] private Button _subButton;
    [SerializeField] private CInputPromptIcon _subIcon;

    [Header("빈 칸·입력 대기 (없어도 됨)")]
    [SerializeField] private GameObject _mainEmpty;
    [SerializeField] private GameObject _subEmpty;
    [SerializeField] private GameObject _mainWaiting;
    [SerializeField] private GameObject _subWaiting;
    #endregion

    #region 내부 변수
    private bool _isMainEmpty;
    private bool _isSubEmpty;
    private Graphic _mainEmptyFill;
    private Graphic _subEmptyFill;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_titleLabel == null || _mainButton == null || _mainIcon == null || _subButton == null || _subIcon == null)
        {
            Debug.LogError("[KeyBindingRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _mainEmptyFill = _mainEmpty != null ? _mainEmpty.GetComponent<Graphic>() : null;
        _subEmptyFill = _subEmpty != null ? _subEmpty.GetComponent<Graphic>() : null;
    }

    private void LateUpdate()
    {
        // 고른 빈 칸은 어두운 바탕을 숨겨 버튼의 고른 색이 보이게
        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        SetFillVisible(_mainEmptyFill, current != _mainButton.gameObject);
        SetFillVisible(_subEmptyFill, current != _subButton.gameObject);
    }
    #endregion

    /// <summary>
    /// 바인딩 번호가 -1이면 키가 없는 빈 칸이다. 클릭 함수가 null이면 바꿀 수 없는 칸이므로 버튼을 막는다.
    /// </summary>
    /// <param name="title">항목 이름 (예: 스킬 1)</param>
    /// <param name="action">이 줄이 보여 줄 액션</param>
    /// <param name="mainIndex">주 조작키 바인딩 번호 (없으면 -1)</param>
    /// <param name="subIndex">보조 조작키 바인딩 번호 (없으면 -1)</param>
    /// <param name="onMainClick">주 조작키 버튼을 눌렀을 때 할 일 (없으면 null)</param>
    /// <param name="onSubClick">보조 조작키 버튼을 눌렀을 때 할 일 (없으면 null)</param>
    public void Setup(string title, InputAction action, int mainIndex, int subIndex, Action onMainClick, Action onSubClick)
    {
        _titleLabel.text = title;
        _mainIcon.ShowBinding(action, mainIndex);
        _subIcon.ShowBinding(action, subIndex);

        // 바인딩이 없거나, 자리만 있고 키가 비어 있으면 빈 칸
        _isMainEmpty = IsEmptyBinding(action, mainIndex);
        _isSubEmpty = IsEmptyBinding(action, subIndex);
        SetEmpty(_mainEmpty, _mainIcon, _isMainEmpty);
        SetEmpty(_subEmpty, _subIcon, _isSubEmpty);
        SetWaiting(NoSlot);

        /*
        줄을 재사용하므로 이전에 등록한 동작을 먼저 지움
        */
        _mainButton.interactable = onMainClick != null;
        _mainButton.onClick.RemoveAllListeners();
        _mainButton.onClick.AddListener(() => onMainClick?.Invoke());

        _subButton.interactable = onSubClick != null;
        _subButton.onClick.RemoveAllListeners();
        _subButton.onClick.AddListener(() => onSubClick?.Invoke());
    }

    /// <summary>
    /// 입력 대기 칸을 켠다. (MainSlot / SubSlot, 끄려면 NoSlot)
    /// </summary>
    public void SetWaiting(int slot)
    {
        bool isMain = slot == MainSlot;
        bool isSub = slot == SubSlot;

        if (_mainWaiting != null)
        {
            _mainWaiting.SetActive(isMain);
        }

        if (_subWaiting != null)
        {
            _subWaiting.SetActive(isSub);
        }

        // 대기 중인 칸은 키 아이콘·"+" 대신 "입력 대기 중"
        _mainIcon.gameObject.SetActive(!isMain && !_isMainEmpty);
        _subIcon.gameObject.SetActive(!isSub && !_isSubEmpty);

        if (_mainEmpty != null)
        {
            _mainEmpty.SetActive(_isMainEmpty && !isMain);
        }

        if (_subEmpty != null)
        {
            _subEmpty.SetActive(_isSubEmpty && !isSub);
        }
    }

    private static bool IsEmptyBinding(InputAction action, int index)
    {
        return action == null || index < 0 || index >= action.bindings.Count || string.IsNullOrEmpty(action.bindings[index].effectivePath);
    }

    private static void SetEmpty(GameObject emptyLook, CInputPromptIcon icon, bool isEmpty)
    {
        if (emptyLook != null)
        {
            emptyLook.SetActive(isEmpty);
        }

        icon.gameObject.SetActive(!isEmpty);
    }

    private static void SetFillVisible(Graphic fill, bool visible)
    {
        if (fill != null && fill.enabled != visible)
        {
            fill.enabled = visible;
        }
    }
}
