using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 누를 수 없는 버튼을 흐리게 보여 준다.
/// 사용 방법
///  - Button과 CanvasGroup이 있는 오브젝트에 붙인다. 코드는 Button의 interactable만 바꾸면 된다.
/// </summary>
[RequireComponent(typeof(Button), typeof(CanvasGroup))]
public class CDisabledDim : MonoBehaviour
{
    #region 인스펙터
    [SerializeField, Range(0f, 1f)] private float _disabledAlpha = 0.45f;
    #endregion

    #region 내부 변수
    private Button _button;
    private CanvasGroup _group;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _button = GetComponent<Button>();
        _group = GetComponent<CanvasGroup>();
    }

    private void Update()
    {
        _group.alpha = _button.interactable ? 1f : _disabledAlpha;
    }
    #endregion
}
