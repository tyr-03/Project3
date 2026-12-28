using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 고를 수 있는 액티브만 커서가 오면 줄 전체가 주황색이 된다. 패시브와 잠긴 스킬은 테두리만 나오고 눌러도 아무 일이 없다.
- 체크는 쓰고 있는 액티브와 적용 중인 패시브에 붙는다.
- 수치가 하나면 크게(_singleValue), 둘이면 두 줄로(_firstValue, _secondValue) 보여 준다.
*/
#endregion
/// <summary>
/// 스킬 변경 화면의 스킬 한 줄 (성급, 아이콘, 이름, 설명, 수치)
/// 사용 방법
///  - UISkillRow 프리팹에 있다. 스킬 변경 화면(CSkillChangeView)이 Draw로 채우고 이벤트를 구독한다.
/// </summary>
[RequireComponent(typeof(Button), typeof(CUICellView))]
public class CSkillChangeCard : MonoBehaviour, ISelectHandler
{
    [Serializable]
    private struct ValueView
    {
        public GameObject root;
        public TMP_Text nameLabel;
        public TMP_Text valueLabel;
    }

    #region 인스펙터
    [SerializeField] private CUIArtData _art;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _starLabel;
    [SerializeField] private Image _gradeBackground;
    [Tooltip("쓰고 있거나 커서가 있을 때 등급 배경을 덮는 주황 바탕")]
    [SerializeField] private GameObject _accentBackground;
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _check;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _descriptionLabel;
    [SerializeField] private GameObject _passiveMark;
    [SerializeField] private GameObject _lockMark;

    [Header("수치")]
    [SerializeField] private ValueView _singleValue;
    [SerializeField] private ValueView _firstValue;
    [SerializeField] private ValueView _secondValue;

    [Header("흐린 정도")]
    [SerializeField, Range(0f, 1f)] private float _lockedAlpha = 0.45f;
    [SerializeField, Range(0f, 1f)] private float _replacedAlpha = 0.7f;
    #endregion

    #region 내부 변수
    private CUICellView _cell;
    private int _star;
    private ESkillState _state;
    private bool _isHighlighted;
    #endregion

    #region 이벤트
    // 커서가 옴 / 고를 수 있는 스킬을 누름 (성급)
    public event Action<int> OnFocused;
    public event Action<int> OnPicked;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _cell = GetComponent<CUICellView>();
        _cell.OnHighlighted += HandleHighlighted;
        GetComponent<Button>().onClick.AddListener(OnClickCard);
    }
    #endregion

    /// <summary>
    /// 줄을 채운다. 켜져 있을 때 부른다.
    /// </summary>
    /// <param name="grade">동료의 등급 (아이콘 배경)</param>
    public void Draw(CSkillInfo info, Grade grade)
    {
        _star = info.star;
        _state = info.state;
        _starLabel.text = info.star.ToString();
        _gradeBackground.sprite = _art.GetGradeBackground(info.state == ESkillState.Locked ? Grade.C : grade);
        _icon.sprite = _art.GetSkillIcon(info.companionType, info.unlock);
        _check.SetActive(IsApplied());
        _nameLabel.text = info.name;
        _descriptionLabel.text = info.description;
        _passiveMark.SetActive(info.isPassive);
        _lockMark.SetActive(info.state == ESkillState.Locked);
        _canvasGroup.alpha = GetAlpha();

        bool isSingle = info.rows.Count == 1;
        DrawValue(_singleValue, info, isSingle ? 0 : info.rows.Count);
        DrawValue(_firstValue, info, isSingle ? info.rows.Count : 0);
        DrawValue(_secondValue, info, 1);

        _cell.SetBlocked(!CanPick());
        DrawAccent();
    }

    private static void DrawValue(ValueView view, CSkillInfo info, int index)
    {
        bool hasValue = index < info.rows.Count;
        view.root.SetActive(hasValue);

        if (hasValue)
        {
            view.nameLabel.text = info.rows[index].name;
            view.valueLabel.text = info.rows[index].now;
        }
    }

    // 쓰고 있는 스킬도 눌러서 달라질 것은 없지만 액티브라 커서 색은 같다
    private bool CanPick()
    {
        return _state == ESkillState.Selectable || _state == ESkillState.Using;
    }

    private bool IsApplied()
    {
        return _state == ESkillState.Using || _state == ESkillState.Passive;
    }

    private float GetAlpha()
    {
        switch (_state)
        {
            case ESkillState.Locked:
                return _lockedAlpha;

            case ESkillState.Replaced:
                return _replacedAlpha;

            default:
                return 1f;
        }
    }

    private void DrawAccent()
    {
        _accentBackground.SetActive(IsApplied() || _isHighlighted);
    }

    private void HandleHighlighted(bool isHighlighted)
    {
        _isHighlighted = isHighlighted;
        DrawAccent();
    }

    public void OnSelect(BaseEventData eventData)
    {
        OnFocused?.Invoke(_star);
    }

    private void OnClickCard()
    {
        if (_state == ESkillState.Selectable)
        {
            OnPicked?.Invoke(_star);
        }
    }
}
