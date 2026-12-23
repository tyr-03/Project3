using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[카드는 그리기만 한다]
카드는 받은 CUpgradeEntry를 그리고, 골라지거나 눌리면 id만 알린다. 무엇을 할지는 화면(파트)이 정한다.
화면은 목록이 바뀔 때마다 카드를 새로 만들지 않고, 있는 카드를 Setup으로 다시 채운다. (패드 선택이 끊기지 않게)

[입력별로 하는 일]
- 패드·키보드로 카드에 선택이 옮겨 가면(OnSelect) → onSelected. 방향키로 움직이기만 해도 왼쪽 상세가 바뀐다.
- 확인 입력(Submit) → onClicked (없으면 onSelected). 편성: 슬롯에 넣기
- 마우스
  · 한 번 클릭 → onSelected (상세만. 클릭마다 창을 띄우지 않음)
  · 더블클릭 → onClicked (편성: 슬롯에 넣기)
  · 끌어다 놓기(드래그 앤 드롭) → 놓은 곳(편성 슬롯 등 IDropHandler)이 카드의 Id를 읽어 처리. 끄는 동안은 카드 사본이 마우스를 따라온다.
- 끌기는 목록 부품이 허락할 때만(CanDrag) 된다. 강화 파트는 놓을 곳이 없어 끈다.
- Button 부품은 선택 표시·방향키 이동용으로만 쓰고, onClick은 쓰지 않는다. (마우스와 패드를 나눠 받기 위해 직접 받음)
- 테두리는 두 겹: 선택 테두리(_selectedMark, 상세에 보이는 카드)와 편성 중 테두리(_markedFrame, 편성된 동료·그 동료의 총기).
- 등급 색은 팀원 CGradeColors(C 흰색, R 초록, SR 파랑, SSR 보라)를 그대로 쓴다.
*/
#endregion
/// <summary>
/// 강화·편성 화면 오른쪽 목록의 카드 한 칸 (레벨, 편성·장착 표시, 등급, 이름, 속성·종류)
/// 사용 방법
///  - UIUpgradeCard 프리팹에 있다. 목록 부품(CUpgradeListPanel)이 Setup으로 채운다.
///  - 끌어다 놓을 곳은 IDropHandler를 붙이고 eventData.pointerDrag에서 CUpgradeCard를 찾아 Id를 읽는다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CUpgradeCard : MonoBehaviour, ISelectHandler, ISubmitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    #region 상수
    private const string LevelFormat = "Lv.{0}";
    #endregion

    #region 인스펙터
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _levelLabel;
    [SerializeField] private GameObject _badge;          // 편성·장착 표시 배경 (없으면 끔)
    [SerializeField] private TMP_Text _badgeLabel;
    [SerializeField] private Image _gradeBackground;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _kindLabel;
    [SerializeField] private GameObject _selectedMark;   // 선택된 카드 테두리
    [Tooltip("편성 중·장착 중 테두리 (선택 테두리와 다른 색). CUpgradeEntry.isMarked일 때 켬")]
    [SerializeField] private GameObject _markedFrame;
    [Header("넣을 수 없는 카드 (알파 장착)")]
    [SerializeField] private Color _blockedBadgeColor = new Color(0.22f, 0.18f, 0.16f, 1f);
    [SerializeField] private Color _blockedTextColor = new Color(0.95f, 0.80f, 0.56f, 1f);
    [SerializeField] private Color _blockedFrameColor = new Color(0.95f, 0.75f, 0.47f, 1f);
    [Header("끄는 동안 따라오는 사본")]
    [SerializeField, Range(0f, 1f)] private float _dragGhostAlpha = 0.7f;
    [Tooltip("놓을 슬롯이 가려지지 않게 작게")]
    [SerializeField, Range(0f, 1f)] private float _dragGhostScale = 0.6f;
    #endregion

    #region 내부 변수
    private CCompanionCardView _companionView;
    private Button _button;
    private string _id;
    private Action<string> _onSelected;
    private Action<string> _onClicked;      // 없으면 눌렀을 때도 _onSelected
    private GameObject _dragGhost;          // 끄는 동안 마우스를 따라오는 카드 사본
    private Image _badgeImage;
    private Color _badgeColor;
    private Color _badgeTextColor;
    private bool _hasBadgeColor;
    private GameObject _blockedFrame;       // 편성 테두리를 복사해 금색으로 칠한 것 (처음 필요할 때 만듦)
    #endregion

    #region 프로퍼티
    public string Id => _id;
    public Button Button => _button;
    // 끌기를 허락할지 (목록 부품이 정함)
    public bool CanDrag { get; set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (_button == null)
        {
            PrepareCard();
        }

        #region NullCheck
        if (_button == null || _nameLabel == null)
        {
            Debug.LogError("[UpgradeCard] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void PrepareCard()
    {
        _button = GetComponent<Button>();
        _companionView = GetComponent<CCompanionCardView>();
    }

    private void OnDisable()
    {
        // 끌던 중에 꺼지면 사본을 지움
        CDragGhost.Destroy(ref _dragGhost);
    }
    #endregion

    /// <summary>
    /// 카드를 채운다.
    /// </summary>
    /// <param name="entry">그릴 값</param>
    /// <param name="isSelected">왼쪽 상세에 보이는 대상인지</param>
    /// <param name="onSelected">골라졌을 때 (패드로 옮김, 마우스 클릭). id를 넘김</param>
    /// <param name="onClicked">눌렀을 때 (확인 입력, 마우스 더블클릭). null이면 onSelected</param>
    public void Setup(CUpgradeEntry entry, bool isSelected, Action<string> onSelected, Action<string> onClicked)
    {
        if (_button == null)
        {
            PrepareCard();
        }

        _id = entry.id;
        _onSelected = onSelected;
        _onClicked = onClicked;

        _icon.sprite = entry.icon;
        _icon.enabled = entry.icon != null;
        _levelLabel.text = string.Format(LevelFormat, entry.level);

        bool hasBadge = !string.IsNullOrEmpty(entry.badge);
        _badge.SetActive(hasBadge);
        _badgeLabel.text = entry.badge;

        _gradeBackground.color = CGradeColors.Get(entry.grade);
        _gradeLabel.text = entry.grade.ToString();
        _nameLabel.text = entry.displayName;
        _kindLabel.text = entry.kindName;

        // 편성 중·장착 중 테두리 (선택 테두리와 따로 켜짐)
        if (_markedFrame != null)
        {
            _markedFrame.SetActive(entry.isMarked);
        }

        _companionView?.Draw(entry);
        DrawBlocked(entry.isBlocked && hasBadge);
        SetSelected(isSelected);
    }

    // 알파 장착 총기: 표시 배경·글자 금색, 금색 테두리 (스타일이 칠한 원래 색은 처음에 기억해 둠)
    private void DrawBlocked(bool isBlocked)
    {
        if (!_hasBadgeColor)
        {
            _badgeImage = _badge.GetComponent<Image>();
            _badgeColor = _badgeImage != null ? _badgeImage.color : Color.white;
            _badgeTextColor = _badgeLabel.color;
            _hasBadgeColor = true;
        }

        if (_badgeImage != null)
        {
            _badgeImage.color = isBlocked ? _blockedBadgeColor : _badgeColor;
        }

        _badgeLabel.color = isBlocked ? _blockedTextColor : _badgeTextColor;

        // 편성 테두리가 없는 카드는 선택 테두리를 본떠 만듦
        GameObject frameSource = _markedFrame != null ? _markedFrame : _selectedMark;

        if (_blockedFrame == null && isBlocked && frameSource != null)
        {
            _blockedFrame = Instantiate(frameSource, frameSource.transform.parent);
            _blockedFrame.transform.SetSiblingIndex(frameSource.transform.GetSiblingIndex());
            _blockedFrame.name = "BlockedFrame";

            foreach (Graphic graphic in _blockedFrame.GetComponentsInChildren<Graphic>(true))
            {
                graphic.color = _blockedFrameColor;
                // 공용 스타일이 편성 테두리 그림을 꺼 두는 경우가 있어 사본은 켬
                graphic.enabled = true;

                if (graphic is Image frame)
                {
                    frame.fillCenter = false;
                }
            }
        }

        if (_blockedFrame != null)
        {
            _blockedFrame.SetActive(isBlocked);
        }
    }

    /// <summary>
    /// 선택 테두리를 켜고 끈다.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        _selectedMark.SetActive(isSelected);
        _companionView?.SetSelected(isSelected);
    }

    public void OnSelect(BaseEventData eventData)
    {
        _onSelected?.Invoke(_id);
    }

    // 확인 입력(Submit)
    public void OnSubmit(BaseEventData eventData)
    {
        if (_button.interactable)
        {
            Click();
        }
    }

    #region 마우스 클릭
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !_button.interactable || eventData.dragging)
        {
            return;
        }

        // 두 번째 클릭(더블클릭) = 누르기, 한 번 클릭 = 고르기
        if (eventData.clickCount >= 2)
        {
            Click();
        }
        else
        {
            _onSelected?.Invoke(_id);
        }
    }

    private void Click()
    {
        if (_onClicked != null)
        {
            _onClicked.Invoke(_id);
        }
        else
        {
            _onSelected?.Invoke(_id);
        }
    }
    #endregion

    #region 끌어다 놓기
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanDrag || eventData.button != PointerEventData.InputButton.Left || !_button.interactable)
        {
            // 끌기를 받지 않으면 부모(스크롤 목록)가 끌기를 이어받게 넘김 (목록을 끌어 스크롤)
            eventData.pointerDrag = ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.beginDragHandler);
            return;
        }

        _onSelected?.Invoke(_id);

        // 카드 모양 그대로 작은 사본이 마우스를 따라옴 (공용 CDragGhost)
        CDragGhost.Destroy(ref _dragGhost);
        _dragGhost = CDragGhost.Create(this, _dragGhostScale, _dragGhostAlpha);
        CDragGhost.Move(_dragGhost, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        CDragGhost.Move(_dragGhost, eventData);
    }

    // 놓은 곳의 처리(IDropHandler)가 이보다 먼저 불린다
    public void OnEndDrag(PointerEventData eventData)
    {
        CDragGhost.Destroy(ref _dragGhost);
    }
    #endregion
}
