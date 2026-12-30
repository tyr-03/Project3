using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[소환 결과 창]
소환 한 번의 결과를 보여 준다. 1회면 큰 화면(_singleView), 여러 회면 카드를 격자로 늘어놓는다.
  위  : 제목
  가운데: 1회 큰 화면 또는 카드들
  아래: [다시 소환] [확인]

- 결과는 이미 확정된 값이다. 어떻게 보여 줄지(연출)는 이 창만의 일이다.
  1회 SR, SSR: 큰 화면 공개 (CGachaSpotReveal: 등급 글자 → 그림 → 정보)
  10회: PlayMultiAsync. 신규, SR 이상은 큰 화면 공개 후 카드(CGachaCardReveal), 신규는 [다음]까지 대기.
        [전체 스킵], 뒤로가기는 모두 공개. 공개 중에는 [다시 소환], [확인]을 숨긴다.
- [다시 소환]은 같은 횟수로 다시 소환한다. 실제 소환, 확인 창은 연 쪽(CGachaScreen)이 맡는다.
  다시 소환한 결과가 오면 연 쪽이 Open을 다시 불러 카드를 바꿔 그린다.
- 연출은 async 함수로 진행하고, 스킵, 닫기, 다시 소환 때 토큰(_revealCts)으로 끊은 뒤 끝 모습을 맞춘다. (StopReveal)
- 뒤로가기와 [확인]은 창을 닫는다.
*/
#endregion
/// <summary>
/// 소환 결과 창. 결과 카드를 보여 주고 다시 소환 / 확인을 받는다.
/// 사용 방법
///  - UIGacha 프리팹 안에 있다. CGachaScreen이 Open(결과 목록, 다시 소환 글자, 가격, 살 수 있는지, 다시 소환 함수)을 부른다.
///  - 카드는 UIGachaCard 프리팹을 _cardPrefab에 연결한다.
/// </summary>
public class CGachaResultPanel : CUIWindow
{
    #region 상수
    private const string PieceFormat = "+{0}";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;          // 어두운 배경 + 창
    [SerializeField] private Transform _cardParent;
    [SerializeField] private CGachaCard _cardPrefab;

    [Header("아래 버튼")]
    [SerializeField] private CGachaPullButton _retryButton;
    [SerializeField] private Button _okButton;

    [Header("1회 결과 큰 화면")]
    [SerializeField] private CUIArtData _art;
    [SerializeField] private GameObject _singleView;
    [SerializeField] private Image _singleBack;         // 오른쪽이 사선인 그림 칸의 등급 바탕
    [SerializeField] private Image _singleCompanion;
    [SerializeField] private Image _singleGun;
    [SerializeField] private TMP_Text _singleMark;      // 그림 뒤 큰 등급 글자
    [SerializeField] private TMP_Text _singleName;
    [SerializeField] private TMP_Text _singleGrade;
    [SerializeField] private GameObject _singleNew;
    [SerializeField] private GameObject _singlePieceRoot;   // 조각 아이콘 + 받은 수
    [SerializeField] private TMP_Text _singlePiece;

    [Header("1회 SR, SSR 공개 연출")]
    [Tooltip("등급 글자가 다 나온 뒤 그림과 정보가 들어오는 시각 (초)")]
    [SerializeField] private float _ssrHitTime = 0.54f;
    [SerializeField] private float _srHitTime = 0.375f;
    [Tooltip("연출 중 처음 보이고 나중에 나오는 것들 (이름, 등급, NEW, 조각, 버튼)")]
    [SerializeField] private GameObject[] _revealLater;

    [Header("10회 한 장씩 공개")]
    [SerializeField] private Button _skipButton;        // 전체 스킵
    [SerializeField] private Button _nextButton;        // 다음 (신규 공개 뒤 입력 대기)
    [SerializeField] private Button _spotButton;        // 큰 그림 클릭으로도 다음 (없어도 됨)
    #endregion

    #region 10회 연출 상수
    private const float SpotLead = 0.045f;          // 큰 공개의 hit = 0.045 + 0.165 × 글자 수
    private const float DuplicateHold = 0.76f;      // 중복 큰 공개는 hit 뒤 이만큼 보이고 자동 진행
    private const float CardGap = 0.105f;           // 다음 카드까지
    private const float EndHold = 0.11f;
    #endregion

