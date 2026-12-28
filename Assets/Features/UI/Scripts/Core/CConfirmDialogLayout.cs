using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
확인 창의 버튼 자리와 좌우 이동만 맡는다. 글자, 색, 누를 때 할 일은 CConfirmDialog가 정한다.

- 버튼이 둘일 때의 자리를 처음 쓸 때 기억해 두고, 셋이나 하나로 열었다가 다시 둘로 열면 그 자리로 되돌린다.
  (창이 꺼진 채 시작하면 Awake가 첫 Open 도중에야 불려서, Awake가 아니라 처음 쓸 때 기억한다)
- 버튼 가로 묶음(buttonRow)이 있는 창은 레이아웃이 자리를 정하므로 순서와 이동만 정한다.
- 좌우 이동은 창 안의 버튼끼리만 잇는다. 자동 이동이면 뒤의 화면으로 빠져나간다.
*/
#endregion
/// <summary>
/// 확인 창 버튼(취소, 세 번째, 확인)의 자리와 이동을 정하는 클래스
/// 사용 방법
///  - CConfirmDialog가 만들어 쓴다. 열 때마다 ShowAlt → ShowConfirm → ArrangeRow 순서로 부른다.
/// </summary>
public class CConfirmDialogLayout
{
    #region 내부 변수
    private readonly Button _confirmButton;
    private readonly Button _cancelButton;
    private readonly Button _altButton;         // 없을 수 있음
    private readonly Transform _buttonRow;      // 없을 수 있음
    private readonly Graphic _timeRing;         // 남은 시간 테두리. 없을 수 있음
    private readonly Graphic _timeNumber;       // 남은 시간 숫자. 없을 수 있음

    private bool _hasLayout;            // 버튼 2개일 때 자리를 기억했는지
    private bool _hasConfirm = true;    // 확인 버튼이 보이는지
    private Vector2 _cancelAnchorMin, _cancelAnchorMax, _confirmAnchorMin, _confirmAnchorMax;
    private Vector2 _cancelPosition;
    #endregion

    #region 프로퍼티
    public bool HasConfirm => _hasConfirm;
    #endregion

    public CConfirmDialogLayout(Button confirmButton, Button cancelButton, Button altButton, Transform buttonRow, Graphic timeRing, Graphic timeNumber)
    {
        _confirmButton = confirmButton;
        _cancelButton = cancelButton;
        _altButton = altButton;
        _buttonRow = buttonRow;
        _timeRing = timeRing;
        _timeNumber = timeNumber;
    }

    /// <summary>
    /// 세 번째 버튼을 켜고 세 버튼이 같은 폭으로 나눠 서게 한다. 끄면 2개 자리로 되돌린다.
    /// </summary>
    public void ShowAlt(bool isVisible)
    {
        if (_altButton == null)
        {
            return;
        }

        _altButton.gameObject.SetActive(isVisible);
        LinkButtons(isVisible);

        RectTransform cancelRect = (RectTransform)_cancelButton.transform;
        RectTransform confirmRect = (RectTransform)_confirmButton.transform;

        if (!_hasLayout)
        {
            _hasLayout = true;
            _cancelAnchorMin = cancelRect.anchorMin;
            _cancelAnchorMax = cancelRect.anchorMax;
            _confirmAnchorMin = confirmRect.anchorMin;
            _confirmAnchorMax = confirmRect.anchorMax;
        }

        if (!isVisible)
        {
            cancelRect.anchorMin = _cancelAnchorMin;
            cancelRect.anchorMax = _cancelAnchorMax;
            confirmRect.anchorMin = _confirmAnchorMin;
            confirmRect.anchorMax = _confirmAnchorMax;
            return;
        }

        // 왼쪽 끝(취소 시작)부터 오른쪽 끝(확인 끝)까지를 3칸으로 나눔. 칸 사이 간격은 2개일 때와 같게
        float left = _cancelAnchorMin.x;
        float right = _confirmAnchorMax.x;
        float gap = _confirmAnchorMin.x - _cancelAnchorMax.x;
        float width = (right - left - gap * 2.0f) / 3.0f;
        RectTransform altRect = (RectTransform)_altButton.transform;

        SetHorizontalAnchors(cancelRect, left, left + width);
        SetHorizontalAnchors(altRect, left + width + gap, left + width * 2.0f + gap);
        SetHorizontalAnchors(confirmRect, right - width, right);
    }

