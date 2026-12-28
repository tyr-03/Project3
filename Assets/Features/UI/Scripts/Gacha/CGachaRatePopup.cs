using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[확률 정보 창]
뽑을 수 있는 대상마다 개별 확률을 보여 주는 창.
확률형 아이템은 대상마다 개별 확률을 게임 안에서 공개해야 한다.
  통상 배너: 등급 묶음 네 칸 (등급 합계 + 그 등급의 이름과 개별 확률)
  한정 배너: 등급마다 대상이 적어 묶지 않고 한 줄씩

- 이 창은 매니저의 확률 데이터(Probability)를 받아 그린다. 등급별 합계는 매니저가 계산한 값을 쓴다.
- 줄은 등급이 높은 순서로 그리고, 같은 등급 안에서는 매니저 목록 순서를 따른다.
- 데이터가 비었거나 가중치가 0인 칸은 뽑히지 않으므로 줄을 만들지 않는다.
- 개별 확률은 그 칸의 가중치 ÷ 받은 목록의 전체 가중치로 계산한다. 칸에 저장된 확률 값(Probability)은 쓰지 않는다.
  한정 배너 목록은 상시 목록의 칸을 함께 써서, 저장된 값은 상시 기준이기 때문이다.
- 아래 확정 규칙(SR 1회)은 매니저 안에 고정된 규칙이라 문구를 상수로 둔다.
*/
#endregion
/// <summary>
/// 소환 화면의 확률 정보 창. 대상별 개별 확률을 보여 준다.
/// 사용 방법
///  - UIGacha 프리팹 안에 있다. CGachaScreen이 Open(배너 이름, 등급별로 묶을지, 확률 데이터, 여러 회 소환 횟수)을 부른다.
///  - 닫기는 Close(), 뒤로가기, NextFloor 입력
/// </summary>
public class CGachaRatePopup : CUIWindow
{
    #region 상수
    private const string TitleFormat = "{0} 확률";
    private const string GuaranteeFormat = "{0}회 소환 시 SR 1회 확정";
    private const string EmptyText = "확률 정보가 없습니다.";
    private const float PercentScale = 100f;
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;          // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private TMP_Text _titleLabel;
    [Tooltip("확정 규칙이나 빈 창 문구")]
    [SerializeField] private TMP_Text _noteLabel;
    [SerializeField] private Button _closeButton;

    [Header("내용")]
    [Tooltip("확률이 들어가는 스크롤 칸. 데이터가 없으면 끈다")]
    [SerializeField] private GameObject _scrollRoot;
    [SerializeField] private RectTransform _content;
    [SerializeField] private LayoutElement _scrollLayout;
    [Tooltip("스크롤 칸이 늘어날 수 있는 가장 큰 높이")]
    [SerializeField] private float _maxScrollHeight = 560.0f;
    [SerializeField] private ScrollRect _scroll;

    [Header("통상 배너")]
    [SerializeField] private GameObject _groupRoot;
    [SerializeField] private CGachaRateGroup[] _groups;

    [Header("한정 배너")]
    [SerializeField] private Transform _rowParent;
    [SerializeField] private CGachaRateRow _rowPrefab;
    #endregion

    #region 내부 변수
    private readonly Grade[] _gradeOrder = { Grade.SSR, Grade.SR, Grade.R, Grade.C };
    private readonly List<CGachaRateRow> _rows = new List<CGachaRateRow>();
    private int _rowCount;      // 지금 쓰는 한정 배너 줄 수 (뒤의 줄은 꺼 둠)
    #endregion

