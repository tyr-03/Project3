using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[멈추는 말풍선]
맨 위 창이 되어 가리키는 것 말고는 누를 수 없다. 맨 위 창 밖의 버튼은 키보드와 패드로 고를 수 없으므로,
보이지 않는 버튼(_confirmButton)이 확인 입력을 대신 받아 가리키는 것을 누른다.
적을 가리키면 그 적을 우선 타겟으로 지정한다.
마우스는 어두운 판의 구멍으로 그대로 통과해 실제 버튼, 3D 구역, 적을 누른다.

[멈추지 않는 말풍선]
창으로 올라가지 않아 아래 조작을 막지 않는다. 어두운 판과 표시도 쓰지 않는다.
일시정지 메뉴는 이 UI보다 위에 그려지므로 따로 감추지 않는다.

- 가리키는 것이 움직이므로(적, 카메라 전환) 자리는 매 프레임 다시 계산한다.
- 버튼은 테두리로, 3D 구역과 적은 모서리 표시로 가리킨다.
*/
#endregion
/// <summary>
/// 위쪽 말풍선. 말하는 사람의 얼굴과 짧은 글을 보여 주고, 버튼과 구역, 적을 가리킨다.
/// 사용 방법
///  - GuideUI 프리팹에 있다. 말풍선 단계(CGuideBubbleStep)가 Open과 Close를 부른다. 언제 닫을지는 단계가 정한다.
/// </summary>
public class CGuideBubble : CGuideWindow
{
    #region 상수
    // 키보드에서는 마우스 클릭, 패드에서는 확인 버튼 그림을 보여 준다
    private const string ClickAction = "UI/Click";
    private const string SubmitAction = "UI/Submit";
    #endregion

    #region 인스펙터
    [SerializeField] private CGuideDim _dim;
    [SerializeField] private Button _confirmButton;         // 확인 입력을 받는 보이지 않는 버튼

    [Header("말풍선")]
    [SerializeField] private RectTransform _plate;
    [SerializeField] private Image _face;
    [SerializeField] private TMP_Text _label;
    [Tooltip("글을 뺀 너비 (얼굴 칸과 오른쪽 여백)")]
    [SerializeField] private float _plateExtraWidth = 248f;

    [Header("표시")]
    [SerializeField] private RectTransform _buttonMark;     // 버튼 테두리
    [SerializeField] private RectTransform _worldMark;      // 구역과 적의 모서리 표시
    [SerializeField] private CInputPromptIcon _enemyKey;    // 적 옆의 누르는 버튼 그림
    [SerializeField] private InputActionAsset _inputActions;
    [Tooltip("적과 모서리 표시 사이의 여백")]
    [SerializeField] private float _worldPadding = 8f;

    [Header("그 밖")]
    [Tooltip("자동 넘기기를 켰을 때 멈추는 말풍선을 보여 주는 시간")]
    [SerializeField] private float _autoSeconds = 8f;
    #endregion

    #region 내부 변수
    private readonly List<Rect> _holes = new List<Rect>();
    private readonly Vector3[] _corners = new Vector3[4];
    private CGuideBubbleStep _step;     // 지금 보여 주는 단계 (닫혀 있으면 null)
    private CGuideContext _context;
    private CEnemyController _enemy;    // 가리키는 적
    private InputAction _extraAction;
    private RectTransform _root;
    private Vector2 _platePosition;     // 프리팹에서 정한 기본 자리
    #endregion

