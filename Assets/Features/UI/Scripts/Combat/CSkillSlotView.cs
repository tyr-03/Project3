using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 동료가 있으면 초상화, 이름·레벨, 쿨타임을 보여 준다.
- 빈 슬롯이면 _emptyRoot("빈 슬롯")를 보여 주고, 칸 전체를 흐리게 하고 버튼을 꺼서 쓸 수 없는 칸임을 나타낸다.
  (파티 편성은 캠프에서 하므로 전투 중 빈 칸은 누를 일이 없다)
- 상시 효과 동료(오퍼레이터)는 쿨타임 대신 "상시"를 보여 준다.
- 쿨타임 중에는 어두운 막이 아래에서부터 남은 비율만큼 초상화를 덮고, 가운데에 남은 초를 쓴다.
- AUTO가 켜져 있으면 저절로 나가는 스킬 칸의 굵은 테두리에 빛이 돈다. (쿨타임 중에도 계속)
- AUTO가 꺼져 있으면 지금 쓸 수 있는 칸의 테두리를 굵은 강조 색으로 칠한다.
- 테두리는 초상화보다 위에 그린다. 굵은 테두리와 도는 빛 안쪽에는 어두운 선(_frameInner)을 깔아 밝은 초상화와 갈라 준다.
- 오른쪽 아래 칸에 지금 쓰는 스킬의 그림을 보여 준다. 어떤 그림인지는 CSkillSlotBar가 정한다.
- 키 표시는 AUTO와 상관없이 쿨타임이 끝난 칸이면 밝게, 쿨타임 중이면 흐리게 보인다.
- 키 글자는 자식의 UIInputPrompt 프리팹(CInputPromptIcon, 액션 Gameplay/Slot1~4)이 스스로 처리한다.
*/
#endregion
/// <summary>
/// 스킬 칸 1개의 표시(초상화, 스킬 그림, 이름·레벨, 쿨타임, 준비 강조, 빈 칸).
/// 사용 방법
///  - CSkillSlotBar가 SetSlot(칸 정보, 스킬 그림) / SetCooldown(남은 비율, 남은 초) / SetAuto(AUTO 켜짐)로 값을 넣어 준다.
///  - 클릭은 같은 오브젝트의 Button으로 받고, 무엇을 할지는 CSkillSlotBar가 정한다.
/// </summary>
public class CSkillSlotView : MonoBehaviour
{
    #region 상수
    private const string PassiveText = "상시";
    private const string EmptyNameText = "-";
    private const string NameFormat = "{0} <size=14><color=#BAD0E0>Lv.{1}</color></size>";
    private const string CooldownFormat = "{0:0.0}";   // TMP SetText 서식: 소수점 한 자리 (3.24 → "3.2")
    #endregion

    #region 인스펙터
    [SerializeField] private Button _button;
    [SerializeField] private CanvasGroup _canvasGroup;   // 빈 칸일 때 칸 전체(키 표시 포함)를 흐리게 한다
    [SerializeField, Range(0f, 1f)] private float _emptyAlpha = 0.4f;   // 빈 칸의 투명도 (1 = 그대로, 0 = 안 보임)
    [SerializeField] private GameObject _filledRoot;     // 동료가 있을 때 보이는 것들
    [SerializeField] private GameObject _emptyRoot;      // 빈 슬롯일 때 보이는 것들
    [SerializeField] private Image _portrait;
    [SerializeField] private Image _cooldownFill;        // 쿨타임 막 (Image Type: Filled, Vertical, 아래에서부터)
    [SerializeField] private GameObject _cooldownBack;   // 남은 초 뒤의 어두운 판
    [SerializeField] private TMP_Text _cooldownLabel;    // 남은 초 "3.2" 또는 "상시"
    [SerializeField] private TMP_Text _nameLabel;        // "[동료 이름] Lv.00"

    [Header("스킬 그림")]
    [SerializeField] private GameObject _skillTile;      // 그림 뒤의 어두운 칸
    [SerializeField] private Image _skillIcon;           // 스킬 그림
    [SerializeField] private Image _passiveIcon;         // 오퍼레이터의 그림 (크기가 달라 따로 둠)
    [Tooltip("쿨타임 중인 스킬 그림의 투명도")]
    [SerializeField, Range(0f, 1f)] private float _coolingIconAlpha = 0.55f;

