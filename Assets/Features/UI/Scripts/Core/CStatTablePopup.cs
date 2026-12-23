using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[스탯 표 창]
항목 / 왼쪽 값 / 오른쪽 값 세 칸짜리 표를 보여 주는 작은 창. 여러 화면이 같은 창을 쓴다.
  - 강화 미리보기: 현재 / 강화 후
  - 총기 스탯 비교: 현재 총기 / 후보 총기
  - 최종 스탯: 왼쪽은 비우고 오른쪽에 최종 값

- 표에 들어갈 값은 여는 쪽이 팀원 값으로 만든다. 창은 그리기만 한다.
- 열리면 뒤로가기 목록에 올라가서, 뒤로가기를 누르면 뒤의 화면보다 이 창이 먼저 닫힌다.
- 줄은 열 때마다 새로 만들지 않고 다시 채운다. 모자라면 더 만들고, 남으면 끈다.
- 닫기 버튼 하나만 고를 수 있게 두어 패드 방향키가 창 밖(뒤의 화면)으로 나가지 않는다.
*/
#endregion
/// <summary>
/// 공용 스탯 표 창 (강화 미리보기, 총기 비교, 최종 스탯)
/// 사용 방법
///  - UIStatTablePopup 프리팹을 화면 프리팹 안에 넣는다. 여는 쪽이 Open(제목, 부제목, 왼쪽 열 이름, 오른쪽 열 이름, 줄 목록)을 부른다.
///  - 닫기는 Close() 또는 뒤로가기
/// </summary>
public class CStatTablePopup : CUIWindow
{
    #region 인스펙터
    [SerializeField] private GameObject _root;              // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private TMP_Text _titleLabel;          // 예: 강화 미리보기
    [SerializeField] private TMP_Text _subtitleLabel;       // 예: 돌격소총 SSR · 성급 강화
    [SerializeField] private TMP_Text _leftHeaderLabel;     // 예: 현재
    [SerializeField] private TMP_Text _rightHeaderLabel;    // 예: 강화 후
    [SerializeField] private Transform _rowParent;
    [SerializeField] private CStatRowView _rowPrefab;
    [SerializeField] private Button _closeButton;

    [Header("오른쪽 값 색 (다름 / 같음)")]
    [SerializeField] private Color _changedColor = new Color(0.31f, 0.70f, 0.91f, 1.0f);
    [SerializeField] private Color _normalColor = new Color(0.91f, 0.93f, 0.95f, 1.0f);
    #endregion

    #region 내부 변수
    private readonly List<CStatRowView> _rows = new List<CStatRowView>();
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _titleLabel == null || _subtitleLabel == null || _leftHeaderLabel == null || _rightHeaderLabel == null
            || _rowParent == null || _rowPrefab == null || _closeButton == null)
        {
            Debug.LogError("[StatTablePopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _closeButton.onClick.AddListener(OnClickClose);
        _root.SetActive(false);
    }

    private void OnDisable()
    {
        Close();
    }
    #endregion

    /// <summary>
    /// 창을 연다. 이미 열려 있으면 내용만 바꾼다.
    /// </summary>
    /// <param name="title">창 제목</param>
    /// <param name="subtitle">부제목 (대상 이름 등)</param>
    /// <param name="leftHeader">왼쪽 값 열 이름 (비우면 열 이름 없음)</param>
    /// <param name="rightHeader">오른쪽 값 열 이름</param>
    /// <param name="rows">표에 그릴 줄들</param>
    /// <param name="compare">두 대상 비교 창이면 true (오른쪽 칸을 좋아짐 초록 / 나빠짐 빨강으로)</param>
    public void Open(string title, string subtitle, string leftHeader, string rightHeader, List<CStatRow> rows, bool compare = false)
    {
        if (!enabled)
        {
            return;
        }

        _titleLabel.text = title;
        _subtitleLabel.text = subtitle;
        _leftHeaderLabel.text = leftHeader;
        _rightHeaderLabel.text = rightHeader;
        DrawRows(rows, compare);

        if (IsOpen)
        {
            return;
        }

        _root.SetActive(true);
        OpenWindow(_closeButton.gameObject);
    }

    // 버튼을 눌렀을 때
    private void OnClickClose()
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

        _root.SetActive(false);
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    private void DrawRows(List<CStatRow> rows, bool compare)
    {
        while (_rows.Count < rows.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            bool isUsed = i < rows.Count;
            _rows[i].gameObject.SetActive(isUsed);

            if (isUsed)
            {
                _rows[i].Setup(rows[i], _changedColor, _normalColor, compare);
            }
        }
    }
}
