using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [PT-02, PT-03] 파티 슬롯 1칸 (4칸 중 하나)
/// </summary>
public class CPartySlotUI : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Button _slotButton;
    [SerializeField] private Button _unequipButton;
    [SerializeField] private Image _iconImage;
    [SerializeField] private Image _gradeFrame;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private GameObject _emptyMark;    // 빈 슬롯일 때 표시
    [SerializeField] private GameObject _selectedMark; // 이동할 슬롯으로 선택됨.
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// null이면 빈 슬롯
    /// </summary>
    /// <param name="index"></param>
    /// <param name="data"></param>
    /// <param name="selected"></param>
    /// <param name="onClick"></param>
    /// <param name="onUnequip"></param>
    public void Setup(int index, CCompanionData data, bool selected, Action<int> onClick, Action<int> onUnequip)
    {
        bool hasCompanion = data != null;

        _iconImage.gameObject.SetActive(hasCompanion);
        _nameText.gameObject.SetActive(hasCompanion);
        _unequipButton.gameObject.SetActive(hasCompanion);
        _emptyMark.SetActive(!hasCompanion);
        _selectedMark.SetActive(selected);

        if (hasCompanion)
        {
            _iconImage.sprite = data.icon;
            _gradeFrame.color = CGradeColors.Get(data.grade);
            _nameText.text = data.displayName;
        }
        else
        {
            _gradeFrame.color = Color.white;
        }

        _slotButton.onClick.RemoveAllListeners();
        _slotButton.onClick.AddListener(() => onClick?.Invoke(index));

        _unequipButton.onClick.RemoveAllListeners();
        _unequipButton.onClick.AddListener(() => onUnequip?.Invoke(index));
    }
    #endregion

}
