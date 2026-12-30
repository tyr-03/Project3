using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
타이틀 메뉴에서 여는 크레딧 화면 (가운데 자동 롤링).

- 내용은 CCreditsData 에셋에서 읽어 처음 한 번 줄을 만든다. (부문 제목 _sectionTemplate, 역할과 이름 줄 _rowTemplate 복제)
- 열면 맨 위에서 _startDelay초 기다린 뒤 초당 _scrollSpeed 픽셀로 올라간다. 끝에 닿으면 멈추고 안내가 "다시 보기"가 된다.
- 일시정지, 재생은 메뉴 입력의 일시정지(Menu/Pause) 액션. 안내 줄도 그 액션의 실제 아이콘을 쓴다.
  끝난 뒤 다시 누르면 처음부터 다시 본다. 마우스 휠, 끌기로 직접 움직이면 일시정지된다.
- 열면 [돌아가기] 버튼을 먼저 선택한다. [돌아가기]와 뒤로가기는 같은 일을 한다. 창 오브젝트를 끄고 OnClosed로 알린다.
- 창 닫기 등록은 OnDisable의 CloseWindow(false)가 하고, 선택은 알림을 받은 CTitleMenu가 메뉴 버튼으로 옮긴다.
*/
#endregion
/// <summary>
/// 크레딧 창. 내용 채우기, 자동 롤링, 열고 닫기와 뒤로가기를 맡는다.
/// 사용 방법
///  - Open()으로 연다.
///  - OnClosed를 구독해 닫힌 것을 받는다. 뒤로가기는 창이 스스로 닫기로 처리한다.
/// </summary>
public class CCreditsPanel : CUIWindow
{
    #region 상수
    private const string PauseFormat = "{Menu/Pause}  일시정지";
    private const string PlayFormat = "{Menu/Pause}  재생";
    private const string ReplayFormat = "{Menu/Pause}  다시 보기";
    #endregion

    #region 인스펙터
    [SerializeField] private Button _returnButton;

    [Header("내용")]
    [SerializeField] private CCreditsData _data;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private CUserScrollNotifier _userScroll;   // 휠, 끌기 알림 (ScrollRect와 같은 오브젝트)
    [SerializeField] private RectTransform _content;
    [SerializeField] private TMP_Text _sectionTemplate;     // 부문 제목 (꺼 둔 원본)
    [SerializeField] private GameObject _rowTemplate;       // 역할, 이름 줄 (꺼 둔 원본)
    [SerializeField] private TMP_Text _rowRoleLabel;        // 원본 줄의 역할 글자
    [SerializeField] private TMP_Text _rowNameLabel;        // 원본 줄의 이름 글자

    [Header("자동 롤링")]
    [SerializeField] private CInputPromptLabel _guide;
    [SerializeField] private float _scrollSpeed = 42f;      // 초당 픽셀
    [SerializeField] private float _startDelay = 2f;
    #endregion

    #region 내부 변수
    private bool _isBuilt;
    private bool _isPaused;
    private bool _isEnded;
    private float _startTime;
    private string _shownFormat;
    #endregion

    #region 이벤트
    public event Action OnClosed;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_returnButton == null || _data == null || _scroll == null || _content == null
            || _sectionTemplate == null || _rowTemplate == null || _rowRoleLabel == null || _rowNameLabel == null
            || _guide == null || _userScroll == null)
        {
            Debug.LogError("[CreditsPanel] 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _returnButton.onClick.AddListener(OnClickReturn);
        _userScroll.OnUserScrolled += HandleUserScrolled;
        #endregion
    }

    private void OnEnable()
    {
        if (CMenuInputHandler.Instance != null)
        {
            CMenuInputHandler.Instance.OnPause += HandlePause;
        }
    }

    private void OnDisable()
    {
        if (CMenuInputHandler.Instance != null)
        {
            CMenuInputHandler.Instance.OnPause -= HandlePause;
        }

        CloseWindow(false);
    }

    private void Update()
    {
        if (!IsOpen || _isPaused || Time.unscaledTime < _startTime)
        {
            return;
        }

        MoveTo(_content.anchoredPosition.y + _scrollSpeed * Mathf.Min(Time.unscaledDeltaTime, 0.06f));
    }
    #endregion

    /// <summary>
    /// 크레딧 창을 열고 맨 위부터 롤링을 시작한다. [돌아가기]를 선택한다.
    /// </summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        gameObject.SetActive(true);
        Build();
        Restart();
        OpenWindow(_returnButton.gameObject);
    }

    /// <summary>
    /// 뒤로가기는 [돌아가기]와 같다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        OnClickReturn();
        return true;
    }

    private void OnClickReturn()
    {
        if (!IsOpen)
        {
            return;
        }

        gameObject.SetActive(false);
        OnClosed?.Invoke();
    }

    #region 롤링
    private void Restart()
    {
        _isPaused = false;
        _isEnded = false;
        _startTime = Time.unscaledTime + _startDelay;
        MoveTo(0f);
    }

    private void HandlePause()
    {
        if (!IsOpen)
        {
            return;
        }

        if (_isEnded)
        {
            Restart();
            return;
        }

        _isPaused = !_isPaused;
        RefreshGuide();
    }

    private float GetMaxScroll()
    {
        RectTransform viewport = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
        return Mathf.Max(0f, _content.rect.height - viewport.rect.height);
    }

    private void MoveTo(float y)
    {
        float max = GetMaxScroll();
        _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, Mathf.Clamp(y, 0f, max));

        _isEnded = _content.anchoredPosition.y >= max - 0.5f && max > 0f;

        if (_isEnded)
        {
            _isPaused = true;
        }

        RefreshGuide();
    }

    // 휠, 끌기로 직접 움직이면 멈춤
    private void HandleUserScrolled()
    {
        if (!IsOpen || _isEnded)
        {
            return;
        }

        _isPaused = true;
        RefreshGuide();
    }

    private void RefreshGuide()
    {
        string format = _isEnded ? ReplayFormat : _isPaused ? PlayFormat : PauseFormat;

        // 문장이 바뀔 때만 다시 만듦
        if (format != _shownFormat)
        {
            _shownFormat = format;
            _guide.SetFormat(format);
        }
    }
    #endregion

    // 에셋 내용으로 부문 제목과 줄을 만든다. (처음 한 번)
    private void Build()
    {
        if (_isBuilt)
        {
            return;
        }

        _isBuilt = true;
        _sectionTemplate.gameObject.SetActive(false);
        _rowTemplate.SetActive(false);

        for (int i = 0; i < _data.sections.Count; i++)
        {
            CCreditsData.Section section = _data.sections[i];
            TMP_Text title = Instantiate(_sectionTemplate, _content);
            title.text = section.title;
            title.gameObject.SetActive(true);

            for (int j = 0; j < section.rows.Count; j++)
            {
                // 원본의 글자를 바꾼 뒤 복제하면 복제본이 같은 글자를 갖는다
                _rowRoleLabel.text = section.rows[j].role;
                _rowNameLabel.text = section.rows[j].name;
                Instantiate(_rowTemplate, _content).SetActive(true);
            }
        }

        // 줄 수가 바뀌었으니 높이를 바로 다시 계산 (첫 롤링 끝 판정이 맞도록)
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
    }
}
