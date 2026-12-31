using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 엘리베이터 화면에서 고른 층의 출현 적 한 칸. 그림만 보여 준다.
/// 사용 방법
///  - UIElevatorFloorRow 프리팹의 적 칸마다 붙어 있다. 층 줄(CElevatorFloorRow)이 Show로 그림을 넣는다.
/// </summary>
public class CElevatorEnemySlot : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Image _art;
    [Tooltip("적 그림의 높이. 폭은 그림 비율대로 정한다")]
    [SerializeField] private float _artHeight = 200.0f;
    [Tooltip("정체를 모르는 그림의 높이")]
    [SerializeField] private float _unknownHeight = 152.0f;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_art == null)
        {
            Debug.LogError("[ElevatorEnemySlot] 적 그림(_art)이 연결되지 않았습니다.", this);
            enabled = false;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 그림을 넣는다.
    /// </summary>
    /// <param name="art">적 그림</param>
    /// <param name="isUnknown">정체를 모르는 그림이면 true (칸 가운데에 작게 놓는다)</param>
    public void Show(Sprite art, bool isUnknown)
    {
        float height = isUnknown ? _unknownHeight : _artHeight;
        float width = art != null ? height * art.rect.width / art.rect.height : height;

        _art.sprite = art;
        _art.enabled = art != null;
        _art.rectTransform.sizeDelta = new Vector2(width, height);
    }
}
