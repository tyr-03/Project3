public enum EUISound
{
    Hover,
    Click,
    Fail,
    WeaponChange,
    CompanionChange,
    Elevator,
    Reset,
    NewGameConfirm
}
public class CSoundControllerUI : CSoundMiddleContoller<EUISound>
{
    public static CSoundControllerUI Instance { get; private set; }

    #region 내부 변수
    private CPointerInputHandler _pointInstance; 
    #endregion
     
    #region 이벤트 함수 
    protected override void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        base.Awake(); 
    }

    protected override void Start()
    {
        base.Start();

        TrybindPointer();

        FadeIn();
    }

    protected override void OnDestroy()
    {
        if (Instance != null && Instance == this)
        {
            Instance = null;
        }

        base.OnDestroy();
    }

    private void OnEnable()
    { 
        TrybindPointer(); 
    }

    private void OnDisable()
    { 
        TryUnbindPointer();
    }
    #endregion

    #region 내부 함수  
    /// <summary>
    /// 포인터가 호버 대상 위로 들어갈때만 사운드 출력
    /// </summary> 
    private void PlayHoverSound(bool hoverChanged)
    {
        if (hoverChanged)
        {
            PlaySound(EUISound.Hover);
        }
    }
    /// <summary>
    /// 클릭할때만 출력
    /// </summary> 
    private void PlayClickSound(bool onClicked)
    {
        if (onClicked)
        {
            PlaySound(EUISound.Click); 
        }
    }

    private void TrybindPointer()
    {
        if(_pointInstance == null && CPointerInputHandler.Instance != null)
        {
            _pointInstance = CPointerInputHandler.Instance;

            CPointerInputHandler.Instance.OnHoverChanged += PlayHoverSound;
            CPointerInputHandler.Instance.OnPressed += PlayClickSound;
        } 
    }
    private void TryUnbindPointer()
    {
        if(CPointerInputHandler.Instance != null)
        {
            CPointerInputHandler.Instance.OnHoverChanged -= PlayHoverSound;
            CPointerInputHandler.Instance.OnPressed -= PlayClickSound;

            _pointInstance = null;
        } 
    }
    #endregion
}
