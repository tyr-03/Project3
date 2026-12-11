using System;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[패널 안의 두 화면]
분류 화면(_categoryRoot) : 오디오 / 화면 / 조작 설정 버튼이 있는 첫 화면.
섹션 화면(_sectionScroll): 고른 분류의 실제 설정 항목들. 스크롤 안에 오디오·화면 섹션이 있고 하나만 켠다.
둘 중 하나만 켜지며, 뒤로가기는 "섹션 → 분류 → 메뉴" 순서로 나간다.

- 값 표시와 입력 처리는 각 섹션(CAudioSettingsSection, CDisplaySettingsSection)이 맡는다.
*/
#endregion
/// <summary>
/// 게임 설정 패널. 분류 화면(오디오 / 화면 / 조작 설정)과 섹션 화면을 오간다.
/// 사용 방법
///  - CombatPauseUI 프리팹 안에 있고 CPauseMenu가 Open() / Close() / Back()을 부른다. Back()은 패널 안에서 처리했으면 true.
///  - 요청은 OnBackRequested(메뉴로) / OnCloseRequested(닫기) / OnKeyBindingRequested(조작 설정 열기)로 알린다.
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
        // 자식 버튼이라 한 번만 등록
        _backButton.onClick.AddListener(OnBackClicked);
        _closeButton.onClick.AddListener(OnCloseClicked);
        _audioButton.onClick.AddListener(OnAudioClicked);
        _displayButton.onClick.AddListener(OnDisplayClicked);
        _keyBindingButton.onClick.AddListener(OnKeyBindingClicked);
        #endregion
    }

    private void OnDisable()
    {
        // 닫힐 때 한 번 디스크에 저장
        CGameSettings.Save();
    }
    #endregion

    /// <summary>
    /// 패널을 열고 항상 분류 화면부터 보여 준다.
    /// </summary>
    public void Open()
    {
        gameObject.SetActive(true);
        ShowCategories();
    }

    /// <summary>
    /// 패널을 닫는다. (OnDisable에서 설정이 저장된다)
    /// </summary>
    public void Close()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 섹션을 보고 있으면 분류 화면으로 돌아가고 true, 이미 분류 화면이면 false.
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

    /// <summary>
    /// 화면의 뒤로가기 버튼. 패널 안에서 한 단계 돌아가고, 더 갈 곳이 없으면 메뉴에 알린다.
    /// (키보드·패드 뒤로가기는 CPauseMenu가 Back()을 직접 부름)
    /// </summary>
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

    /// <summary>
    /// 분류 화면을 보여 준다.
    /// </summary>
    private void ShowCategories()
    {
        // 지금 화면을 먼저 꺼야 새 화면의 CSelectOnEnable이 선택을 가져감
        _sectionScroll.SetActive(false);
        _categoryRoot.SetActive(true);
    }

    /// <summary>
    /// 섹션 하나만 켜서 보여 준다.
    /// </summary>
    /// <param name="section">보여 줄 섹션 (_audioSection 또는 _displaySection)</param>
    private void ShowSection(GameObject section)
    {
        _categoryRoot.SetActive(false);
        _audioSection.SetActive(section == _audioSection);
        _displaySection.SetActive(section == _displaySection);
        _sectionScroll.SetActive(true);
    }
}
