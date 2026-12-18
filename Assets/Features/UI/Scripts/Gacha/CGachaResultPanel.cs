using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[소환 결과 창]
소환 한 번의 결과를 카드로 보여 준다. 1회면 카드 1장, 여러 회면 격자로 늘어놓는다.
  위  : 제목, 요약 (신규 · 중복 · 받은 강화 조각)
  가운데: 카드들
  아래: [다시 소환] [확인]

- 결과는 이미 확정된 값이다. 카드를 어떻게 보여 줄지(연출)는 이 창만의 일이라 RevealCards 한 곳에 모았다.
  지금은 모두 한 번에 켠다. 한 장씩 뒤집는 연출은 RevealCards만 바꾸면 된다.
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
    private const string OkText = "확인";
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
    #endregion

    #region 내부 변수
    private readonly List<CGachaCard> _cards = new List<CGachaCard>();
    private int _cardCount;         // 지금 쓰는 카드 수 (뒤의 카드는 꺼 둠)
    private Action _onRetry;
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

        _retryButton.onClick.AddListener(Retry);
        _okButton.onClick.AddListener(Close);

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
    public void Open(List<GachaResultData> results, string title, string retryText, string retryCostText,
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
        DrawCards(results);

        if (!IsOpen)
        {
            _root.SetActive(true);
            OpenWindow(_okButton.gameObject);
        }

        RevealCards();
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

        Close();
        return true;
    }

    private void Retry()
    {
        _onRetry?.Invoke();
    }

    private void DrawSummary(List<GachaResultData> results)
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

        _summaryLabel.text = string.Format(SummaryFormat, newCount, results.Count - newCount, pieces);
    }

    // 카드를 결과 수만큼 채운다. 보여 주는 일은 RevealCards가 한다.
    private void DrawCards(List<GachaResultData> results)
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

    // 카드를 보여 준다. 연출(한 장씩 뒤집기, 높은 등급 강조 등)을 넣을 곳
    private void RevealCards()
    {
        // TODO: [연출] 카드 공개 연출이 정해지면 여기서 순서대로 보여 준다.
        for (int i = 0; i < _cardCount; i++)
        {
            _cards[i].gameObject.SetActive(true);
        }
    }
}
