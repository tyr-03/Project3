using System;

/// <summary>
/// 다른 동료가 든 총기를 가져올지 묻는 확인 창. 편성 화면과 알파 장비 화면이 같은 문구를 쓴다.
/// 사용 방법
///  - CGunTakeDialog.Ask(확인 창, 총기를 든 동료 id, 가져올 때 할 일)을 부른다. 취소하면 아무 일도 없다.
/// </summary>
public static class CGunTakeDialog
{
    #region 상수
    private const string Title = "총기 가져오기";
    private const string QuestionFormat = "{0}의 총기를 가져올까요?";
    private const string ConfirmText = "가져오기";
    private const string CancelText = "취소";
    #endregion

    public static void Ask(CConfirmDialog dialog, string ownerId, Action onTake)
    {
        string question = string.Format(QuestionFormat, CFormationReader.GetCompanionName(ownerId));
        dialog.SetStyle(Title, EConfirmTone.Info).Open(question, ConfirmText, CancelText, onTake, null);
    }
}
