using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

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
public class CFormationSlot : MonoBehaviour, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>
    /// 끌기·자리 바꾸기 중 슬롯 상태
    /// </summary>
    public enum EDragState
    {
        None,
        Picked,     // 자리 바꾸기로 집음 ("선택한 동료")
        Moving,     // 끄는 중, 슬롯 줄 근처 ("이동 중")
        Removing,   // 끄는 중, 슬롯 줄 밖 ("편성 해제")
        Target,     // 다른 슬롯·카드가 위에 있음, 동료가 있는 슬롯 ("⇄ 교체 대상")
        Insert,     // 카드가 위에 있음, 빈 슬롯 ("+ 배치")
    }

    #region 상수
    private const string EmptyText = "<size=150%>＋</size>\n빈 슬롯";
    private const string PickedText = "선택한 동료";
    private const string MovingText = "이동 중";
    private const string RemovingText = "편성 해제";
    private const string TargetText = "⇄  교체 대상";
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

    [Header("끌기 상태 표시 (없어도 됨)")]
    [Tooltip("슬롯 테두리 네 줄 (상태 색으로 칠함)")]
    [SerializeField] private Image[] _stateFrame;
    [Tooltip("아래 띠 (선택한 동료 · 이동 중 · 편성 해제 · 교체 대상)")]
    [SerializeField] private Image _stateBand;
    [SerializeField] private TMP_Text _stateLabel;
    [Tooltip("빈 슬롯에 카드를 올렸을 때 (+ 배치)")]
    [SerializeField] private GameObject _insertMark;
    [SerializeField] private Color _guideColor = new Color(0.47f, 0.85f, 1f, 1f);
    [SerializeField] private Color _targetColor = new Color(0.94f, 0.76f, 0.49f, 1f);
    [SerializeField] private Color _removeColor = new Color(1f, 0.62f, 0.57f, 1f);

    [Header("스킬 변경 화면 모양 (없어도 됨)")]
    [Tooltip("큰 효과 이름 + 아래 띠(동료 이름 · ★성급)")]
    [SerializeField] private GameObject _skillLook;
    [SerializeField] private TMP_Text _skillEffectLabel;
    [SerializeField] private Image _skillBand;
    [SerializeField] private TMP_Text _skillRoleLabel;
    [SerializeField] private TMP_Text _skillStarLabel;
    [Tooltip("왼쪽 원화 (부모가 가림 상자)")]
    [SerializeField] private Image _skillArt;
    [SerializeField] private Color _skillBandColor = new Color(0.10f, 0.19f, 0.26f, 1f);
    [SerializeField] private Color _skillBandSelectedColor = new Color(0.47f, 0.85f, 1f, 1f);
    [SerializeField] private Color _skillBandText = Color.white;
    [SerializeField] private Color _skillBandSelectedText = new Color(0.04f, 0.13f, 0.2f, 1f);

    [Header("총기 편성 모양 (없어도 됨)")]
    [Tooltip("큰 총기 그림 + 아래 띠(동료 얼굴 · 직군 · 총기 종류) + 등급선")]
    [SerializeField] private GameObject _gunLook;
    [SerializeField] private Image _gunLookImage;
    [SerializeField] private Image _gunLookBand;
    [SerializeField] private Image _gunLookFace;
    [SerializeField] private TMP_Text _gunLookRole;
    [SerializeField] private TMP_Text _gunLookName;
    [SerializeField] private Image _gunLookLine;

    [Header("동료 편성 모양 (없어도 됨)")]
    [Tooltip("왼쪽 원화 + 오른쪽 이름·등급 + 아래 띠(Lv)")]
    [SerializeField] private GameObject _companionLook;
    [SerializeField] private Image _companionArt;
    [SerializeField] private TMP_Text _companionName;
    [SerializeField] private TMP_Text _companionGrade;
    [SerializeField] private Image _companionBand;
    [SerializeField] private TMP_Text _companionLevel;
    [Tooltip("얼굴 위에 겹치는 장착 총기 그림")]
    [SerializeField] private Image _gunImage;

    [Header("투명도·크기")]
    [Tooltip("총기 그림이 있을 때 뒤의 얼굴 투명도")]
    [SerializeField, Range(0f, 1f)] private float _gunFaceAlpha = 0.28f;
    [Tooltip("끄는 동안 원래 슬롯 얼굴의 투명도")]
    [SerializeField, Range(0f, 1f)] private float _movingFaceAlpha = 0.5f;
    [Tooltip("끄는 동안 마우스를 따라오는 사본의 투명도 / 크기")]
    [SerializeField, Range(0f, 1f)] private float _dragGhostAlpha = 0.7f;
    [SerializeField, Range(0f, 1f)] private float _dragGhostScale = 0.8f;
    #endregion

    #region 내부 변수
    private Button _button;
    private int _index;
    private GameObject _dragGhost;      // 끄는 동안 마우스를 따라오는 슬롯 사본
    private bool _isDragging;
    private bool _droppedOnSlot;        // 끈 이 슬롯이 다른 슬롯 위에 놓였는지 (OnEndDrag에서 확인)
    private bool _isEmpty = true;
    private bool _isPicked;
    private bool _isOut;                // 끄는 중 슬롯 줄 밖에 있는지
    private bool _isSelected;
    private EDragState _state;
    private TextAlignmentOptions _nameAlignment = TextAlignmentOptions.MidlineLeft;
    #endregion

    #region 이벤트
    public event Action<int> OnClicked;
    // 보유 목록 카드를 이 슬롯에 놓았을 때 (슬롯 번호, 카드 id)
    public event Action<int, string> OnCardDropped;
    // 다른 슬롯을 이 슬롯에 놓았을 때 (끈 슬롯 번호, 이 슬롯 번호)
    public event Action<int, int> OnSlotDropped;
    // 이 슬롯을 슬롯 줄 밖에 놓았을 때 (이 슬롯 번호)
    public event Action<int> OnDraggedOut;
    // 끌던 것(다른 슬롯 번호 또는 카드 id)이 이 슬롯 위에 올라옴 (이 슬롯 번호, 끈 슬롯 번호(카드면 -1), 카드 id(슬롯이면 null))
    public event Action<int, int, string> OnDragEnter;
    // 끌던 것이 이 슬롯 위에서 벗어남, 또는 이 슬롯 끌기가 슬롯 줄 안·밖을 오감 (안내 줄을 다시 쓰라는 뜻)
    public event Action<int> OnDragLeave;
    // 이 슬롯을 끄는 중 슬롯 줄 밖으로 나가거나 돌아옴 (이 슬롯 번호, 밖이면 true)
    public event Action<int, bool> OnDragOutChanged;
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

        #region NullCheck
        if (_button == null || _numberLabel == null || _nameLabel == null)
        {
            Debug.LogError("[FormationSlot] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _button.onClick.AddListener(OnClickSlot);
        _nameAlignment = _nameLabel.alignment;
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

    public void DrawGun(Sprite gun)
    {
        _gunImage.sprite = gun;
        _gunImage.enabled = gun != null;
        _faceImage.color = new Color(1f, 1f, 1f, gun != null ? _gunFaceAlpha : 1f);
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
        _isEmpty = isEmpty;
        _isPicked = isPicked;
        _isSelected = isSelected;
        _nameLabel.text = isEmpty ? EmptyText : memberName;
        // 빈 슬롯은 가운데에 "＋ / 빈 슬롯" (두 줄이라 아래 기준으로 위로 늘어남)
        _nameLabel.alignment = isEmpty ? TextAlignmentOptions.Bottom : _nameAlignment;
        _faceImage.sprite = face;
        // 그림이 없으면 흰 사각형 대신 숨김
        _faceImage.enabled = face != null;
        _subLabel.text = subText;
        _selectedMark.SetActive(isSelected && !isPicked);
        _pickedMark.SetActive(isPicked && _stateBand == null);

        // 다시 그리면 끌기 중 잠깐 표시는 지움 (집은 슬롯 표시만 남김)
        SetState(isPicked ? EDragState.Picked : EDragState.None);
    }

    /// <summary>
    /// 스킬 변경 화면 모양: 오른쪽에 큰 효과 이름, 아래 띠에 동료 이름과 ★성급(상시 효과면 "패시브"). Draw 다음에 부른다.
    /// </summary>
    public void SetSkillLook(bool isOn, string effectName, string roleName, string starText, Sprite art = null)
    {
        // 왼쪽에 원화 (원화 칸이 있을 때만, 없으면 얼굴)
        if (_skillArt != null)
        {
            bool hasArt = isOn && !_isEmpty && art != null;
            _skillArt.sprite = art;
            _skillArt.transform.parent.gameObject.SetActive(hasArt);
            if (hasArt)
            {
                _faceImage.enabled = false;
            }
        }

        if (_skillLook == null)
        {
            return;
        }

        isOn = isOn && !_isEmpty;
        _skillLook.SetActive(isOn);
        _nameLabel.gameObject.SetActive(!isOn);
        _subLabel.gameObject.SetActive(!isOn);
        // 아래 띠가 번호 자리를 덮으므로 숨김 (번호는 공용 스타일이 왼쪽 위에도 그림)
        _numberLabel.gameObject.SetActive(!isOn);

        if (!isOn)
        {
            return;
        }

        _skillEffectLabel.text = effectName;
        _skillRoleLabel.text = roleName;
        _skillStarLabel.text = starText;
        _skillBand.color = _isSelected ? _skillBandSelectedColor : _skillBandColor;
        _skillRoleLabel.color = _skillStarLabel.color = _isSelected ? _skillBandSelectedText : _skillBandText;
    }

    /// <summary>
    /// 동료 편성 모양: 왼쪽에 원화, 오른쪽 위에 이름과 등급, 아래 띠에 레벨. Draw 다음에 부른다.
    /// </summary>
    public void SetCompanionLook(bool isOn, Sprite art, string memberName, string gradeText, Color gradeColor, string levelText)
    {
        if (_companionLook == null)
        {
            return;
        }

        isOn = isOn && !_isEmpty;
        _companionLook.SetActive(isOn);

        if (!isOn)
        {
            return;
        }

        // 원화와 띠가 얼굴·이름·번호 자리를 대신함
        _nameLabel.gameObject.SetActive(false);
        _subLabel.gameObject.SetActive(false);
        _numberLabel.gameObject.SetActive(false);
        _faceImage.enabled = false;

        _companionArt.sprite = art;
        _companionArt.enabled = art != null;
        _companionName.text = memberName;
        _companionGrade.text = gradeText;
        _companionGrade.color = gradeColor;
        _companionLevel.text = levelText;
        _companionBand.color = _isSelected ? _skillBandSelectedColor : _skillBandColor;
        _companionLevel.color = _isSelected ? _skillBandSelectedText : _skillBandText;
    }

    /// <summary>
    /// 총기 편성 모양: 위에 큰 총기 그림, 아래 띠에 동료 얼굴·직군과 총기 종류, 맨 아래 총기 등급선. Draw·DrawGun 다음에 부른다.
    /// </summary>
    public void SetGunLook(bool isOn, Sprite gun, Sprite face, string roleName, string gunName, Color gradeColor)
    {
        if (_gunLook == null)
        {
            return;
        }

        isOn = isOn && !_isEmpty;
        _gunLook.SetActive(isOn);

        if (!isOn)
        {
            return;
        }

        // 띠가 이름·번호 자리를 덮고, 얼굴·작은 총기 그림은 띠와 큰 그림이 대신함
        _nameLabel.gameObject.SetActive(false);
        _subLabel.gameObject.SetActive(false);
        _numberLabel.gameObject.SetActive(false);
        _faceImage.enabled = false;
        if (_gunImage != null)
        {
            _gunImage.enabled = false;
        }

        _gunLookImage.sprite = gun;
        _gunLookImage.enabled = gun != null;
        _gunLookFace.sprite = face;
        _gunLookFace.enabled = face != null;
        _gunLookRole.text = roleName;
        _gunLookName.text = gunName;
        _gunLookLine.color = gradeColor;
        _gunLookLine.enabled = gun != null && !_isSelected;
        _gunLookBand.color = _isSelected ? _skillBandSelectedColor : _skillBandColor;
        _gunLookRole.color = _gunLookName.color = _isSelected ? _skillBandSelectedText : _skillBandText;
    }

    /// <summary>
    /// 끌기·자리 바꾸기 상태 표시를 바꾼다. (테두리·아래 띠·배치 표시)
    /// </summary>
    public void SetState(EDragState state)
    {
        _state = state;

        if (_stateBand == null)
        {
            return;
        }

        Color color = _guideColor;
        string text = string.Empty;

        switch (state)
        {
            case EDragState.Picked:
                text = PickedText;
                break;

            case EDragState.Moving:
                text = MovingText;
                break;

            case EDragState.Removing:
                color = _removeColor;
                text = RemovingText;
                break;

            case EDragState.Target:
                color = _targetColor;
                text = TargetText;
                break;
        }

        bool hasFrame = state != EDragState.None;
        bool hasBand = !string.IsNullOrEmpty(text);

        if (_stateFrame != null)
        {
            foreach (Image line in _stateFrame)
            {
                line.color = color;
                line.gameObject.SetActive(hasFrame);
            }
        }

        _stateBand.color = color;
        _stateBand.gameObject.SetActive(hasBand);
        _stateLabel.text = text;

        if (_insertMark != null)
        {
            _insertMark.SetActive(state == EDragState.Insert);
        }

        // 끄는 동안 원래 슬롯은 흐리게 (총기 그림이 있으면 DrawGun의 흐림을 그대로 둠)
        if (_gunImage == null || !_gunImage.enabled)
        {
            bool isMoving = state == EDragState.Moving || state == EDragState.Removing;
            _faceImage.color = new Color(1f, 1f, 1f, isMoving ? _movingFaceAlpha : 1f);
        }
    }

    #region 끌던 것이 위로 지나감
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!eventData.dragging || eventData.pointerDrag == null)
        {
            return;
        }

        CUpgradeCard card = eventData.pointerDrag.GetComponent<CUpgradeCard>();

        if (card != null && card.CanDrag)
        {
            SetState(_isEmpty ? EDragState.Insert : EDragState.Target);
            OnDragEnter?.Invoke(_index, -1, card.Id);
            return;
        }

        CFormationSlot slot = eventData.pointerDrag.GetComponent<CFormationSlot>();

        if (slot != null && slot != this && slot._isDragging)
        {
            SetState(EDragState.Target);
            OnDragEnter?.Invoke(_index, slot._index, null);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_state != EDragState.Target && _state != EDragState.Insert)
        {
            return;
        }

        SetState(_isPicked ? EDragState.Picked : EDragState.None);
        OnDragLeave?.Invoke(_index);
    }
    #endregion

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
        _dragGhost = CDragGhost.Create(this, _dragGhostScale, _dragGhostAlpha);
        CDragGhost.Move(_dragGhost, eventData);
        _isOut = false;
        SetState(EDragState.Moving);
        OnDragOutChanged?.Invoke(_index, false);
    }

    public void OnDrag(PointerEventData eventData)
    {
        CDragGhost.Move(_dragGhost, eventData);

        if (!_isDragging)
        {
            return;
        }

        // 슬롯 줄 밖으로 나가면 "편성 해제", 돌아오면 "이동 중"
        bool isOut = !IsNearRow(eventData);

        if (isOut != _isOut)
        {
            _isOut = isOut;
            SetState(isOut ? EDragState.Removing : EDragState.Moving);
            OnDragOutChanged?.Invoke(_index, isOut);
        }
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
        SetState(_isPicked ? EDragState.Picked : EDragState.None);

        // 다른 슬롯에 놓였으면 그쪽이 이미 알림 (결과 문구가 지워지지 않게 안내 지우기도 하지 않음)
        if (_droppedOnSlot)
        {
            return;
        }

        OnDragLeave?.Invoke(_index);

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

    private void OnClickSlot()
    {
        OnClicked?.Invoke(_index);
    }
}
