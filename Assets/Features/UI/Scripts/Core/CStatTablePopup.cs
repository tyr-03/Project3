using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[전체 능력치 창]
고른 대상의 지금 능력치를 한 줄에 하나씩 보여 준다. 강화한 뒤의 값은 그래프와 레벨업 창이 보여 준다.
- 값은 팀원 코드가 계산한 것을 받아 그리기만 한다.
- 줄은 열 때마다 새로 만들지 않고 다시 채운다. 모자라면 더 만들고, 남으면 끈다.
- 닫기 버튼 하나만 고를 수 있어 방향 입력이 뒤의 화면으로 나가지 않는다.
*/
#endregion
/// <summary>
/// 전체 능력치 창
/// 사용 방법
///  - UIStatTablePopup 프리팹을 화면 프리팹 안에 넣고, 여는 쪽이 Open(보여 줄 능력치 종류, 값)을 부른다.
///  - 닫기는 Close() 또는 뒤로가기
/// </summary>
public class CStatTablePopup : CUIWindow
{
    #region 인스펙터
    [SerializeField] private GameObject _root;              // 어두운 배경 + 창 (처음엔 꺼 둠)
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
        if (_root == null || _rowParent == null || _rowPrefab == null || _closeButton == null)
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
    /// 창을 연다. 값이 없으면 열지 않는다.
    /// </summary>
    /// <param name="kinds">보여 줄 능력치 (위에서부터)</param>
    /// <param name="values">지금 값</param>
    public void Open(EStatKind[] kinds, CStatValues values)
    {
        if (!enabled || values == null || IsOpen)
        {
            return;
        }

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
                _rows[i].DrawValue(kinds[i], values.Get(kinds[i]));
            }
        }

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

    private void OnClickClose()
    {
        Close();
    }
}
