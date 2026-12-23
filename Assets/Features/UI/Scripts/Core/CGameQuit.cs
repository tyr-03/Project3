using UnityEngine;

/// <summary>
/// 게임을 끄는 공용 함수. 타이틀·캠프·전투의 종료 버튼이 모두 이 함수를 쓴다.
/// 사용 방법
///  - 확인 창에서 [종료]를 눌렀을 때 CGameQuit.Quit()을 부른다.
///  - 끄기 전에 할 일(전투 정산 등)은 부르는 쪽이 먼저 끝낸다.
/// </summary>
public static class CGameQuit
{
    /// <summary>
    /// 게임을 끈다. 에디터에서는 Application.Quit이 동작하지 않으므로 플레이 모드를 끝낸다.
    /// </summary>
    public static void Quit()
    {
        Debug.Log("[GameQuit] 게임 종료");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
