using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 버튼을 마우스로 눌렀는지 확인 입력으로 눌렀는지 구분해서 알린다.
/// 사용 방법
///  - Button이 있는 오브젝트에 붙이고 OnPressed(마우스면 true)를 구독한다. Button의 onClick은 쓰지 않는다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CPressListener : MonoBehaviour, ISubmitHandler, IPointerClickHandler
{
    #region 내부 변수
    private Button _button;
    #endregion

    #region 이벤트
    public event Action<bool> OnPressed;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _button = GetComponent<Button>();
    }
    #endregion

    public void OnSubmit(BaseEventData eventData)
    {
        Press(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Press(true);
        }
    }

    private void Press(bool isMouse)
    {
        if (_button.IsInteractable())
        {
            OnPressed?.Invoke(isMouse);
        }
    }
}
