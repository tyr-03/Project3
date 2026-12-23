using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[스킬 변경 화면]
- 편성 파트의 스킬 편성 모드에서만 켠다. 오른쪽 보유 목록 자리를 덮고, 왼쪽 스킬·총기 줄 자리에 설명 상자, 슬롯 옆 버튼 자리에 안내 상자를 둔다.
- 카드 ★1~★4는 2×2, ★5는 오른쪽 따로 ("★ 5 스킬" 칸)
- 카드 상태
  · 사용 중: 고른 슬롯 동료가 지금 쓰는 액티브 (OwnedCompanion.GetSkillStar)
  · 상시 적용: 스킬이 상시 효과(오퍼레이터)이거나 그 성급 효과가 패시브(딜러·힐러 ★5)
  · 대체됨: 상시 효과인데 같은 효과가 더 높은 성급에서 이미 해금됨
  · 미해금: 동료 성급보다 높은 성급
  · 미등록: 그 성급에 등록된 효과가 없음
- 수치는 CSkillValuePreview.GetEffects (전투 규칙과 같은 계산)
- 바꾸기(확인 입력 · 더블클릭)는 고를 수 있는 카드만 OnApply로 알린다. 나머지는 OnBlocked(안내 문구)
- 위 버튼: "스킬 성장"은 단축키 없이 클릭만, "동료 편성"은 스킬 줄과 같은 NextFloor 입력 아이콘
*/
#endregion
/// <summary>
/// 스킬 편성 모드의 스킬 변경 화면 (오른쪽 카드 · 왼쪽 설명 · 아래 안내)
/// 사용 방법
///  - UIFormationPart 프리팹의 SkillChangeView에 있다. 편성 파트(CFormationPart)가 Draw / Hide를 부른다.
///  - _cards에 ★1~★5 카드를 순서대로 연결한다. _icons에는 UISkill{효과 이름} 스프라이트 17종을 넣는다. (같은 효과는 성급이 달라도 같은 그림)
/// </summary>
public class CSkillChangeView : MonoBehaviour
{
    [Serializable]
    public struct CardTone
    {
        public Color art;
        public Color background;
        public Color icon;
        public Color name;
        public Color value;
        public Color line;
        public Color badge;
    }

    // 카드 한 장에 필요한 글 (왼쪽 설명 · 아래 안내에도 씀)
    private struct CardInfo
    {
        public int star;
        public CSkillChangeCard.EState state;
        public bool isPassive;
        public string name;
        public string value;
        public string description;
        public SkillEffectType effect;
        public bool hasUnlock;
        public int replacedBy;
    }

