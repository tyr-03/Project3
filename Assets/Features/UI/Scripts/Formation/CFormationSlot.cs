using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[슬롯은 그리기와 입력 알림만 한다]
무엇을 할지는 편성 파트(CFormationPart)가 정한다.
- 누르기(클릭, 확인 입력) → OnClicked
- 슬롯 위 버튼 → OnSwapClicked(교체하기), OnRemoveClicked(빼기)
- 보유 카드나 다른 슬롯이 끌려 올라옴 / 벗어남 / 놓임 → OnDragEntered / OnDragLeft / OnCardDropped, OnSlotDropped
- 이 슬롯을 끌기 → OnDragStarted, 슬롯 줄 밖으로 나가거나 돌아오면 OnDragOutChanged, 끝나면 OnDragEnded
  줄 밖에 놓였는지는 OnDragEnded의 두 번째 값으로 알린다. 다른 슬롯에 놓였으면 언제나 false다.
순서: 놓은 곳의 OnDrop이 끈 쪽의 OnEndDrag보다 먼저 불린다. 그래서 OnDrop에서 "슬롯에 놓였음"을 표시해 두고 OnEndDrag에서 확인한다.

[모양]
- 동료 편성: 큰 칸에 동료, 그 아래에 총기와 스킬
- 총기 편성: 큰 칸에 총기, 그 아래에 동료 얼굴. 총기를 들지 않은 동료는 기본 총기를 아주 어둡게 보여 준다
- 빈 슬롯: 번호와 더하기 표시만

