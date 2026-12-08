using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 키 설정 목록의 한 줄 (항목 이름 + 주 조작키 버튼 + 보조 조작키 버튼)
/// 모양은 프리팹에서 정하고, 코드는 텍스트와 버튼 동작만 채운다.
/// </summary>
public class CKeyBindingRow : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private Button _mainButton;
    [SerializeField] private TMP_Text _mainLabel;
    [SerializeField] private Button _subButton;
    [SerializeField] private TMP_Text _subLabel;
    #endregion

    /// <summary>
    /// 클릭 함수가 null이면 바꿀 수 없는 칸이므로 버튼을 막는다.
    /// </summary>
    public void Setup(string title, string mainText, string subText, Action onMainClick, Action onSubClick)
    {
        _titleLabel.text = title;
        _mainLabel.text = mainText;
        _subLabel.text = subText;

        _mainButton.interactable = onMainClick != null;
        _mainButton.onClick.RemoveAllListeners();
        _mainButton.onClick.AddListener(() => onMainClick?.Invoke());

        _subButton.interactable = onSubClick != null;
        _subButton.onClick.RemoveAllListeners();
        _subButton.onClick.AddListener(() => onSubClick?.Invoke());
    }
}