    #region 상수
    private const int MaxStar = 5;
    private const string OwnedTitle = "보유 스킬";
    private const string PassiveTitle = "상시 효과";
    private const string CountFormat = "{0}  <style=Accent>{1}</style>";
    private const string CooldownFormat = "{0}　·　재사용 대기시간 {1:0.#}초";
    private const string AutoApplyFormat = "{0}　·　편성 시 자동 적용";
    private const string IconPrefix = "UISkill";
    private const string IconPlusSuffix = "Plus";
    private const string MissingName = "미등록";
    private const string MissingValue = "효과 정보 없음";
    private const string ActiveTag = "액티브";
    private const string PassiveTag = "패시브";
    private const string UsingBadge = "사용 중";
    private const string PassiveBadge = "상시 적용";
    private const string ReplacedBadge = "대체됨";
    private const string LockedBadge = "미해금";
    private const string SplitActive = "액티브";
    private const string SplitPassive = "패시브";
    private const string SplitMissing = "정보 없음";
    private const string SplitLockedHint = "5성 달성 시 해금";
    private const string SplitPassiveHint = "편성 시 자동 적용";
    private const string SplitActiveHint = "선택하여 사용";
    private const string SplitMissingHint = "등록된 효과가 없습니다";
    private const string InfoTitleFormat = "★ {0}　{1}";
    private const string MissingInfoTitle = "★ {0}　스킬";
    private const string MissingInfoText = "등록된 스킬 정보가 없습니다.";
    private const string EffectFormat = "효과　<style=Accent><b>{0}</b></style>";
    private const string ConditionFormat = "{0}　<style=Accent><b>{1}</b></style>";
    private const string LockCondition = "해금 조건";
    private const string LockConditionValue = "{0}성 달성";
    private const string ReplacedCondition = "상위 효과";
    private const string ReplacedConditionValue = "★ {0}";
    private const string PassiveCondition = "발동 조건";
    private const string PassiveConditionValue = "파티 편성";
    private const string CooldownCondition = "재사용 대기시간";
    private const string CooldownConditionValue = "{0:0.#}초";
    private const string HintLockedTitle = "미해금";
    private const string HintLockedText = "동료를 {0}성으로 강화하면\n해금됩니다.";
    private const string HintReplacedTitle = "효과 대체";
    private const string HintReplacedText = "상위 성급의 효과만 적용됩니다.";
    private const string HintPassiveTitle = "상시 효과";
    private const string HintPassiveText = "편성 중 자동으로 적용됩니다.";
    private const string HintMissingTitle = "미등록";
    private const string HintMissingText = "현재 선택할 수 없습니다.";
    private const string HintActiveTitle = "스킬 변경";
    private const string HintActiveText = "더블클릭 또는 확인 입력으로\n바로 변경됩니다.";
    #endregion

    #region 인스펙터
    [Header("오른쪽 카드")]
    [SerializeField] private TMP_Text _countTitle;
    [SerializeField] private TMP_Text _subtitle;
    [Tooltip("★1~★5 순서 (★5는 오른쪽 따로 놓인 칸)")]
    [SerializeField] private CSkillChangeCard[] _cards;
    [SerializeField] private TMP_Text _splitKind;
    [SerializeField] private TMP_Text _splitHint;
    [SerializeField] private Sprite[] _icons;

    [Header("왼쪽 설명")]
    [SerializeField] private GameObject _infoTag;
    [SerializeField] private TMP_Text _infoTagLabel;
    [SerializeField] private TMP_Text _infoTitle;
    [SerializeField] private TMP_Text _infoDescription;
    [SerializeField] private GameObject _infoMetrics;
    [SerializeField] private TMP_Text _infoEffect;
    [SerializeField] private TMP_Text _infoCondition;

    [Header("아래 안내")]
    [SerializeField] private TMP_Text _hintTitle;
    [SerializeField] private TMP_Text _hintText;
    [SerializeField] private Color _hintNormalColor = new Color(0.91f, 0.96f, 0.99f, 1f);
    [SerializeField] private Color _hintPassiveColor = new Color(0.53f, 0.89f, 0.81f, 1f);

    [Header("위 버튼")]
    [SerializeField] private Button _growthButton;
    [SerializeField] private Button _backButton;

    [Header("카드 색")]
    [SerializeField] private CardTone _normalTone;
    [SerializeField] private CardTone _usingTone;
    [SerializeField] private CardTone _passiveTone;
    [SerializeField] private CardTone _replacedTone;
    [SerializeField] private CardTone _lockedTone;
    #endregion

    #region 내부 변수
    private readonly CardInfo[] _infos = new CardInfo[MaxStar];
    private string _companionId;
    private int _focusStar;
    private int _ownedStar;
    private float _cooldown;
    private bool _isSetup;
    private float _titleX;
    private bool _hasTitleX;
    #endregion

    #region 이벤트
    public event Action<int> OnApply;           // 고를 수 있는 카드를 바꾸기로 누름 (성급)
    public event Action<string> OnBlocked;      // 고를 수 없는 카드를 누름 (안내 문구)
    public event Action OnGrowthClicked;
    public event Action OnBackClicked;
    #endregion

    #region 프로퍼티
    public bool IsOpen => gameObject.activeSelf;
    #endregion

