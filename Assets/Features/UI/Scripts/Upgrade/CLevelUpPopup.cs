using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[레벨업 창]
한 번에 몇 레벨 올릴지 고르고 강화한다. 동료, 총기, 알파 능력치가 같이 쓴다.
- 고를 수 있는 범위: 1레벨부터 지금 복제 물질로 올릴 수 있는 만큼 (레벨 상한도 넘지 않음, CLevelUpCost)
- 막대: 왼쪽과 오른쪽 입력을 누르고 있으면 점점 빠르게 한 칸씩 (CHoldStepSlider). 마우스는 손잡이를 끈다.
- 막대 양 끝의 빼기와 더하기: 마우스로 누르고 있으면 점점 빠르게 (CHoldButton 반복 모드)
- 최소, 최대: 버튼 또는 Slot1, Slot2 입력
- 막대에서 확인 입력을 하거나 강화 버튼을 누르면 강화하고, 뒤로가기와 취소 버튼은 닫기만 한다.

[능력치 줄]
레벨에 따라 오르는 능력치만 보여 준다. 줄 수에 따라 창의 높이가 저절로 바뀐다. (LayoutGroup)
레벨마다의 능력치는 여는 쪽이 넘긴 함수로 읽는다. 그래서 창은 대상이 동료인지 총기인지 몰라도 된다.
*/
#endregion
/// <summary>
/// 레벨업 창. 올릴 레벨 수를 막대로 고르고 강화한다.
/// 사용 방법
///  - UILevelUpPopup 프리팹을 화면 프리팹 안에 넣고, 여는 쪽이 Open(제목, 대상, 능력치 종류, 레벨의 능력치를 주는 함수, 강화할 때 할 일)을 부른다.
///  - 강화할 때 할 일은 고른 레벨 수를 받는다. 창은 그 전에 닫힌다.
/// </summary>
public class CLevelUpPopup : CUIWindow
{
    #region 상수
    private const string LevelTitle = "Lv.";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;              // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private CValueChangeView _levelView;
    [SerializeField] private Transform _rowParent;
    [SerializeField] private CStatRowView _rowPrefab;
    [SerializeField] private TMP_Text _costLabel;

    [Header("레벨 고르기")]
    [SerializeField] private CHoldStepSlider _slider;
    [SerializeField] private CHoldButton _minusButton;
    [SerializeField] private CHoldButton _plusButton;
    [SerializeField] private Button _minButton;
    [SerializeField] private Button _maxButton;

    [Header("아래")]
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Button _confirmButton;
    #endregion

    #region 내부 변수
    private readonly List<CStatRowView> _rows = new List<CStatRowView>();
    private readonly List<EStatKind> _growingKinds = new List<EStatKind>();     // 이 대상이 레벨업으로 오르는 능력치
    private CUpgradeEntry _entry;
    private Func<int, CStatValues> _getStats;
    private Action<int> _onConfirm;
    #endregion

