using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 고른 층의 특징(웨이브, 엘리트, 보스) 한 칸. 커서가 오면 설명 창을 띄우도록 알린다.
/// 사용 방법
///  - UIElevatorFloorRow 프리팹에 특징마다 하나씩 있다. 층 줄(CElevatorFloorRow)이 SetOn으로 있는지 정한다.
///  - 커서가 오고 가는 것은 OnFocused로 알린다. 없는 특징은 어둡게 두고 고를 수 없다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CElevatorTraitButton : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    #region 인스펙터
    [SerializeField] private EFloorTrait _trait;
    [Tooltip("그 층에 없을 때 켜는 어두운 덮개")]
    [SerializeField] private GameObject _dimCover;
    #endregion

    #region 내부 변수
    private Button _button;
    #endregion

    #region 프로퍼티
    public EFloorTrait Trait => _trait;
    public bool IsOn => Button.interactable;

    // 꺼져 있는 줄 안에서는 Awake보다 먼저 불릴 수 있어 쓸 때 찾는다
    public Button Button
    {
        get
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }

            return _button;
        }
    }
    #endregion

    #region 이벤트
    // 커서가 오면 true, 떠나면 false
    public event Action<CElevatorTraitButton, bool> OnFocused;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_dimCover == null)
        {
            Debug.LogError("[ElevatorTraitButton] 어두운 덮개(_dimCover)가 연결되지 않았습니다.", this);
            enabled = false;
        }
        #endregion
    }
    #endregion

    public void SetOn(bool isOn)
    {
        Button.interactable = isOn;
        _dimCover.SetActive(!isOn);
    }

    public void OnSelect(BaseEventData eventData)
    {
        OnFocused?.Invoke(this, true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        OnFocused?.Invoke(this, false);
    }
}
