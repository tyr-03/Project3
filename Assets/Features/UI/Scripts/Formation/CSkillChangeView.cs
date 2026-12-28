using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 스킬 변경 화면의 오른쪽 (재사용 대기시간과 1성부터 5성까지의 스킬 줄)
/// 사용 방법
///  - UIFormationPart 프리팹 안에 있고 보유 목록 자리에 켜진다. 편성 파트가 Draw / Hide를 부른다.
///  - _cards에 1성부터 순서대로 연결한다. 스킬을 바꾸는 일은 OnPicked(성급)를 받은 편성 파트가 한다.
/// </summary>
public class CSkillChangeView : MonoBehaviour
{
    #region 상수
    private const string CooldownFormat = "{0:0.#}초";
    #endregion

    #region 인스펙터
    [Tooltip("재사용 대기시간 줄. 상시 효과 동료는 끈다")]
    [SerializeField] private GameObject _cooldownRow;
    [SerializeField] private TMP_Text _cooldownLabel;
    [Tooltip("1성부터 5성까지 순서대로")]
    [SerializeField] private CSkillChangeCard[] _cards;
    #endregion

    #region 내부 변수
    private string _companionId;
    private bool _isSetup;
    #endregion

    #region 프로퍼티
    // 커서가 마지막에 있던 스킬의 성급
    public int FocusedStar { get; private set; }
    // 쓰고 있는 액티브의 성급. 상시 효과 동료는 0
    public int UsingStar { get; private set; }
    #endregion

    #region 이벤트
    public event Action<int> OnPicked;
    #endregion

    /// <summary>
    /// 동료의 스킬을 그린다. 다른 동료로 바뀌면 커서 자리를 쓰고 있는 스킬로 맞춘다.
    /// </summary>
    /// <param name="leftTarget">줄에서 왼쪽 입력을 했을 때 갈 곳</param>
    public void Draw(OwnedCompanion owned, CCompanionData data, Selectable leftTarget)
    {
        Setup();
        gameObject.SetActive(true);
        UsingStar = owned.GetSkillStar(data.skill);
        _cooldownRow.SetActive(!data.skill.isPassive);
        _cooldownLabel.text = string.Format(CooldownFormat, data.skill.cooldown);

        for (int i = 0; i < _cards.Length; i++)
        {
            CSkillInfo info = CSkillInfo.Build(owned, data, i + 1);
            _cards[i].gameObject.SetActive(info != null);

            if (info != null)
            {
                _cards[i].Draw(info, data.grade);
            }
        }

        if (_companionId != owned.companionId)
        {
            _companionId = owned.companionId;
            FocusedStar = UsingStar > 0 ? UsingStar : FindFirstStar();
        }

        LinkCards(leftTarget);
    }

    public void Hide()
    {
        _companionId = null;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 커서가 마지막에 있던 스킬 줄. 없으면 null
    /// </summary>
    public GameObject GetFirstSelected()
    {
        return FocusedStar > 0 ? _cards[FocusedStar - 1].gameObject : null;
    }

    // 꺼진 채로 시작하면 Awake가 늦게 불려 처음 그릴 때 연결한다
    private void Setup()
    {
        if (_isSetup)
        {
            return;
        }

        _isSetup = true;

        for (int i = 0; i < _cards.Length; i++)
        {
            _cards[i].OnFocused += HandleCardFocused;
            _cards[i].OnPicked += HandleCardPicked;
        }
    }

    private void LinkCards(Selectable leftTarget)
    {
        for (int i = 0; i < _cards.Length; i++)
        {
            Selectable card = _cards[i].GetComponent<Selectable>();
            card.navigation = CUINavigation.Make(FindCard(i, -1), FindCard(i, 1), leftTarget, null);
        }
    }

    // from에서 step 방향으로 다음에 켜져 있는 줄. 없으면 null
    private Selectable FindCard(int from, int step)
    {
        for (int i = from + step; i >= 0 && i < _cards.Length; i += step)
        {
            if (_cards[i].gameObject.activeSelf)
            {
                return _cards[i].GetComponent<Selectable>();
            }
        }

        return null;
    }

    private int FindFirstStar()
    {
        for (int i = 0; i < _cards.Length; i++)
        {
            if (_cards[i].gameObject.activeSelf)
            {
                return i + 1;
            }
        }

        return 0;
    }

    private void HandleCardFocused(int star)
    {
        FocusedStar = star;
    }

    private void HandleCardPicked(int star)
    {
        OnPicked?.Invoke(star);
    }
}
