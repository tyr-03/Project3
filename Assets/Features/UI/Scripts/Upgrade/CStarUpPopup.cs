using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 돌파(성급 올리기) 확인 창. 늘어나는 별과 최대 레벨, 필요한 조각을 보여 주고 묻는다.
/// 사용 방법
///  - UIStarUpPopup 프리팹을 화면 프리팹 안에 넣고, 여는 쪽이 Open(대상, 돌파할 때 할 일)을 부른다.
///  - 되돌릴 수 없는 일이라 취소가 먼저 골라져 있다. 닫기는 Close() 또는 뒤로가기
/// </summary>
public class CStarUpPopup : CUIWindow
{
    #region 상수
    private const string MaxLevelTitle = "최대 Lv.";
    private const string PieceFormat = "{0:N0}/{1:N0}";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _root;              // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private CStarView _starView;
    [SerializeField] private CValueChangeView _levelView;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private TMP_Text _pieceLabel;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Button _confirmButton;
    #endregion

    #region 내부 변수
    private Action _onConfirm;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_root == null || _starView == null || _levelView == null || _gradeLabel == null || _pieceLabel == null
            || _cancelButton == null || _confirmButton == null)
        {
            Debug.LogError("[StarUpPopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _cancelButton.onClick.AddListener(OnClickCancel);
        _confirmButton.onClick.AddListener(OnClickConfirm);
        #endregion

        _root.SetActive(false);
    }

    private void OnDisable()
    {
        Close();
    }
    #endregion

    public void Open(CUpgradeEntry entry, Action onConfirm)
    {
        if (!enabled || entry == null || entry.isMaxStar || entry.upgradeTable == null || IsOpen)
        {
            return;
        }

        _onConfirm = onConfirm;
        _starView.Draw(entry.star, entry.star + 1);
        _levelView.Draw(MaxLevelTitle, entry.levelCap, entry.upgradeTable.GetLevelCap(entry.star + 1));
        _gradeLabel.text = entry.grade.ToString();
        _gradeLabel.color = CGradeColors.Get(entry.grade);
        _pieceLabel.text = string.Format(PieceFormat, entry.ownedPieces, entry.starUpCost);

        _root.SetActive(true);
        OpenWindow(_cancelButton.gameObject);
    }

    /// <summary>
    /// 돌파하지 않고 닫는다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        _root.SetActive(false);
        _onConfirm = null;
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    private void OnClickCancel()
    {
        Close();
    }

    // 닫고 나서 할 일을 부름 (할 일이 화면을 다시 그리므로 창이 먼저 닫혀 있어야 함)
    private void OnClickConfirm()
    {
        Action onConfirm = _onConfirm;
        Close();
        onConfirm?.Invoke();
    }
}
