using System;
using UnityEngine;

/// <summary>
/// 캠프 강화, 편성 공통 화면(CCampManageScreen)에서 구역 하나(연구실, 무기고)가 보여 줄 내용
/// 사용 방법
///  - 공통 화면 인스펙터의 _zones에 구역마다 하나씩 채운다. 그 구역 줄로 화면을 열면 이 내용으로 열린다.
///  - parts는 탭 순서대로 연결한다. 같은 파트(편성, 강화)를 여러 구역이 같이 써도 된다.
/// </summary>
[Serializable]
public class CCampManageZone
{
    [Tooltip("이 내용이 속한 구역 줄. 이 줄로 열면 이 구역으로 열리고, 닫으면 이 구역이 선택된다")]
    public CCampSlot slot;
    [Tooltip("총기를 다루는 구역이면 true (동료 구역은 false)")]
    public bool isGunMode;
    [Tooltip("오른쪽 목록을 채울 제공자")]
    public CUpgradeSource source;
    [Tooltip("탭 순서대로 (첫 번째가 처음 열리는 탭)")]
    public CCampManagePart[] parts;
}
