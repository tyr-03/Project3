using UnityEngine;

#region 상세 설명
/*
[윤곽선 그리는 방식을 갈아 끼우는 구조]
구역을 연결하는 쪽(캠프 허브 등)은 COutlineView 타입으로만 들고 Show / Hide만 부른다.
그래서 그리는 방식이 바뀌어도 연결하는 쪽 코드는 그대로다.

- 지금: CFrameOutlineView. 묶음 전체를 감싸는 사각 테두리 이미지 (셰이더 없음)
- 나중: 모양을 따라가는 윤곽선이 필요하면 이 클래스를 상속한 새 부품(예: CSilhouetteOutlineView)을 만들고,
  인스펙터에서 연결만 바꾼다.
*/
#endregion
/// <summary>
/// 3D 묶음의 윤곽선을 화면에 보이고 숨기는 부품의 부모 클래스
/// 사용 방법
///  - 직접 붙이지 않고, 상속한 부품(CFrameOutlineView 등)을 붙인다.
///  - 연결하는 쪽은 COutlineView로 받아 Show(묶음 부모) / Hide()를 부른다.
/// </summary>
public abstract class COutlineView : MonoBehaviour
{
    /// <summary>
    /// 묶음 부모 아래 오브젝트 전체의 윤곽선을 보인다. 이전 윤곽선은 지운다.
    /// </summary>
    /// <param name="root">묶음 부모</param>
    public abstract void Show(Transform root);

    /// <summary>
    /// 윤곽선을 숨긴다.
    /// </summary>
    public abstract void Hide();
}