    #region 내부 변수
    private readonly List<CGachaCard> _cards = new List<CGachaCard>();
    private int _cardCount;         // 지금 쓰는 카드 수 (뒤의 카드는 꺼 둠)
    private Action _onRetry;
    private Image _singleArt;       // 지금 결과의 큰 그림 (동료 칸이나 총기 칸)
    private CGachaSpotReveal _spotReveal;       // 큰 화면 공개 연출
    private readonly CGachaCardReveal _cardReveal = new CGachaCardReveal();     // 카드가 튀어나오는 연출
    private CancellationTokenSource _revealCts; // 연출을 중간에 끊는 토큰
    private bool _isPlaying;                    // 10회 공개 중
    private bool _advance;                      // [다음]을 눌렀는지
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _cardParent == null || _cardPrefab == null || _retryButton == null || _okButton == null
            || _art == null || _singleView == null || _singleBack == null || _singleCompanion == null || _singleGun == null
            || _singleMark == null || _singleName == null || _singleGrade == null || _singleNew == null
            || _singlePieceRoot == null || _singlePiece == null || _skipButton == null || _nextButton == null)
        {
            Debug.LogError("[GachaResultPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _retryButton.Button.onClick.AddListener(OnClickRetry);
        _okButton.onClick.AddListener(OnClickOk);
        _skipButton.onClick.AddListener(OnClickSkip);
        _nextButton.onClick.AddListener(OnClickNext);

        if (_spotButton != null)
        {
            _spotButton.onClick.AddListener(OnClickNext);
        }
        #endregion

        _singleArt = _singleCompanion;
        _spotReveal = new CGachaSpotReveal(_singleMark);
        _skipButton.gameObject.SetActive(false);
        _nextButton.gameObject.SetActive(false);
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
    /// <param name="retryText">다시 소환 버튼 글자</param>
    /// <param name="retryCost">다시 소환에 드는 복제 코어 수</param>
    /// <param name="canRetry">다시 소환할 수 있는지 (재화 부족이면 false)</param>
    /// <param name="onRetry">다시 소환을 눌렀을 때 부를 함수</param>
    public void Open(List<CGachaResult> results, string retryText, int retryCost, bool canRetry, Action onRetry)
    {
        if (!enabled)
        {
            return;
        }

        // 앞의 연출이 남아 있으면 먼저 끝낸다
        StopReveal(false);
        _retryButton.Draw(retryText, retryCost, canRetry);
        _onRetry = onRetry;

        // 1회면 큰 화면, 여러 회면 카드 격자
        bool isSingle = results.Count == 1;
        _cardParent.gameObject.SetActive(!isSingle);
        _singleView.SetActive(isSingle);

        if (isSingle)
        {
            DrawSingle(results[0]);
        }

        DrawCards(results, isSingle ? 0 : results.Count);

        if (!IsOpen)
        {
            _root.SetActive(true);
            OpenWindow(_okButton.gameObject);
        }

        // 10회: 한 장씩 공개
        if (!isSingle && isActiveAndEnabled)
        {
            PlayMultiAsync(new List<CGachaResult>(results), CreateRevealToken()).Forget();
            return;
        }

        SetPlaying(false);
        RevealCards();

        // 1회 SR, SSR: 큰 화면 공개
        if (isSingle && results[0].grade >= Grade.SR && isActiveAndEnabled)
        {
            float hit = results[0].grade == Grade.SSR ? _ssrHitTime : _srHitTime;
            CanvasGroup[] infos = CUICanvasGroup.GetOrAdd(_revealLater);
            _spotReveal.PlayAsync(_singleArt, infos, hit, null, null, CreateRevealToken()).Forget();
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

        StopSound();
        StopReveal(false);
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
            OnClickSkip();
            return true;
        }

        Close();
        return true;
    }

    private void OnClickRetry()
    {
        _onRetry?.Invoke();
    }

    // 1회 결과: 왼쪽 큰 그림 / 오른쪽 이름, 등급, NEW (또는 받은 조각)
    // SR, SSR은 CGachaSpotReveal이 공개 연출을 한다. C, R은 바로 보여 준다.
    private void DrawSingle(CGachaResult result)
    {
        _singleArt = result.isGun ? _singleGun : _singleCompanion;
        _singleCompanion.gameObject.SetActive(!result.isGun);
        _singleGun.gameObject.SetActive(result.isGun);
        _singleArt.sprite = result.illust != null ? result.illust : result.portrait;
        _singleArt.enabled = _singleArt.sprite != null;

        if (CSoundcontrollerGacha.Instance != null)
        {
            CSoundcontrollerGacha.Instance.PlayGachaSound(result.grade);
        }

        string gradeText = result.grade.ToString();
        _singleBack.sprite = _art.GetGradeBackground(result.grade);
        _singleMark.text = gradeText;
        _singleName.text = result.displayName;
        _singleGrade.text = gradeText;
        _singleGrade.color = CGradeColors.Get(result.grade);

        _singleNew.SetActive(result.isNew);
        _singlePieceRoot.SetActive(!result.isNew);
        _singlePiece.text = string.Format(PieceFormat, result.pieces);
    }

    #region 10회 한 장씩 공개
    // 카드 자리를 비워 두고 순서대로 채운다.
    //  신규 또는 SR 이상이면 먼저 큰 화면으로 공개 (1회 연출과 같음)
    //    - 신규: [다음] 입력까지 대기
    //    - 중복 SR, SSR: 잠깐 보여 주고 자동 진행
    //  이어서 카드가 튀어나오듯 자리에 들어간다. [전체 스킵], 뒤로가기는 모두 공개.
    private async UniTask PlayMultiAsync(List<CGachaResult> results, CancellationToken token)
    {
        SetPlaying(true);
        _cardReveal.Prepare(_cards, _cardCount);

        for (int i = 0; i < _cardCount; i++)
        {
            if (results[i].isNew || results[i].grade >= Grade.SR)
            {
                await ShowSpotAsync(results[i], token);
            }

            _cardReveal.Pop(i);
            await _cardReveal.WaitAsync(CardGap, token);
        }

        await _cardReveal.WaitAsync(EndHold, token);
        StopReveal(true);
    }

    private async UniTask ShowSpotAsync(CGachaResult result, CancellationToken token)
    {
        _advance = false;
        _cardParent.gameObject.SetActive(false);
        _singleView.SetActive(true);
        DrawSingle(result);

        _nextButton.gameObject.SetActive(true);
        CUISelection.Select(_nextButton.gameObject);

        float hit = SpotLead + CGachaSpotReveal.LetterGap * result.grade.ToString().Length;
        float shown = _cardReveal.Clock;
        await _spotReveal.PlayAsync(_singleArt, GetSpotGroups(), hit, IsAdvanced, _cardReveal.Tick, token);

        // 신규는 입력까지, 중복은 잠깐 보여 주고 넘어간다
        while (!_advance && (result.isNew || _cardReveal.Clock - shown < hit + DuplicateHold))
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
            _cardReveal.Tick();
        }

        _advance = false;
        _singleView.SetActive(false);
        _cardParent.gameObject.SetActive(true);
        _nextButton.gameObject.SetActive(false);
        CUISelection.Select(_skipButton.gameObject);
    }

    // 큰 공개 오른쪽 정보 (이름, 등급, NEW, 조각)
    private CanvasGroup[] GetSpotGroups()
    {
        return CUICanvasGroup.GetOrAdd(new GameObject[] { _singleGrade.gameObject, _singleName.gameObject, _singleNew, _singlePieceRoot });
    }

    private bool IsAdvanced()
    {
        return _advance;
    }

    // 버튼을 눌렀을 때
    private void OnClickSkip()
    {
        StopSound();
        StopReveal(true);
    }

    // 등급 소리가 창보다 길어, 스킵하거나 닫을 때 끊는다
    private void StopSound()
    {
        if (CSoundcontrollerGacha.Instance != null)
        {
            CSoundcontrollerGacha.Instance.StopPlaying();
        }
    }

    // [다음] 버튼, 큰 화면 클릭: 다음 공개로 넘김
    private void OnClickNext()
    {
        if (_isPlaying)
        {
            _advance = true;
        }
    }

    /// <summary>
    /// 연출을 멈추고 끝 모습으로 맞춘다. 연출 중이 아니면 바뀌는 것이 없다.
    /// </summary>
    /// <param name="selectOk">10회 공개가 끝나 [확인]을 고를지 (전체 스킵, 끝까지 봄)</param>
    private void StopReveal(bool selectOk)
    {
        CancelReveal();
        _spotReveal.Finish();

        if (!_isPlaying)
        {
            return;
        }

        _cardReveal.Finish();
        _singleView.SetActive(false);
        _cardParent.gameObject.SetActive(true);
        SetPlaying(false);

        if (selectOk)
        {
            CUISelection.Select(_okButton.gameObject);
        }
    }

    // 새 연출에 넘길 토큰. 창이 파괴될 때도 끊긴다
    private CancellationToken CreateRevealToken()
    {
        CancelReveal();
        _revealCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
        return _revealCts.Token;
    }

    private void CancelReveal()
    {
        if (_revealCts == null)
        {
            return;
        }

        _revealCts.Cancel();
        _revealCts.Dispose();
        _revealCts = null;
    }

    // 공개 중: [전체 스킵] [다음] / 끝: [다시 소환] [확인]
    private void SetPlaying(bool playing)
    {
        _isPlaying = playing;
        _advance = false;

        _skipButton.gameObject.SetActive(playing);

        if (!playing)
        {
            _nextButton.gameObject.SetActive(false);
        }

        _retryButton.gameObject.SetActive(!playing);
        _okButton.gameObject.SetActive(!playing);

        if (playing)
        {
            CUISelection.Select(_skipButton.gameObject);
        }
    }
    #endregion

    // 앞에서부터 count장을 카드로 채운다. 보여 주는 일은 RevealCards가 한다.
    private void DrawCards(List<CGachaResult> results, int count)
    {
        while (_cards.Count < count)
        {
            _cards.Add(Instantiate(_cardPrefab, _cardParent));
        }

        _cardCount = count;

        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].gameObject.SetActive(false);

            if (i < _cardCount)
            {
                _cards[i].Draw(results[i]);
            }
        }
    }

    // 카드를 한꺼번에 보여 준다. 한 장씩 공개하는 연출은 PlayMultiAsync가 맡고, 이 함수는 그 연출을 쓰지 않을 때 쓴다.
    private void RevealCards()
    {
        for (int i = 0; i < _cardCount; i++)
        {
            _cards[i].gameObject.SetActive(true);
        }
    }
}
