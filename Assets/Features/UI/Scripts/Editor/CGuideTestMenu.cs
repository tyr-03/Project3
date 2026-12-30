using UnityEngine;
using UnityEditor;

/// <summary>
/// 안내를 시험할 때 쓰는 에디터 메뉴
/// </summary>
public static class CGuideTestMenu
{
    // 처음 하는 사람처럼 모든 안내를 다시 보게 한다. 세이브는 지우지 않는다
    [MenuItem("Tools/Guide/본 기록 지우기")]
    private static void ClearRecord()
    {
        CGuideRecord.Clear();
        Debug.Log("[GuideTestMenu] 안내 본 기록을 지웠습니다.");
    }

    [MenuItem("Tools/Guide/지금 안내 건너뛰기")]
    private static void SkipCurrent()
    {
        CGuidePlayer player = Object.FindObjectOfType<CGuidePlayer>();

        if (player != null)
        {
            player.SkipCurrent();
        }
    }

    [MenuItem("Tools/Guide/지금 안내 건너뛰기", true)]
    private static bool CanSkipCurrent()
    {
        return Application.isPlaying;
    }
}
