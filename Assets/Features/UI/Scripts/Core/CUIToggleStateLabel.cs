using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
토글 옆에 지금 상태를 글자로 보여 준다. (스위치 왼쪽 "켜짐" / "꺼짐")
토글 값이 바뀔 때마다, 그리고 켜질 때 한 번 글자를 고친다. 토글 동작은 바꾸지 않는다.
*/
#endregion
/// <summary>
/// 토글의 켜짐·꺼짐을 글자로 보여 주는 표시. 토글과 같은 오브젝트나 자식에 붙인다.
/// 사용 방법
///  - _toggle과 _label을 연결한다. 글자는 상수(OnText / OffText)를 쓴다.
/// </summary>
public class CUIToggleStateLabel : MonoBehaviour
{
    #region 상수
    private const string OnText = "켜짐";
    private const string OffText = "꺼짐";
    #endregion

    #region 인스펙터
    [SerializeField] private Toggle _toggle;
    [SerializeField] private TMP_Text _label;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_toggle == null || _label == null)
        {
            Debug.LogError("[UIToggleStateLabel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }

    private void OnEnable()
    {
        _toggle.onValueChanged.AddListener(Apply);
        Apply(_toggle.isOn);
    }

    private void OnDisable()
    {
        _toggle.onValueChanged.RemoveListener(Apply);
    }
    #endregion

    private void Apply(bool isOn)
    {
        _label.text = isOn ? OnText : OffText;
    }
}
