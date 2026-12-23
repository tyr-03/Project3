using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[접기 버튼의 두 모습]
목록 아래 버튼은 펼친 상태와 접힌 상태의 모습이 다르다.
- 펼침: 낮은 버튼(44)에 "목록 접기", 화살표 위
- 접힘: 높은 버튼(60)에 "구역 목록", 화살표 아래, 왼쪽 밝은 칸과 아래 강조선
화살표 회전은 CSideMenu가 하고, 여기서는 글자·높이·접힘 장식만 바꾼다. (접고 펴는 동작과 모습을 나눔)
*/
#endregion
/// <summary>
/// 구역 목록(CSideMenu)의 접기 버튼 모습을 펼침·접힘 상태에 맞춘다.
/// 사용 방법
///  - 접기 버튼에 붙이고 _sideMenu, 글자, 높이를 바꿀 LayoutElement, 접혔을 때만 켤 장식을 연결한다.
///  - 다른 코드에서 부를 것은 없다. CSideMenu.OnExpandedChanged를 스스로 구독한다.
/// </summary>
public class CSideMenuToggleView : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CSideMenu _sideMenu;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private LayoutElement _layout;
    [Tooltip("접혔을 때만 켜는 장식 (왼쪽 밝은 칸, 아래 강조선 등)")]
    [SerializeField] private GameObject _collapsedDecor;

    [SerializeField] private string _expandedText = "목록 접기";
    [SerializeField] private string _collapsedText = "구역 목록";
    [SerializeField] private float _expandedHeight = 44.0f;
    [SerializeField] private float _collapsedHeight = 60.0f;
    [SerializeField] private float _expandedFontSize = 18.0f;
    [SerializeField] private float _collapsedFontSize = 21.0f;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_sideMenu == null || _label == null || _layout == null)
        {
            Debug.LogError("[SideMenuToggleView] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }

    private void OnEnable()
    {
        // 처음 상태는 CSideMenu가 Start에서 알려 줌. 다시 켜질 때는 지금 상태로 맞춤
        _sideMenu.OnExpandedChanged += HandleExpandedChanged;
        HandleExpandedChanged(_sideMenu.IsExpanded);
    }

    private void OnDisable()
    {
        _sideMenu.OnExpandedChanged -= HandleExpandedChanged;
    }
    #endregion

    /// <summary>
    /// 펼침·접힘 상태의 글자, 높이, 장식을 맞춘다.
    /// </summary>
    /// <param name="isExpanded">펼쳤으면 true</param>
    private void HandleExpandedChanged(bool isExpanded)
    {
        _label.text = isExpanded ? _expandedText : _collapsedText;
        _label.fontSize = isExpanded ? _expandedFontSize : _collapsedFontSize;
        _layout.preferredHeight = isExpanded ? _expandedHeight : _collapsedHeight;

        if (_collapsedDecor != null)
        {
            _collapsedDecor.SetActive(!isExpanded);
        }
    }
}
