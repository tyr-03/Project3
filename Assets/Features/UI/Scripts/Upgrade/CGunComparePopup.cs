using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[능력치 비교 창]
총기 두 개의 그림, 이름, 레벨과 능력치를 나란히 보여 준다. 왼쪽이 지금 든 총기, 오른쪽이 바꿀 총기다.
- 값은 총기 자체의 능력치(레벨과 성급 반영)다. 팀원 코드가 계산한 것을 받아 그리기만 한다.
- 동료가 총기를 들지 않았으면 왼쪽은 기본 총기 그림이고 값은 "-"다.
- 닫기 버튼 하나만 고를 수 있어 방향 입력이 뒤의 화면으로 나가지 않는다.
*/
#endregion
/// <summary>
/// 총기 두 개의 능력치 비교 창 (총기 편성, 알파 장비)
/// 사용 방법
///  - UIGunComparePopup 프리팹을 화면 프리팹 안에 넣고, 여는 쪽이 Open(제공자, 지금 총기, 바꿀 총기)을 부른다.
///  - 닫기는 Close() 또는 뒤로가기
/// </summary>
public class CGunComparePopup : CUIWindow
{
    // 비교하는 총기 하나의 그림과 글자
    [Serializable]
    private class GunView
    {
        public Image background;
        public Image picture;
        public GameObject levelCell;
        public TMP_Text levelLabel;
        public TMP_Text nameLabel;
    }

    #region 상수
    private const string LevelFormat = "Lv.{0}";
    #endregion

    #region 인스펙터
    [SerializeField] private CUIArtData _art;
    [SerializeField] private GameObject _root;              // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private GunView _left;
    [SerializeField] private GunView _right;
    [SerializeField] private Transform _rowParent;
    [SerializeField] private CStatRowView _rowPrefab;
    [SerializeField] private Button _closeButton;
    #endregion

    #region 내부 변수
    private readonly List<CStatRowView> _rows = new List<CStatRowView>();
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_art == null || _root == null || _rowParent == null || _rowPrefab == null || _closeButton == null)
        {
            Debug.LogError("[GunComparePopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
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
    /// 창을 연다. 바꿀 총기가 없으면 열지 않는다.
    /// </summary>
    /// <param name="source">총기 제공자 (능력치를 읽음)</param>
    /// <param name="currentId">지금 든 총기 id. 없으면 null</param>
    /// <param name="candidateId">바꿀 총기 id</param>
    public void Open(CUpgradeSource source, string currentId, string candidateId)
    {
        CUpgradeEntry current = source.Get(currentId);
        CUpgradeEntry candidate = source.Get(candidateId);

        if (!enabled || candidate == null || IsOpen)
        {
            return;
        }

        DrawGun(_left, current);
        DrawGun(_right, candidate);
        DrawRows(source.StatKinds, GetStats(source, current), GetStats(source, candidate));
        _root.SetActive(true);
        OpenWindow(_closeButton.gameObject);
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

    private static CStatValues GetStats(CUpgradeSource source, CUpgradeEntry gun)
    {
        return gun != null ? source.GetStats(gun.id, gun.level, gun.star) : null;
    }

    private void DrawGun(GunView view, CUpgradeEntry gun)
    {
        view.levelCell.SetActive(gun != null);

        if (gun == null)
        {
            view.background.sprite = _art.GetGradeBackground(Grade.C);
            view.picture.sprite = _art.DefaultGunPicture;
            view.nameLabel.text = CFormationReader.DefaultGunText;
            return;
        }

        view.background.sprite = _art.GetGradeBackground(gun.grade);
        view.picture.sprite = _art.GetGunPicture(gun.gunType.Value, gun.grade, gun.isTutorialGun);
        view.levelLabel.text = string.Format(LevelFormat, gun.level);
        view.nameLabel.text = gun.displayName;
    }

    private void DrawRows(EStatKind[] kinds, CStatValues left, CStatValues right)
    {
        while (_rows.Count < kinds.Length)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            bool isUsed = i < kinds.Length;
            _rows[i].gameObject.SetActive(isUsed);

            if (isUsed)
            {
                _rows[i].DrawCompare(kinds[i], left, right);
                // 한 줄씩 번갈아 바탕을 깐다
                _rows[i].GetComponent<Image>().enabled = i % 2 == 0;
            }
        }
    }

    private void OnClickClose()
    {
        Close();
    }
}