[위에 나오는 버튼]
교체하기와 빼기는 끌고 있는 카드에도 가려지지 않게 따로 Canvas(덮어쓰기 정렬)에 그린다.
*/
#endregion
/// <summary>
/// 편성 화면의 전투 슬롯 한 칸 (동료 또는 총기, 아래 칸, 교체하기와 빼기, 대상 설정)
/// 사용 방법
///  - UIFormationSlot 프리팹에 있다. 편성 파트가 Setup으로 한 번 정하고, DrawCompanion이나 DrawGun으로 다시 그린다.
///  - 고름, 어두움, 위 버튼은 SetSelected / SetDimmed / ShowActions로 바꾼다.
/// </summary>
public class CFormationSlot : MonoBehaviour, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    #region 상수
    private const int ActionSortingOffset = 5;      // 위 버튼을 화면보다 이만큼 위 순서로 그림
    #endregion

    #region 인스펙터
    [SerializeField] private CUIArtData _art;

    [Header("큰 칸")]
    [SerializeField] private Button _button;
    [SerializeField] private CItemCardView _card;
    [SerializeField] private TMP_Text _numberLabel;
    [Tooltip("그림과 이름 칸. 빈 슬롯이면 끈다")]
    [SerializeField] private GameObject _filledLook;
    [SerializeField] private GameObject _levelCell;
    [SerializeField] private GameObject _starCell;
    [Tooltip("총기를 들지 않은 동료의 어두운 기본 총기")]
    [SerializeField] private GameObject _defaultGunLook;
    [SerializeField] private GameObject _plusMark;
    [SerializeField] private float _companionHeight = 664f;
    [SerializeField] private float _gunHeight = 572f;

    [Header("동료 편성의 아래 칸")]
    [SerializeField] private GameObject _companionRow;
    [SerializeField] private Image _gunBackground;
    [SerializeField] private Image _gunPicture;
    [SerializeField] private GameObject _gunDarkCover;
    [SerializeField] private Image _skillBackground;
    [SerializeField] private Image _skillIcon;
    [Tooltip("스킬 변경 중인 동료의 스킬 칸 바탕")]
    [SerializeField] private GameObject _skillUsingBackground;

    [Header("총기 편성의 아래 칸")]
    [SerializeField] private GameObject _faceRow;
    [SerializeField] private Image _faceBackground;
    [SerializeField] private Image _facePicture;

    [Header("아래 칸을 덮는 어두운 그림 (큰 칸의 덮개 안에 있음)")]
    [SerializeField] private GameObject _companionRowCover;
    [SerializeField] private GameObject _faceRowCover;

    [Header("위에 나오는 버튼")]
    [SerializeField] private Canvas _actionCanvas;
    [Tooltip("버튼이 나와 있는 동안 그림을 덮는 어두운 그림")]
    [SerializeField] private GameObject _actionCover;
    [SerializeField] private Button _swapButton;
    [SerializeField] private CUICellView _swapCell;
    [SerializeField] private Button _removeButton;
    [SerializeField] private CUICellView _removeCell;

    [Header("대상 설정")]
    [SerializeField] private CTargetPicker _targetPicker;

    [Header("끌기")]
    [Tooltip("슬롯 줄 둘레의 여유. 이보다 멀리 놓아야 빠진다")]
    [SerializeField, Range(0f, 200f)] private float _dropOutMargin = 80f;
    [SerializeField, Range(0f, 1f)] private float _dragGhostScale = 0.6f;
    #endregion

    #region 내부 변수
    private int _index;
    private CUpgradeCard _dragCard;     // 끄는 동안 보여 줄 카드의 원본 (편성 파트가 채움)
    private GameObject _dragGhost;
    private bool _isDragging;
    private bool _isOut;                // 끄는 중 슬롯 줄 밖에 있는지
    private bool _droppedOnSlot;        // 끈 이 슬롯이 다른 슬롯에 놓였는지
    private bool _isDragOver;           // 끌던 것이 이 슬롯 위에 있는지
    #endregion

    #region 이벤트
    public event Action<int> OnClicked;
    public event Action<int> OnSwapClicked;
    public event Action<int> OnRemoveClicked;
    // 대상을 골랐을 때 (이 슬롯, 대상, 확인 입력인지)
    public event Action<int, ETargetPriority, bool> OnTargetPicked;
    // 끌던 카드나 슬롯이 올라옴 (이 슬롯) / 벗어남
    public event Action<int> OnDragEntered;
    public event Action OnDragLeft;
    // 보유 카드를 놓음 (이 슬롯, 카드 id) / 다른 슬롯을 놓음 (끈 슬롯, 이 슬롯)
    public event Action<int, string> OnCardDropped;
    public event Action<int, int> OnSlotDropped;
    // 이 슬롯을 끌기 시작함 / 줄 밖으로 나가거나 돌아옴 (밖이면 true) / 끝남 (줄 밖에 놓았으면 true)
    public event Action<int> OnDragStarted;
    public event Action<int, bool> OnDragOutChanged;
    public event Action<int, bool> OnDragEnded;
    #endregion

    #region 프로퍼티
    public Button Button => _button;
    public Button SwapButton => _swapButton;
    public Button RemoveButton => _removeButton;
    public CTargetPicker TargetPicker => _targetPicker;
    // 마우스로 끌 수 있는지 (편성 파트가 정함)
    public bool CanDrag { get; set; }
    #endregion

    #region 이벤트 함수
    private void OnDisable()
    {
        // 끌던 중에 꺼지면 사본을 지움
        CDragGhost.Destroy(ref _dragGhost);
        _isDragging = false;
        _isDragOver = false;
    }
    #endregion

    /// <summary>
    /// 몇 번 슬롯인지 정하고 버튼을 연결한다. 편성 파트가 준비할 때 한 번 부른다.
    /// </summary>
    /// <param name="index">0부터. 화면에는 1부터 보인다</param>
    /// <param name="dragCard">끄는 동안 보여 줄 카드의 원본</param>
    public void Setup(int index, CUpgradeCard dragCard)
    {
        _index = index;
        _dragCard = dragCard;
        _numberLabel.text = (index + 1).ToString();

        _button.onClick.AddListener(OnClickSlot);
        _swapButton.onClick.AddListener(OnClickSwap);
        _removeButton.onClick.AddListener(OnClickRemove);
        _targetPicker.OnPicked += HandleTargetPicked;
        _targetPicker.Hide();
        HideActions();
    }

    /// <summary>
    /// 동료 편성 모양으로 그린다.
    /// </summary>
    /// <param name="companion">슬롯의 동료. 빈 슬롯이면 null</param>
    /// <param name="gun">동료가 든 총기. 없으면 null</param>
    /// <param name="skillIcon">쓰고 있는 스킬 그림. 없으면 null</param>
    /// <param name="isSkillUsing">스킬 칸을 강조할지 (스킬 변경 중인 동료)</param>
    public void DrawCompanion(CUpgradeEntry companion, CEquipmentData gun, Sprite skillIcon, bool isSkillUsing)
    {
        SetLook(false, companion != null, _companionHeight);
        _defaultGunLook.SetActive(false);
        _plusMark.SetActive(companion == null);

        if (companion == null)
        {
            return;
        }

        _card.Draw(companion, true);
        _gunBackground.sprite = _art.GetGradeBackground(gun != null ? gun.grade : Grade.C);
        _gunPicture.sprite = gun != null ? _art.GetGunPicture(gun.gunType, gun.grade, gun.isTutorial) : _art.DefaultGunPicture;
        _gunDarkCover.SetActive(gun == null);
        _skillBackground.sprite = _art.GetGradeBackground(companion.grade);
        _skillIcon.sprite = skillIcon;
        _skillIcon.enabled = skillIcon != null;     // 그림이 없으면 흰 사각형 대신 빈칸
        _skillUsingBackground.SetActive(isSkillUsing);
    }

    /// <summary>
    /// 총기 편성 모양으로 그린다.
    /// </summary>
    /// <param name="gun">슬롯의 동료가 든 총기. 없으면 null</param>
    /// <param name="companion">슬롯의 동료. 빈 슬롯이면 null</param>
    public void DrawGun(CUpgradeEntry gun, CCompanionData companion)
    {
        SetLook(true, gun != null, _gunHeight);
        _defaultGunLook.SetActive(companion != null && gun == null);
        _plusMark.SetActive(companion != null && gun == null);

        if (gun != null)
        {
            _card.Draw(gun, true);
        }

        _faceRow.SetActive(companion != null);

        if (companion != null)
        {
            _faceBackground.sprite = _art.GetGradeBackground(companion.grade);
            _facePicture.sprite = companion.fullIllust != null ? companion.fullIllust : companion.illust;
        }
    }

    // 두 모양이 같이 쓰는 부분을 켜고 끈다
    private void SetLook(bool isGunMode, bool isFilled, float height)
    {
        ((RectTransform)_button.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        _filledLook.SetActive(isFilled);
        _levelCell.SetActive(isFilled);
        _starCell.SetActive(isFilled);
        _companionRow.SetActive(!isGunMode && isFilled);
        _faceRow.SetActive(isGunMode);
        _companionRowCover.SetActive(!isGunMode && isFilled);
        _faceRowCover.SetActive(isGunMode);
    }

    /// <summary>
    /// 고른 슬롯으로 표시할지 정한다.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        _card.Cell.SetSelected(isSelected);
    }

    /// <summary>
    /// 지금 쓰지 않는 슬롯으로 어둡게 할지 정한다.
    /// </summary>
    public void SetDimmed(bool isDimmed)
    {
        _card.Cell.SetDimmed(isDimmed);
    }

    #region 위에 나오는 버튼
    /// <summary>
    /// 교체하기와 빼기를 띄운다.
    /// </summary>
    /// <param name="isDragOver">끌고 있는 중이면 true. 커서가 없어도 밝게 보인다</param>
    public void ShowActions(bool canSwap, bool canRemove, bool isDragOver)
    {
        _actionCanvas.gameObject.SetActive(true);
        _actionCover.SetActive(true);
        _swapButton.gameObject.SetActive(canSwap);
        _removeButton.gameObject.SetActive(canRemove);
        _swapCell.SetSelected(isDragOver);
        _removeCell.SetSelected(isDragOver);

        // 정렬 순서는 켜진 뒤에만 정할 수 있다
        _actionCanvas.overrideSorting = true;
        _actionCanvas.sortingOrder = _actionCanvas.rootCanvas.sortingOrder + ActionSortingOffset;
    }

    public void HideActions()
    {
        _actionCanvas.gameObject.SetActive(false);
        _actionCover.SetActive(false);
    }
    #endregion

    #region 끌던 것이 위로 지나감
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button.interactable && (GetCard(eventData) != null || GetOtherSlot(eventData) != null))
        {
            _isDragOver = true;
            OnDragEntered?.Invoke(_index);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_isDragOver)
        {
            _isDragOver = false;
            OnDragLeft?.Invoke();
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        _isDragOver = false;

        if (!_button.interactable)
        {
            return;
        }

        CUpgradeCard card = GetCard(eventData);

        if (card != null)
        {
            OnCardDropped?.Invoke(_index, card.Id);
            return;
        }

        CFormationSlot slot = GetOtherSlot(eventData);

        if (slot != null)
        {
            slot._droppedOnSlot = true;
            OnSlotDropped?.Invoke(slot._index, _index);
        }
    }

    // 끌고 있는 보유 카드. 없으면 null
    private static CUpgradeCard GetCard(PointerEventData eventData)
    {
        return eventData.dragging && eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<CUpgradeCard>() : null;
    }

    // 끌고 있는 다른 슬롯. 없으면 null
    private CFormationSlot GetOtherSlot(PointerEventData eventData)
    {
        CFormationSlot slot = eventData.dragging && eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<CFormationSlot>() : null;
        return slot != null && slot != this && slot._isDragging ? slot : null;
    }
    #endregion

    #region 이 슬롯을 끌기
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanDrag || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        _isDragging = true;
        _isOut = false;
        _droppedOnSlot = false;

        // 편성 파트가 _dragCard를 채운 뒤에 사본을 만든다
        OnDragStarted?.Invoke(_index);
        CDragGhost.Destroy(ref _dragGhost);
        _dragGhost = CDragGhost.Create(_dragCard, _dragGhostScale, 1f);
        CDragGhost.Move(_dragGhost, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging)
        {
            return;
        }

        CDragGhost.Move(_dragGhost, eventData);
        bool isOut = !IsNearRow(eventData);

        if (isOut != _isOut)
        {
            _isOut = isOut;
            OnDragOutChanged?.Invoke(_index, isOut);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        CDragGhost.Destroy(ref _dragGhost);
        OnDragEnded?.Invoke(_index, !_droppedOnSlot && !IsNearRow(eventData));
    }

    // 마우스가 슬롯 줄(부모)이나 그 둘레의 여유 안에 있는지
    private bool IsNearRow(PointerEventData eventData)
    {
        RectTransform row = transform.parent as RectTransform;
        Vector2 localPoint;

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

    private void OnClickSlot()
    {
        OnClicked?.Invoke(_index);
    }

    private void OnClickSwap()
    {
        OnSwapClicked?.Invoke(_index);
    }

    private void OnClickRemove()
    {
        OnRemoveClicked?.Invoke(_index);
    }

    private void HandleTargetPicked(ETargetPriority priority, bool isSubmit)
    {
        OnTargetPicked?.Invoke(_index, priority, isSubmit);
    }
}
