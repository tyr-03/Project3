using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Equipment", fileName = "Equipment_")]
public class CEquipmentData : CUpgradableData
{
    #region 인스펙터
    [Header("장비")]
    public EquipCategory category;

    [Tooltip("튜토리얼 지급 전용 장비. 아이템으로는 존재하지만 뽑기 풀에서는 제외된다.")]
    public bool isTutorial;

    [Header("총기 전용 (category = Gun)")]
    public GunType gunType;
    public FirePattern firePattern;
    public Vector2 muzzleOffset;   // 발사 위치

    [Tooltip("정비창에 표시할 메시 전용 프리팹. 비어 있으면 아이콘을 사용한다.")]
    public GameObject previewModel;

    [Tooltip("전투에서 주인공이 손에 드는 총 프리팹 (Features/Player/Gun의 PF_ 프리팹). 비어 있으면 전투 씬에 배치된 총을 그대로 쓴다.")]
    public GameObject combatPrefab;

    [Header("수치")]
    public StatBlock baseStat;
    #endregion
}