using UnityEngine;

/// <summary>
/// 튜토리얼 존에서 쓰는 전용 구성 (총기, 동료). 전용 스킬은 동료 SO의 skill에 연결되어 있다.
/// CTutorialZone이 Resources에서 불러오므로 에셋은 Features/Tutorial/Resources/TutorialLoadout 에 둔다.
/// </summary>
[CreateAssetMenu(menuName = "GameData/Tutorial Loadout", fileName = "TutorialLoadout")]
public class CTutorialLoadout : ScriptableObject
{
    public const string ResourcePath = "TutorialLoadout";

    #region 인스펙터
    [Tooltip("튜토리얼 존 층 번호 (CStageDataSO의 Floor Index)")]
    [SerializeField] private int _floorIndex = 0;

    [Tooltip("주인공이 쓰는 튜토리얼 전용 총기 (유저의 강화와 관계없이 레벨 1). CGameDatabase에 등록되어 있어야 함")]
    [SerializeField] private CEquipmentData _gun;

    [Tooltip("1번 슬롯에 들어가는 튜토리얼 전용 동료. CGameDatabase에 등록하지 않음 (뽑기 / 목록 제외)")]
    [SerializeField] private CCompanionData _companion;
    #endregion

    #region 프로퍼티
    public int FloorIndex => _floorIndex;
    public CEquipmentData Gun => _gun;
    public CCompanionData Companion => _companion;
    #endregion
}
