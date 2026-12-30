using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 저장과 적용은 CGameSettings가 맡는다. 배경음, 효과음은 CSoundManager로 전달되고, 효과음 슬라이더는 UI 소리도 함께 조절한다.
- 씬에 CSoundManager가 없으면 배경음, 효과음은 값만 저장된다.
*/
#endregion
/// <summary>
/// 게임 설정의 오디오 섹션. 음량 슬라이더 3개(전체, 배경음, 효과음)를 CGameSettings 값과 이어 준다.
/// 사용 방법
///  - GameSettingsPanel 프리팹 안에 있다. 켜질 때 저장값을 채우므로 다른 코드에서 부를 것은 없다.
///  - 음량 값이 필요한 쪽은 CGameSettings에서 읽는다.
/// </summary>
public class CAudioSettingsSection : MonoBehaviour
{
    #region 인스펙터
    // 슬라이더 범위 0 ~ 1 (화면에는 0 ~ 100)
    [SerializeField] private Slider _masterSlider;
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private TMP_Text _masterValue;
    [SerializeField] private TMP_Text _bgmValue;
    [SerializeField] private TMP_Text _sfxValue;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_masterSlider == null || _bgmSlider == null || _sfxSlider == null
            || _masterValue == null || _bgmValue == null || _sfxValue == null)
        {
            Debug.LogError("[AudioSettingsSection] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _masterSlider.onValueChanged.AddListener(HandleMasterChanged);
        _bgmSlider.onValueChanged.AddListener(HandleBgmChanged);
        _sfxSlider.onValueChanged.AddListener(HandleSfxChanged);
        #endregion
    }

    private void OnEnable()
    {
        // 보일 때마다 저장값으로 맞춤 (SetValueWithoutNotify: 변경 이벤트 없이 값만)
        _masterSlider.SetValueWithoutNotify(CGameSettings.MasterVolume);
        _bgmSlider.SetValueWithoutNotify(CGameSettings.BgmVolume);
        _sfxSlider.SetValueWithoutNotify(CGameSettings.SfxVolume);
        RefreshTexts();
    }
    #endregion

    // 값을 기록하고 숫자 갱신
    private void HandleMasterChanged(float value)
    {
        CGameSettings.SetMasterVolume(value);
        RefreshTexts();
    }

    private void HandleBgmChanged(float value)
    {
        CGameSettings.SetBgmVolume(value);
        RefreshTexts();
    }

    private void HandleSfxChanged(float value)
    {
        CGameSettings.SetSfxVolume(value);
        RefreshTexts();
    }

    /// <summary>
    /// 슬라이더 옆 숫자를 0 ~ 100으로 표시 (0.5 → "50")
    /// </summary>
    private void RefreshTexts()
    {
        _masterValue.text = Mathf.RoundToInt(_masterSlider.value * 100.0f).ToString();
        _bgmValue.text = Mathf.RoundToInt(_bgmSlider.value * 100.0f).ToString();
        _sfxValue.text = Mathf.RoundToInt(_sfxSlider.value * 100.0f).ToString();
    }
}
