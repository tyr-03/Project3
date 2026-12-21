using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[펼쳐지는 목록 (드롭다운)]
버튼을 누르면 아래로 항목 목록이 펼쳐지고, 하나를 고르면 닫히면서 고른 번호를 알린다. (정렬 기준, 나중에 해상도 등)
Unity 기본 드롭다운(TMP_Dropdown)은 우리 뒤로가기(CBackKeyStack)와 선택 복구(CSelectOnNavigate)를 몰라서,
공용 버튼(UIButton)으로 같은 동작을 직접 만들었다.

- 열리면 뒤로가기 목록에 올라간다. 그래서 뒤로가기는 목록부터 닫고, 화면 단축키(맨 위 창일 때만 반응)도 열린 동안 막힌다.
- 열리면 지금 고른 항목에 선택이 가 있다. 방향 입력으로 옮기고 확인(Submit)으로 고른다. 닫히면 선택은 펼치기 버튼으로 돌아온다.
- 목록 밖을 누르면(_blocker) 고르지 않고 닫는다.
- 목록은 따로 Canvas(덮어쓰기 정렬)를 달아 같은 화면의 다른 UI(카드, 슬롯 등) 위에 그린다.
- 항목 버튼은 열 때 모자란 만큼 만들고 남으면 끈다. (목록이 바뀌어도 새로 만들지 않음)
*/
#endregion
/// <summary>
/// 공용 펼침 목록. 펼치기 버튼, 항목 목록, 고른 항목 표시를 맡는다.
/// 사용 방법
///  - UIDropdownList 프리팹을 넣고, 쓰는 쪽에서 SetOptions(항목 이름들)와 SetValue(번호)로 채운다.
///  - 고른 번호는 OnValueChanged로 받는다. 단축키로 열고 닫을 때는 Toggle() / Open() / Close()
/// </summary>
public class CDropdownList : CUIWindow
{
    #region 상수
    private const int SortingOffset = 10;   // 목록을 화면보다 이만큼 위 순서로 그림
    #endregion

    #region 인스펙터
    [SerializeField] private Button _toggleButton;
    [SerializeField] private TMP_Text _valueLabel;
    [Tooltip("펼치기 버튼 글자 모양. {0}에 고른 항목 이름이 들어간다 (예: 정렬: {0}  ▼)")]
    [SerializeField] private string _valueFormat = "{0}  ▼";

    [Header("펼쳐지는 목록 (처음엔 꺼 둠)")]
    [Tooltip("Canvas(덮어쓰기 정렬)와 GraphicRaycaster가 붙은 목록 루트")]
    [SerializeField] private GameObject _listRoot;
    [Tooltip("목록 밖을 누르면 닫는 투명 버튼 (화면 전체 크기)")]
    [SerializeField] private Button _blocker;
    [SerializeField] private Transform _itemParent;
    [SerializeField] private Button _itemPrefab;

    [Header("항목 색 (고른 항목 / 기본)")]
    [SerializeField] private Color _selectedColor = new Color(0.18f, 0.44f, 0.60f, 1.0f);
    [SerializeField] private Color _normalColor = new Color(0.17f, 0.21f, 0.26f, 1.0f);
    #endregion

    #region 이벤트
    // 항목을 골라 값이 바뀌었을 때 (같은 항목을 다시 고르면 오지 않음)
    public event Action<int> OnValueChanged;
    #endregion

    #region 내부 변수
    private readonly List<string> _options = new List<string>();
    private readonly List<Button> _items = new List<Button>();
    private int _value;
    private Canvas _listCanvas;
    private Image _arrow;
    private string _arrowFormat;
    #endregion

