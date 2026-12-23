using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 동료가 있으면 초상화, 이름·레벨, 쿨타임을 보여 준다.
- 빈 슬롯이면 _emptyRoot("빈 슬롯")를 보여 주고, 칸 전체를 흐리게 하고 버튼을 꺼서 쓸 수 없는 칸임을 나타낸다.
  (파티 편성은 캠프에서 하므로 전투 중 빈 칸은 누를 일이 없다)
- 상시 효과 동료(오퍼레이터)는 쿨타임 대신 "상시"를 보여 준다.
- 키 표시는 자식의 UIInputPrompt 프리팹(CInputPromptIcon, 액션 Gameplay/Slot1~4)이 스스로 처리한다.
*/
#endregion
/// <summary>
/// 스킬 칸 1개의 표시(초상화, 이름·레벨, 쿨타임, 자동 시전 테두리, 빈 칸).
/// 사용 방법
///  - CSkillSlotBar가 SetSlot(칸 정보) / SetCooldown(비율, 남은 초) / SetAutoCast(켜짐)로 값을 넣어 준다.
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
    [SerializeField] private Image _cooldownFill;        // Image Type: Filled, Vertical (아래에서 위로 차오르는 어두운 막)
    [SerializeField] private TMP_Text _cooldownLabel;    // 남은 초 "3.2" 또는 "상시"
    [SerializeField] private TMP_Text _nameLabel;        // "[동료 이름] Lv.00"

    [Tooltip("자동 시전 중에 칸 테두리를 도는 연출 (AutoCastRing 프리팹)")]
    [SerializeField] private GameObject _autoCastRing;

    [Header("장식 (없어도 됨)")]
    [Tooltip("칸 아래 등급 색 줄")]
    [SerializeField] private Image _gradeLine;
    [Tooltip("등급 순서(C, R, SR, SSR)의 줄 색")]
    [SerializeField] private Color[] _gradeColors;
    [Tooltip("상시 효과 동료의 오른쪽 위 \"상시\" 표")]
    [SerializeField] private GameObject _passiveTag;
    [Tooltip("스킬을 쓸 수 있을 때 켜는 표시 (왼쪽 파란 줄)")]
    [SerializeField] private GameObject _readyMark;
    #endregion

    #region 내부 변수
    private bool _isPassive;
    private bool _isEmpty = true;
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
            || _cooldownFill == null || _cooldownLabel == null || _nameLabel == null
            || _autoCastRing == null)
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
    public void SetSlot(SkillSlotInfo info)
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
        _shownTenths = -1;
        ApplyDecor(info);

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
            _cooldownFill.fillAmount = 0.0f;
            _cooldownLabel.gameObject.SetActive(_passiveTag == null);
            _cooldownLabel.text = PassiveText;
        }
    }

    // 등급 줄, 상시 표, 준비 표시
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

        if (_readyMark != null)
        {
            _readyMark.SetActive(!info.IsEmpty && !info.IsPassive);
        }
    }

    /// <summary>
    /// 자동 시전 테두리를 켜고 끈다. 바뀔 때만 적용한다.
    /// </summary>
    public void SetAutoCast(bool isOn)
    {
        if (_autoCastRing.activeSelf != isOn)
        {
            _autoCastRing.SetActive(isOn);
        }
    }

    /// <summary>
    /// 쿨타임을 그린다.
    /// </summary>
    /// <param name="ratio">어두운 막 비율 (1 = 가득, 0 = 없음)</param>
    /// <param name="remain">남은 시간(초)</param>
    public void SetCooldown(float ratio, float remain)
    {
        _cooldownFill.fillAmount = ratio;

        // 남은 시간이 있을 때만 숫자 표시
        bool isCooling = remain > 0.0f;
        _cooldownLabel.gameObject.SetActive(isCooling);

        if (_readyMark != null)
        {
            _readyMark.SetActive(!_isEmpty && !_isPassive && !isCooling);
        }

        if (!isCooling)
        {
            _shownTenths = -1;
            return;
        }

        // 0.1초 단위가 바뀔 때만 다시 쓴다. SetText(서식, 숫자)는 문자열을 새로 만들지 않는다.
        int tenths = Mathf.RoundToInt(remain * 10.0f);

        if (tenths != _shownTenths)
        {
            _shownTenths = tenths;
            _cooldownLabel.SetText(CooldownFormat, tenths * 0.1f);
        }
    }
}
