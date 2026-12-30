using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
- 켜져 있는 동안만 목록(CGuideTargetList)에 올라간다. 꺼진 화면의 대상은 없는 것으로 본다.
- 보이는지는 부모까지의 CanvasGroup 투명도도 함께 본다. 화면이 바뀌는 중이라 반투명하면 아직 보이지 않는 것이다.
- 캠프 구역 줄이면 _slot을 연결한다. 줄과 짝인 3D 구역도 함께 밝아지고, 어느 쪽을 눌러도 된다.
- 실행 중에 만드는 목록(카드 등)은 목록에 붙이고 _usesFirstButton을 켠다. 첫 번째 버튼을 가리킨다.
- 감추기는 이 오브젝트의 CanvasGroup으로 한다. 자리를 그대로 두어 옆 버튼이 밀리지 않는다.
*/
#endregion
/// <summary>
/// 안내가 가리키거나 감출 버튼, 화면에 붙이는 이름표
/// 사용 방법
///  - 버튼이나 화면에 붙이고 _data에 이름표 에셋을 연결한다. 안내에서 같은 에셋을 쓰면 짝이 된다.
/// </summary>
public class CGuideTarget : MonoBehaviour
{
    #region 상수
    private const float VisibleAlpha = 0.99f;
    #endregion

    #region 인스펙터
    [SerializeField] private CGuideTargetData _data;
    [Tooltip("캠프 구역 줄일 때 연결한다. 짝인 3D 구역도 함께 가리킨다")]
    [SerializeField] private CCampSlot _slot;
    [Tooltip("켜면 자식 중 첫 번째 버튼을 가리킨다. 실행 중에 만드는 목록에 쓴다")]
    [SerializeField] private bool _usesFirstButton;
    #endregion

    #region 내부 변수
    private Button _button;             // 이 오브젝트의 버튼 (화면에 붙였으면 null)
    private CanvasGroup _hideGroup;     // 감출 때 쓰는 그룹
    private bool _isHidden;
    #endregion

    #region 프로퍼티
    public CGuideTargetData Data => _data;
    // 마지막으로 눌린 시각 (Time.unscaledTime). 누른 적이 없으면 음수
    public float LastPressedTime { get; private set; } = -1f;
    public bool IsVisible => isActiveAndEnabled && !_isHidden && HasVisibleGroups();
    // 보이고, 누를 버튼도 지금 누를 수 있는지
    public bool CanPress => IsVisible && IsPressable(GetPressObject());
    // 밝게 남길 자리
    public RectTransform Rect
    {
        get
        {
            GameObject target = GetPressObject();
            return (RectTransform)(target != null ? target.transform : transform);
        }
    }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_data == null)
        {
            Debug.LogError("[GuideTarget] 이름표가 연결되지 않았습니다: " + name, this);
            enabled = false;
            return;
        }
        #endregion

        _button = GetComponent<Button>();

        if (_button != null)
        {
            _button.onClick.AddListener(HandleClicked);
        }
    }

    private void OnEnable()
    {
        CGuideTargetList.Add(this);
    }

    private void OnDisable()
    {
        CGuideTargetList.Remove(this);
    }
    #endregion

    /// <summary>
    /// 접힌 목록 안의 줄이면 목록을 펼친다. (가리키기 전에 부름)
    /// </summary>
    public void Reveal()
    {
        CSideMenu menu = _slot != null ? GetComponentInParent<CSideMenu>() : null;

        if (menu != null)
        {
            menu.SetExpanded(true);
        }
    }

    /// <summary>
    /// 가리키는 버튼을 누른 것과 같은 일을 한다. (확인 입력)
    /// </summary>
    public void Press()
    {
        GameObject target = GetPressObject();

        if (target != null && IsPressable(target))
        {
            ExecuteEvents.Execute(target, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }
    }

    /// <summary>
    /// 자리는 그대로 두고 감추거나 다시 보인다. 감춘 버튼은 누를 수 없다.
    /// </summary>
    public void SetHidden(bool isHidden)
    {
        if (_isHidden == isHidden)
        {
            return;
        }

        _isHidden = isHidden;

        if (_hideGroup == null)
        {
            _hideGroup = CUICanvasGroup.GetOrAdd(gameObject);
        }

        _hideGroup.alpha = isHidden ? 0f : 1f;
        _hideGroup.interactable = !isHidden;
        _hideGroup.blocksRaycasts = !isHidden;
    }

    /// <summary>
    /// 짝인 3D 구역의 범위. 구역이 없으면 false
    /// </summary>
    public bool TryGetZoneBounds(out Bounds bounds)
    {
        bounds = new Bounds();

        if (_slot == null || _slot.Zone == null)
        {
            return false;
        }

        Collider zoneCollider = _slot.Zone.GetComponentInChildren<Collider>();

        if (zoneCollider == null)
        {
            return false;
        }

        bounds = zoneCollider.bounds;
        return true;
    }

    private void HandleClicked()
    {
        LastPressedTime = Time.unscaledTime;
    }

    // 실제로 누를 오브젝트. 목록이 비어 있으면 null
    private GameObject GetPressObject()
    {
        if (!_usesFirstButton)
        {
            return gameObject;
        }

        Button first = GetComponentInChildren<Button>();
        return first != null ? first.gameObject : null;
    }

    private bool IsPressable(GameObject target)
    {
        return target != null && CUISelection.CanSelect(target);
    }

    // 부모까지 올라가며 투명한 그룹이 있는지 본다
    private bool HasVisibleGroups()
    {
        Transform current = transform;

        while (current != null)
        {
            CanvasGroup group;

            if (current.TryGetComponent(out group) && group.alpha < VisibleAlpha)
            {
                return false;
            }

            current = current.parent;
        }

        return true;
    }
}
