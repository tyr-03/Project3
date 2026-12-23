using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 대상 설정 팝업의 카드 하나 (슬롯 1~4 또는 "전체"). 카드를 누르면 다음 값, 카드 안 앞·뒤 화살표 버튼은 앞뒤 값
/// 사용 방법
///  - CTargetPriorityPopup이 Draw로 채우고, OnChangeRequested(카드, 방향)를 구독한다. 값을 실제로 바꾸는 일은 팝업이 한다.
///  - 앞·뒤 화살표 버튼은 마우스용이라 패드 이동(Navigation)에서 빠져 있다. 패드는 카드끼리만 오간다.
/// </summary>
public class CTargetPriorityCard : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Button _button;         // 카드 전체 (누르면 다음 값)
    [SerializeField] private Button _prevButton;     // <
    [SerializeField] private Button _nextButton;     // >
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _valueLabel;
    [SerializeField] private CanvasGroup _canvasGroup;
    [Tooltip("누를 수 없을 때 카드 투명도")]
    [SerializeField, Range(0f, 1f)] private float _disabledAlpha = 0.4f;
    [Tooltip("동료 얼굴. 전체 카드처럼 얼굴이 없는 카드는 비워 둔다")]
    [SerializeField] private Image _faceImage;
    #endregion

    #region 이벤트
    // OnChangeRequested: (이 카드, 방향). 방향 -1 = 앞 값, 1 = 다음 값
    public event Action<CTargetPriorityCard, int> OnChangeRequested;
    #endregion

    #region 프로퍼티
    public GameObject Selectable => _button.gameObject;     // 패드로 고르는 오브젝트
    public bool IsInteractable => _button.interactable;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_button == null || _prevButton == null || _nextButton == null
            || _nameLabel == null || _valueLabel == null || _canvasGroup == null)
        {
            Debug.LogError("[TargetPriorityCard] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 한 번만 등록
        _button.onClick.AddListener(OnClickCard);
        _prevButton.onClick.AddListener(OnClickPrev);
        _nextButton.onClick.AddListener(OnClickNext);
    }
    #endregion

    /// <summary>
    /// 카드를 그린다. 동료가 없는 슬롯은 isInteractable = false (흐리게, 누를 수 없음)
    /// </summary>
    /// <param name="cardName">동료 이름, "빈 슬롯", "전체"</param>
    /// <param name="face">동료 얼굴 그림. 빈 슬롯·전체 카드는 null</param>
    /// <param name="valueText">값 글자 (빈 슬롯은 "-")</param>
    public void Draw(string cardName, Sprite face, string valueText, bool isInteractable)
    {
        _nameLabel.text = cardName;
        _valueLabel.text = valueText;

        if (_faceImage != null)
        {
            _faceImage.sprite = face;
            // 그림이 없으면 흰 사각형 대신 숨김
            _faceImage.enabled = face != null;
        }

        _button.interactable = isInteractable;
        _prevButton.gameObject.SetActive(isInteractable);
        _nextButton.gameObject.SetActive(isInteractable);
        _canvasGroup.alpha = isInteractable ? 1.0f : _disabledAlpha;
    }

    /// <summary>
    /// Target 입력(팝업이 받음)처럼 바깥에서 앞뒤 값을 요청할 때
    /// </summary>
    public void RequestChange(int direction)
    {
        if (_button.interactable)
        {
            OnChangeRequested?.Invoke(this, direction);
        }
    }

    private void OnClickCard()
    {
        RequestChange(1);
    }

    private void OnClickPrev()
    {
        RequestChange(-1);
    }

    private void OnClickNext()
    {
        RequestChange(1);
    }
}
