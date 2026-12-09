using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Equipment", fileName = "Equipment_")]
public class CEquipmentData : CUpgradableData
{
    #region 인스펙터
    [Header("장비")]
    public EquipCategory category;

    [Header("총기 전용 (category = Gun)")]
    public GunType gunType;
    public FirePattern firePattern;
    public Vector2 muzzleOffset;   // 발사 위치

    [Header("수치")]
    public StatBlock baseStat;
    #endregion
}