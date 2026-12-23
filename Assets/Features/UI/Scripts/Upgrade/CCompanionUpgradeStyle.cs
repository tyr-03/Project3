using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[캠프 관리 화면의 강화·편성 표시]
장식(테두리, 줄무늬, 화살표, 탭 밑줄, 로고, 등급 배지 등)은 모두 UICampManage 프리팹에 놓여 있다.
이 컴포넌트는 데이터에 따라 바뀌는 부분만 그린다.
- 그림 칸: 등급색 덮개와 큰 등급 글자, 비교 화면에서 칸 높이 줄이기
- 강화 파트: 탭 밑줄과 글자색, 실행 버튼 화살표 위치와 사용 가능 색
- 포커스 틀: 공용 버튼·파트 버튼·카드·펼침 목록 항목을 고르면 하나뿐인 틀을 그 위로 옮긴다.
- 파트들이 같이 쓰는 등급색, 총기 그림 찾기
*/
#endregion
/// <summary>
/// 캠프 관리 화면(연구실·무기고)에서 데이터에 따라 바뀌는 표시를 그린다.
/// 사용 방법
///  - UICampManage 루트에 있다. 파트는 Screen.GetComponentInChildren으로 찾아 Draw 함수를 부른다.
///  - 색과 장식은 프리팹에서 정한다.
/// </summary>
public class CCompanionUpgradeStyle : MonoBehaviour
{
    #region 인스펙터
    [Header("대상 정보와 재화")]
    [SerializeField] private CCompanionUpgradePanels _panels;
    [Tooltip("등급색·총기 그림을 꺼내 쓰는 강화 카드 프리팹")]
    [SerializeField] private CCompanionCardView _cardView;

    [Header("그림 칸")]
    [SerializeField] private Image _portraitBox;
    [Tooltip("칸을 줄였을 때 원래 크기로 그리는 바탕 (처음엔 꺼 둠)")]
    [SerializeField] private Image _portraitBack;
    [SerializeField] private RectMask2D _portraitClip;
    [SerializeField] private RawImage _portraitPreview;
    [SerializeField] private Image _portraitTint;
    [SerializeField] private TMP_Text _portraitMark;
    [Tooltip("그림 바탕 위에 덮는 등급색의 진하기 (원·점선·사선은 비쳐 보임)")]
    [SerializeField, Range(0f, 1f)] private float _portraitTintAlpha = 0.3f;
    [Tooltip("줄인 칸에서 3D 미리보기 텍스처를 세로로 보이는 비율")]
    [SerializeField, Range(0.1f, 1f)] private float _compactPreviewVisible = 0.86f;
    [Tooltip("그림 뒤 큰 등급 글자 (동료 / 총기)")]
    [SerializeField] private Color _portraitMarkColor = new Color(1f, 1f, 1f, 0.2f);
    [SerializeField] private Color _portraitGunMarkColor = new Color(0.13f, 0.2f, 0.38f, 0.2f);

    [Header("강화 탭")]
    [SerializeField] private Button _levelTab;
    [SerializeField] private Button _starTab;
    [SerializeField] private TMP_Text _levelTabLabel;
    [SerializeField] private TMP_Text _starTabLabel;
    [SerializeField] private Image _levelMark;
    [SerializeField] private Image _starMark;
    [SerializeField] private ColorBlock _normalColors;
    [SerializeField] private Color _tabColor;
    [SerializeField] private Color _tabTextColor = Color.white;
    [SerializeField] private Color _accent;

    [Header("실행 버튼")]
    [SerializeField] private Button _action;
    [SerializeField] private TMP_Text _actionLabel;
    [SerializeField] private Image _actionArrow;
    [SerializeField] private Image _actionStripe;
    [SerializeField] private Color _primaryText;
    [SerializeField] private Color _disabledText;
    [Tooltip("화살표 x 위치 (레벨업 / 성급 강화)")]
    [SerializeField] private float _levelArrowX = -54f;
    [SerializeField] private float _starArrowX = -78f;

    [Header("포커스 틀")]
    [SerializeField] private Image _frame;
    [Tooltip("고르면 틀을 씌우는 버튼 (공용 화면과 파트 버튼)")]
    [SerializeField] private Button[] _focusButtons;
    [SerializeField] private CDropdownList _sort;
    [SerializeField] private CDropdownList _filter;
    [SerializeField] private float _buttonPadding = 10f;
    [SerializeField] private float _cardPadding = 6f;
    #endregion

