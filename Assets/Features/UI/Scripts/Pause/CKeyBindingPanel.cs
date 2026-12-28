using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[역할 나눔]
- CKeyBindingSettings : 저장·불러오기·중복 검사 같은 "규칙" (static)
- CKeyRebinder        : 키 하나를 실제로 바꾸는 "작업"
- CKeyBindingRow      : 목록 한 줄의 "모양"
- CKeyBindingPanel(이 클래스) : 위 셋을 묶어 화면을 만드는 "조립자"

- 패널이 꺼질 때 진행 중인 변경을 취소하고 변경값을 저장한다.
- "기본값 복원"은 확인 창에서 한 번 더 확인한 뒤 지금 탭(키보드·마우스 / 게임패드)만 되돌린다.
- 빈 "-" 칸은 입력 에셋에 경로가 빈 키로 들어 있다. 다른 칸처럼 골라 새 입력을 넣고, 저장·중복 검사·기본값 복원(다시 "-")도 같다.
  에셋에 그 장치 그룹의 키 자리가 아예 없는 칸만 바꿀 수 없다. (항목을 새로 추가하면 에셋에 빈 키를 함께 넣는다)
- 열 때는 마지막으로 쓴 장치의 탭을 보여 준다. 열려 있는 동안 장치가 바뀌어도 탭은 그대로 둔다.
- 방향 입력 이동은 줄 순서대로 직접 정한다. 자동 이동에 맡기면 왼쪽 메뉴 열로 빠질 수 있다.
- 결과는 글자 대신 칸으로 보여 준다. 새 입력을 기다리는 칸은 깜빡이고, 넣을 수 없는 입력이면 붉게 표시한다. (CKeyBindingRow)
*/
#endregion
/// <summary>
/// 키 설정 화면. 한 줄에 주 조작키와 보조 조작키를 보여 주고, 버튼을 누르면 새 입력으로 바꾼다.
/// 사용 방법
///  - 공용 설정 화면(CSettingsMenu)이 Open() / Close()를 부른다. 뒤로가기도 CSettingsMenu가 맡는다.
///  - 보여 줄 항목은 인스펙터의 _items 목록에서 정한다. 바뀐 키는 CKeyBindingSettings가 저장한다.
/// </summary>
public class CKeyBindingPanel : MonoBehaviour
{
    #region 상수
    // 확인 창 문구 (\n 줄바꿈)
    private const string RestoreTitle = "입력 초기화";
    private const string RestoreKeyboardMessage = "키보드·마우스 입력을 모두 기본값으로 되돌릴까요?";
    private const string RestoreGamepadMessage = "게임패드 입력을 모두 기본값으로 되돌릴까요?";
    private const string RestoreText = "되돌리기";
    private const string CancelText = "취소";
    #endregion

    #region 인스펙터
    [Header("입력")]
    [SerializeField] private InputActionAsset _inputActions;
    // 인스펙터 순서대로 줄이 만들어짐
    [SerializeField] private List<CKeyBindingItem> _items = new List<CKeyBindingItem>();

    [Header("버튼")]
    [SerializeField] private Button _keyboardTabButton;
    [SerializeField] private Button _gamepadTabButton;
    [SerializeField] private Button _restoreButton;

    [Header("탭 선택 표시")]
    [SerializeField] private CUIRowStateView _keyboardTabView;
    [SerializeField] private CUIRowStateView _gamepadTabView;
    [SerializeField] private CSelectOnEnable _firstSelect;      // 열 때 처음 고를 탭을 정함

    [Header("목록")]
    [SerializeField] private RectTransform _rowsContent;    // 줄들이 들어갈 부모 (스크롤 Content)
    [SerializeField] private CKeyBindingRow _rowPrefab;

    [Header("확인 창")]
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private Sprite _restoreIcon;
    [SerializeField] private Sprite _cancelIcon;
    #endregion

