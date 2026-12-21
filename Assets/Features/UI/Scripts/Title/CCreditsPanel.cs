using System;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
타이틀 메뉴에서 여는 크레딧 화면. 내용은 프리팹의 글자로만 보여 준다.

- 열면 [돌아가기] 버튼을 먼저 선택한다.
- [돌아가기]와 뒤로가기는 같은 일을 한다. 창 오브젝트를 끄고 OnClosed로 알린다.
- 창 닫기 등록은 OnDisable의 CloseWindow(false)가 하고,
  선택은 알림을 받은 CTitleMenu가 메뉴 버튼으로 옮긴다.
*/
#endregion
/// <summary>
/// 크레딧 창. 열고 닫기와 뒤로가기만 맡는다.
/// 사용 방법
///  - Open()으로 연다.
///  - OnClosed를 구독해 닫힌 것을 받는다. 뒤로가기는 창이 스스로 닫기로 처리한다.
/// </summary>
public class CCreditsPanel : CUIWindow
{
    #region 상수
    private const string MissingReference = "[CreditsPanel] 연결되지 않은 참조가 있습니다.";
    #endregion

    #region 인스펙터
    [SerializeField] private Button _returnButton;
    #endregion

    #region 이벤트
    public event Action OnClosed;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_returnButton == null)
        {
            Debug.LogError(MissingReference, this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _returnButton.onClick.AddListener(OnClickReturn);
        #endregion
    }

    private void OnDisable()
    {
        CloseWindow(false);
    }
    #endregion

    /// <summary>
    /// 크레딧 창을 열고 [돌아가기]를 선택한다.
    /// </summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        gameObject.SetActive(true);
        OpenWindow(_returnButton.gameObject);
    }

    /// <summary>
    /// 뒤로가기는 [돌아가기]와 같다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        OnClickReturn();
        return true;
    }

    private void OnClickReturn()
    {
        if (!IsOpen)
        {
            return;
        }

        gameObject.SetActive(false);
        OnClosed?.Invoke();
    }
}
