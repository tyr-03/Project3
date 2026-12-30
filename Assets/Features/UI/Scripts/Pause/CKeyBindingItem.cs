using System;

/// <summary>
/// 키 설정 목록 한 줄에 보여 줄 항목(이름, 액션 이름, 방향 부분).
/// 사용 방법
///  - CKeyBindingPanel 인스펙터의 Items 목록에서 순서대로 채운다.
/// </summary>
[Serializable]
public class CKeyBindingItem
{
    public string Title;        // 화면에 보이는 이름 (예: 위로, 슬롯 1 (스킬, 편성))
    public string ActionName;   // Input Actions의 액션 이름 (예: Navigate, Slot1)
    public string PartName;     // 방향 입력의 up/down/left/right, 일반 버튼은 비워 둔다
}
