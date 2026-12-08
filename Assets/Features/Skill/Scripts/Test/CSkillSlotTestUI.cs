using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// [SK-01, SK-02 테스트 전용] 스킬 슬롯 4칸 + 쿨다운 게이지 임시 UI
/// 실제 스킬 슬롯 UI(남두님 담당)가 들어오면 이 파일과 Test 폴더째 삭제하면 된다.
/// 프리팹 없이 실행 시 화면 하단에 UI를 직접 생성하며, CSkillSlotController의 공개 API / 이벤트만 사용한다.
/// 사용법
///  - 전투 테스트 씬의 아무 오브젝트에 붙이고 플레이 (CSkillSlotController가 없으면 같은 오브젝트에 자동 추가)
///  - 클릭 또는 숫자키 1~4: 해당 슬롯 시전 / Tab키: 자동 시전 토글 (CCompanionAutoCaster가 있을 때)
///  - 한글 이름 표시가 필요하면 _font에 GULIM SDF 연결
/// </summary>
public class CSkillSlotTestUI : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Vector2 _slotSize = new Vector2(110f, 110f);
    [SerializeField] private float _spacing = 16f;
    [SerializeField] private float _bottomMargin = 30f;
    [SerializeField] private bool _enableKeyboard = true;
    #endregion

    #region 내부 클래스
    private class SlotView
    {
        public Image Background;
        public Image Icon;
        public RectTransform CooldownFill; // 아래에서부터 남은 쿨다운 비율만큼 덮음
        public TMP_Text NameText;
        public TMP_Text CooldownText;
        public float FlashUntil;
        public Color FlashColor;
    }
    #endregion

    #region 내부 변수
    private static readonly Color EmptyColor = new Color(0.15f, 0.15f, 0.15f, 0.8f);
    private static readonly Color ReadyColor = new Color(0.2f, 0.45f, 0.8f, 0.9f);
    private static readonly Color CastFlashColor = new Color(1f, 0.9f, 0.3f, 1f);
    private static readonly Color FailFlashColor = new Color(0.85f, 0.2f, 0.2f, 1f);
    private const float FlashTime = 0.15f;

    private CSkillSlotController _controller;
    private CCompanionAutoCaster _autoCaster;
    private SlotView[] _views;
    private TMP_Text _autoCastText;
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        _controller = CSkillSlotController.Instance;

        if (_controller == null)
        {
            _controller = gameObject.AddComponent<CSkillSlotController>();
        }

        _autoCaster = FindObjectOfType<CCompanionAutoCaster>();

        BuildUI();

        _controller.OnSlotsChanged += RefreshSlots;
        _controller.OnSlotCast += HandleSlotCast;
        _controller.OnCastFailed += HandleCastFailed;
        _controller.OnSlotReady += HandleSlotReady;

        RefreshSlots();
    }

    private void Update()
    {
        if (_controller == null || _views == null)
        {
            return;
        }

        HandleKeyboard();

        for (int i = 0; i < _views.Length; i++)
        {
            UpdateCooldown(i);
        }

        if (_autoCastText != null)
        {
            _autoCastText.text = _autoCaster != null
                ? $"Auto Cast: {(_autoCaster.IsAutoCasting ? "ON" : "OFF")} (Tab)"
                : "Auto Cast: -";
        }
    }

    private void OnDestroy()
    {
        if (_controller == null)
        {
            return;
        }

        _controller.OnSlotsChanged -= RefreshSlots;
        _controller.OnSlotCast -= HandleSlotCast;
        _controller.OnCastFailed -= HandleCastFailed;
        _controller.OnSlotReady -= HandleSlotReady;
    }
    #endregion

    #region 커스텀 (private) - 갱신
    private void HandleKeyboard()
    {
        // 숫자키 시전은 _enableKeyboard로 끌 수 있음 (다른 테스트 스크립트와 숫자키가 겹칠 때)
        if (_enableKeyboard)
        {
            for (int i = 0; i < _views.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    _controller.RequestCast(i);
                }
            }
        }

        // Tab 자동 시전 토글은 항상 동작
        if (_autoCaster != null && Input.GetKeyDown(KeyCode.Tab))
        {
            _autoCaster.SetAutoCast(!_autoCaster.IsAutoCasting);
        }
    }

    private void RefreshSlots()
    {
        if (_views == null)
        {
            return;
        }

        for (int i = 0; i < _views.Length; i++)
        {
            var info = _controller.GetSlot(i);
            var view = _views[i];

            view.Icon.enabled = !info.IsEmpty && info.Companion.icon != null;
            view.Icon.sprite = info.IsEmpty ? null : info.Companion.icon;
            view.NameText.text = info.IsEmpty
                ? $"{i + 1}\n(Empty)"
                : $"{i + 1}. {info.Skill.displayName}\n★{info.Star} Lv.{info.Level}";
        }
    }

    private void UpdateCooldown(int index)
    {
        var view = _views[index];
        var info = _controller.GetSlot(index);
        float ratio = _controller.GetCooldownRatio(index);
        float remaining = _controller.GetCooldownRemaining(index);

        view.CooldownFill.anchorMax = new Vector2(1f, ratio);
        view.CooldownText.text = remaining > 0f ? remaining.ToString("0.0") : string.Empty;

        if (Time.unscaledTime < view.FlashUntil)
        {
            view.Background.color = view.FlashColor;
        }
        else
        {
            view.Background.color = info.IsEmpty ? EmptyColor : ReadyColor;
        }
    }

    private void Flash(int index, Color color)
    {
        if (_views == null || index < 0 || index >= _views.Length)
        {
            return;
        }

        _views[index].FlashColor = color;
        _views[index].FlashUntil = Time.unscaledTime + FlashTime;
    }

    private void HandleSlotCast(int index, CSkillData skill)
    {
        Flash(index, CastFlashColor);
        Debug.Log($"[SkillSlotTestUI] 슬롯 {index + 1} 시전: {skill.displayName}");
    }

    private void HandleCastFailed(int index, ESkillSlotCastResult result)
    {
        Flash(index, FailFlashColor);
        Debug.Log($"[SkillSlotTestUI] 슬롯 {index + 1} 시전 실패: {result}");
    }

    private void HandleSlotReady(int index)
    {
        Debug.Log($"[SkillSlotTestUI] 슬롯 {index + 1} 쿨다운 종료");
    }
    #endregion

    #region 커스텀 (private) - UI 생성
    private void BuildUI()
    {
        EnsureEventSystem();

        var canvasGo = new GameObject("SkillSlotTestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        int count = _controller.SlotCount;
        float totalWidth = count * _slotSize.x + (count - 1) * _spacing;

        var bar = CreateRect("SkillBar", canvasGo.transform);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.sizeDelta = new Vector2(totalWidth, _slotSize.y);
        bar.anchoredPosition = new Vector2(0f, _bottomMargin);

        _views = new SlotView[count];

        for (int i = 0; i < count; i++)
        {
            _views[i] = CreateSlot(bar, i, -totalWidth * 0.5f + i * (_slotSize.x + _spacing));
        }

        _autoCastText = CreateText("AutoCastText", bar, 20f, TextAlignmentOptions.Center);
        var autoRect = _autoCastText.rectTransform;
        autoRect.anchorMin = new Vector2(0f, 1f);
        autoRect.anchorMax = new Vector2(1f, 1f);
        autoRect.pivot = new Vector2(0.5f, 0f);
        autoRect.sizeDelta = new Vector2(0f, 30f);
        autoRect.anchoredPosition = new Vector2(0f, 6f);
    }

    private SlotView CreateSlot(RectTransform parent, int index, float x)
    {
        var view = new SlotView();

        var root = CreateRect($"Slot{index + 1}", parent);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0f, 0.5f);
        root.sizeDelta = _slotSize;
        root.anchoredPosition = new Vector2(x, 0f);

        view.Background = root.gameObject.AddComponent<Image>();
        view.Background.color = EmptyColor;

        var button = root.gameObject.AddComponent<Button>();
        int captured = index;
        button.onClick.AddListener(() => _controller.RequestCast(captured));

        var icon = CreateRect("Icon", root);
        Stretch(icon, 8f);
        view.Icon = icon.gameObject.AddComponent<Image>();
        view.Icon.preserveAspect = true;
        view.Icon.raycastTarget = false;

        view.CooldownFill = CreateRect("CooldownFill", root);
        view.CooldownFill.anchorMin = Vector2.zero;
        view.CooldownFill.anchorMax = new Vector2(1f, 0f);
        view.CooldownFill.offsetMin = view.CooldownFill.offsetMax = Vector2.zero;
        var fillImage = view.CooldownFill.gameObject.AddComponent<Image>();
        fillImage.color = new Color(0f, 0f, 0f, 0.65f);
        fillImage.raycastTarget = false;

        view.NameText = CreateText("Name", root, 16f, TextAlignmentOptions.Top);
        Stretch(view.NameText.rectTransform, 4f);

        view.CooldownText = CreateText("Cooldown", root, 32f, TextAlignmentOptions.Center);
        Stretch(view.CooldownText.rectTransform, 0f);

        return view;
    }

    private TMP_Text CreateText(string name, Transform parent, float size, TextAlignmentOptions alignment)
    {
        var rect = CreateRect(name, parent);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (_font != null)
        {
            text.font = _font;
        }

        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;

        return text;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }
    #endregion
}
