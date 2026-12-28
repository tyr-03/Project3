using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[소환 결과 창]
소환 한 번의 결과를 보여 준다. 1회면 큰 화면(_singleView, 없으면 카드 1장), 여러 회면 카드를 격자로 늘어놓는다.
  위  : 제목, 요약 (신규 · 중복 · 받은 강화 조각)
  가운데: 1회 큰 화면 또는 카드들
  아래: [다시 소환] [확인]

- 결과는 이미 확정된 값이다. 어떻게 보여 줄지(연출)는 이 창만의 일이다.
  1회 SR·SSR: RevealSingle (등급 글자 → 그림 → 정보)
  10회: RevealMulti. 신규·SR 이상은 큰 화면 공개 후 카드, 신규는 [다음]까지 대기.
        [전체 스킵]·뒤로가기는 모두 공개. 공개 중에는 [다시 소환]·[확인]·요약을 숨긴다.
- [다시 소환]은 같은 횟수로 다시 소환한다. 실제 소환·확인 창은 연 쪽(CGachaScreen)이 맡는다.
  다시 소환한 결과가 오면 연 쪽이 Open을 다시 불러 카드를 바꿔 그린다.
- 뒤로가기와 [확인]은 창을 닫는다.
*/
#endregion
/// <summary>
/// 소환 결과 창. 결과 카드와 요약을 보여 주고 다시 소환 / 확인을 받는다.
/// 사용 방법
///  - UIGacha 프리팹 안에 있다. CGachaScreen이 Open(결과 목록, 제목, 다시 소환 글자, 가격 글자, 누를 수 있는지, 다시 소환 함수)을 부른다.
///  - 카드는 UIGachaCard 프리팹을 _cardPrefab에 연결한다.
/// </summary>
public class CGachaResultPanel : CUIWindow
{
    #region 상수
    private const string SummaryFormat = "신규 {0} · 중복 {1} · 강화 조각 +{2}";
    // 숫자만 밝고 크게, 사이에 흐린 세로줄
    private const string HeaderSummaryFormat = "신규  <size=125%><color=#E8EDF2>{0}</color></size>   <color=#4C6A80>|</color>   중복  <size=125%><color=#E8EDF2>{1}</color></size>   <color=#4C6A80>|</color>   강화 조각  <size=125%><color=#E8EDF2>+{2}</color></size>";
    private const string OkText = "확인";
    private const string SinglePieceFormat = "중복 · 조각 +{0}";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;          // 어두운 배경 + 창
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _summaryLabel;
    [SerializeField] private Transform _cardParent;
    [SerializeField] private CGachaCard _cardPrefab;

    [Header("아래 버튼")]
    [SerializeField] private Button _retryButton;
    [SerializeField] private TMP_Text _retryLabel;
    [SerializeField] private TMP_Text _retryCostLabel;
    [SerializeField] private Button _okButton;
    [SerializeField] private TMP_Text _okLabel;

    [Header("1회 결과 큰 화면 (없으면 카드 한 장)")]
    [SerializeField] private GameObject _singleView;
    [SerializeField] private Image _singleBack;         // 왼쪽 사선 그림 칸 (등급색으로 물들임)
    [SerializeField] private Image _singleLine;         // 사선 경계의 등급색 줄
    [SerializeField] private Image _singleArt;
    [SerializeField] private TMP_Text _singleMark;      // 그림 뒤 큰 등급 글자
    [SerializeField] private TMP_Text _singleGrade;
    [SerializeField] private TMP_Text _singleName;
    [SerializeField] private GameObject _singleNew;
    [SerializeField] private TMP_Text _singlePiece;
    [Tooltip("순서: C, R, SR, SSR")]
    [SerializeField] private Color[] _companionTints;
    [SerializeField] private Color[] _gunTints;         // 총기는 어두운 모델이 보이게 밝은 바탕
    [SerializeField] private Color[] _gradeTexts;
    [SerializeField] private bool _headerSummary;       // 요약을 헤더 모양으로 쓸지
    [SerializeField] private Color _markColor = new Color(1f, 1f, 1f, 0.2f);
    [SerializeField] private Color _gunMarkColor = new Color(0.13f, 0.2f, 0.38f, 0.22f);
    [Tooltip("총기 그림은 가로로 길어 동료 그림과 다른 칸에 놓는다 (그림 칸 기준 왼쪽 위 위치, 크기)")]
    [SerializeField] private Vector2 _gunArtPosition = new Vector2(70f, -150f);
    [SerializeField] private Vector2 _gunArtSize = new Vector2(760f, 380f);