    #region 프로퍼티
    private int Count => Mathf.RoundToInt(_slider.value);
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _titleLabel == null || _levelView == null || _rowParent == null || _rowPrefab == null || _costLabel == null
            || _slider == null || _minusButton == null || _plusButton == null || _minButton == null
            || _maxButton == null || _cancelButton == null || _confirmButton == null)
        {
            Debug.LogError("[LevelUpPopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _slider.wholeNumbers = true;
        _slider.onValueChanged.AddListener(HandleValueChanged);
        _slider.OnSubmitted += HandleSliderSubmitted;
        _minusButton.OnRepeat += HandleMinusRepeat;
        _plusButton.OnRepeat += HandlePlusRepeat;
        _minButton.onClick.AddListener(OnClickMin);
        _maxButton.onClick.AddListener(OnClickMax);
        _cancelButton.onClick.AddListener(OnClickCancel);
        _confirmButton.onClick.AddListener(OnClickConfirm);
        #endregion

        _root.SetActive(false);
    }

    private void OnDisable()
    {
        Close();
    }
    #endregion

    /// <summary>
    /// 창을 연다. 1레벨도 올릴 수 없으면 열지 않는다.
    /// </summary>
    /// <param name="title">창 위의 제목</param>
    /// <param name="entry">올릴 대상 (레벨, 상한, 보유 복제 물질, 강화 표)</param>
    /// <param name="kinds">이 대상에게 있는 능력치</param>
    /// <param name="getStats">레벨을 받아 그 레벨의 능력치를 주는 함수</param>
    /// <param name="onConfirm">강화를 누르면 고른 레벨 수로 부를 함수</param>
    public void Open(string title, CUpgradeEntry entry, EStatKind[] kinds, Func<int, CStatValues> getStats, Action<int> onConfirm)
    {
        if (!enabled || entry == null || IsOpen)
        {
            return;
        }

        int max = CLevelUpCost.GetMaxCount(entry);

        if (max < 1)
        {
            return;
        }

        _titleLabel.text = title;
        _entry = entry;
        _getStats = getStats;
        _onConfirm = onConfirm;
        SetupRows(kinds, getStats(entry.level), getStats(entry.level + max));

        // 범위를 바꾸면 value가 맞춰지며 onValueChanged가 불리므로, 다 정한 뒤 한 번 그림
        _slider.minValue = 1;
        _slider.maxValue = max;
        _slider.SetValueWithoutNotify(1);
        _slider.interactable = max > 1;
        Draw();

        _root.SetActive(true);
        SubscribeInput();

        // 고를 것이 없으면(1레벨만) 바로 강화 버튼
        OpenWindow(_slider.interactable ? _slider.gameObject : _confirmButton.gameObject);
    }

    /// <summary>
    /// 강화하지 않고 닫는다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        _root.SetActive(false);
        UnsubscribeInput();
        _entry = null;
        _getStats = null;
        _onConfirm = null;
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // 닫고 나서 할 일을 부름 (할 일이 화면을 다시 그리므로 창이 먼저 닫혀 있어야 함)
    private void Confirm()
    {
        if (!IsOpen)
        {
            return;
        }

        int count = Count;
        Action<int> onConfirm = _onConfirm;
        Close();
        onConfirm?.Invoke(count);
    }

    // 지금 레벨과 가장 많이 올린 레벨의 값이 다른 능력치만 줄로 만든다
    private void SetupRows(EStatKind[] kinds, CStatValues now, CStatValues last)
    {
        _growingKinds.Clear();

        for (int i = 0; i < kinds.Length; i++)
        {
            if (now != null && last != null && last.Get(kinds[i]) > now.Get(kinds[i]))
            {
                _growingKinds.Add(kinds[i]);
            }
        }

        while (_rows.Count < _growingKinds.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(i < _growingKinds.Count);
        }
    }

    private void Draw()
    {
        int count = Count;
        _levelView.Draw(LevelTitle, _entry.level, _entry.level + count);
        _costLabel.text = CLevelUpCost.GetTotal(_entry, count).ToString("N0");

        CStatValues now = _getStats(_entry.level);
        CStatValues after = _getStats(_entry.level + count);

        for (int i = 0; i < _growingKinds.Count; i++)
        {
            _rows[i].DrawGrowth(_growingKinds[i], now.Get(_growingKinds[i]), after.Get(_growingKinds[i]));
        }
    }

    #region 버튼
    private void OnClickCancel()
    {
        Close();
    }

    private void OnClickConfirm()
    {
        Confirm();
    }

    private void OnClickMin()
    {
        _slider.value = _slider.minValue;
    }

    private void OnClickMax()
    {
        _slider.value = _slider.maxValue;
    }
    #endregion

    // 막대에서 확인 입력을 했을 때
    private void HandleSliderSubmitted()
    {
        Confirm();
    }

    private void HandleValueChanged(float value)
    {
        Draw();
    }

    private void HandleMinusRepeat()
    {
        _slider.Step(-1);
    }

    private void HandlePlusRepeat()
    {
        _slider.Step(1);
    }

    #region 단축키 (CCampInputHandler)
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnSlot += HandleSlotKey;
        }
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnSlot -= HandleSlotKey;
        }
    }

    // Slot1 입력: 최소 / Slot2 입력: 최대 (맨 위 창일 때만)
    private void HandleSlotKey(int slot)
    {
        if (!IsOpen || !CBackKeyStack.IsTop(this))
        {
            return;
        }

        if (slot == 0)
        {
            OnClickMin();
        }
        else if (slot == 1)
        {
            OnClickMax();
        }
    }
    #endregion
}
