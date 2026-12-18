public class CSoundControllerUI : CSoundController
{
    /// <summary>
    /// 버튼에 String을 입력하여 연결
    /// </summary>
    /// <param name="name"></param>
    public void PlayUISound(string name)
    {
        _source.PlayOneShot(_soundClip.Clips[name]);
    }
}
