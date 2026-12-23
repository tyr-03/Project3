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
- CKeyBindingPanel(이 클래스) : 위 셋을 묶어 화면을 만들고, 결과 문구를 보여 주는 "조립자"

- 패널이 꺼질 때 진행 중인 변경을 취소하고 변경값을 저장한다.
- "기본값 복원"은 확인 창에서 한 번 더 확인한 뒤 지금 탭(키보드·마우스 / 게임패드)만 되돌린다.
- 빈 "+" 칸은 입력 에셋에 경로가 빈 키로 들어 있다. 다른 칸처럼 골라 새 입력을 넣고, 저장·중복 검사·기본값 복원(다시 "+")도 같다.
  에셋에 그 장치 그룹의 키 자리가 아예 없는 칸만 바꿀 수 없다는 안내를 보여 준다. (항목을 새로 추가하면 에셋에 빈 키를 함께 넣는다)
- 키는 아이콘(CInputPromptIcon)으로 보여 주고, 취소 키 안내는 CInputPromptLabel("{Menu/Back} 취소")이 맡는다.
*/
#endregion
/// <summary>
/// 키 설정 화면. 한 줄에 주 조작키와 보조 조작키를 보여 주고, 버튼을 누르면 새 입력으로 바꾼다.
/// 사용 방법
///  - 공용 설정 화면(CSettingsMenu)이 Open() / Close()를 부른다. 화면의 뒤로 버튼은 OnBackRequested로 알린다.
///  - 보여 줄 항목은 인스펙터의 _items 목록에서 정한다. 바뀐 키는 CKeyBindingSettings가 저장한다.
/// </summary>
public class CKeyBindingPanel : MonoBehaviour
{
    #region 상수
    // 확인 창 문구 (\n 줄바꿈)
    private const string RestoreTitle = "입력 초기화";
    private const string RestoreKeyboardMessage = "키보드·마우스 입력을 <hl>모두 기본값</hl>으로 되돌릴까요?";
    private const string RestoreGamepadMessage = "게임패드 입력을 <hl>모두 기본값</hl>으로 되돌릴까요?";
    private const string RestoreText = "되돌리기";
    private const string CancelText = "취소";

    // 안내 줄에 쓰는 사용법 · 결과 문구
    private const string HintText = "변경할 칸을 선택한 뒤 새 입력을 누르세요.";
    private const string WaitingKeyboardText = "키보드에서 새 키를 누르세요.";
    private const string WaitingGamepadText = "게임패드에서 새 버튼을 누르세요.";
    private const string NoSlotText = "이 칸에는 입력을 넣을 수 없습니다.";
    private const string ChangedText = "입력을 변경했습니다.";
    private const string DuplicateText = "이미 사용 중인 입력입니다. 기존 입력을 유지했습니다.";
    private const string CanceledText = "입력 변경을 취소했습니다.";
    private const string RestoredText = "기본 입력으로 되돌렸습니다.";
    #endregion

    #region 인스펙터
    [Header("입력")]
    [SerializeField] private InputActionAsset _inputActions;
    // 인스펙터 순서대로 줄이 만들어짐
    [SerializeField] private List<CKeyBindingItem> _items = new List<CKeyBindingItem>();

    [Header("텍스트")]
    [SerializeField] private TMP_Text _hintLabel;       // 안내 줄 (사용법, 변경했습니다 등 결과)
    [SerializeField] private CInputPromptLabel _cancelPrompt;
    [SerializeField] private Color _hintColor = new Color(0.937f, 0.965f, 1.0f, 1f);       // #EFF6FF
    [SerializeField] private Color _warningColor = new Color(1.0f, 0.776f, 0.42f, 1f);     // #FFC66B

    [Header("버튼")]
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _keyboardTabButton;
    [SerializeField] private Button _gamepadTabButton;
    [SerializeField] private Button _restoreButton;

    [Header("탭 선택 표시")]
    [SerializeField] private GameObject _keyboardTabMark;
    [SerializeField] private GameObject _gamepadTabMark;

    [Header("목록")]
    [SerializeField] private RectTransform _rowsContent;    // 줄들이 들어갈 부모 (스크롤 Content)
    [SerializeField] private CKeyBindingRow _rowPrefab;

    [Header("확인 창")]
    [SerializeField] private CConfirmDialog _confirmDialog;
    #endregion