    #region 프로퍼티
    public int Value => _value;
    public Button ToggleButton => _toggleButton;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_toggleButton == null || _valueLabel == null || _listRoot == null || _blocker == null
            || _itemParent == null || _itemPrefab == null)
        {
            Debug.LogError("[DropdownList] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _listCanvas = _listRoot.GetComponent<Canvas>();
        _listRoot.SetActive(false);

        // 자식 버튼이라 처음 한 번만 등록
        _toggleButton.onClick.AddListener(Toggle);
        _blocker.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        // 화면이 닫히며 꺼지면 목록도 닫음 (꺼지는 중이라 선택은 되돌리지 않음)
        if (IsOpen)
        {
            Hide();
        }
    }
    #endregion

    /// <summary>
    /// 항목 이름들을 넣는다. 고른 번호가 범위를 넘으면 0으로 돌린다.
    /// </summary>
    public void SetOptions(IList<string> options)
    {
        _options.Clear();
        _options.AddRange(options);

        if (_value >= _options.Count)
        {
            _value = 0;
        }

        Redraw();
    }

    /// <summary>
    /// 고른 번호를 바꾼다. (OnValueChanged는 오지 않음. 쓰는 쪽이 값을 맞출 때)
    /// </summary>
    public void SetValue(int index)
    {
        _value = Mathf.Clamp(index, 0, Mathf.Max(0, _options.Count - 1));
        Redraw();
    }

    /// <summary>
    /// 열려 있으면 닫고, 닫혀 있으면 연다.
    /// </summary>
    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>
    /// 목록을 펼치고 지금 고른 항목을 선택한다.
    /// </summary>
    public void Open()
    {
        if (IsOpen || _options.Count == 0 || !isActiveAndEnabled)
        {
            return;
        }

        // 먼저 열림으로 등록해야 DrawItems가 항목을 그림 (닫혀 있으면 글자만 바꿈)
        // 뒤로가기를 목록이 먼저 받도록 맨 위에 올림. 항목 선택은 목록을 켠 뒤에
        OpenWindow(null);
        DrawItems();
        ApplySorting();
        _listRoot.SetActive(true);
        if (_arrow != null)
        {
            _arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        }
        SelectNow(_items[_value].gameObject);
    }

    /// <summary>
    /// 고르지 않고 목록을 닫는다. 선택은 펼치기 버튼으로 돌아간다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        Hide();

        // 열기 전 선택(카드 등)이 아니라 펼치기 버튼으로 돌아감
        SelectNow(_toggleButton.gameObject);
    }

    /// <summary>
    /// 뒤로가기는 고르지 않고 닫기
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        Close();
        return true;
    }

    public void SetArrow(Image arrow, string format = null)
    {
        if (_arrow != null)
        {
            _arrow.gameObject.SetActive(false);
        }
        _arrow = arrow;
        _arrowFormat = format;
        if (_arrow != null)
        {
            _arrow.gameObject.SetActive(true);
        }
        Redraw();
    }

    private void Hide()
    {
        _listRoot.SetActive(false);
        if (_arrow != null)
        {
            _arrow.rectTransform.localRotation = Quaternion.identity;
        }
        CloseWindow(false);
    }

    private void OnItemClicked(int index)
    {
        bool isChanged = index != _value;
        _value = index;
        Redraw();
        Close();

        if (isChanged)
        {
            OnValueChanged?.Invoke(index);
        }
    }

    // 펼치기 버튼 글자와 (열려 있으면) 항목 색
    private void Redraw()
    {
        _valueLabel.text = _options.Count > 0 ? string.Format(_arrowFormat ?? _valueFormat, _options[_value]) : string.Empty;

        if (IsOpen)
        {
            DrawItems();
        }
    }

    // 있는 항목 버튼을 다시 채우고, 모자라면 만들고, 남으면 끔
    private void DrawItems()
    {
        while (_items.Count < _options.Count)
        {
            Button item = Instantiate(_itemPrefab, _itemParent);
            int index = _items.Count;   // 람다가 바뀌는 변수 대신 이 값을 기억하게 지역 변수로 복사
            item.name = "Item" + index;
            item.onClick.AddListener(() => OnItemClicked(index));
            item.gameObject.SetActive(true);
            _items.Add(item);
        }

        for (int i = 0; i < _items.Count; i++)
        {
            bool isUsed = i < _options.Count;
            _items[i].gameObject.SetActive(isUsed);

            if (!isUsed)
            {
                continue;
            }

            TMP_Text label = _items[i].GetComponentInChildren<TMP_Text>();

            if (label != null)
            {
                label.text = _options[i];
            }

            // 공용 버튼은 흰 그림에 색을 곱하는(Color Tint) 방식이라 기본 색(normalColor)을 바꿈
            ColorBlock colors = _items[i].colors;
            colors.normalColor = i == _value ? _selectedColor : _normalColor;
            colors.selectedColor = _arrow != null ? colors.normalColor : _itemPrefab.colors.selectedColor;
            _items[i].colors = colors;
        }

        LinkNavigation();
    }

    // 항목끼리만 위아래로 이동 (자동 이동이면 목록 밖 버튼으로 빠져나갈 수 있음)
    private void LinkNavigation()
    {
        for (int i = 0; i < _options.Count; i++)
        {
            Navigation navigation = new Navigation();
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = i > 0 ? _items[i - 1] : null;
            navigation.selectOnDown = i < _options.Count - 1 ? _items[i + 1] : null;
            _items[i].navigation = navigation;
        }
    }

    // 목록을 같은 화면의 다른 UI보다 위에 그림 (화면 Canvas 순서 + SortingOffset)
    private void ApplySorting()
    {
        if (_listCanvas == null)
        {
            return;
        }

        Canvas parent = GetComponentInParent<Canvas>();
        int baseOrder = parent != null ? parent.rootCanvas.sortingOrder : 0;
        _listCanvas.overrideSorting = true;
        _listCanvas.sortingOrder = baseOrder + SortingOffset;
    }
}