    #region 프로퍼티
    public float AutoSeconds => _autoSeconds;
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_dim == null || _confirmButton == null || _plate == null || _face == null || _label == null
            || _buttonMark == null || _worldMark == null || _enemyKey == null || _inputActions == null)
        {
            Debug.LogError("[GuideBubble] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _root = (RectTransform)transform;
        _platePosition = _plate.anchoredPosition;
        _confirmButton.onClick.AddListener(OnClickConfirm);
    }

    private void OnEnable()
    {
        CInputDeviceWatcher.OnDeviceChanged += HandleDeviceChanged;
    }

    protected override void OnDisable()
    {
        CInputDeviceWatcher.OnDeviceChanged -= HandleDeviceChanged;
        Close();
        base.OnDisable();
    }

    protected override void Update()
    {
        base.Update();

        if (_extraAction != null && CBackKeyStack.IsTop(this) && _extraAction.WasPerformedThisFrame())
        {
            PressTarget();
        }
    }

    // 카메라와 적이 모두 움직인 뒤에 자리를 맞춘다
    private void LateUpdate()
    {
        if (_step != null && _step.IsPausing)
        {
            DrawMarks();
        }
    }
    #endregion

    public void Open(CGuideBubbleStep step, CGuideContext context)
    {
        _step = step;
        _context = context;
        _extraAction = string.IsNullOrEmpty(step.ExtraAction) ? null : _inputActions.FindAction(step.ExtraAction);
        DrawPlate();

        _dim.gameObject.SetActive(step.IsPausing);
        _confirmButton.gameObject.SetActive(step.IsPausing);
        _buttonMark.gameObject.SetActive(false);
        _worldMark.gameObject.SetActive(false);
        HandleDeviceChanged();

        if (!step.IsPausing)
        {
            SetShown(true);
            return;
        }

        DrawMarks();
        // 확인 입력으로 누를 수 없는 단계는 실제 키를 눌러야 하므로 키를 막지 않음
        OpenGuide(_confirmButton.gameObject, step.CanConfirm);
    }

    public void Close()
    {
        if (_step == null)
        {
            return;
        }

        _step = null;
        _context = null;
        _enemy = null;
        _extraAction = null;
        SetShown(false);
        CloseGuide();
    }

    private void DrawPlate()
    {
        _face.sprite = _step.Speaker != null ? _step.Speaker.GetFace(_step.Expression) : null;
        _face.enabled = _face.sprite != null;
        _label.text = _step.Text;
        _plate.sizeDelta = new Vector2(_label.GetPreferredValues(_step.Text).x + _plateExtraWidth, _plate.sizeDelta.y);
        _plate.anchoredPosition = _platePosition + _step.Offset;
    }

    private void OnClickConfirm()
    {
        if (_step != null && _step.CanConfirm)
        {
            PressTarget();
        }
    }

    // 가리키는 것을 누른다. 적이면 우선 타겟으로 지정
    private void PressTarget()
    {
        if (_step.PointsAtEnemy)
        {
            if (_enemy != null && _enemy.IsAlive)
            {
                _context.Scene.Combat.SetPriorityTarget(_enemy);
            }

            return;
        }

        CGuideTarget target = CGuideTargetList.Find(_step.Target);

        if (target != null && target.CanPress)
        {
            target.Press();
        }
    }

    private void HandleDeviceChanged()
    {
        string action = CInputDeviceWatcher.IsKeyboard ? ClickAction : SubmitAction;
        _enemyKey.Setup(_inputActions, action, string.Empty, false);
    }

    #region 가리키는 자리
    private void DrawMarks()
    {
        _holes.Clear();
        bool hasWorld = _step.PointsAtEnemy ? AddEnemyHole() : AddTargetHoles();
        bool hasButton = !hasWorld && _holes.Count > 0;

        _buttonMark.gameObject.SetActive(hasButton);
        _worldMark.gameObject.SetActive(hasWorld);
        _enemyKey.gameObject.SetActive(hasWorld && _step.PointsAtEnemy);

        if (_holes.Count > 0)
        {
            // 구역은 줄 다음에 넣으므로 마지막 구멍이 3D 쪽
            Place(hasWorld ? _worldMark : _buttonMark, _holes[_holes.Count - 1]);
        }

        _dim.SetHoles(_holes);
    }

    private bool AddEnemyHole()
    {
        if (_enemy == null || !_enemy.IsAlive)
        {
            _enemy = _context.Scene.FindVisibleEnemy();
        }

        if (_enemy == null)
        {
            return false;
        }

        Collider body = _enemy.GetComponentInChildren<Collider>();
        return body != null && AddWorldHole(body.bounds);
    }

    // 버튼 자리를 넣고, 짝인 3D 구역이 있으면 그 자리도 넣는다. 3D 구역을 넣었으면 true
    private bool AddTargetHoles()
    {
        CGuideTarget target = CGuideTargetList.Find(_step.Target);

        if (target == null)
        {
            return false;
        }

        _holes.Add(GetLocalRect(target.Rect));

        Bounds bounds;
        return target.TryGetZoneBounds(out bounds) && AddWorldHole(bounds);
    }

    // 3D 범위가 화면에서 차지하는 자리에 구멍을 낸다. 화면에 없으면 false
    private bool AddWorldHole(Bounds bounds)
    {
        Camera worldCamera = _context.Scene.WorldCamera;
        Rect screenRect;

        if (worldCamera == null || !CScreenRect.TryGet(bounds, worldCamera, out screenRect))
        {
            return false;
        }

        Rect area = _root.rect;
        Vector2 min = Vector2.Max(ToLocal(screenRect.min) - Vector2.one * _worldPadding, area.min);
        Vector2 max = Vector2.Min(ToLocal(screenRect.max) + Vector2.one * _worldPadding, area.max);

        // 화면 밖
        if (min.x >= max.x || min.y >= max.y)
        {
            return false;
        }

        _holes.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
        return true;
    }

    private Rect GetLocalRect(RectTransform target)
    {
        // 모든 화면 UI가 Overlay 캔버스라 월드 좌표가 곧 화면 좌표
        target.GetWorldCorners(_corners);
        Vector2 min = ToLocal(_corners[0]);
        Vector2 max = ToLocal(_corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private Vector2 ToLocal(Vector2 screenPoint)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, null, out local);
        return local;
    }

    private void Place(RectTransform mark, Rect rect)
    {
        // 표시는 부모 가운데가 기준
        mark.anchoredPosition = rect.center - _root.rect.center;
        mark.sizeDelta = rect.size;
    }
    #endregion
}
