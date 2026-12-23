using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 대상 우선순위 창의 한 줄. "얼굴 이름  ‹ 값 ›" 형태로, 좌우 버튼으로 값을 바꾼다.
/// 사용 방법
///  - CTargetPriorityPanel이 SetName / SetFace / SetValue / SetInteractable로 채우고, OnValueChanged(줄, 새 값)를 구독한다.
/// </summary>
public class CTargetPriorityRow : MonoBehaviour
{
    #region 상수
    private const int PriorityCount = 4;    // ETargetPriority 개수 (Close, Far, Strong, Weak)
    private const string CloseText = "가까운 적";
    private const string FarText = "먼 적";
    private const string StrongText = "강한 적";
    private const string WeakText = "약한 적";
    #endregion

    #region 인스펙터
    [SerializeField] private Image _faceImage;           // 동료 얼굴
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _valueLabel;
    [SerializeField] private Button _prevButton;
    [SerializeField] private Button _nextButton;
    [SerializeField] private CanvasGroup _canvasGroup;   // 비활성일 때 흐리게
    [Tooltip("좌우 버튼이 선택되면 줄 전체를 강조 (밝은 줄 + 왼쪽 막대 + 하늘색 값). 없어도 된다")]
    [SerializeField] private CUIRowStateView _rowView;
    #endregion

    #region 내부 변수
    private ETargetPriority _value;     // 지금 고른 우선순위
    #endregion

    #region 프로퍼티
    public ETargetPriority Value => _value;
    #endregion

    #region 이벤트
    // OnValueChanged: (이 줄, 새 값). 어느 줄인지 알 수 있게 this를 함께 보냄
    public event Action<CTargetPriorityRow, ETargetPriority> OnValueChanged;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_faceImage == null || _nameLabel == null || _valueLabel == null || _prevButton == null || _nextButton == null
            || _canvasGroup == null)
        {
            Debug.LogError("[TargetPriorityRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 한 번만 등록
        _prevButton.onClick.AddListener(OnClickPrev);
        _nextButton.onClick.AddListener(OnClickNext);

        // 선택은 줄이 아니라 좌우 버튼이 받으므로, 둘 중 하나가 선택돼 있으면 줄을 강조
        if (_rowView != null)
        {
            _rowView.SetSelectTargets(new GameObject[] { _prevButton.gameObject, _nextButton.gameObject });
        }
    }
    #endregion

    /// <summary>
    /// 우선순위의 화면 글자 (편성 화면의 대상 설정 팝업도 같은 글자를 쓴다)
    /// </summary>
    public static string GetText(ETargetPriority value)
    {
        switch (value)
        {
            case ETargetPriority.Close:
                return CloseText;

            case ETargetPriority.Far:
                return FarText;

            case ETargetPriority.Strong:
                return StrongText;

            case ETargetPriority.Weak:
                return WeakText;

            default:
                return value.ToString();
        }
    }

    /// <summary>
    /// 줄 왼쪽의 이름을 쓴다. (전체, ALPHA, 동료 이름)
    /// </summary>
    public void SetName(string rowName)
    {
        _nameLabel.text = rowName;
    }

    /// <summary>
    /// 이름 왼쪽의 얼굴을 그린다. 얼굴이 없으면(null) 숨긴다.
    /// </summary>
    public void SetFace(Sprite face)
    {
        _faceImage.sprite = face;
        _faceImage.enabled = face != null;
    }

    /// <summary>
    /// 값을 바꾸고 글자를 다시 그린다. (이벤트는 보내지 않는다)
    /// "전체" 줄이 다른 줄 값을 맞출 때 같은 알림이 반복되지 않게 하려고.
    /// </summary>
    public void SetValue(ETargetPriority value)
    {
        _value = value;
        _valueLabel.text = GetText(value);
    }

    /// <summary>
    /// 파티원이 없는 줄은 비활성으로 둔다. (흐리게)
    /// </summary>
    public void SetInteractable(bool isInteractable)
    {
        _prevButton.interactable = isInteractable;
        _nextButton.interactable = isInteractable;
        _canvasGroup.alpha = isInteractable ? 1.0f : 0.4f;
    }

    private void OnClickPrev()
    {
        ChangeValue(-1);
    }

    private void OnClickNext()
    {
        ChangeValue(1);
    }

    /// <summary>
    /// 값을 앞(-1) 또는 뒤(+1)로 하나 옮기고 알린다. 끝에서 넘기면 반대쪽 끝으로.
    /// </summary>
    private void ChangeValue(int direction)
    {
        int count = PriorityCount;
        int next = ((int)_value + direction + count) % count;

        SetValue((ETargetPriority)next);
        OnValueChanged?.Invoke(this, _value);
    }
}