    /// <summary>
    /// 확인 버튼을 보이거나 숨긴다. 숨기면 취소 버튼을 두 버튼의 가운데로 옮기고, 남은 시간 표시도 취소 버튼으로 옮긴다.
    /// </summary>
    public void ShowConfirm(bool isVisible)
    {
        if (_hasConfirm == isVisible)
        {
            return;
        }

        _hasConfirm = isVisible;
        _confirmButton.gameObject.SetActive(isVisible);

        // 레이아웃이 남은 버튼을 가운데에 놓음
        if (_buttonRow != null)
        {
            return;
        }

        RectTransform cancelRect = (RectTransform)_cancelButton.transform;
        RectTransform confirmRect = (RectTransform)_confirmButton.transform;

        if (isVisible)
        {
            // 앵커는 앞서 부른 ShowAlt가 되돌리지만, 세 번째 버튼이 없는 창도 있어 여기서도 되돌림
            cancelRect.anchorMin = _cancelAnchorMin;
            cancelRect.anchorMax = _cancelAnchorMax;
            cancelRect.anchoredPosition = _cancelPosition;
        }
        else
        {
            _cancelAnchorMin = cancelRect.anchorMin;
            _cancelAnchorMax = cancelRect.anchorMax;
            _cancelPosition = cancelRect.anchoredPosition;
            cancelRect.anchorMin = (cancelRect.anchorMin + confirmRect.anchorMin) * 0.5f;
            cancelRect.anchorMax = (cancelRect.anchorMax + confirmRect.anchorMax) * 0.5f;
            cancelRect.anchoredPosition = (cancelRect.anchoredPosition + confirmRect.anchoredPosition) * 0.5f;
        }

        RectTransform timeParent = isVisible ? confirmRect : cancelRect;

        if (_timeRing != null)
        {
            _timeRing.transform.SetParent(timeParent, false);
        }

        if (_timeNumber != null)
        {
            _timeNumber.transform.SetParent(timeParent, false);
        }
    }

    /// <summary>
    /// 버튼 가로 묶음의 좌우 순서와 이동을 정한다. 묶음이 없는 창이면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="isCancelRight">취소를 오른쪽에 둘지 (시간이 끝나면 취소가 실행될 때)</param>
    public void ArrangeRow(bool isCancelRight)
    {
        if (_buttonRow == null)
        {
            return;
        }

        Button left = isCancelRight ? _confirmButton : _cancelButton;
        Button right = isCancelRight ? _cancelButton : _confirmButton;

        left.transform.SetAsFirstSibling();
        right.transform.SetAsLastSibling();
        left.navigation = CUINavigation.Make(null, null, null, right);
        right.navigation = CUINavigation.Make(null, null, left, null);
    }

    // 취소 ↔ (세 번째) ↔ 확인
    private void LinkButtons(bool hasAlt)
    {
        Button middleOrConfirm = hasAlt ? _altButton : _confirmButton;
        Button middleOrCancel = hasAlt ? _altButton : _cancelButton;

        _cancelButton.navigation = CUINavigation.Make(null, null, null, middleOrConfirm);
        _confirmButton.navigation = CUINavigation.Make(null, null, middleOrCancel, null);
        _altButton.navigation = CUINavigation.Make(null, null, _cancelButton, _confirmButton);
    }

    private static void SetHorizontalAnchors(RectTransform rect, float min, float max)
    {
        rect.anchorMin = new Vector2(min, rect.anchorMin.y);
        rect.anchorMax = new Vector2(max, rect.anchorMax.y);
    }
}
