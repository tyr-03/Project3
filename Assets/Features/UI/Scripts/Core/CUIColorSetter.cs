using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 같은 오브젝트의 그래픽(이미지, 글자)을 CUIColors의 색으로 칠한다.
/// 사용 방법
///  - 색이 늘 같은 이미지나 글자에 붙이고 인스펙터에서 색 이름과 불투명도를 고른다. 고르면 편집 중에도 바로 칠해진다.
///  - 상태에 따라 색이 바뀌는 그래픽에는 붙이지 않는다. 그 색은 상태를 아는 코드가 칠한다.
/// </summary>
[RequireComponent(typeof(Graphic))]
public class CUIColorSetter : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private EUIColor _color;
    [Tooltip("불투명도. 0이면 안 보이고 1이면 뒤가 비치지 않는다")]
    [Range(0f, 1f)]
    [SerializeField] private float _alpha = 1f;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        Apply();
    }

    // 인스펙터에서 값을 바꾸면 바로 칠한다
    private void OnValidate()
    {
        Apply();
    }
    #endregion

    private void Apply()
    {
        Color color = CUIColors.Get(_color);
        color.a = _alpha;
        GetComponent<Graphic>().color = color;
    }
}
