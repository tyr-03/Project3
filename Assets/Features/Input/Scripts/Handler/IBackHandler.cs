/// <summary>
/// 뒤로가기를 받는 창. CBackKeyStack에 올려 두면 맨 위 창부터 HandleBack이 불린다.
/// </summary>
public interface IBackHandler
{
    /// <summary>
    /// 뒤로가기 처리. 처리했으면 true, 지금 처리할 수 없으면 false (아래 창으로 넘어감)
    /// </summary>
    bool HandleBack();
}
