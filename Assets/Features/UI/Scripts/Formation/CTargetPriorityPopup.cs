using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[대상 설정 팝업]
편성 화면의 "대상 설정" 버튼으로 화면 가운데에 띄운다. 슬롯 1~4 동료가 어떤 적을 먼저 노릴지 고른다.
- 맨 위 "전체" 카드: 편성된 동료 모두를 같은 값으로. 값이 서로 다르면 "섞임"
- 슬롯 카드 1~4: 동료 이름과 값. 빈 슬롯은 흐리게, 누를 수 없음
- 값은 파티 매니저에 동료별로 읽고 쓴다. (CPartyManager.GetTargetPriority / SetTargetPriority)
  동료를 따라가므로 슬롯을 바꿔도 값이 유지되고, 전투의 동료 사격(CCompanionCombatSpawner)이 이 값으로 대상을 고른다.
  저장: 대상 우선순위는 CPartyManager가 파티 저장 데이터(CPartySaveData.targetPriorities)에 함께 저장한다.
- 조작
  · 마우스: 카드를 누르면 다음 값, 카드 안 < > 는 앞뒤 값
  · 패드·키보드: Slot1~4 입력 = 그 슬롯 카드 고르기 (편성 화면과 같은 뜻), Target 입력 = 다음 값 (전투의 대상 바꾸기 입력),
    확인 입력 = 다음 값, 방향 = 카드 이동 ("전체" 카드는 방향키로)
  · 카드 왼쪽 위에 슬롯 키 아이콘(번호 글자는 없음). 아래 안내 줄은 두지 않는다.
  · 확인 버튼 · 뒤로가기 = 닫기 (취소가 없음)
- ALPHA는 편성 화면에 없어서 여기서 고르지 않는다. (전투의 대상 설정 창 CTargetPriorityPanel에서 고른다)
*/
#endregion
/// <summary>
/// 편성 화면의 대상 설정 팝업
/// 사용 방법
///  - UIFormationPart 프리팹 안에 있다. 편성 파트가 Open()을 부른다.
///  - _slotCards에 슬롯 1~4 카드를 순서대로 연결한다.
/// </summary>
public class CTargetPriorityPopup : CUIWindow
{
    #region 상수
    private const string AllCardName = "전체";
    private const string EmptySlotName = "빈 슬롯";
    private const string MixedText = "<style=Gold>섞임</style>";     // 섞임은 금색
    private const string NoValueText = "-";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;          // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private CTargetPriorityCard _allCard;
    [Tooltip("슬롯 1 ~ 4 카드를 순서대로 연결")]
    [SerializeField] private CTargetPriorityCard[] _slotCards;
    [SerializeField] private Button _confirmButton;
    #endregion

