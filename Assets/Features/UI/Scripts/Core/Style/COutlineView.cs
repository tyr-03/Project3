using UnityEngine;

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
