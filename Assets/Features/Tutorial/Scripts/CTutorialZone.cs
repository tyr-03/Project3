using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 튜토리얼 존(0층): 스테이지가 시작될 때 층을 확인해, 튜토리얼 층이면 전용 권총 / 동료 / 스킬만 쓰게 하고 다른 층이면 유저의 구성으로 되돌린다.
///  - 유저의 편성, 장착, 저장 데이터는 바뀌지 않는다. (CPartyManager / CEquipmentManager의 BeginTutorial, EndTutorial)
///  - 구성은 Features/Tutorial/Resources/TutorialLoadout 에셋에서 바꾼다.
/// 연동 방법: 씬에 배치할 것 없음. 씬이 열릴 때 CCombatManager가 있으면 자동으로 붙는다.
/// </summary>
public class CTutorialZone : MonoBehaviour
{
    #region 내부 변수
    private CCombatManager _combatManager;
    private CTutorialLoadout _loadout;
    #endregion

    #region 프로퍼티
    /// <summary>
    /// 지금 튜토리얼 전용 구성으로 전투 중인지
    /// </summary>
    public static bool IsActive { get; private set; }
    #endregion

    #region 초기화
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        IsActive = false;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    // sceneLoaded는 Awake / OnEnable 뒤, Start 앞에 불리므로 CCombatManager가 첫 스테이지를 시작하기 전에 구독된다
    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CCombatManager combatManager = FindObjectOfType<CCombatManager>();

        if (combatManager != null && combatManager.GetComponent<CTutorialZone>() == null)
        {
            combatManager.gameObject.AddComponent<CTutorialZone>();
        }
    }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _combatManager = GetComponent<CCombatManager>();
        _loadout = Resources.Load<CTutorialLoadout>(CTutorialLoadout.ResourcePath);

        if (_loadout == null || _loadout.Gun == null || _loadout.Companion == null)
        {
            Debug.LogError("[TutorialZone] Resources/TutorialLoadout 에셋이 없거나 총기 / 동료가 비어 있습니다.");
            enabled = false;
            return;
        }

        _combatManager.OnStageStarted += HandleStageStarted;
    }

    private void OnDestroy()
    {
        if (_combatManager != null)
        {
            _combatManager.OnStageStarted -= HandleStageStarted;
        }

        // 캠프로 돌아가는 등 씬을 떠날 때. 전투 씬 오브젝트가 함께 사라지는 중이라 변경 알림은 보내지 않는다
        End(false);
    }
    #endregion

    #region 커스텀 (private)
    private void HandleStageStarted(CStageDataSO stage)
    {
        if (stage != null && stage.FloorIndex == _loadout.FloorIndex)
        {
            Begin();
        }
        else
        {
            End(true);
        }
    }

    private void Begin()
    {
        CPartyManager party = CPartyManager.Instance;
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (CGameDatabase.Instance != null && party != null)
        {
            CGameDatabase.Instance.SetTutorialCompanion(_loadout.Companion);
            party.BeginTutorial(_loadout.Companion);
        }

        if (equipment != null)
        {
            equipment.BeginTutorial(_loadout.Gun);
        }

        if (!IsActive)
        {
            IsActive = true;
            Debug.Log($"[TutorialZone] 튜토리얼 존 시작: {_loadout.Gun.displayName} / {_loadout.Companion.displayName}");
        }
    }

    private static void End(bool notify)
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;

        if (CPartyManager.Instance != null)
        {
            CPartyManager.Instance.EndTutorial(notify);
        }

        if (CEquipmentManager.Instance != null)
        {
            CEquipmentManager.Instance.EndTutorial(notify);
        }

        if (CGameDatabase.Instance != null)
        {
            CGameDatabase.Instance.SetTutorialCompanion(null);
        }

        Debug.Log("[TutorialZone] 튜토리얼 존 종료: 유저의 편성 / 장착으로 복원");
    }
    #endregion
}
