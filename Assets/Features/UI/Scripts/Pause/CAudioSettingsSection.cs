using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
TODO: [요청 · 사운드 담당] 음량을 실제 소리에 반영할 함수 (지금은 CGameSettings에 저장만 한다)
      예: public void ApplyVolumes(float master, float bgm, float sfx);  → 연결: 각 OnXxxChanged에서 호출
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
        _masterSlider.onValueChanged.AddListener(OnMasterChanged);
        _bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        _sfxSlider.onValueChanged.AddListener(OnSfxChanged);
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
