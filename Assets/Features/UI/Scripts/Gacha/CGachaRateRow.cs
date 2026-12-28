using UnityEngine;
using TMPro;

/// <summary>
/// 확률 정보 창의 한 줄 (이름, 개별 확률).
/// 사용 방법
///  - UIGachaRateRow, UIGachaRateLine 프리팹에 있다. CGachaRatePopup과 CGachaRateGroup이 만들어 Draw를 부른다.
/// </summary>
public class CGachaRateRow : MonoBehaviour
{
    #region 상수
    // 소수점 아래는 세 자리까지, 뒤에 남는 0은 쓰지 않음
    public const string RateFormat = "{0:0.###}%";
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _rateLabel;
    [Tooltip("한 줄 걸러 켜는 바탕. 없어도 된다")]
    [SerializeField] private GameObject _stripe;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_nameLabel == null || _rateLabel == null)
        {
            Debug.LogError("[GachaRateRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 한 줄을 그린다.
    /// </summary>
    /// <param name="displayName">동료나 총기 이름</param>
    /// <param name="rate">확률 (퍼센트, 예: 2.5)</param>
    /// <param name="hasStripe">바탕을 켤지</param>
    public void Draw(string displayName, float rate, bool hasStripe)
    {
        _nameLabel.text = displayName;
        _rateLabel.text = string.Format(RateFormat, rate);

        if (_stripe != null)
        {
            _stripe.SetActive(hasStripe);
        }
    }
}
