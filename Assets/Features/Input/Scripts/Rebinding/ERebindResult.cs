/// <summary>
/// 키 변경(리바인딩) 결과. CKeyRebinder.OnFinished로 전달
/// </summary>
public enum ERebindResult
{
    Changed,    // 새 입력으로 바뀜
    Canceled,   // 취소함
    Duplicate   // 이미 쓰는 입력이라 원래대로 되돌림
}