    #region 내부 변수
    private readonly CKeyRebinder _rebinder = new CKeyRebinder();
    private readonly List<CKeyBindingRow> _rows = new List<CKeyBindingRow>();   // 만들어 둔 줄들 (재사용)
    private string _group = CKeyBindingSettings.KeyboardGroup;                    // 지금 보고 있는 탭
    #endregion

    #region 이벤트
    public event Action OnBackRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_inputActions == null || _hintLabel == null || _cancelPrompt == null || _backButton == null
            || _keyboardTabButton == null || _gamepadTabButton == null || _restoreButton == null
            || _keyboardTabMark == null || _gamepadTabMark == null || _rowsContent == null || _rowPrefab == null
            || _confirmDialog == null)
        {
            Debug.LogError("[CKeyBindingPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _backButton.onClick.AddListener(OnClickBack);
        _keyboardTabButton.onClick.AddListener(OnClickKeyboardTab);
        _gamepadTabButton.onClick.AddListener(OnClickGamepadTab);
        _restoreButton.onClick.AddListener(OnClickRestore);
        // 패널이 만든 객체라 한 번만 구독
        _rebinder.OnFinished += HandleRebindFinished;
        #endregion
    }

    private void OnEnable()
    {
        // 열 때마다 안내 줄을 사용법으로 되돌리고 마지막 탭을 다시 그림
        ShowGroup(_group);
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

    private void OnClickBack()
    {
        OnBackRequested?.Invoke();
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
        _confirmDialog.SetStyle(RestoreTitle, EConfirmTone.Caution).Open(message, RestoreText, CancelText, RestoreDefaults, null);
    }

    /// <summary>
    /// 지금 탭의 키를 모두 기본값으로 되돌리고 목록을 다시 그린다.
    /// </summary>
    private void RestoreDefaults()
    {
        CKeyBindingSettings.ResetGroup(_inputActions, _group);
        RefreshRows();
        SetMessage(RestoredText, false);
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
        _keyboardTabMark.SetActive(!isGamepad);
        _gamepadTabMark.SetActive(isGamepad);

        // 키 변경 중 취소 키는 탭의 장치를 따르므로 안내 아이콘도 맞춤
        _cancelPrompt.SetGroup(group);

        RefreshRows();
    }

    // 목록을 다시 채움
    private void RefreshRows()
    {
        SetMessage(HintText, false);

        // 줄은 처음 한 번만 만들고 재사용 (새로 만들면 선택이 사라짐)
        while (_rows.Count < _items.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowsContent));
        }

        for (int i = 0; i < _items.Count; i++)
        {
            SetupRow(_rows[i], _items[i]);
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
        // 에셋에 키 자리가 없는 칸도 고를 수 있게 둔다. 누르면 넣을 수 없다는 안내
        Action onMainClick = OnNoSlotClicked;
        Action onSubClick = OnNoSlotClicked;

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

        SetMessage(_group == CKeyBindingSettings.GamepadGroup ? WaitingGamepadText : WaitingKeyboardText, false);
        row.SetWaiting(slot);
        _rebinder.Begin(_inputActions, action, bindingIndex, _group);
    }

    /// <summary>
    /// 키 바꾸기가 끝나면 결과 문구를 보여 주고 목록을 다시 그린다. (CKeyRebinder.OnFinished)
    /// </summary>
    private void HandleRebindFinished(ERebindResult result)
    {
        // 목록을 먼저 다시 그린 뒤(안내 줄이 사용법으로 돌아감) 결과 문구를 씀
        RefreshRows();

        switch (result)
        {
            case ERebindResult.Changed:
                SetMessage(ChangedText, false);
                break;

            case ERebindResult.Duplicate:
                SetMessage(DuplicateText, true);
                break;

            default:
                SetMessage(CanceledText, false);
                break;
        }
    }

    private void OnNoSlotClicked()
    {
        SetMessage(NoSlotText, false);
    }

    /// <summary>
    /// 안내 줄에 사용법·결과를 쓴다. 경고(이미 사용 중)는 금색.
    /// </summary>
    private void SetMessage(string text, bool isWarning)
    {
        _hintLabel.text = text;
        _hintLabel.color = isWarning ? _warningColor : _hintColor;
    }
}