    #region 내부 변수
    private readonly CKeyRebinder _rebinder = new CKeyRebinder();
    private readonly List<CKeyBindingRow> _rows = new List<CKeyBindingRow>();   // 만들어 둔 줄들 (재사용)
    private string _group = CKeyBindingSettings.KeyboardGroup;                    // 지금 보고 있는 탭
    private CKeyBindingRow _rebindRow;      // 새 입력을 기다리는 줄
    private int _rebindSlot;                // 그 줄의 칸 (주 / 보조)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_inputActions == null
            || _keyboardTabButton == null || _gamepadTabButton == null || _restoreButton == null
            || _keyboardTabView == null || _gamepadTabView == null || _firstSelect == null || _rowsContent == null || _rowPrefab == null
            || _confirmDialog == null || _restoreIcon == null || _cancelIcon == null)
        {
            Debug.LogError("[CKeyBindingPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _keyboardTabButton.onClick.AddListener(OnClickKeyboardTab);
        _gamepadTabButton.onClick.AddListener(OnClickGamepadTab);
        _restoreButton.onClick.AddListener(OnClickRestore);
        // 패널이 만든 객체라 한 번만 구독
        _rebinder.OnFinished += HandleRebindFinished;
        #endregion
    }

    private void OnEnable()
    {
        // 마지막으로 쓴 장치의 탭을 보여 주고 그 탭 버튼부터 고름
        bool isKeyboard = CInputDeviceWatcher.IsKeyboard;
        _firstSelect.SetFirst(isKeyboard ? _keyboardTabButton : _gamepadTabButton);
        ShowGroup(isKeyboard ? CKeyBindingSettings.KeyboardGroup : CKeyBindingSettings.GamepadGroup);
    }

    private void OnDisable()
    {
        // 진행 중인 변경을 먼저 취소해야 액션과 메뉴 입력이 다시 켜짐
        _rebinder.Cancel();

        CKeyBindingSettings.Save(_inputActions);
    }
    #endregion

    public void Open()
    {
        gameObject.SetActive(true);
    }

    /// <summary>패널을 닫는다. (OnDisable에서 저장)</summary>
    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void OnClickKeyboardTab()
    {
        ShowGroup(CKeyBindingSettings.KeyboardGroup);
    }

    private void OnClickGamepadTab()
    {
        ShowGroup(CKeyBindingSettings.GamepadGroup);
    }

    /// <summary>
    /// 기본값 복원 버튼. 확인 창을 먼저 띄운다.
    /// </summary>
    private void OnClickRestore()
    {
        // 새 입력을 기다리는 중에는 무시
        if (_rebinder.IsRunning)
        {
            return;
        }

        bool isGamepad = _group == CKeyBindingSettings.GamepadGroup;
        string message = isGamepad ? RestoreGamepadMessage : RestoreKeyboardMessage;

        // 처음 선택은 취소 쪽 (실수 방지)
        // 바꾼 키가 모두 사라지므로 주의 색조
        _confirmDialog.SetStyle(RestoreTitle, EConfirmTone.Caution).SetIcons(_restoreIcon, _cancelIcon)
            .Open(message, RestoreText, CancelText, RestoreDefaults, null);
    }

    /// <summary>
    /// 지금 탭의 키를 모두 기본값으로 되돌리고 목록을 다시 그린다.
    /// </summary>
    private void RestoreDefaults()
    {
        CKeyBindingSettings.ResetGroup(_inputActions, _group);
        RefreshRows();
    }

    // 장치 그룹 탭 변경
    private void ShowGroup(string group)
    {
        if (_rebinder.IsRunning)
        {
            return;
        }

        _group = group;

        // 선택된 탭만 표시
        bool isGamepad = group == CKeyBindingSettings.GamepadGroup;
        _keyboardTabView.SetNotice(!isGamepad);
        _gamepadTabView.SetNotice(isGamepad);

        RefreshRows();
    }

    // 목록을 다시 채움
    private void RefreshRows()
    {
        // 줄은 처음 한 번만 만들고 재사용 (새로 만들면 선택이 사라짐)
        while (_rows.Count < _items.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowsContent));
        }

        for (int i = 0; i < _items.Count; i++)
        {
            SetupRow(_rows[i], _items[i]);
        }

        RefreshNavigation();
    }

    // 방향 입력 이동: 탭 · 되돌리기 → 첫 줄 → 아래 줄. 주·보조 칸은 좌우로 오감
    private void RefreshNavigation()
    {
        if (_rows.Count == 0)
        {
            return;
        }

        CKeyBindingRow first = _rows[0];
        _keyboardTabButton.navigation = CUINavigation.Make(null, first.MainButton, null, _gamepadTabButton);
        _gamepadTabButton.navigation = CUINavigation.Make(null, first.MainButton, _keyboardTabButton, _restoreButton);
        _restoreButton.navigation = CUINavigation.Make(null, first.SubButton, _gamepadTabButton, null);

        for (int i = 0; i < _rows.Count; i++)
        {
            CKeyBindingRow row = _rows[i];
            Selectable upMain = i > 0 ? _rows[i - 1].MainButton : _keyboardTabButton;
            Selectable upSub = i > 0 ? _rows[i - 1].SubButton : _restoreButton;
            Selectable downMain = i < _rows.Count - 1 ? _rows[i + 1].MainButton : null;
            Selectable downSub = i < _rows.Count - 1 ? _rows[i + 1].SubButton : null;

            row.MainButton.navigation = CUINavigation.Make(upMain, downMain, null, row.SubButton);
            row.SubButton.navigation = CUINavigation.Make(upSub, downSub, row.MainButton, null);
        }
    }

    /// <summary>
    /// 항목 하나의 액션과 지금 탭의 바인딩 번호를 찾아 줄에 채운다.
    /// </summary>
    private void SetupRow(CKeyBindingRow row, CKeyBindingItem item)
    {
        InputAction action = _inputActions.FindAction(item.ActionName);
        // [0] = 주 조작키, [1] = 보조 조작키
        List<int> indexes = CKeyBindingSettings.FindBindingIndexes(action, item.PartName, _group);

        // 키가 없는 칸은 -1
        int mainIndex = -1;
        int subIndex = -1;
        // 에셋에 키 자리가 없는 칸도 고를 수 있게 둔다. 누르면 붉게 표시
        Action onMainClick = () => row.ShowRejected(CKeyBindingRow.MainSlot);
        Action onSubClick = () => row.ShowRejected(CKeyBindingRow.SubSlot);

        if (indexes.Count > 0)
        {
            mainIndex = indexes[0];
            onMainClick = () => StartRebind(row, CKeyBindingRow.MainSlot, action, mainIndex);
        }

        if (indexes.Count > 1)
        {
            subIndex = indexes[1];
            onSubClick = () => StartRebind(row, CKeyBindingRow.SubSlot, action, subIndex);
        }

        // Hierarchy에서 알아보기 쉽게 이름 변경
        row.name = item.Title;
        row.Setup(item.Title, action, mainIndex, subIndex, onMainClick, onSubClick);
    }

    /// <summary>
    /// 키 바꾸기를 시작한다. (줄의 버튼 클릭)
    /// </summary>
    private void StartRebind(CKeyBindingRow row, int slot, InputAction action, int bindingIndex)
    {
        if (_rebinder.IsRunning)
        {
            return;
        }

        _rebindRow = row;
        _rebindSlot = slot;
        row.SetWaiting(slot);
        _rebinder.Begin(_inputActions, action, bindingIndex, _group);
    }

    /// <summary>
    /// 키 바꾸기가 끝나면 목록을 다시 그린다. 이미 쓰는 입력이면 그 칸을 붉게 표시한다. (CKeyRebinder.OnFinished)
    /// </summary>
    private void HandleRebindFinished(ERebindResult result)
    {
        RefreshRows();

        if (result == ERebindResult.Duplicate)
        {
            _rebindRow.ShowRejected(_rebindSlot);
        }
    }
}
