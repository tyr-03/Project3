using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 복제 코어를 쓰는 소환 버튼. 횟수 글자와 가격을 그리고, 코어가 모자라면 누를 수 없게 한다.
/// 사용 방법
///  - UIGacha 프리팹의 1회, 10회 소환 버튼과 결과 창의 다시 소환 버튼에 있다.
///  - 여는 쪽이 Draw(글자, 가격, 살 수 있는지)를 부르고, 누름은 Button.onClick으로 받는다.
/// </summary>
public class CGachaPullButton : MonoBehaviour
{
    #region 상수
    private const string CostFormat = "{0:N0}";
    #endregion

    #region 인스펙터
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private TMP_Text _costLabel;
    [Tooltip("누를 수 있을 때만 켜는 테두리. 없어도 된다")]
    [SerializeField] private GameObject _outline;
    #endregion

    #region 프로퍼티
    public Button Button => _button;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_button == null || _label == null || _costLabel == null)
        {
            Debug.LogError("[GachaPullButton] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 버튼을 그린다.
    /// </summary>
    /// <param name="text">버튼 글자 (예: 10회 소환)</param>
    /// <param name="cost">필요한 복제 코어 수</param>
    /// <param name="canPay">코어가 충분한지. 모자라면 글자가 흐려지고 가격이 빨간색이 된다</param>
    public void Draw(string text, int cost, bool canPay)
    {
        _label.text = text;
        _label.color = CUIColors.Get(canPay ? EUIColor.Text : EUIColor.SubText);
        _costLabel.text = string.Format(CostFormat, cost);
        _costLabel.color = CUIColors.Get(canPay ? EUIColor.Text : EUIColor.Decrease);
        _button.interactable = canPay;

        if (_outline != null)
        {
            _outline.SetActive(canPay);
        }
    }
}
