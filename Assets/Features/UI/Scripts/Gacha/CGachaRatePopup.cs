using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[확률 정보 창]
뽑을 수 있는 대상마다 개별 확률을 보여 주는 창. 위에는 등급별 합계, 아래에는 대상별 줄을 스크롤로 보여 준다.
확률형 아이템은 대상마다 개별 확률을 게임 안에서 공개해야 한다.

- 확률 계산은 가챠 매니저가 한다. 이 창은 매니저의 확률 데이터(Probability)를 받아 그리기만 한다.
- 줄은 등급이 높은 순서로 그리고, 같은 등급 안에서는 매니저 목록 순서를 따른다.
- 데이터가 비었거나 가중치가 0인 칸은 뽑히지 않으므로 줄을 만들지 않는다.
- 아래 안내 문구의 여러 회 소환 확정 규칙은 매니저 안에 고정된 규칙이라 문구를 상수로 둔다.

TODO: [가챠 매니저] 여러 회 소환 확정 등급 조회 요청
      확정 등급(지금은 SR)을 돌려주는 함수가 있으면 문구의 등급을 그 값으로 채운다.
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
    private const string CompanionTitleText = "동료 소환 · 확률 정보";
    private const string GunTitleText = "총기 소환 · 확률 정보";
    private const string NoteText = "1회 소환 기준 · 모든 확률의 합 100%";
    private const string MultiNoteFormat = "{0}회 소환 시 1회는 SR 등급에서 확정으로 뽑습니다.";
    private const string CloseText = "닫기";
    private const string EmptyText = "확률 정보가 없습니다.";
    private static readonly string[] HeaderTexts = { "등급", "이름", "계열", "개별 확률" };
    private const string GradeRateFormat = "{0}\n{1:0.000}%";
    private const float PercentScale = 100f;
    private static readonly Grade[] GradeOrder = { Grade.SSR, Grade.SR, Grade.R, Grade.C };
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
            || _gradeLabels == null || _gradeLabels.Length != GradeOrder.Length
            || _headerLabels == null || _headerLabels.Length != HeaderTexts.Length
            || _rowParent == null || _rowPrefab == null || _closeButton == null || _closeLabel == null)
        {
            Debug.LogError("[GachaRatePopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _closeButton.onClick.AddListener(Close);

        _closeLabel.text = CloseText;

        for (int i = 0; i < HeaderTexts.Length; i++)
        {
            _headerLabels[i].text = HeaderTexts[i];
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
        _multiNoteLabel.text = string.Format(MultiNoteFormat, multiNum);

        Draw(probability);

        _root.SetActive(true);
        OpenWindow(_closeButton.gameObject);

        if (CCampInputHandler.Instance != null)
        {
            CCampInputHandler.Instance.OnSpeed += HandleCloseKey;
        }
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
        if (!IsOpen)
        {
            return false;
        }

        Close();
        return true;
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

        for (int i = 0; i < GradeOrder.Length; i++)
        {
            float gradeRate = 0f;

            if (probability != null)
            {
                gradeRate = GetGradeProb(probability, GradeOrder[i]) * PercentScale;
                DrawGradeRows(probability, GradeOrder[i]);
            }

            _gradeLabels[i].text = string.Format(GradeRateFormat, GradeOrder[i], gradeRate);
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

        for (int i = 0; i < datas.Count; i++)
        {
            CUpgradableData data = datas[i].Data;

            if (data == null || data.grade != grade || datas[i].Weight <= 0)
            {
                continue;
            }

            float rate = datas[i].Probability * PercentScale;
            GetRow(_rowCount).Setup(grade, data.displayName, GetKindName(data), rate);
            _rowCount++;
        }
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
