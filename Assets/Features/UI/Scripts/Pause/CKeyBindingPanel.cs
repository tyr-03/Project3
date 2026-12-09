using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 키 설정 화면. 한 줄에 주 조작키와 보조 조작키를 보여 주고, 버튼을 누르면 새 입력으로 바꾼다.
/// - 보여 줄 항목은 인스펙터의 _items 목록에서 정한다.
/// - 실제 키 변경은 CKeyRebinder가 맡고, 이 클래스는 목록 표시와 결과 문구만 담당한다.
/// - 패널이 꺼질 때 진행 중인 변경을 취소하고 변경값을 저장한다.
/// </summary>
public class CKeyBindingPanel : MonoBehaviour
{
    #region 상수
    private const string EmptyKeyText = "-";
    #endregion

    #region 인스펙터
    [Header("입력")]
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private List<CKeyBindingItem> _items = new List<CKeyBindingItem>();

    [Header("텍스트")]
    [SerializeField] private TMP_Text _hintLabel;
    [SerializeField] private TMP_Text _statusLabel;

    [Header("버튼")]
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _keyboardTabButton;
    [SerializeField] private Button _gamepadTabButton;
    [SerializeField] private Button _restoreButton;

    [Header("탭 선택 표시")]
    [SerializeField] private GameObject _keyboardTabMark;
    [SerializeField] private GameObject _gamepadTabMark;

    [Header("목록")]
    [SerializeField] private RectTransform _rowsContent;
    [SerializeField] private CKeyBindingRow _rowPrefab;
    #endregion

    #region 내부 변수
    private readonly CKeyRebinder _rebinder = new CKeyRebinder();
    private readonly List<CKeyBindingRow> _rows = new List<CKeyBindingRow>();
    private string _group = CKeyBindingSettings.KeyboardGroup;
    #endregion

    #region 이벤트
    public event Action OnBackRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_inputActions == null || _hintLabel == null || _statusLabel == null || _backButton == null
            || _keyboardTabButton == null || _gamepadTabButton == null || _restoreButton == null
            || _keyboardTabMark == null || _gamepadTabMark == null || _rowsContent == null || _rowPrefab == null)
        {
            Debug.LogError("[CKeyBindingPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _backButton.onClick.AddListener(OnBackClicked);
        _keyboardTabButton.onClick.AddListener(OnKeyboardTabClicked);
        _gamepadTabButton.onClick.AddListener(OnGamepadTabClicked);
        _restoreButton.onClick.AddListener(OnRestoreClicked);
        _rebinder.OnFinished += OnRebindFinished;
        #endregion
    }

    private void OnEnable()
    {
        _statusLabel.text = string.Empty;
        ShowGroup(_group);
    }

    private void OnDisable()
    {
        // 진행 중인 변경을 먼저 취소해야 액션과 메뉴 입력이 다시 켜진다.
        _rebinder.Cancel();

        CKeyBindingSettings.Save(_inputActions);
    }
    #endregion

    public void Open()
    {
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void OnBackClicked()
    {
        OnBackRequested?.Invoke();
    }

    private void OnKeyboardTabClicked()
    {
        ShowGroup(CKeyBindingSettings.KeyboardGroup);
    }

    private void OnGamepadTabClicked()
    {
        ShowGroup(CKeyBindingSettings.GamepadGroup);
    }

    private void OnRestoreClicked()
    {
        if (_rebinder.IsRunning)
        {
            return;
        }

        CKeyBindingSettings.ResetGroup(_inputActions, _group);
        RefreshRows();
        _statusLabel.text = "기본 입력으로 되돌렸습니다.";
    }

    // 장치 그룹(키보드·마우스 / 게임패드) 탭을 바꾼다.
    private void ShowGroup(string group)
    {
        if (_rebinder.IsRunning)
        {
            return;
        }

        _group = group;

        bool isGamepad = group == CKeyBindingSettings.GamepadGroup;
        _keyboardTabMark.SetActive(!isGamepad);
        _gamepadTabMark.SetActive(isGamepad);

        RefreshRows();
    }

    // 목록과 안내 문구를 다시 채운다. 뒤로가기 키가 바뀔 수 있으므로 안내 문구도 함께 갱신한다.
    private void RefreshRows()
    {
        _hintLabel.text = "왼쪽은 주 조작키, 오른쪽은 보조 조작키입니다. 버튼을 누른 뒤 새 입력을 눌러 주세요. ("
            + GetBackKeyText() + ": 취소)";

        // 줄은 처음 한 번만 만들고 다시 사용한다.
        while (_rows.Count < _items.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowsContent));
        }

        for (int i = 0; i < _items.Count; i++)
        {
            SetupRow(_rows[i], _items[i]);
        }
    }

    private void SetupRow(CKeyBindingRow row, CKeyBindingItem item)
    {
        InputAction action = _inputActions.FindAction(item.ActionName);
        List<int> indexes = CKeyBindingSettings.FindBindingIndexes(action, item.PartName, _group);

        string mainText = EmptyKeyText;
        string subText = EmptyKeyText;
        Action onMainClick = null;
        Action onSubClick = null;

        if (indexes.Count > 0)
        {
            int mainIndex = indexes[0];
            mainText = GetKeyText(action, mainIndex);
            onMainClick = () => StartRebind(action, mainIndex);
        }

        if (indexes.Count > 1)
        {
            int subIndex = indexes[1];
            subText = GetKeyText(action, subIndex);
            onSubClick = () => StartRebind(action, subIndex);
        }

        row.name = item.Title;
        row.Setup(item.Title, mainText, subText, onMainClick, onSubClick);
    }

    private void StartRebind(InputAction action, int bindingIndex)
    {
        if (_rebinder.IsRunning)
        {
            return;
        }

        _statusLabel.text = "새 입력을 기다리는 중입니다. (" + GetBackKeyText() + ": 취소)";
        _rebinder.Begin(_inputActions, action, bindingIndex, _group);
    }

    private void OnRebindFinished(ERebindResult result)
    {
        switch (result)
        {
            case ERebindResult.Changed:
                _statusLabel.text = "입력을 변경했습니다.";
                break;
            case ERebindResult.Duplicate:
                _statusLabel.text = "이미 사용 중인 입력입니다. 기존 입력을 유지했습니다.";
                break;
            default:
                _statusLabel.text = "입력 변경을 취소했습니다.";
                break;
        }

        RefreshRows();
    }

    private string GetKeyText(InputAction action, int bindingIndex)
    {
        // 길게 누르기(Hold) 같은 인터랙션 이름은 빼고 키 이름만 보여 준다. (항목 이름에 "(길게)"로 표시)
        string text = action.GetBindingDisplayString(bindingIndex, InputBinding.DisplayStringOptions.DontIncludeInteractions);
        return string.IsNullOrEmpty(text) ? EmptyKeyText : text;
    }

    private string GetBackKeyText()
    {
        string text = CKeyBindingSettings.GetBackKeyText(_inputActions, _group);
        return string.IsNullOrEmpty(text) ? EmptyKeyText : text;
    }
}
