using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[슬롯 조작]
슬롯은 그리기와 입력 알림만 한다. 무엇을 할지는 편성 파트(CFormationPart)가 정한다.
- 누르기(마우스 클릭, 확인 입력) → OnClicked. 편성 파트가 "고르기 / 자리 바꾸기 집기 / 바꾸기"를 정한다.
- 마우스로 슬롯을 끌어
  · 다른 슬롯에 놓으면 → 놓인 슬롯이 OnSlotDropped(끈 슬롯, 놓인 슬롯)  (자리 바꾸기)
  · 슬롯 줄(부모)에서 _dropOutMargin만큼 더 떨어진 곳에 놓으면 → 끈 슬롯이 OnDraggedOut(번호)  (빼기)
  · 슬롯 줄 안이나 그 둘레 여유 안에 놓으면 아무 일도 없다. (실수로 빠지지 않게 둔 여유)
  · 끄는 중에는 빠지지 않는다. 마우스를 놓은 순간에만 판정한다.
- 보유 카드를 끌어다 놓으면 → OnCardDropped(슬롯, 카드 id)  (넣기)
순서: 놓은 곳의 OnDrop이 끈 쪽의 OnEndDrag보다 먼저 불린다. 그래서 OnDrop에서 "슬롯에 놓였음"을 표시해 두고 OnEndDrag에서 확인한다.
*/
#endregion
/// <summary>
/// 편성 화면 아래 전투 슬롯 한 칸 (번호, 동료 얼굴, 동료 이름, 아래 줄, 선택·집기 표시)
/// 사용 방법
///  - UIFormationSlot 프리팹에 있다. 편성 파트(CFormationPart)가 Setup(번호)으로 한 번 정하고, Draw로 매번 다시 그린다.
///  - 끌기를 허락할지는 편성 파트가 CanDrag로 정한다. (빈 슬롯은 끌 것이 없음)
/// </summary>
[RequireComponent(typeof(Button))]
public class CFormationSlot : MonoBehaviour, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    #region 상수
    private const string EmptyText = "+ 빈 슬롯";
    private const float DragGhostAlpha = 0.7f;      // 끄는 동안 따라오는 사본의 투명도
    private const float DragGhostScale = 0.8f;      // 사본 크기
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _numberLabel;
    [SerializeField] private Image _faceImage;           // 동료 얼굴 (빈 슬롯은 숨김)
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _subLabel;         // 장착 총기·스킬 이름
    [SerializeField] private GameObject _selectedMark;   // 지금 고른 슬롯
    [Tooltip("자리 바꾸기로 집은 슬롯 표시 (선택 표시와 다른 색)")]
    [SerializeField] private GameObject _pickedMark;
    [Tooltip("슬롯 줄 둘레의 여유 (UI 단위). 이 안에 놓으면 빠지지 않고, 더 멀리 놓아야 빠진다")]
    [SerializeField, Range(0.0f, 200.0f)] private float _dropOutMargin = 80.0f;
    #endregion

    #region 내부 변수
    private Button _button;
    private Image _gunImage;
    private int _index;
    private GameObject _dragGhost;      // 끄는 동안 마우스를 따라오는 슬롯 사본
    private bool _isDragging;
    private bool _droppedOnSlot;        // 끈 이 슬롯이 다른 슬롯 위에 놓였는지 (OnEndDrag에서 확인)
    #endregion

    #region 이벤트
    public event Action<int> OnClicked;
    // 보유 목록 카드를 이 슬롯에 놓았을 때 (슬롯 번호, 카드 id)
    public event Action<int, string> OnCardDropped;
    // 다른 슬롯을 이 슬롯에 놓았을 때 (끈 슬롯 번호, 이 슬롯 번호)
    public event Action<int, int> OnSlotDropped;
    // 이 슬롯을 슬롯 줄 밖에 놓았을 때 (이 슬롯 번호)
    public event Action<int> OnDraggedOut;
    #endregion

    #region 프로퍼티
    public Button Button => _button;
    // 마우스로 끌 수 있는지 (편성 파트가 정함)
    public bool CanDrag { get; set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(NotifyClicked);
    }

    private void OnDisable()
    {
        // 끌던 중에 꺼지면 사본을 지움
        CDragGhost.Destroy(ref _dragGhost);
        _isDragging = false;
    }
    #endregion

    /// <summary>
    /// 몇 번 슬롯인지 정한다. (0부터, 표시는 1부터)
    /// </summary>
    public void Setup(int index)
    {
        _index = index;
        _numberLabel.text = (index + 1).ToString();
    }

    public void PrepareStyle(Sprite frame, Color accent)
    {
        _numberLabel.color = accent;
        _nameLabel.fontStyle |= FontStyles.Bold;
        _subLabel.color = accent;
        _subLabel.enableAutoSizing = true;
        _subLabel.fontSizeMin = 14f;
        _subLabel.fontSizeMax = 20f;
        _subLabel.enableWordWrapping = true;
        _subLabel.rectTransform.sizeDelta = new Vector2(-104f, 72f);
        _subLabel.alignment = TextAlignmentOptions.MidlineLeft;
        Image selected = _selectedMark.GetComponent<Image>();
        selected.sprite = frame;
        selected.fillCenter = false;
        selected.color = accent;
        Image picked = _pickedMark.GetComponent<Image>();
        picked.sprite = frame;
        picked.fillCenter = false;

        _gunImage = CCompanionUpgradeStyle.AddImage(_faceImage.transform, null, Color.white);
        _gunImage.name = "EquippedGun";
        _gunImage.preserveAspect = true;
        _gunImage.enabled = false;
    }

    public void DrawGun(Sprite gun)
    {
        _gunImage.sprite = gun;
        _gunImage.enabled = gun != null;
        _faceImage.color = new Color(1f, 1f, 1f, gun != null ? 0.28f : 1f);
    }

    /// <summary>
    /// 슬롯을 다시 그린다.
    /// </summary>
    /// <param name="memberName">동료 이름. 비었으면 null</param>
    /// <param name="face">동료 얼굴 그림. 비었으면 null</param>
    /// <param name="subText">아래 줄 (장착 총기·스킬 이름 등). 없으면 빈 문자열</param>
    /// <param name="isSelected">지금 고른 슬롯인지</param>
    /// <param name="isPicked">자리 바꾸기로 집은 슬롯인지</param>
    public void Draw(string memberName, Sprite face, string subText, bool isSelected, bool isPicked)
    {
        bool isEmpty = string.IsNullOrEmpty(memberName);
        _nameLabel.text = isEmpty ? EmptyText : memberName;
        _faceImage.sprite = face;
        // 그림이 없으면 흰 사각형 대신 숨김
        _faceImage.enabled = face != null;
        _subLabel.text = subText;
        _selectedMark.SetActive(isSelected);
        _pickedMark.SetActive(isPicked);
    }

    #region 놓기 (다른 것이 이 슬롯 위에 놓임)
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null)
        {
            return;
        }

        // 보유 카드 (끌기를 받은 카드만 pointerDrag가 카드)
        CUpgradeCard card = eventData.pointerDrag.GetComponent<CUpgradeCard>();

        if (card != null && card.CanDrag)
        {
            OnCardDropped?.Invoke(_index, card.Id);
            return;
        }

        // 다른 슬롯
        CFormationSlot slot = eventData.pointerDrag.GetComponent<CFormationSlot>();

        if (slot != null && slot != this && slot._isDragging)
        {
            slot._droppedOnSlot = true;
            OnSlotDropped?.Invoke(slot._index, _index);
        }
    }
    #endregion

    #region 끌기 (이 슬롯을 끔)
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanDrag || eventData.button != PointerEventData.InputButton.Left || !_button.interactable)
        {
            return;
        }

        _isDragging = true;
        _droppedOnSlot = false;

        // 슬롯 모양 그대로 사본이 마우스를 따라옴 (공용 CDragGhost)
        CDragGhost.Destroy(ref _dragGhost);
        _dragGhost = CDragGhost.Create(this, DragGhostScale, DragGhostAlpha);
        CDragGhost.Move(_dragGhost, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        CDragGhost.Move(_dragGhost, eventData);
    }

    // 놓은 곳의 OnDrop이 먼저 불린 뒤에 불린다
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        CDragGhost.Destroy(ref _dragGhost);

        // 다른 슬롯에 놓였으면 그쪽이 이미 알림
        if (_droppedOnSlot)
        {
            return;
        }

        // 슬롯 줄(부모)에서 여유만큼 넓힌 영역 밖에 놓았을 때만 빼기
        if (!IsNearRow(eventData))
        {
            OnDraggedOut?.Invoke(_index);
        }
    }

    // 놓은 곳이 슬롯 줄 근처인지 판단
    private bool IsNearRow(PointerEventData eventData)
    {
        RectTransform row = transform.parent as RectTransform;
        Vector2 localPoint;

        // 화면 좌표 → 줄 안의 좌표 (캔버스 방식과 상관없이 맞음)
        if (row == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(row, eventData.position, eventData.pressEventCamera, out localPoint))
        {
            return false;
        }

        Rect area = row.rect;
        area.xMin -= _dropOutMargin;
        area.xMax += _dropOutMargin;
        area.yMin -= _dropOutMargin;
        area.yMax += _dropOutMargin;
        return area.Contains(localPoint);
    }
    #endregion

    private void NotifyClicked()
    {
        OnClicked?.Invoke(_index);
    }
}
