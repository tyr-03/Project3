using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[확률 정보 창]
뽑을 수 있는 대상마다 개별 확률을 보여 주는 창. 위에는 등급별 합계, 아래에는 대상별 줄을 스크롤로 보여 준다.
확률형 아이템은 대상마다 개별 확률을 게임 안에서 공개해야 한다.

- 이 창은 매니저의 확률 데이터(Probability)를 받아 그린다. 등급별 합계는 매니저가 계산한 값을 쓴다.
- 줄은 등급이 높은 순서로 그리고, 같은 등급 안에서는 매니저 목록 순서를 따른다.
- 데이터가 비었거나 가중치가 0인 칸은 뽑히지 않으므로 줄을 만들지 않는다.
- 개별 확률은 그 칸의 가중치 ÷ 받은 목록의 전체 가중치로 계산한다. 칸에 저장된 확률 값(Probability)은 쓰지 않는다.
  한정 배너 목록은 상시 목록의 칸을 함께 써서, 저장된 값은 상시 기준이기 때문이다.
- 아래 안내 문구의 여러 회 소환 확정 규칙(SR 1회)은 매니저 안에 고정된 규칙이라 문구를 상수로 둔다.
*/
#endregion
/// <summary>
/// 소환 화면의 확률 정보 창. 등급별 합계와 대상별 개별 확률을 보여 준다.
/// 사용 방법
///  - UIGacha 프리팹 안에 있다. CGachaScreen이 Open(총기인지, 확률 데이터, 여러 회 소환 횟수)을 부른다.
///  - 닫기는 Close(), 뒤로가기, Speed 입력
/// </summary>
public class CGachaRatePopup : CUIWindow
{
    #region 상수
    // 확률 창 문구
    private const string CompanionTitleText = "동료 소환 확률 정보";
    private const string GunTitleText = "총기 소환 확률 정보";
    private const string NoteText = "1회 소환 기준 · 합계 100%";
    private const string MultiNoteFormat = "{0}회 소환 중 <style=Accent>1회는 SR 등급 확정</style> · 나머지 {1}회는 위 확률 적용";
    private const string CloseText = "닫기";
    private const string EmptyText = "확률 정보가 없습니다.";

    // 등급 칸: 작은 기울임 등급, 큰 숫자 + 작은 %
    private const string GradeRateFormat = "<size=60%><i>{0}</i></size>\n{1:0.000}<size=60%>%</size>";
    private const float PercentScale = 100f;

    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;          // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _noteLabel;
    [SerializeField] private TMP_Text _multiNoteLabel;
    [Tooltip("SSR, SR, R, C 순서")]
    [SerializeField] private TMP_Text[] _gradeLabels;
    [Tooltip("등급, 이름, 계열, 개별 확률 순서")]
    [SerializeField] private TMP_Text[] _headerLabels;
    [SerializeField] private Transform _rowParent;
    [SerializeField] private CGachaRateRow _rowPrefab;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TMP_Text _closeLabel;
    #endregion

    #region 내부 변수
    private readonly string[] _headerTexts = { "등급", "이름", "계열", "개별 확률" };
    private readonly Grade[] _gradeOrder = { Grade.SSR, Grade.SR, Grade.R, Grade.C };
    private readonly List<CGachaRateRow> _rows = new List<CGachaRateRow>();
    private int _rowCount;      // 지금 쓰는 줄 수 (뒤의 줄은 꺼 둠)
    #endregion

    #region 프로퍼티
    private bool IsTop => CBackKeyStack.IsTop(this);
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _titleLabel == null || _noteLabel == null || _multiNoteLabel == null
            || _gradeLabels == null || _gradeLabels.Length != _gradeOrder.Length
            || _headerLabels == null || _headerLabels.Length != _headerTexts.Length
            || _rowParent == null || _rowPrefab == null || _closeButton == null || _closeLabel == null)
        {
            Debug.LogError("[GachaRatePopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _closeButton.onClick.AddListener(OnClickClose);

        _closeLabel.text = CloseText;

        for (int i = 0; i < _headerTexts.Length; i++)
        {
            _headerLabels[i].text = _headerTexts[i];
        }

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
    /// <param name="isGunMode">총기 소환이면 true, 동료 소환이면 false</param>
    /// <param name="probability">가챠 매니저의 확률 데이터. 없으면 null (빈 창으로 연다)</param>
    /// <param name="multiNum">여러 회 소환 횟수</param>
    public void Open(bool isGunMode, Probability probability, int multiNum)
    {
        if (!enabled || IsOpen)
        {
            return;
        }

        _titleLabel.text = isGunMode ? GunTitleText : CompanionTitleText;
        _multiNoteLabel.text = string.Format(MultiNoteFormat, multiNum, multiNum - 1);

        Draw(probability);

        _root.SetActive(true);
        OpenWindow(_closeButton.gameObject);

        if (CCampInputHandler.Instance != null)
        {
            CCampInputHandler.Instance.OnSpeed += HandleCloseKey;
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
            CCampInputHandler.Instance.OnSpeed -= HandleCloseKey;
        }

        _root.SetActive(false);
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // Speed 입력: 확률 버튼과 같은 입력으로 닫기 (위에 다른 창이 있으면 무시)
    private void HandleCloseKey()
    {
        if (IsTop)
        {
            Close();
        }
    }

    // 등급 합계와 대상별 줄을 그린다
    private void Draw(Probability probability)
    {
        _rowCount = 0;

        for (int i = 0; i < _gradeOrder.Length; i++)
        {
            float gradeRate = 0f;

            if (probability != null)
            {
                gradeRate = GetGradeProb(probability, _gradeOrder[i]) * PercentScale;
                DrawGradeRows(probability, _gradeOrder[i]);
            }

            _gradeLabels[i].text = string.Format(GradeRateFormat, _gradeOrder[i], gradeRate);
        }

        // 그릴 대상이 없으면 안내 문구 자리에 알린다
        _noteLabel.text = _rowCount == 0 ? EmptyText : NoteText;

        for (int i = _rowCount; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }
    }

    // grade 등급인 대상의 줄을 매니저 목록 순서대로 그린다
    private void DrawGradeRows(Probability probability, Grade grade)
    {
        List<ProDatas> datas = probability.ProDatas;
        int totalWeight = GetTotalWeight(datas);

        for (int i = 0; i < datas.Count; i++)
        {
            CUpgradableData data = datas[i].Data;

            if (data == null || data.grade != grade || datas[i].Weight <= 0)
            {
                continue;
            }

            float rate = (float)datas[i].Weight / totalWeight * PercentScale;
            GetRow(_rowCount).Setup(grade, data.displayName, GetKindName(data), rate);
            _rowCount++;
        }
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

    // 동료는 계열, 총기는 총 종류
    private string GetKindName(CUpgradableData data)
    {
        CCompanionData companion = data as CCompanionData;

        if (companion != null)
        {
            return CCompanionDetailText.TypeName(companion.type);
        }

        CEquipmentData equipment = data as CEquipmentData;

        if (equipment != null)
        {
            return CGunUpgradeSource.GunTypeName(equipment.gunType);
        }

        return string.Empty;
    }

    // index번째 줄. 모자라면 만든다.
    private CGachaRateRow GetRow(int index)
    {
        while (_rows.Count <= index)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        _rows[index].gameObject.SetActive(true);
        return _rows[index];
    }
}
