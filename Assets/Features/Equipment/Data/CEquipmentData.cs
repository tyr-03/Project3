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

    [Tooltip("발사 속도 = 총알이 날아가는 속도 (m/s). 연사 속도(baseStat.attackSpeed)와 다르며 강화로 오르지 않는 무기 고유 값. 0이면 총알 프리팹의 기본 속도를 쓴다.")]
    [Min(0f)] public float projectileSpeed;

    [Header("수치")]
    public StatBlock baseStat;
    #endregion
}