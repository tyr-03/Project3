/// <summary>
/// 타이틀에서 본 진행 기록 상태. CTitleProgress.Check가 돌려준다.
/// </summary>
public enum ETitleSaveState
{
    Empty,      // 진행 기록 파일이 없거나 모두 비어 있음
    Ready,      // 이어 할 진행 기록이 있음
    Invalid     // 읽을 수 없는 진행 기록 파일이 있음
}