    [Header("상태별 색")]
    [SerializeField] private Image _frame;               // 칸 테두리
    [Tooltip("굵은 테두리와 도는 빛 안쪽의 어두운 선")]
    [SerializeField] private GameObject _frameInner;
    [Tooltip("쓸 수 있는 칸의 굵은 테두리 그림. 비우면 그림을 바꾸지 않는다")]
    [SerializeField] private Sprite _readyFrame;
    [Tooltip("그 밖의 칸(쿨타임 중 등)의 얇은 테두리 그림")]
    [SerializeField] private Sprite _thinFrame;
    [SerializeField] private CInputPromptIcon _keyIcon;  // 칸 왼쪽 아래 키 표시
    [Tooltip("자동 시전 중에 칸 테두리를 도는 연출 (AutoCastRing 프리팹)")]
    [SerializeField] private GameObject _autoCastRing;
    [SerializeField] private Color _readyColor = new Color(0.890f, 0.749f, 0.333f);        // #E3BF55
    [SerializeField] private Color _frameColor = new Color(0.541f, 0.506f, 0.408f);        // #8A8168
    [SerializeField] private Color _coolingFrameColor = new Color(0.290f, 0.271f, 0.212f); // #4A4536
    [Tooltip("쿨타임 중인 칸의 키 색")]
    [SerializeField] private Color _keyColor = new Color(0.522f, 0.490f, 0.408f);          // #857D68
    [Tooltip("쿨타임이 끝난 칸의 키 색")]
    [SerializeField] private Color _usableKeyColor = new Color(0.051f, 0.055f, 0.051f);    // #0D0E0D

    [Header("장식 (없어도 됨)")]
    [Tooltip("칸 아래 등급 색 줄")]
    [SerializeField] private Image _gradeLine;
    [Tooltip("등급 순서(C, R, SR, SSR)의 줄 색")]
    [SerializeField] private Color[] _gradeColors;
    [Tooltip("상시 효과 동료의 오른쪽 위 \"상시\" 표")]
    [SerializeField] private GameObject _passiveTag;
    #endregion

    #region 내부 변수
    private bool _isPassive;
    private bool _isEmpty = true;
    private bool _isCooling;
    private bool _isAuto;
    private int _shownTenths = -1;   // 화면에 표시 중인 남은 시간(0.1초 단위). 바뀔 때만 글자를 다시 쓴다.
    #endregion