    #region 내부 변수
    private readonly string[] _companionIds = new string[CPartyData.SlotCount];  // 카드마다 동료 ID (빈 슬롯은 null)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _allCard == null || _confirmButton == null
            || _slotCards == null || _slotCards.Length != CPartyData.SlotCount || Array.IndexOf(_slotCards, null) >= 0)
        {
            Debug.LogError("[TargetPriorityPopup] 인스펙터에 연결되지 않은 참조가 있습니다. (슬롯 카드는 " + CPartyData.SlotCount + "개)", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _allCard.OnChangeRequested += HandleChangeRequested;

        for (int i = 0; i < _slotCards.Length; i++)
        {
            _slotCards[i].OnChangeRequested += HandleChangeRequested;
        }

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
    /// 팝업을 연다. 지금 편성으로 카드를 채우고 첫 동료 카드를 고른다.
    /// </summary>
    public void Open()
    {
        if (!enabled || IsOpen)
        {
            return;
        }

        Draw();
        _root.SetActive(true);
        SubscribeInput();
        OpenWindow(FindFirstCard());
    }

    // 버튼을 눌렀을 때
    private void OnClickConfirm()
    {
        Close();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        _root.SetActive(false);
        UnsubscribeInput();
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // 편성과 고른 값으로 카드 5장을 그림
    private void Draw()
    {
        int memberCount = 0;
        bool isSame = true;
        ETargetPriority firstValue = ETargetPriority.Close;

        for (int i = 0; i < _slotCards.Length; i++)
        {
            string companionId = CFormationReader.GetSlotCompanion(i);
            _companionIds[i] = string.IsNullOrEmpty(companionId) ? null : companionId;

            if (_companionIds[i] == null)
            {
                _slotCards[i].Draw(EmptySlotName, null, NoValueText, false);
                continue;
            }

            ETargetPriority value = GetValue(i);
            _slotCards[i].Draw(CFormationReader.GetCompanionName(companionId), CFormationReader.GetCompanionFace(companionId), CTargetPriorityRow.GetText(value), true);

            // 전체 카드에 보일 값: 모두 같으면 그 값, 다르면 "섞임"
            if (memberCount == 0)
            {
                firstValue = value;
            }
            else if (value != firstValue)
            {
                isSame = false;
            }

            memberCount++;
        }

        string allText = memberCount == 0 ? NoValueText : (isSame ? CTargetPriorityRow.GetText(firstValue) : MixedText);
        _allCard.Draw(AllCardName, null, allText, memberCount > 0);
    }

    // 처음 고를 카드: 첫 동료 카드 (없으면 확인 버튼)
    private GameObject FindFirstCard()
    {
        for (int i = 0; i < _slotCards.Length; i++)
        {
            if (_slotCards[i].IsInteractable)
            {
                return _slotCards[i].Selectable;
            }
        }

        return _confirmButton.gameObject;
    }

    /// <summary>
    /// 카드에서 값을 바꿔 달라는 요청. 파티 매니저의 값을 바꾸고 다시 그린다.
    /// </summary>
    /// <param name="card">요청한 카드</param>
    /// <param name="direction">-1 = 앞 값, 1 = 다음 값</param>
    private void HandleChangeRequested(CTargetPriorityCard card, int direction)
    {
        if (card == _allCard)
        {
            // 전체: 첫 동료 값을 기준으로 한 칸 옮겨 모두에게 (섞여 있어도 같은 규칙)
            ETargetPriority next = Step(GetFirstMemberValue(), direction);

            for (int i = 0; i < _companionIds.Length; i++)
            {
                if (_companionIds[i] != null)
                {
                    SetValue(i, next);
                }
            }
        }
        else
        {
            int index = Array.IndexOf(_slotCards, card);
            SetValue(index, Step(GetValue(index), direction));
        }

        Draw();
    }

    private ETargetPriority GetFirstMemberValue()
    {
        for (int i = 0; i < _companionIds.Length; i++)
        {
            if (_companionIds[i] != null)
            {
                return GetValue(i);
            }
        }

        return ETargetPriority.Close;
    }

    // 슬롯 카드의 동료 값 (파티 매니저가 없거나 빈 슬롯이면 가까운 적)
    private ETargetPriority GetValue(int index)
    {
        CPartyManager party = CPartyManager.Instance;
        return party != null ? party.GetTargetPriority(_companionIds[index]) : ETargetPriority.Close;
    }

    private void SetValue(int index, ETargetPriority value)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party != null && _companionIds[index] != null)
        {
            party.SetTargetPriority(_companionIds[index], value);
        }
    }

    // 한 칸 앞뒤 값 (끝에서는 반대쪽 끝으로 돈다)
    private static ETargetPriority Step(ETargetPriority value, int direction)
    {
        int count = Enum.GetValues(typeof(ETargetPriority)).Length;
        int next = ((int)value + direction + count) % count;
        return (ETargetPriority)next;
    }

    #region 단축키 (CCampInputHandler)
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnSlot += HandleSlotKey;
            input.OnTarget += HandleTargetKey;
        }
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnSlot -= HandleSlotKey;
            input.OnTarget -= HandleTargetKey;
        }
    }

    // 맨 위 창일 때만 단축키를 받음 (확인 창 등이 위에 있으면 무시)
    private bool CanUseKey()
    {
        return IsOpen && CBackKeyStack.IsTop(this) && EventSystem.current != null;
    }

    // Slot1~4 입력: 그 슬롯 카드를 고름 (빈 슬롯은 고르지 않음)
    private void HandleSlotKey(int slot)
    {
        if (!CanUseKey() || slot < 0 || slot >= _slotCards.Length || !_slotCards[slot].IsInteractable)
        {
            return;
        }

        SelectNow(_slotCards[slot].Selectable);
    }

    // Target 입력: 고른 카드의 다음 값
    private void HandleTargetKey()
    {
        if (!CanUseKey())
        {
            return;
        }

        CTargetPriorityCard card = FindCard(EventSystem.current.currentSelectedGameObject);

        if (card != null)
        {
            card.RequestChange(1);
        }
    }

    // 지금 고른 오브젝트가 어느 카드인지 (카드가 아니면 null)
    private CTargetPriorityCard FindCard(GameObject selected)
    {
        if (selected == null)
        {
            return null;
        }

        if (_allCard.Selectable == selected)
        {
            return _allCard;
        }

        for (int i = 0; i < _slotCards.Length; i++)
        {
            if (_slotCards[i].Selectable == selected)
            {
                return _slotCards[i];
            }
        }

        return null;
    }
    #endregion
}
