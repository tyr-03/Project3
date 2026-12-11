using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 키 설정 목록의 한 줄 (항목 이름 + 주 조작키 버튼 + 보조 조작키 버튼). 모양은 프리팹 UIKeyBindingRow에서 정한다.
/// 사용 방법
///  - CKeyBindingPanel이 Setup(이름, 액션, 주 번호, 보조 번호, 주 클릭 시 함수, 보조 클릭 시 함수)으로 채운다.
/// </summary>
public class CKeyBindingRow : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private Button _mainButton;
    [SerializeField] private CInputPromptIcon _mainIcon;
    [SerializeField] private Button _subButton;
    [SerializeField] private CInputPromptIcon _subIcon;
    #endregion

    /// <summary>
    /// 바인딩 번호가 -1이면 키가 없는 빈 칸이다. 클릭 함수가 null이면 바꿀 수 없는 칸이므로 버튼을 막는다.
    /// </summary>
    /// <param name="title">항목 이름 (예: 스킬 1)</param>
    /// <param name="action">이 줄이 보여 줄 액션</param>
    /// <param name="mainIndex">주 조작키 바인딩 번호 (없으면 -1)</param>
    /// <param name="subIndex">보조 조작키 바인딩 번호 (없으면 -1)</param>
    /// <param name="onMainClick">주 조작키 버튼을 눌렀을 때 할 일 (없으면 null)</param>
    /// <param name="onSubClick">보조 조작키 버튼을 눌렀을 때 할 일 (없으면 null)</param>
    public void Setup(string title, InputAction action, int mainIndex, int subIndex, Action onMainClick, Action onSubClick)
    {
        _titleLabel.text = title;
        _mainIcon.ShowBinding(action, mainIndex);
        _subIcon.ShowBinding(action, subIndex);

        /*
        줄을 재사용하므로 이전에 등록한 동작을 먼저 지움
        */
        _mainButton.interactable = onMainClick != null;
        _mainButton.onClick.RemoveAllListeners();
        _mainButton.onClick.AddListener(() => onMainClick?.Invoke());

        _subButton.interactable = onSubClick != null;
        _subButton.onClick.RemoveAllListeners();
        _subButton.onClick.AddListener(() => onSubClick?.Invoke());
    }
}
