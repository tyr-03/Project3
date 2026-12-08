using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 설정의 오디오 섹션. 음량 슬라이더 3개(전체, 배경음, 효과음)의 값 표시와 입력 처리를 담당한다.
/// TODO: 효과음 실제로 변경 반영하기
/// </summary>
public class CAudioSettingsSection : MonoBehaviour
{
    #region 인스펙터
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
        _masterSlider.onValueChanged.AddListener(OnMasterChanged);
        _bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        _sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        #endregion
    }

    private void OnEnable()
    {
        // TODO: 효과음 실제로 변경 반영하기
        // SetValueWithoutNotify는 값만 바꾸고 변경 이벤트를 발생시키지 않는다.
        _masterSlider.SetValueWithoutNotify(CGameSettings.MasterVolume);
        _bgmSlider.SetValueWithoutNotify(CGameSettings.BgmVolume);
        _sfxSlider.SetValueWithoutNotify(CGameSettings.SfxVolume);
        RefreshTexts();
    }
    #endregion

    private void OnMasterChanged(float value)
    {
        CGameSettings.SetMasterVolume(value);
        RefreshTexts();
    }

    private void OnBgmChanged(float value)
    {
        CGameSettings.SetBgmVolume(value);
        RefreshTexts();
    }

    private void OnSfxChanged(float value)
    {
        CGameSettings.SetSfxVolume(value);
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        _masterValue.text = Mathf.RoundToInt(_masterSlider.value * 100.0f).ToString();
        _bgmValue.text = Mathf.RoundToInt(_bgmSlider.value * 100.0f).ToString();
        _sfxValue.text = Mathf.RoundToInt(_sfxSlider.value * 100.0f).ToString();
    }
}