    private void Setup()
    {
        if (_isSetup)
        {
            return;
        }

        _isSetup = true;

        foreach (CSkillChangeCard card in _cards)
        {
            card.OnPeek += HandleCardPeek;
            card.OnApply += HandleCardApply;
        }

        if (_growthButton != null)
        {
            _growthButton.onClick.AddListener(() => OnGrowthClicked?.Invoke());
        }

        if (_backButton != null)
        {
            _backButton.onClick.AddListener(() => OnBackClicked?.Invoke());
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 고른 슬롯 동료의 스킬 카드를 그린다. 같은 동료를 다시 그리면 고른 카드를 유지한다.
    /// </summary>
    public void Draw(string companionId, string roleName, OwnedCompanion owned, CCompanionData data)
    {
        Setup();
        gameObject.SetActive(true);

        CSkillData skill = data.skill;
        bool isNewCompanion = companionId != _companionId;
        _companionId = companionId;
        _ownedStar = owned.Star;
        _cooldown = skill.cooldown;

        int usingStar = owned.GetSkillStar(skill);
        int count = 0;

        for (int star = 1; star <= MaxStar; star++)
        {
            CardInfo info = BuildInfo(skill, star, usingStar, owned.Level, data);
            _infos[star - 1] = info;

            if (info.state == CSkillChangeCard.EState.Normal || info.state == CSkillChangeCard.EState.Using || info.state == CSkillChangeCard.EState.Passive)
            {
                count++;
            }

            CSkillChangeCard card = _cards[star - 1];
            card.Draw(star, info.state, info.name, info.value, GetIcon(skill, info), GetTone(info.state), GetBadge(info.state));
        }

        _countTitle.text = string.Format(CountFormat, skill.isPassive ? PassiveTitle : OwnedTitle, count);
        _subtitle.text = skill.isPassive ? string.Format(AutoApplyFormat, roleName) : string.Format(CooldownFormat, roleName, skill.cooldown);
        DrawSplit(_infos[MaxStar - 1]);

        if (isNewCompanion || _focusStar < 1)
        {
            _focusStar = usingStar > 0 ? usingStar : Mathf.Clamp(_ownedStar, 1, MaxStar);
        }

        Peek(_focusStar);
    }

    // 지금 고른 카드 (패드로 들어올 때 처음 고를 것)
    public GameObject GetFocusedCard()
    {
        return _focusStar >= 1 ? _cards[_focusStar - 1].gameObject : _cards[0].gameObject;
    }

    #region 카드 정보
    private CardInfo BuildInfo(CSkillData skill, int star, int usingStar, int level, CCompanionData data)
    {
        CardInfo info = new CardInfo { star = star, name = MissingName, value = MissingValue, state = CSkillChangeCard.EState.Missing };
        StarUnlock unlock = default;
        bool found = false;

        foreach (StarUnlock u in skill.starUnlocks)
        {
            if (u.star == star)
            {
                unlock = u;
                found = true;
                break;
            }
        }

        if (!found)
        {
            return info;
        }

        info.hasUnlock = true;
        info.effect = unlock.effect;
        info.isPassive = skill.isPassive || unlock.isPassive;
        info.name = CSkillValuePreview.GetEffectName(unlock.effect);
        info.description = string.IsNullOrEmpty(unlock.description) ? info.name : unlock.description;
        info.value = GetValueText(skill, unlock, level, data);
        info.replacedBy = FindReplacingStar(skill, unlock);

        if (star > _ownedStar)
        {
            info.state = CSkillChangeCard.EState.Locked;
        }
        else if (info.isPassive && info.replacedBy > 0)
        {
            info.state = CSkillChangeCard.EState.Replaced;
        }
        else if (info.isPassive)
        {
            info.state = CSkillChangeCard.EState.Passive;
        }
        else
        {
            info.state = star == usingStar ? CSkillChangeCard.EState.Using : CSkillChangeCard.EState.Normal;
        }

        return info;
    }

    // 이 성급 효과의 수치 (그 성급만 해금됐다고 보고 계산: "획득량 +10%")
    private static string GetValueText(CSkillData skill, StarUnlock unlock, int level, CCompanionData data)
    {
        List<SkillEffectValue> values = CSkillValuePreview.GetEffects(skill, unlock.star, level, data.skillGrowthRate, data.upgradeTable);

        foreach (SkillEffectValue v in values)
        {
            if (v.effect != unlock.effect)
            {
                continue;
            }

            string number = v.usesDefault ? string.Empty : CSkillValuePreview.FormatValue(v.kind, v.value);

            if (string.IsNullOrEmpty(number))
            {
                return string.IsNullOrEmpty(v.valueName) ? v.effectName : v.valueName;
            }

            return v.valueName + " " + number;
        }

        return string.Empty;
    }

    // 같은 효과가 더 높은 성급에서 이미 해금돼 있으면 그 성급 (상시 효과 대체), 없으면 0
    private int FindReplacingStar(CSkillData skill, StarUnlock unlock)
    {
        int best = 0;

        foreach (StarUnlock u in skill.starUnlocks)
        {
            if (u.effect == unlock.effect && u.star > unlock.star && u.star <= _ownedStar)
            {
                best = Mathf.Max(best, u.star);
            }
        }

        return best;
    }

    // UISkill{효과}, 같은 효과의 상위 성급이면 UISkill{효과}Plus (없으면 기본)
    private Sprite GetIcon(CSkillData skill, CardInfo info)
    {
        if (!info.hasUnlock || _icons == null)
        {
            return null;
        }

        bool isUpper = false;

        foreach (StarUnlock u in skill.starUnlocks)
        {
            if (u.effect == info.effect && u.star < info.star)
            {
                isUpper = true;
                break;
            }
        }

        string baseName = IconPrefix + info.effect;
        Sprite plain = null;

        foreach (Sprite sprite in _icons)
        {
            if (sprite == null)
            {
                continue;
            }

            if (isUpper && sprite.name == baseName + IconPlusSuffix)
            {
                return sprite;
            }

            if (sprite.name == baseName)
            {
                plain = sprite;
            }
        }

        return plain;
    }

    private CardTone GetTone(CSkillChangeCard.EState state)
    {
        switch (state)
        {
            case CSkillChangeCard.EState.Using:
                return _usingTone;

            case CSkillChangeCard.EState.Passive:
                return _passiveTone;

            case CSkillChangeCard.EState.Replaced:
                return _replacedTone;

            case CSkillChangeCard.EState.Locked:
            case CSkillChangeCard.EState.Missing:
                return _lockedTone;

            default:
                return _normalTone;
        }
    }

    private static string GetBadge(CSkillChangeCard.EState state)
    {
        switch (state)
        {
            case CSkillChangeCard.EState.Using:
                return UsingBadge;

            case CSkillChangeCard.EState.Passive:
                return PassiveBadge;

            case CSkillChangeCard.EState.Replaced:
                return ReplacedBadge;

            case CSkillChangeCard.EState.Locked:
                return LockedBadge;

            default:
                return string.Empty;
        }
    }
    #endregion

    #region 그리기
    // ★5 칸 위 글: 액티브 / 패시브 / 정보 없음, 아래 글: 해금 조건 등
    private void DrawSplit(CardInfo info)
    {
        if (!info.hasUnlock)
        {
            _splitKind.text = SplitMissing;
            _splitHint.text = SplitMissingHint;
            return;
        }

        _splitKind.text = info.isPassive ? SplitPassive : SplitActive;

        if (info.state == CSkillChangeCard.EState.Locked)
        {
            _splitHint.text = SplitLockedHint;
        }
        else
        {
            _splitHint.text = info.isPassive ? SplitPassiveHint : SplitActiveHint;
        }
    }

    // 카드에 마우스를 올리거나 선택했을 때
    private void HandleCardPeek(int star)
    {
        Peek(star);
    }

    // 고른 카드: 흰 테두리, 왼쪽 설명, 아래 안내
    private void Peek(int star)
    {
        if (star < 1 || star > MaxStar)
        {
            return;
        }

        _focusStar = star;

        for (int i = 0; i < _cards.Length; i++)
        {
            _cards[i].SetFocus(i == star - 1);
        }

        CardInfo info = _infos[star - 1];
        DrawInfo(info);
        DrawHint(info);
    }

    private void DrawInfo(CardInfo info)
    {
        // 태그가 없으면 제목을 태그 자리(왼쪽)로 당김
        RectTransform titleRect = _infoTitle.rectTransform;
        RectTransform tagRect = (RectTransform)_infoTag.transform;

        if (!_hasTitleX)
        {
            _titleX = titleRect.anchoredPosition.x;
            _hasTitleX = true;
        }

        titleRect.anchoredPosition = new Vector2(info.hasUnlock ? _titleX : tagRect.anchoredPosition.x, titleRect.anchoredPosition.y);

        if (!info.hasUnlock)
        {
            _infoTag.SetActive(false);
            _infoTitle.text = string.Format(MissingInfoTitle, info.star);
            _infoDescription.text = MissingInfoText;
            _infoMetrics.SetActive(false);
            return;
        }

        _infoTag.SetActive(true);
        _infoTagLabel.text = info.isPassive ? PassiveTag : ActiveTag;
        _infoTitle.text = string.Format(InfoTitleFormat, info.star, info.name);
        _infoDescription.text = info.description;
        _infoMetrics.SetActive(true);
        _infoEffect.text = string.Format(EffectFormat, info.value);

        string label;
        string value;

        switch (info.state)
        {
            case CSkillChangeCard.EState.Locked:
                label = LockCondition;
                value = string.Format(LockConditionValue, info.star);
                break;

            case CSkillChangeCard.EState.Replaced:
                label = ReplacedCondition;
                value = string.Format(ReplacedConditionValue, info.replacedBy);
                break;

            case CSkillChangeCard.EState.Passive:
                label = PassiveCondition;
                value = PassiveConditionValue;
                break;

            default:
                label = CooldownCondition;
                value = string.Format(CooldownConditionValue, _cooldown);
                break;
        }

        _infoCondition.text = string.Format(ConditionFormat, label, value);
    }

    private void DrawHint(CardInfo info)
    {
        _hintTitle.text = GetHintTitle(info);
        _hintText.text = GetHintText(info);
        _hintTitle.color = info.state == CSkillChangeCard.EState.Passive ? _hintPassiveColor : _hintNormalColor;
    }

    private static string GetHintTitle(CardInfo info)
    {
        switch (info.state)
        {
            case CSkillChangeCard.EState.Locked:
                return HintLockedTitle;

            case CSkillChangeCard.EState.Replaced:
                return HintReplacedTitle;

            case CSkillChangeCard.EState.Passive:
                return HintPassiveTitle;

            case CSkillChangeCard.EState.Missing:
                return HintMissingTitle;

            default:
                return HintActiveTitle;
        }
    }

    private static string GetHintText(CardInfo info)
    {
        switch (info.state)
        {
            case CSkillChangeCard.EState.Locked:
                return string.Format(HintLockedText, info.star);

            case CSkillChangeCard.EState.Replaced:
                return HintReplacedText;

            case CSkillChangeCard.EState.Passive:
                return HintPassiveText;

            case CSkillChangeCard.EState.Missing:
                return HintMissingText;

            default:
                return HintActiveText;
        }
    }
    #endregion

    // 확인 입력 · 더블클릭: 고를 수 있는 카드만 바꾸기, 아니면 안내 줄에 이유
    private void HandleCardApply(int star)
    {
        Peek(star);
        CardInfo info = _infos[star - 1];

        switch (info.state)
        {
            case CSkillChangeCard.EState.Normal:
                OnApply?.Invoke(star);
                break;

            case CSkillChangeCard.EState.Using:
                break;

            default:
                OnBlocked?.Invoke(GetHintTitle(info) + " · " + GetHintText(info).Replace("\n", " "));
                break;
        }
    }
}
