using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [PT-01] 보유 동료 목록의 한 칸
/// </summary>
public class CCompanionListItem : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Button _button;
    [SerializeField] private Image _iconImage;
    [SerializeField] private Image _gradeFrame;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _starText;
    [SerializeField] private GameObject _partyMark;      // 편성 중 표시
    [SerializeField] private GameObject _selectedMark;   // 선택 표시
    #endregion

    #region 커스텀 (public)
    public void Setup(OwnedCompanion owned, CCompanionData data, bool inParty, bool selected, Action<string> onClick)
    {
        _iconImage.sprite = data.icon;
        _gradeFrame.color = CGradeColors.Get(data.grade);
        _nameText.text = data.displayName;
        _levelText.text = $"LV.{owned.Level}";
        _starText.text = $"★{owned.Star}";
        _partyMark.SetActive(inParty);
        _selectedMark.SetActive(selected);

        string id = owned.companionId;
        _button.onClick.RemoveAllListeners();
        _button.onClick.AddListener(() => onClick?.Invoke(id));
    }
    #endregion
}
