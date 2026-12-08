using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 설정 패널. 분류 화면(오디오 / 화면 / 조작 설정)과 섹션 화면을 오간다.
/// 값 표시와 입력 처리는 각 섹션(CAudioSettingsSection, CDisplaySettingsSection)이 맡고,
/// 조작 설정은 별도 패널이라 OnKeyBindingRequested로 알린다.
/// TODO: 설정값 저장방식 논의 (현재 PlayerPrefs.Save();)
/// </summary>
public class CGameSettingsPanel : MonoBehaviour
{
    #region 인스펙터
    [Header("버튼")]
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _closeButton;

    [Header("분류")]
    [SerializeField] private GameObject _categoryRoot;
    [SerializeField] private Button _audioButton;
    [SerializeField] private Button _displayButton;
    [SerializeField] private Button _keyBindingButton;

    [Header("섹션")]
    [SerializeField] private GameObject _sectionScroll;
    [SerializeField] private GameObject _audioSection;
    [SerializeField] private GameObject _displaySection;
    #endregion

    #region 이벤트
    public event Action OnBackRequested;
    public event Action OnCloseRequested;
    public event Action OnKeyBindingRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_backButton == null || _closeButton == null || _categoryRoot == null || _audioButton == null
            || _displayButton == null || _keyBindingButton == null || _sectionScroll == null
            || _audioSection == null || _displaySection == null)
        {
            Debug.LogError("[GameSettingsPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _backButton.onClick.AddListener(OnBackClicked);
        _closeButton.onClick.AddListener(OnCloseClicked);
        _audioButton.onClick.AddListener(OnAudioClicked);
        _displayButton.onClick.AddListener(OnDisplayClicked);
        _keyBindingButton.onClick.AddListener(OnKeyBindingClicked);
        #endregion
    }

    private void OnDisable()
    {
        // 패널이 닫힐 때 바뀐 설정을 PlayerPrefs.Save();한다.
        // TODO: 설정값 저장방식 논의
        CGameSettings.Save();
    }
    #endregion

    public void Open()
    {
        gameObject.SetActive(true);
        ShowCategories();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 섹션을 보고 있으면 분류 화면으로 돌아가고 true, 이미 분류 화면이면 false를 반환한다. (패널 밖으로 나갈 차례)
    /// </summary>
    public bool Back()
    {
        if (_categoryRoot.activeSelf)
        {
            return false;
        }

        ShowCategories();
        return true;
    }

    private void OnBackClicked()
    {
        if (!Back())
        {
            OnBackRequested?.Invoke();
        }
    }

    private void OnCloseClicked()
    {
        OnCloseRequested?.Invoke();
    }

    private void OnAudioClicked()
    {
        ShowSection(_audioSection);
    }

    private void OnDisplayClicked()
    {
        ShowSection(_displaySection);
    }

    private void OnKeyBindingClicked()
    {
        OnKeyBindingRequested?.Invoke();
    }

    private void ShowCategories()
    {
        _sectionScroll.SetActive(false);
        _categoryRoot.SetActive(true);
    }

    private void ShowSection(GameObject section)
    {
        _categoryRoot.SetActive(false);
        _audioSection.SetActive(section == _audioSection);
        _displaySection.SetActive(section == _displaySection);
        _sectionScroll.SetActive(true);
    }
}
