using UnityEngine;

/// <summary>
/// 게임 설정 패널. 오디오 섹션과 화면 섹션 중 하나를 보여 준다. 분류 버튼과 뒤로가기는 CSettingsMenu가 맡는다.
/// 사용 방법
///  - 공용 설정 화면(CSettingsMenu)이 OpenAudio() / OpenDisplay() / Close()를 부른다.
///  - 값 표시와 입력 처리는 각 섹션(CAudioSettingsSection, CDisplaySettingsSection)이 맡는다.
/// </summary>
public class CGameSettingsPanel : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private GameObject _audioSection;
    [SerializeField] private GameObject _displaySection;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_audioSection == null || _displaySection == null)
        {
            Debug.LogError("[GameSettingsPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnDisable()
    {
        // 닫힐 때 한 번 디스크에 저장
        CGameSettings.Save();
    }
    #endregion

    public void OpenAudio()
    {
        ShowSection(_audioSection);
    }

    public void OpenDisplay()
    {
        ShowSection(_displaySection);
    }

    /// <summary>
    /// 패널을 닫는다. (OnDisable에서 설정이 저장된다)
    /// </summary>
    public void Close()
    {
        gameObject.SetActive(false);
    }

    // 섹션 하나만 켜서 보여 준다
    private void ShowSection(GameObject section)
    {
        // 껐다 켜야 섹션의 CSelectOnEnable이 첫 항목을 다시 선택함
        gameObject.SetActive(false);
        _audioSection.SetActive(section == _audioSection);
        _displaySection.SetActive(section == _displaySection);
        gameObject.SetActive(true);
    }
}