    #region 프로퍼티
    // CSkillSlotBar가 클릭 리스너를 등록할 때 사용
    public Button Button => _button;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_button == null || _canvasGroup == null || _filledRoot == null || _emptyRoot == null || _portrait == null
            || _cooldownFill == null || _cooldownBack == null || _cooldownLabel == null || _nameLabel == null
            || _frame == null || _keyIcon == null || _autoCastRing == null
            || _frameInner == null || _skillTile == null || _skillIcon == null || _passiveIcon == null)
        {
            Debug.LogError("[SkillSlotView] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 슬롯의 동료를 그린다. 편성이 바뀌었을 때 부른다.
    /// </summary>
    /// <param name="info">슬롯 정보 (빈 칸인지, 동료, 레벨, 상시 효과 여부)</param>
    /// <param name="skillIcon">지금 쓰는 스킬의 그림. 없으면 null</param>
    public void SetSlot(SkillSlotInfo info, Sprite skillIcon)
    {
        // 빈 칸이면 빈 칸 모양만, 아니면 동료 모양만
        _filledRoot.SetActive(!info.IsEmpty);
        _emptyRoot.SetActive(info.IsEmpty);

        // 빈 칸은 흐리게, 누를 수 없게
        float alpha = info.IsEmpty ? _emptyAlpha : 1.0f;
        _canvasGroup.alpha = alpha;
        _button.interactable = !info.IsEmpty;
        _nameLabel.alpha = alpha;

        _isEmpty = info.IsEmpty;
        _isPassive = info.IsPassive;
        _isCooling = false;
        _shownTenths = -1;
        ApplyDecor(info);
        ApplySkillIcon(info, skillIcon);
        ApplyState();

        if (info.IsEmpty)
        {
            _nameLabel.text = EmptyNameText;
            return;
        }

        // 아이콘이 없는 동료는 흰 사각형 대신 빈칸
        _portrait.sprite = info.Companion.hudIcon != null ? info.Companion.hudIcon : info.Companion.icon;
        _portrait.enabled = _portrait.sprite != null;
        // 레벨은 작고 흐리게. "00": 두 자리 (5 → "05")
        _nameLabel.text = string.Format(NameFormat, info.Companion.displayName, info.Level.ToString("00"));

        // 상시 효과는 쿨타임 대신 "상시" 고정 (상시 표가 있으면 그 표로 보여 줌)
        if (info.IsPassive)
        {
            _cooldownLabel.gameObject.SetActive(_passiveTag == null);
            _cooldownLabel.text = PassiveText;
        }
    }

    // 등급 줄, 상시 표
    private void ApplyDecor(SkillSlotInfo info)
    {
        if (_gradeLine != null)
        {
            int grade = info.IsEmpty ? -1 : (int)info.Companion.grade;
            bool hasColor = _gradeColors != null && grade >= 0 && grade < _gradeColors.Length;
            _gradeLine.enabled = hasColor;

            if (hasColor)
            {
                _gradeLine.color = _gradeColors[grade];
            }
        }

        if (_passiveTag != null)
        {
            _passiveTag.SetActive(!info.IsEmpty && info.IsPassive);
        }
    }

    // 오퍼레이터와 다른 동료는 그림 크기가 달라 둘 중 하나만 켠다. 그림이 없으면 칸째 숨긴다
    private void ApplySkillIcon(SkillSlotInfo info, Sprite skillIcon)
    {
        bool isOperator = !info.IsEmpty && info.Companion.type == CompanionType.Operator;
        Image icon = isOperator ? _passiveIcon : _skillIcon;
        _skillTile.SetActive(!info.IsEmpty && skillIcon != null);
        _skillIcon.enabled = !isOperator;
        _passiveIcon.enabled = isOperator;
        icon.sprite = skillIcon;
    }

    // 쿨타임, AUTO에 맞춰 쿨타임 막·테두리·키 표시를 바꾼다
    private void ApplyState()
    {
        // 직접 눌러 쓸 수 있는 칸
        bool isReady = !_isEmpty && !_isPassive && !_isCooling && !_isAuto;
        // 쿨타임이 끝난 칸 (AUTO가 쓰는 칸도 포함)
        bool isUsable = !_isEmpty && !_isPassive && !_isCooling;
        // AUTO가 저절로 쓰는 칸
        bool isAutoCast = !_isEmpty && !_isPassive && _isAuto;
        Color frameColor = _isCooling ? _coolingFrameColor : _frameColor;

        _frame.color = isReady ? _readyColor : frameColor;

        if (_readyFrame != null && _thinFrame != null)
        {
            _frame.sprite = isReady ? _readyFrame : _thinFrame;
        }

        _keyIcon.SetTextKeyColor(isUsable ? _usableKeyColor : _keyColor);
        _autoCastRing.SetActive(isAutoCast);
        // 도는 빛이 켜지면 얇은 테두리는 빛에 가려지므로 끈다
        _frame.enabled = !isAutoCast;
        _frameInner.SetActive(isReady || isAutoCast);
        SetAlpha(_skillIcon, _isCooling ? _coolingIconAlpha : 1.0f);
        _cooldownBack.SetActive(_isCooling);
        _cooldownFill.enabled = _isCooling;
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    /// <summary>
    /// AUTO가 켜져 있는지 받는다. 켜져 있으면 테두리에 도는 빛을, 꺼져 있으면 준비된 칸의 강조를 보여 준다.
    /// </summary>
    public void SetAuto(bool isOn)
    {
        // 바뀔 때만 적용
        if (_isAuto == isOn)
        {
            return;
        }

        _isAuto = isOn;
        ApplyState();
    }

    /// <summary>
    /// 쿨타임을 그린다.
    /// </summary>
    /// <param name="ratio">남은 비율 (1 = 방금 씀, 0 = 끝남)</param>
    /// <param name="remain">남은 시간(초)</param>
    public void SetCooldown(float ratio, float remain)
    {
        // 남은 시간이 있을 때만 숫자 표시
        bool isCooling = remain > 0.0f;
        _cooldownLabel.gameObject.SetActive(isCooling);

        if (isCooling != _isCooling)
        {
            _isCooling = isCooling;
            ApplyState();
        }

        if (!isCooling)
        {
            _shownTenths = -1;
            return;
        }

        _cooldownFill.fillAmount = ratio;

        // 0.1초 단위가 바뀔 때만 다시 쓴다. SetText(서식, 숫자)는 문자열을 새로 만들지 않는다.
        int tenths = Mathf.RoundToInt(remain * 10.0f);

        if (tenths != _shownTenths)
        {
            _shownTenths = tenths;
            _cooldownLabel.SetText(CooldownFormat, tenths * 0.1f);
        }
    }
}