    #region 프로퍼티
    private bool IsTop => CBackKeyStack.IsTop(this);
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _titleLabel == null || _noteLabel == null || _closeButton == null
            || _scrollRoot == null || _content == null || _scrollLayout == null || _scroll == null
            || _groupRoot == null || _groups == null || _rowParent == null || _rowPrefab == null)
        {
            Debug.LogError("[GachaRatePopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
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
    /// 창을 연다. 이미 열려 있으면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="bannerName">배너 이름 (예: 딜러 소환)</param>
    /// <param name="isGrouped">등급별로 묶어 보여 주면 true, 한 줄씩이면 false</param>
    /// <param name="probability">가챠 매니저의 확률 데이터. 없으면 null (빈 창으로 연다)</param>
    /// <param name="multiNum">여러 회 소환 횟수</param>
    public void Open(string bannerName, bool isGrouped, Probability probability, int multiNum)
    {
        if (!enabled || IsOpen)
        {
            return;
        }

        bool hasData = HasData(probability);
        _titleLabel.text = string.Format(TitleFormat, bannerName);
        _noteLabel.text = hasData ? string.Format(GuaranteeFormat, multiNum) : EmptyText;

        _root.SetActive(true);
        _scrollRoot.SetActive(hasData);

        if (hasData)
        {
            Draw(probability, isGrouped);
        }

        OpenWindow(_closeButton.gameObject);

        if (CCampInputHandler.Instance != null)
        {
            CCampInputHandler.Instance.OnNextFloor += HandleCloseKey;
        }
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

        if (CCampInputHandler.Instance != null)
        {
            CCampInputHandler.Instance.OnNextFloor -= HandleCloseKey;
        }

        _root.SetActive(false);
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // NextFloor 입력: 확률 버튼과 같은 입력으로 닫기 (위에 다른 창이 있으면 무시)
    private void HandleCloseKey()
    {
        if (IsTop)
        {
            Close();
        }
    }

    // 뽑힐 수 있는 대상이 하나라도 있는지
    private bool HasData(Probability probability)
    {
        return probability != null && GetTotalWeight(probability.ProDatas) > 0;
    }

    private void Draw(Probability probability, bool isGrouped)
    {
        _groupRoot.SetActive(isGrouped);
        _rowParent.gameObject.SetActive(!isGrouped);

        if (isGrouped)
        {
            DrawGroups(probability);
        }
        else
        {
            DrawRows(probability);
        }

        // 줄이 적으면 창도 작게, 많으면 정한 높이까지만 늘리고 스크롤한다
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
        _scrollLayout.preferredHeight = Mathf.Min(LayoutUtility.GetPreferredHeight(_content), _maxScrollHeight);
        _scroll.verticalNormalizedPosition = 1.0f;
    }

    // 통상 배너: 등급 묶음마다 합계와 줄
    private void DrawGroups(Probability probability)
    {
        List<ProDatas> datas = probability.ProDatas;
        int totalWeight = GetTotalWeight(datas);

        for (int i = 0; i < _groups.Length; i++)
        {
            Grade grade = _groups[i].Grade;
            _groups[i].Clear();
            _groups[i].DrawTotal(GetGradeProb(probability, grade) * PercentScale);

            for (int k = 0; k < datas.Count; k++)
            {
                if (IsRowOf(datas[k], grade))
                {
                    _groups[i].AddRow(datas[k].Data.displayName, GetRate(datas[k], totalWeight));
                }
            }
        }
    }

    // 한정 배너: 등급이 높은 순서로 한 줄씩
    private void DrawRows(Probability probability)
    {
        List<ProDatas> datas = probability.ProDatas;
        int totalWeight = GetTotalWeight(datas);
        _rowCount = 0;

        for (int i = 0; i < _gradeOrder.Length; i++)
        {
            for (int k = 0; k < datas.Count; k++)
            {
                if (IsRowOf(datas[k], _gradeOrder[i]))
                {
                    AddRow(datas[k].Data.displayName, GetRate(datas[k], totalWeight));
                }
            }
        }

        for (int i = _rowCount; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }
    }

    private void AddRow(string displayName, float rate)
    {
        if (_rowCount >= _rows.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        _rows[_rowCount].gameObject.SetActive(true);
        _rows[_rowCount].Draw(displayName, rate, _rowCount % 2 == 0);
        _rowCount++;
    }

    // 그 등급에서 뽑힐 수 있는 칸인지
    private bool IsRowOf(ProDatas data, Grade grade)
    {
        return data.Data != null && data.Data.grade == grade && data.Weight > 0;
    }

    private float GetRate(ProDatas data, int totalWeight)
    {
        return (float)data.Weight / totalWeight * PercentScale;
    }

    // 뽑힐 수 있는 칸(데이터가 있는 칸)의 가중치 합
    private int GetTotalWeight(List<ProDatas> datas)
    {
        int total = 0;

        for (int i = 0; i < datas.Count; i++)
        {
            if (datas[i].Data != null)
            {
                total += datas[i].Weight;
            }
        }

        return total;
    }

    private float GetGradeProb(Probability probability, Grade grade)
    {
        switch (grade)
        {
            case Grade.C:
                return probability.GradeC.GradeProb;

            case Grade.R:
                return probability.GradeR.GradeProb;

            case Grade.SR:
                return probability.GradeSR.GradeProb;

            case Grade.SSR:
                return probability.GradeSSR.GradeProb;

            default:
                return 0f;
        }
    }
}
