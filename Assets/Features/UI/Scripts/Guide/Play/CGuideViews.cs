using System;
using UnityEngine;

/// <summary>
/// 안내가 쓰는 화면 묶음 (대사창, 말풍선, 가이드 창). CGuidePlayer의 인스펙터에서 연결한다.
/// </summary>
[Serializable]
public class CGuideViews
{
    #region 인스펙터
    [SerializeField] private CDialoguePanel _dialogue;
    [SerializeField] private CGuideBubble _bubble;
    [SerializeField] private CGuidePopup _popup;
    #endregion

    #region 프로퍼티
    public CDialoguePanel Dialogue => _dialogue;
    public CGuideBubble Bubble => _bubble;
    public CGuidePopup Popup => _popup;
    public bool IsReady => _dialogue != null && _bubble != null && _popup != null;
    #endregion
}
