using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 모델 미리보기 그림(RawImage)을 마우스 왼쪽으로 좌우로 끌어 모델을 돌리는 부품.
/// 사용 방법
///  - CModelPreview가 연결한 RawImage 오브젝트에 붙이고 _preview에 그 CModelPreview를 연결한다.
///  - 돌리는 속도는 CModelPreview의 _dragSpeed에서 정한다.
/// </summary>
public class CModelPreviewDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    #region 인스펙터
    [SerializeField] private CModelPreview _preview;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_preview == null)
        {
            Debug.LogError("[ModelPreviewDrag] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnDisable()
    {
        // 끄는 도중에 창이 닫혀도 자동 회전이 멈춘 채로 남지 않게
        if (_preview != null)
        {
            _preview.SetDragging(false);
        }
    }
    #endregion

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (enabled && eventData.button == PointerEventData.InputButton.Left)
        {
            _preview.SetDragging(true);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (enabled && eventData.button == PointerEventData.InputButton.Left)
        {
            _preview.RotateByDrag(eventData.delta.x);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (enabled && eventData.button == PointerEventData.InputButton.Left)
        {
            _preview.SetDragging(false);
        }
    }
}