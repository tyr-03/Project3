using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[레벨업 창]
강화 파트에서 레벨업 버튼을 누르면 뜬다. 한 번에 몇 레벨 올릴지 고르고 강화한다.
- 고를 수 있는 범위: 1 ~ "지금 복제 물질로 올릴 수 있는 만큼" (레벨 상한도 넘지 않음)
- 슬라이더: 방향키·스틱(←→)을 누르고 있으면 점점 빠르게 한 칸씩 (CHoldStepSlider). 마우스는 손잡이를 끈다.
- − / + 버튼: 마우스로 누르고 있으면 점점 빠르게 (공용 CHoldButton 반복 모드)
- 최소 / 최대: 버튼 또는 Slot1 / Slot2 입력
- 확인 입력(슬라이더에서) · 강화 버튼 = 강화, 뒤로가기 · 취소 버튼 = 닫기

[비용 계산]
레벨마다 비용이 다르다. 팀원 강화 표(CUpgradeTableData.GetLevelUpCost)를 레벨마다 불러 더한다.

- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 닫기로 받는다. 뒤의 화면 단축키는 "맨 위 창"이 아니어서 막힌다.
*/
#endregion
/// <summary>
/// 레벨업 창. 올릴 레벨 수를 슬라이더로 고르고 강화한다.
/// 사용 방법
///  - UIUpgradePart 프리팹 안에 있다. 강화 파트(CUpgradePart)가 Open(대상, 강화할 때 할 일)을 부른다.
///  - 강화할 때 할 일은 고른 레벨 수를 받는다. 창은 그 전에 닫힌다.
/// </summary>
public class CLevelUpPopup : CUIWindow
{
    #region 상수
    // 작은 "Lv." + 큰 숫자, 바뀐 뒤 레벨은 하늘색
    private const string LevelFormat = "<size=60%>Lv.</size> {0}<space=1.4em><size=80%>→</size><space=1.4em><style=Accent><size=60%>Lv.</size> {1}</style>";
    private const string CountFormat = "+{0}";
    // 필요량(하늘색)과 보유량을 한 줄에 칸을 맞춰 표시
    private const string CostFormat = "필요 복제 물질<pos=46%><style=Accent><size=130%>{0}</size></style><pos=58%>보유<pos=78%><size=130%>{1}</size>";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;              // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _levelLabel;          // Lv. 5 → Lv. 8
    [SerializeField] private TMP_Text _countLabel;          // +3
    [SerializeField] private TMP_Text _costLabel;
    [SerializeField] private CHoldStepSlider _slider;
    [SerializeField] private CHoldButton _minusButton;
    [SerializeField] private CHoldButton _plusButton;
    [SerializeField] private Button _minButton;
    [SerializeField] private Button _maxButton;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Button _confirmButton;
    #endregion

    #region 내부 변수
    // 1레벨 올릴 때, 2레벨 올릴 때 ... 필요한 복제 물질 합 (인덱스 0 = 1레벨)
    private readonly List<int> _totalCosts = new List<int>();
    private CUpgradeEntry _entry;
    private Action<int> _onConfirm;
    #endregion

    #region 프로퍼티
    private int Count => Mathf.RoundToInt(_slider.value);
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _nameLabel == null || _levelLabel == null || _countLabel == null || _costLabel == null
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
        _slider.onValueChanged.AddListener(OnValueChanged);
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
    /// <param name="entry">올릴 대상 (레벨·상한·보유 복제 물질·강화 표)</param>
    /// <param name="onConfirm">강화를 누르면 고른 레벨 수로 부를 함수</param>
    public void Open(CUpgradeEntry entry, Action<int> onConfirm)
    {
        if (!enabled || entry == null || IsOpen)
        {
            return;
        }

        int max = CountLevels(entry, _totalCosts);

        if (max < 1)
        {
            return;
        }

        _entry = entry;
        _onConfirm = onConfirm;
        _nameLabel.text = entry.displayName;

        // 범위를 먼저 바꾸면 value가 맞춰지며 onValueChanged가 불리므로, 다 정한 뒤 한 번 그림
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

    // 버튼을 눌렀을 때
    private void OnClickCancel()
    {
        Close();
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
        _onConfirm = null;
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // 버튼을 눌렀을 때
    private void OnClickConfirm()
    {
        Confirm();
    }

    // OnSubmitted 이벤트를 받았을 때
    private void HandleSliderSubmitted()
    {
        Confirm();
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

    /// <summary>
    /// 지금 복제 물질로 몇 레벨까지 올릴 수 있는지 센다. 레벨마다 필요한 합도 채운다.
    /// 강화 표가 없거나 보유량을 모르면 1레벨(올릴 수 있을 때)만
    /// </summary>
    /// <param name="entry">올릴 대상</param>
    /// <param name="totalCosts">인덱스 i = (i + 1)레벨 올릴 때 필요한 합 (안에서 비우고 채움)</param>
    private static int CountLevels(CUpgradeEntry entry, List<int> totalCosts)
    {
        totalCosts.Clear();

        if (entry.isAtLevelCap)
        {
            return 0;
        }

        // 다음 1레벨은 화면이 받은 비용 그대로 (팀원 서비스 값)
        if (entry.upgradeTable == null || entry.ownedMaterial < 0)
        {
            totalCosts.Add(entry.levelUpCost);
            return 1;
        }

        int total = 0;

        for (int level = entry.level; level < entry.levelCap; level++)
        {
            int cost = entry.upgradeTable.GetLevelUpCost(level);

            if (total + cost > entry.ownedMaterial)
            {
                break;
            }

            total += cost;
            totalCosts.Add(total);
        }

        return totalCosts.Count;
    }

    private void OnValueChanged(float value)
    {
        Draw();
    }

    private void Draw()
    {
        int count = Count;
        _levelLabel.text = string.Format(LevelFormat, _entry.level, _entry.level + count);
        _countLabel.text = string.Format(CountFormat, count);

        int need = count >= 1 && count <= _totalCosts.Count ? _totalCosts[count - 1] : 0;
        string owned = _entry.ownedMaterial < 0 ? "-" : _entry.ownedMaterial.ToString("N0");
        _costLabel.text = string.Format(CostFormat, need.ToString("N0"), owned);

        // 끝이면 그쪽 버튼을 막음 (누르고 있던 반복도 CHoldButton이 멈춤)
        _minusButton.GetComponent<Button>().interactable = count > _slider.minValue;
        _plusButton.GetComponent<Button>().interactable = count < _slider.maxValue;
    }

    private void HandleMinusRepeat()
    {
        _slider.Step(-1);
    }

    private void HandlePlusRepeat()
    {
        _slider.Step(1);
    }

    // 버튼을 눌렀을 때
    private void OnClickMin()
    {
        SetMin();
    }

    private void SetMin()
    {
        _slider.value = _slider.minValue;
    }

    // 버튼을 눌렀을 때
    private void OnClickMax()
    {
        SetMax();
    }

    private void SetMax()
    {
        _slider.value = _slider.maxValue;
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
            SetMin();
        }
        else if (slot == 1)
        {
            SetMax();
        }
    }
    #endregion
}
