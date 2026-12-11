using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
- Image는 Image Type: Filled로 둔다. (예: Radial 360, 위에서 시계 방향 → 버튼 테두리를 한 바퀴)
- 버튼 진행도와 ExternalProgress 중 큰 값을 그린다.
- 그리기만 하고 판단은 하지 않는다.
*/
#endregion
/// <summary>
/// 길게 누르기 게이지. CHoldButton의 진행도를 Image(Filled)의 fillAmount로 그린다.
/// 사용 방법
///  - CHoldButton과 같은 오브젝트에 붙이고 버튼과 게이지 Image를 연결한다. Repeat 모드 버튼에는 붙이지 않는다.
///  - 버튼 밖 입력(예: 전투 키 E의 Hold)도 같은 게이지에 보이려면 쓰는 쪽에서 ExternalProgress(0~1)를 매 프레임 넣는다.
/// </summary>
public class CHoldGauge : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CHoldButton _holdButton;
    [SerializeField] private Image _fill;
    #endregion

    #region 프로퍼티
    // 버튼 밖 입력의 진행도 (0 ~ 1). 쓰지 않으면 0
    public float ExternalProgress { get; set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_holdButton == null || _fill == null)
        {
            Debug.LogError("[HoldGauge] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _fill.fillAmount = 0.0f;
    }

    private void OnDisable()
    {
        ExternalProgress = 0.0f;
        _fill.fillAmount = 0.0f;
    }

    private void Update()
    {
        // 매 프레임 바뀌는 값이라 매 프레임 읽어서 그림
        _fill.fillAmount = Mathf.Clamp01(Mathf.Max(_holdButton.Progress, ExternalProgress));
    }
    #endregion
}