    [Header("1회 SR·SSR 공개 연출")]
    [Tooltip("등급 글자가 다 나온 뒤 그림과 정보가 들어오는 시각 (초)")]
    [SerializeField] private float _ssrHitTime = 0.54f;
    [SerializeField] private float _srHitTime = 0.375f;
    [Tooltip("연출 중 처음 보이고 나중에 나오는 것들 (등급·이름·NEW·요약·버튼)")]
    [SerializeField] private GameObject[] _revealLater;

    [Header("10회 한 장씩 공개 (없으면 한 번에)")]
    [SerializeField] private Button _skipButton;        // 전체 스킵
    [SerializeField] private Button _nextButton;        // 다음 (신규 공개 뒤 입력 대기)
    [SerializeField] private Button _spotButton;        // 큰 그림 클릭으로도 다음 (없어도 됨)
    #endregion

    #region 연출 상수
    private const float LetterGap = 0.165f;         // 글자 사이 간격
    private const float LetterTime = 0.124f;        // 글자 하나가 찍히는 시간
    private const float MarkFadeTime = 0.13f;       // 뒤 글자가 흐려지는 시간
    private const float LandLead = 0.045f;          // 그림은 hit보다 조금 먼저
    private const float LandTime = 0.18f;
    private const float InfoFadeTime = 0.115f;
    private const float MarkStartAlpha = 0.94f;
    // 10회
    private const float SpotLead = 0.045f;          // 큰 공개의 hit = 0.045 + 0.165 × 글자 수
    private const float DuplicateHold = 0.76f;      // 중복 큰 공개는 hit 뒤 이만큼 보이고 자동 진행
    private const float CardPopTime = 0.195f;
    private const float CardGap = 0.105f;           // 다음 카드까지
    private const float EndHold = 0.11f;
    #endregion

