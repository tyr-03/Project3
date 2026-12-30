using UnityEngine.UI;

/// <summary>
/// 방향키, 패드 이동을 직접 정할 때 쓰는 도우미. 자동 이동이 엉뚱한 곳으로 빠지는 화면에서 쓴다.
/// 사용 방법
///  - button.navigation = CUINavigation.Make(위, 아래, 왼쪽, 오른쪽); 갈 곳이 없는 방향은 null
/// </summary>
public static class CUINavigation
{
    public static Navigation Make(Selectable up, Selectable down, Selectable left, Selectable right)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = left;
        navigation.selectOnRight = right;
        return navigation;
    }
}
