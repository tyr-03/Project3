using UnityEngine;

/// <summary>
/// 강화 목록 정렬 기준
/// </summary>
public enum EUpgradeSort
{
    Level,      // 레벨
    Grade,      // 등급
    Kind,       // 동료는 속성(힐러, 딜러 등), 총기는 총기 종류. 같은 종류 안에서는 등급순
    Acquired    // 획득순 (최근에 얻은 것이 앞)
}

/// <summary>
/// 강화 방식
/// </summary>
public enum EUpgradeMode
{
    LevelUp,    // 복제 물질로 레벨 +1
    StarUp      // 같은 등급 조각으로 성급 +1
}

/// <summary>
/// 강화 화면이 그리는 대상 하나(동료 1명, 총기 1개)의 표시 값. 동료인지 총기인지 몰라도 그릴 수 있게 값만 모은다.
/// 사용 방법
///  - 강화 대상 제공자(CUpgradeSource를 상속한 부품)가 팀원 데이터로 채워서 넘긴다. 화면은 읽기만 한다.
/// </summary>
public class CUpgradeEntry
{
    #region 상수
    public const int UnknownCount = -1;     // 재화 매니저가 없어 알 수 없는 값
    #endregion

    #region 필드 - 기본 정보
    public string id;
    public string displayName;
    public CompanionType companionType; // 동료 카드의 역할 아이콘
    public GunType? gunType;    // 총기만 지정. 동료와 권총(0)을 구분한다.
    public bool isTutorialGun;
    public Grade grade;
    public Sprite portrait;     // 왼쪽 큰 그림 (없으면 빈칸)
    public Sprite icon;         // 동료는 카드 그림, 총기는 이름 옆의 하얀색 아이콘
    public GameObject previewModel;   // 왼쪽에 3D로 띄울 모델 (있으면 그림 대신 모델, 없으면 portrait)
    public GameObject combatPrefab;   // 총기의 등급별 재질을 가져올 전투 총 프리팹. 동료는 null
    public int partyNumber;     // 편성 번호 (1부터). 총기는 든 동료의 번호. 편성되지 않았으면 0
    public Sprite ownerFace;    // 총기를 든 동료의 얼굴. 없으면 null
    public bool isAlphaGun;     // 알파가 든 총기인지
    public bool isDimmed;       // 쓸 수 있지만 어둡게 보일 카드 (파트가 정함)
    public bool isBlocked;      // 눌러도 아무 일이 없는 카드 (파트가 정함)
    #endregion

    #region 필드 - 강화 상태
    public int level;
    public int levelCap;        // 지금 성급의 레벨 상한 (강화 데이터가 없으면 0)
    public int star;
    public bool isMaxStar;
    public bool isAtLevelCap;
    #endregion

    #region 필드 - 비용
    public int levelUpCost;                     // 다음 레벨에 필요한 복제 물질
    public int starUpCost;                      // 다음 성급에 필요한 조각
    public int ownedMaterial = UnknownCount;    // 보유 복제 물질
    public int ownedPieces = UnknownCount;      // 보유 조각 (이 대상 등급의 조각)
    // 팀원 강화 표 (여러 레벨을 한 번에 올릴 때 레벨마다 비용을 읽음. 없으면 null)
    public CUpgradeTableData upgradeTable;
    // 알파 능력치의 강화 데이터. 있으면 레벨마다의 비용을 여기서 읽는다
    public CStatUpgradeData statUpgrade;
    #endregion
}