    #region 내부 변수
    private readonly List<CGachaCard> _cards = new List<CGachaCard>();
    private int _cardCount;         // 지금 쓰는 카드 수 (뒤의 카드는 꺼 둠)
    private Action _onRetry;
    private bool _hasArtRect;       // 동료 그림 칸 원래 값을 읽었는지
    private Vector2 _artPosition;
    private Vector2 _artSize;
    private Coroutine _revealRoutine;
    private CGachaResult _revealTarget;     // 연출할 1회 결과 (없으면 연출 없음)
    private Coroutine _multiRoutine;
    private bool _isPlaying;                // 10회 공개 중
    private bool _advance;                  // [다음]을 눌렀는지
    private readonly List<CanvasGroup> _cardGroups = new List<CanvasGroup>();
    private float[] _popStart;              // 카드마다 튀어나오기 시작한 시각 (음수면 아직)
    private float _clock;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _titleLabel == null || _summaryLabel == null || _cardParent == null || _cardPrefab == null
            || _retryButton == null || _retryLabel == null || _retryCostLabel == null || _okButton == null || _okLabel == null)
        {
            Debug.LogError("[GachaResultPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _retryButton.onClick.AddListener(OnClickRetry);
        _okButton.onClick.AddListener(OnClickOk);

        if (_skipButton != null)
        {
            _skipButton.onClick.AddListener(() => StopMulti(true));
            _skipButton.gameObject.SetActive(false);
        }

        if (_nextButton != null)
        {
            _nextButton.onClick.AddListener(OnClickNext);
            _nextButton.gameObject.SetActive(false);
        }

        if (_spotButton != null)
        {
            _spotButton.onClick.AddListener(OnClickNext);
        }

        _okLabel.text = OkText;
        _root.SetActive(false);
    }

    private void OnDisable()
    {
        Close();
    }
    #endregion

    /// <summary>
    /// 결과를 그리고 창을 연다. 이미 열려 있으면 내용만 바꾼다. (다시 소환)
    /// </summary>
    /// <param name="results">소환 결과 (나온 순서)</param>
    /// <param name="title">창 제목</param>
    /// <param name="retryText">다시 소환 버튼 글자</param>
    /// <param name="retryCostText">다시 소환 가격 글자</param>
    /// <param name="canRetry">다시 소환할 수 있는지 (재화 부족이면 false)</param>
    /// <param name="onRetry">다시 소환을 눌렀을 때 부를 함수</param>
    public void Open(List<CGachaResult> results, string title, string retryText, string retryCostText,
        bool canRetry, Action onRetry)
    {
        if (!enabled)
        {
            return;
        }

        _titleLabel.text = title;
        _retryLabel.text = retryText;
        _retryCostLabel.text = retryCostText;
        _retryButton.interactable = canRetry;
        _onRetry = onRetry;

        DrawSummary(results);

        // 1회면 큰 화면, 여러 회면 카드 격자
        bool isSingle = _singleView != null && results.Count == 1;
        _cardParent.gameObject.SetActive(!isSingle);
        if (_singleView != null)
        {
            _singleView.SetActive(isSingle);
        }

        StopReveal();
        StopMulti(false);
        _revealTarget = null;

        if (isSingle)
        {
            DrawSingle(results[0]);
            if (results[0].grade >= Grade.SR)
            {
                _revealTarget = results[0];
            }
            results = EmptyResults;
        }

        DrawCards(results);

        if (!IsOpen)
        {
            _root.SetActive(true);
            OpenWindow(_okButton.gameObject);
        }

        // 10회: 한 장씩 공개
        bool playMulti = results.Count > 1 && _singleView != null && _skipButton != null && _nextButton != null && isActiveAndEnabled;
        if (playMulti)
        {
            _multiRoutine = StartCoroutine(RevealMulti(new List<CGachaResult>(results)));
            return;
        }

        SetPlaying(false);
        RevealCards();

        if (_revealTarget != null && isActiveAndEnabled)
        {
            float hit = _revealTarget.grade == Grade.SSR ? _ssrHitTime : _srHitTime;
            _revealRoutine = StartCoroutine(RevealSingle(_revealTarget, hit, GetGroups(_revealLater), false));
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickOk()
    {
        Close();
    }

    /// <summary>
    /// 창을 닫고 열기 전 선택으로 되돌린다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        StopReveal();
        StopMulti(false);
        _onRetry = null;
        _root.SetActive(false);
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        // 10회 공개 중 뒤로가기는 전체 스킵
        if (_isPlaying)
        {
            StopMulti(true);
            return true;
        }

        Close();
        return true;
    }

    private void OnClickRetry()
    {
        _onRetry?.Invoke();
    }

    private void DrawSummary(List<CGachaResult> results)
    {
        int newCount = 0;
        int pieces = 0;

        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].isNew)
            {
                newCount++;
            }
            else
            {
                pieces += results[i].pieces;
            }
        }

        _summaryLabel.text = string.Format(_headerSummary ? HeaderSummaryFormat : SummaryFormat,
            newCount, results.Count - newCount, pieces);
    }

    // 1회 결과: 왼쪽 큰 그림, 오른쪽 등급·이름·NEW (또는 받은 조각)
    // SR·SSR은 RevealSingle이 공개 연출을 한다. C·R은 바로 보여 준다.
    private void DrawSingle(CGachaResult result)
    {
        int index = (int)result.grade;
        Color[] tints = result.isGun ? _gunTints : _companionTints;
        Color accent = CGradeColors.Get(result.grade);

        _singleBack.color = tints != null && index < tints.Length ? tints[index] : accent;
        _singleLine.color = accent;

        Sprite art = result.illust != null ? result.illust : result.portrait;
        _singleArt.sprite = art;
        _singleArt.enabled = art != null;

        CSoundcontrollerGacha.Instance.PlayGachaSound(result.grade);

        // 동료 그림 칸은 프리팹 값, 총기는 별도 칸
        RectTransform artRect = _singleArt.rectTransform;
        if (!_hasArtRect)
        {
            _hasArtRect = true;
            _artPosition = artRect.anchoredPosition;
            _artSize = artRect.sizeDelta;
        }
        artRect.anchoredPosition = result.isGun ? _gunArtPosition : _artPosition;
        artRect.sizeDelta = result.isGun ? _gunArtSize : _artSize;

        string gradeText = result.grade.ToString();
        _singleMark.text = gradeText;
        _singleMark.color = result.isGun ? _gunMarkColor : _markColor;
        _singleGrade.text = gradeText;
        _singleGrade.color = _gradeTexts != null && index < _gradeTexts.Length ? _gradeTexts[index] : accent;
        _singleName.text = result.displayName;

        _singleNew.SetActive(result.isNew);
        _singlePiece.gameObject.SetActive(!result.isNew);
        _singlePiece.text = string.Format(SinglePieceFormat, result.pieces);
    }

    #region 1회 공개 연출
    // 뒤 등급 글자가 한 자씩 찍힘(S → SS → SSR) → 그림이 내려앉고 뒤 글자가 흐려짐 → 등급·이름·NEW가 나타남
    // canAdvance: [다음]을 누르면 연출을 끝 모습으로 건너뛴다 (10회)
    private IEnumerator RevealSingle(CGachaResult result, float hit, CanvasGroup[] infos, bool canAdvance)
    {
        Color restColor = _singleMark.color;
        Color startColor = restColor;
        startColor.a = MarkStartAlpha;

        SetInfoAlpha(infos, 0f);

        RectTransform art = _singleArt.rectTransform;
        Color artColor = _singleArt.color;
        artColor.a = 0f;
        _singleArt.color = artColor;

        _singleMark.color = startColor;
        _singleMark.ForceMeshUpdate();
        TMP_TextInfo info = _singleMark.textInfo;
        TMP_MeshInfo[] source = info.CopyMeshInfoVertexData();
        int letters = info.characterCount;
        float end = hit + Mathf.Max(MarkFadeTime, InfoFadeTime, LandTime - LandLead);
         
        float time = 0f;
        while (time < end)
        {
            // 글자 색을 바꾸면 TMP가 모양을 다시 만들어 크기 조절이 풀리므로 꼭짓점 알파로 흐린다
            float fade = Mathf.Clamp01((time - hit) / MarkFadeTime);
            DrawLetters(info, source, letters, time, Mathf.Lerp(startColor.a, restColor.a, fade));

            float land = (time - (hit - LandLead)) / LandTime;
            artColor.a = Mathf.Clamp01(land / 0.25f);
            _singleArt.color = artColor;
            art.localScale = Vector3.one * LandScale(land);

            SetInfoAlpha(infos, Mathf.Clamp01((time - hit) / InfoFadeTime));

            if (canAdvance && _advance)
            {
                break;
            }

            yield return null;
            time += Time.unscaledDeltaTime;
            if (_isPlaying)
            {
                Tick();     // 10회: 공통 시계도 함께
            }
        }

        FinishReveal(restColor);
        SetInfoAlpha(infos, 1f);
        _revealRoutine = null;
    }

    // 글자마다 시간차를 두고 크게 → 작게 튕기며 찍힌다
    private void DrawLetters(TMP_TextInfo info, TMP_MeshInfo[] source, int letters, float time, float markAlpha)
    {
        for (int i = 0; i < letters; i++)
        {
            TMP_CharacterInfo character = info.characterInfo[i];
            if (!character.isVisible)
            {
                continue;
            }

            float t = (time - i * LetterGap) / LetterTime;
            float scale = PunchScale(t);
            byte alpha = (byte)(t <= 0f ? 0 : Mathf.RoundToInt(markAlpha * 255f));

            int material = character.materialReferenceIndex;
            int vertex = character.vertexIndex;
            Vector3[] from = source[material].vertices;
            Vector3[] to = info.meshInfo[material].vertices;
            Color32[] colors = info.meshInfo[material].colors32;
            Vector3 center = (from[vertex] + from[vertex + 2]) * 0.5f;

            for (int k = 0; k < 4; k++)
            {
                to[vertex + k] = center + (from[vertex + k] - center) * scale;
                colors[vertex + k].a = alpha;
            }
        }

        _singleMark.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
    }

    private static float PunchScale(float t)
    {
        if (t <= 0f)
        {
            return 1.48f;
        }

        if (t < 0.2f)
        {
            return Mathf.Lerp(1.48f, 1.29f, t / 0.2f);
        }

        if (t < 0.46f)
        {
            return Mathf.Lerp(1.29f, 0.94f, (t - 0.2f) / 0.26f);
        }

        if (t < 0.72f)
        {
            return Mathf.Lerp(0.94f, 1.028f, (t - 0.46f) / 0.26f);
        }

        if (t < 1f)
        {
            return Mathf.Lerp(1.028f, 1f, (t - 0.72f) / 0.28f);
        }

        return 1f;
    }

    // 그림이 살짝 크게 들어와 내려앉는다
    private static float LandScale(float t)
    {
        if (t <= 0f)
        {
            return 1.18f;
        }

        if (t < 0.25f)
        {
            return Mathf.Lerp(1.18f, 1.09f, t / 0.25f);
        }

        if (t < 0.46f)
        {
            return Mathf.Lerp(1.09f, 0.986f, (t - 0.25f) / 0.21f);
        }

        if (t < 0.73f)
        {
            return Mathf.Lerp(0.986f, 1.008f, (t - 0.46f) / 0.27f);
        }

        if (t < 1f)
        {
            return Mathf.Lerp(1.008f, 1f, (t - 0.73f) / 0.27f);
        }

        return 1f;
    }

    private static CanvasGroup[] GetGroups(GameObject[] targets)
    {
        if (targets == null)
        {
            return new CanvasGroup[0];
        }

        CanvasGroup[] groups = new CanvasGroup[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] == null)
            {
                continue;
            }

            groups[i] = GetGroup(targets[i]);
        }
        return groups;
    }

    private static CanvasGroup GetGroup(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return group != null ? group : target.AddComponent<CanvasGroup>();
    }

    // 큰 공개 오른쪽 정보 (등급·이름·NEW·조각)
    private CanvasGroup[] GetSpotGroups()
    {
        return GetGroups(new GameObject[] { _singleGrade.gameObject, _singleName.gameObject, _singleNew, _singlePiece.gameObject });
    }

    private static void SetInfoAlpha(CanvasGroup[] groups, float alpha)
    {
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] != null)
            {
                groups[i].alpha = alpha;
            }
        }
    }

    // 연출을 멈추고 끝 모습으로 맞춘다 (창을 닫거나 다시 소환할 때)
    private void StopReveal()
    {
        if (_revealRoutine == null)
        {
            return;
        }

        StopCoroutine(_revealRoutine);
        _revealRoutine = null;
        FinishReveal(_revealTarget != null && _revealTarget.isGun ? _gunMarkColor : _markColor);
    }

    private void FinishReveal(Color markColor)
    {
        _singleMark.color = markColor;
        _singleMark.ForceMeshUpdate();
        Color artColor = _singleArt.color;
        artColor.a = 1f;
        _singleArt.color = artColor;
        _singleArt.rectTransform.localScale = Vector3.one;
        SetInfoAlpha(GetGroups(_revealLater), 1f);
    }
    #endregion

    #region 10회 한 장씩 공개
    // 카드 자리를 비워 두고 순서대로 채운다.
    //  신규 또는 SR 이상이면 먼저 큰 화면으로 공개 (1회 연출과 같음)
    //    - 신규: [다음] 입력까지 대기
    //    - 중복 SR·SSR: 잠깐 보여 주고 자동 진행
    //  이어서 카드가 튀어나오듯 자리에 들어간다. [전체 스킵]·뒤로가기는 모두 공개.
    private IEnumerator RevealMulti(List<CGachaResult> results)
    {
        SetPlaying(true);
        _clock = 0f;
        _popStart = new float[_cardCount];
        PrepareCards();

        for (int i = 0; i < results.Count && i < _cardCount; i++)
        {
            CGachaResult result = results[i];

            if (result.isNew || result.grade >= Grade.SR)
            {
                yield return ShowSpot(result);
            }

            _popStart[i] = _clock;
            yield return Wait(CardGap);
        }

        yield return Wait(EndHold);
        _multiRoutine = null;
        StopMulti(true);
    }

    private IEnumerator ShowSpot(CGachaResult result)
    {
        _advance = false;
        _cardParent.gameObject.SetActive(false);
        _singleView.SetActive(true);
        DrawSingle(result);

        _nextButton.gameObject.SetActive(true);
        Select(_nextButton);

        float hit = SpotLead + LetterGap * result.grade.ToString().Length;
        float shown = _clock;
        CSoundcontrollerGacha.Instance.PlayGachaSound(result.grade);
        yield return RevealSingle(result, hit, GetSpotGroups(), true);

        // 신규는 입력까지, 중복은 잠깐 보여 주고 넘어간다
        while (!_advance && (result.isNew || _clock - shown < hit + DuplicateHold))
        {
            yield return null;
            Tick();
        }

        _advance = false;
        _singleView.SetActive(false);
        _cardParent.gameObject.SetActive(true);
        _nextButton.gameObject.SetActive(false);
        Select(_skipButton);
    }

    private IEnumerator Wait(float seconds)
    {
        float end = _clock + seconds;
        while (_clock < end)
        {
            yield return null;
            Tick();
        }
    }

    // 시계를 돌리고 들어가는 중인 카드 모양을 맞춘다
    private void Tick()
    {
        _clock += Time.unscaledDeltaTime;

        for (int i = 0; i < _cardCount; i++)
        {
            if (_popStart[i] < 0f)
            {
                continue;
            }

            float t = (_clock - _popStart[i]) / CardPopTime;
            _cardGroups[i].alpha = Mathf.Clamp01(t / 0.5f);
            _cards[i].transform.localScale = Vector3.one * PopScale(t);
        }
    }

    // 카드는 처음부터 켜 두고 투명하게 (격자 자리가 밀리지 않게)
    private void PrepareCards()
    {
        while (_cardGroups.Count < _cards.Count)
        {
            _cardGroups.Add(GetGroup(_cards[_cardGroups.Count].gameObject));
        }

        for (int i = 0; i < _cardCount; i++)
        {
            _cards[i].gameObject.SetActive(true);
            _cardGroups[i].alpha = 0f;
            _popStart[i] = -1f;
        }
    }

    // 카드 등장 크기:1.23 → 0.96 → 1.018 → 1
    private static float PopScale(float t)
    {
        if (t <= 0f)
        {
            return 1.23f;
        }

        if (t < 0.5f)
        {
            return Mathf.Lerp(1.23f, 0.96f, t / 0.5f);
        }

        if (t < 0.78f)
        {
            return Mathf.Lerp(0.96f, 1.018f, (t - 0.5f) / 0.28f);
        }

        if (t < 1f)
        {
            return Mathf.Lerp(1.018f, 1f, (t - 0.78f) / 0.22f);
        }

        return 1f;
    }

    // [다음] 버튼·큰 화면 클릭: 다음 공개로 넘김
    private void OnClickNext()
    {
        Advance();
    }

    private void Advance()
    {
        if (_isPlaying)
        {
            _advance = true;
        }
    }

    // 공개를 멈춘다. reveal이면 모든 카드를 끝 모습으로 보여 준다 (전체 스킵·끝)
    private void StopMulti(bool reveal)
    {
        if (_multiRoutine != null)
        {
            StopCoroutine(_multiRoutine);
            _multiRoutine = null;
        }

        if (_revealRoutine != null)
        {
            StopCoroutine(_revealRoutine);
            _revealRoutine = null;
        }

        if (!_isPlaying)
        {
            return;
        }

        for (int i = 0; i < _cardCount && i < _cardGroups.Count; i++)
        {
            _cardGroups[i].alpha = 1f;
            _cards[i].transform.localScale = Vector3.one;
        }

        FinishReveal(_singleMark.color);
        _singleView.SetActive(false);
        _cardParent.gameObject.SetActive(true);
        SetPlaying(false);

        if (reveal)
        {
            Select(_okButton);
        }
    }

    // 공개 중: [전체 스킵] [다음] / 끝: 요약, [다시 소환] [확인]
    private void SetPlaying(bool playing)
    {
        _isPlaying = playing;
        _advance = false;

        if (_skipButton != null)
        {
            _skipButton.gameObject.SetActive(playing);
        }

        if (_nextButton != null && !playing)
        {
            _nextButton.gameObject.SetActive(false);
        }

        _retryButton.gameObject.SetActive(!playing);
        _okButton.gameObject.SetActive(!playing);
        _summaryLabel.gameObject.SetActive(!playing);

        if (playing)
        {
            Select(_skipButton);
        }
    }

    private static void Select(Button button)
    {
        if (button != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
    #endregion

    private static readonly List<CGachaResult> EmptyResults = new List<CGachaResult>();

    // 카드를 결과 수만큼 채운다. 보여 주는 일은 RevealCards가 한다.
    private void DrawCards(List<CGachaResult> results)
    {
        while (_cards.Count < results.Count)
        {
            _cards.Add(Instantiate(_cardPrefab, _cardParent));
        }

        _cardCount = results.Count;

        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].gameObject.SetActive(false);

            if (i < _cardCount)
            {
                _cards[i].Setup(results[i]);
            }
        }
    }

    // 카드를 한꺼번에 보여 준다. 한 장씩 공개하는 연출은 RevealMulti가 맡고, 이 함수는 그 연출을 쓰지 않을 때(1회, 부품이 비었을 때) 쓴다.
    private void RevealCards()
    {
        for (int i = 0; i < _cardCount; i++)
        {
            _cards[i].gameObject.SetActive(true);
        }
    }
}
