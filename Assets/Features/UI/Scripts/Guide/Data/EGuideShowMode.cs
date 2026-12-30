using UnityEngine;

/// <summary>
/// 안내를 다시 보여 주는 규칙
/// </summary>
public enum EGuideShowMode
{
    [InspectorName("한 번만")]
    Once,
    [InspectorName("못 깬 층에서만")]
    UntilCleared
}