    #region 내부 변수
    private GameObject _lastSelected;
    private float _compactShift;
    private Vector2 _previewAnchorMin;
    private Vector2 _previewAnchorMax;
    private Vector2 _previewSize;
    private List<RectTransform> _compactBelow = new List<RectTransform>();
    #endregion

    #region 프로퍼티
    public Color Accent => _accent;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (!_panels.IsReady || _cardView == null || _portraitBox == null || _portraitBack == null || _portraitClip == null
            || _portraitTint == null || _portraitMark == null || _levelTab == null || _starTab == null
            || _levelTabLabel == null || _starTabLabel == null || _levelMark == null || _starMark == null
            || _action == null || _actionLabel == null || _actionArrow == null || _actionStripe == null
            || _frame == null || _focusButtons == null || _sort == null || _filter == null)
        {
            Debug.LogError("[CompanionUpgradeStyle] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    // 화면에 하나만 두고 선택 대상이 달라질 때만 옮긴다. 목록은 풀에서 재사용한 항목도 포함한다.
    private void LateUpdate()
    {
        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (current == _lastSelected && (current != null || !_frame.gameObject.activeSelf))
        {
            return;
        }

        _lastSelected = current;
        CFocusFrame.SetVisible(_frame.rectTransform, false);
        if (current == null || !current.TryGetComponent(out Button button))
        {
            return;
        }

        bool item = (_sort.IsOpen && current.transform.IsChildOf(_sort.transform))
            || (_filter.IsOpen && current.transform.IsChildOf(_filter.transform));
        bool card = current.TryGetComponent<CCompanionCardView>(out _);
        if (!item && !card && Array.IndexOf(_focusButtons, button) < 0)
        {
            return;
        }

        CFocusFrame.Attach(_frame.rectTransform, current.transform, item ? 0f : (card ? _cardPadding : _buttonPadding));
    }
    #endregion

    #region 그림 칸
    /// <summary>
    /// 그림 칸 높이를 줄인다 (아래에 비교 표와 교체 카드가 들어감). 0이면 원래대로.
    /// 원·점선 바탕과 3D 미리보기는 찌그러지지 않게 원래 크기 그대로 두고 위아래만 잘라 보인다.
    /// </summary>
    public void SetCompactPortrait(float height)
    {
        RectTransform box = _portraitBox.rectTransform;

        if (_compactShift > 0f)
        {
            box.sizeDelta += Vector2.up * _compactShift;
            foreach (RectTransform below in _compactBelow)
            {
                below.anchoredPosition -= Vector2.up * _compactShift;
            }
            _compactBelow.Clear();
            _compactShift = 0f;
            _portraitBox.enabled = true;
            _portraitBack.gameObject.SetActive(false);
            _portraitClip.enabled = false;
            if (_portraitPreview != null)
            {
                _portraitPreview.uvRect = new Rect(0f, 0f, 1f, 1f);
                _portraitPreview.rectTransform.anchorMin = _previewAnchorMin;
                _portraitPreview.rectTransform.anchorMax = _previewAnchorMax;
                _portraitPreview.rectTransform.sizeDelta = _previewSize;
            }
        }

        float shift = box.sizeDelta.y - height;
        if (height <= 0f || shift <= 0f)
        {
            return;
        }

        // 바탕은 원래 크기로 가운데에 두고 칸 밖은 잘라 낸다
        _portraitBack.rectTransform.sizeDelta = box.sizeDelta;
        _portraitBack.gameObject.SetActive(true);
        _portraitBox.enabled = false;
        _portraitClip.enabled = true;

        float bottom = box.anchoredPosition.y - box.sizeDelta.y;
        foreach (RectTransform sibling in box.parent)
        {
            if (sibling != box && sibling.anchoredPosition.y <= bottom + 1f)
            {
                sibling.anchoredPosition += Vector2.up * shift;
                _compactBelow.Add(sibling);
            }
        }

        // 3D 미리보기는 비율을 지키며 조금 줄이고(위아래 일부만 잘라) 총이 잘리지 않게 한다
        if (_portraitPreview != null)
        {
            RectTransform preview = _portraitPreview.rectTransform;
            float aspect = box.sizeDelta.x / box.sizeDelta.y;
            _previewAnchorMin = preview.anchorMin;
            _previewAnchorMax = preview.anchorMax;
            _previewSize = preview.sizeDelta;
            preview.anchorMin = preview.anchorMax = new Vector2(0.5f, 0.5f);
            preview.sizeDelta = new Vector2(height / _compactPreviewVisible * aspect, height);
            _portraitPreview.uvRect = new Rect(0f, (1f - _compactPreviewVisible) * 0.5f, 1f, _compactPreviewVisible);
        }
        box.sizeDelta -= Vector2.up * shift;
        _compactShift = shift;
    }

    // 그림 바탕을 등급색으로 물들이고 큰 등급 글자를 깐다. 원·점선·사선 바탕 그림은 그대로 둔다.
    private void DrawPortraitGrade(CUpgradeEntry entry)
    {
        bool hasEntry = entry != null;
        _portraitTint.gameObject.SetActive(hasEntry);
        _portraitMark.gameObject.SetActive(hasEntry);

        if (!hasEntry)
        {
            return;
        }

        Color grade = _cardView.GetGradeColor(entry.grade);
        grade.a = _portraitTintAlpha;
        _portraitTint.color = grade;
        _portraitMark.text = entry.grade.ToString();
        _portraitMark.color = entry.gunType.HasValue ? _portraitGunMarkColor : _portraitMarkColor;
    }
    #endregion

    #region 강화 파트
    public void DrawDetail(CUpgradeEntry entry, bool level)
    {
        _panels.Draw(entry, level, _cardView);
        DrawPortraitGrade(entry);
    }

    public void DrawTabs(bool level)
    {
        _levelMark.gameObject.SetActive(level);
        _starMark.gameObject.SetActive(!level);
        SetTabColor(_levelTab, _levelTabLabel, level);
        SetTabColor(_starTab, _starTabLabel, !level);
    }

    private void SetTabColor(Button tab, TMP_Text label, bool selected)
    {
        ColorBlock colors = _normalColors;
        if (selected)
        {
            colors.normalColor = _tabColor;
        }
        tab.colors = colors;
        label.color = selected ? _accent : _tabTextColor;
    }

    public void DrawAction(bool level)
    {
        bool active = _action.interactable;
        _actionArrow.rectTransform.anchoredPosition = new Vector2(level ? _levelArrowX : _starArrowX, 0f);
        _actionArrow.color = _actionLabel.color = active ? _primaryText : _disabledText;
        _actionStripe.gameObject.SetActive(active);
    }
    #endregion

    #region 편성
    public void DrawIdentity(CUpgradeEntry entry, string nameSuffix = null)
    {
        _panels.DrawIdentity(entry, _cardView);
        if (entry != null)
        {
            _panels.AppendNameSuffix(nameSuffix);
        }
        DrawPortraitGrade(entry);
    }

    public Sprite GetSlotGun(string id)
    {
        if (string.IsNullOrEmpty(id) || CGameDatabase.Instance == null)
        {
            return null;
        }

        CEquipmentData gun = CGameDatabase.Instance.GetEquipment(id);
        if (gun == null)
        {
            return null;
        }

        if (gun.icon != null)
        {
            return gun.icon;
        }

        Sprite thumb = _cardView.GetGunThumb(gun.gunType, gun.isTutorial);
        return thumb != null ? thumb : _cardView.GetGunIcon(gun.gunType, gun.isTutorial);
    }

    /// <summary>
    /// 총기를 들지 않은 동료가 쓰는 기본 총기 그림 (튜토리얼 권총과 같은 리볼버)
    /// </summary>
    public Sprite GetDefaultGun()
    {
        Sprite thumb = _cardView.GetGunThumb(GunType.Pistol, true);
        return thumb != null ? thumb : _cardView.GetGunIcon(GunType.Pistol, true);
    }

    public Color GetGradeColor(Grade grade)
    {
        return _cardView.GetGradeColor(grade);
    }

    public Sprite GetGunThumb(GunType type, bool tutorial)
    {
        return _cardView.GetGunThumb(type, tutorial);
    }

    public Sprite GetGradeBackground(Grade grade)
    {
        return _cardView.GetGradeBackground(grade);
    }
    #endregion
}
