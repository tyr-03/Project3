using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[확률 정보 창]
뽑을 수 있는 대상마다 개별 확률을 보여 주는 창. 위에는 등급별 합계, 아래에는 대상별 줄을 스크롤로 보여 준다.
확률형 아이템은 대상마다 개별 확률을 게임 안에서 공개해야 한다.

- 확률 계산은 가챠 매니저가 한다. 이 창은 받은 숫자를 그리기만 한다.
- 지금은 매니저가 확률을 알려 주지 않아 목업 값을 보여 준다. (아래 TODO)

TODO: [가챠 매니저] 확률 조회 요청
      동료/총기 각각 "등급별 실제 확률"과 "대상별 (데이터, 확률%) 목록"을 돌려주는 함수가 필요하다.
      받으면 DrawMock 대신 그 값으로 줄을 채운다.
*/
#endregion
/// <summary>
/// 소환 화면의 확률 정보 창. 등급별 합계와 대상별 개별 확률을 보여 준다.
/// 사용 방법
///  - UIGacha 프리팹 안에 있다. CGachaScreen이 Open(총기인지)을 부른다.
///  - 닫기는 Close(), 뒤로가기, Speed 입력
/// </summary>
public class CGachaRatePopup : CUIWindow
{
    #region 상수
    private const string CompanionTitleText = "동료 소환 · 확률 정보";
    private const string GunTitleText = "총기 소환 · 확률 정보";
    private const string NoteText = "1회 소환 기준 · 모든 확률의 합 100%";
    private const string MultiNoteText = "여러 회 소환도 1회 확률을 횟수만큼 적용합니다.";
    private const string CloseText = "닫기";
    private static readonly string[] HeaderTexts = { "등급", "이름", "계열", "개별 확률" };
    private const string GradeRateFormat = "{0}\n{1:0.000}%";

    // 목업 값 (TODO 참고)
    private const string MockNameFormat = "{0} {1}";
    private const string MockCompanionName = "동료";
    private const string MockGunName = "총기";
    private const string MockKindName = "-";
    private static readonly Grade[] GradeOrder = { Grade.SSR, Grade.SR, Grade.R, Grade.C };
    private static readonly float[] MockGradeRates = { 5f, 15f, 20f, 60f };
    private static readonly int[] MockCounts = { 2, 3, 2, 2 };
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

        _noteLabel.text = NoteText;
        _multiNoteLabel.text = MultiNoteText;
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
    public void Open(bool isGunMode)
    {
        if (!enabled || IsOpen)
        {
            return;
        }

        _titleLabel.text = isGunMode ? GunTitleText : CompanionTitleText;

        // TODO: [가챠 매니저] 확률 조회 함수가 생기면 그 값으로 그린다.
        DrawMock(isGunMode);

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

    // 목업: 등급 합계를 같은 등급 수만큼 나눠 줄을 만든다
    private void DrawMock(bool isGunMode)
    {
        string kind = isGunMode ? MockGunName : MockCompanionName;
        _rowCount = 0;

        for (int i = 0; i < GradeOrder.Length; i++)
        {
            _gradeLabels[i].text = string.Format(GradeRateFormat, GradeOrder[i], MockGradeRates[i]);

            float rate = MockGradeRates[i] / MockCounts[i];

            for (int j = 0; j < MockCounts[i]; j++)
            {
                string name = string.Format(MockNameFormat, kind, (char)('A' + _rowCount));
                GetRow(_rowCount).Setup(GradeOrder[i], name, MockKindName, rate);
                _rowCount++;
            }
        }

        for (int i = _rowCount; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }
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
