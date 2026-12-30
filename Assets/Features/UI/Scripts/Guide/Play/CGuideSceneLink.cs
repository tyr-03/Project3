using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

#region 상세 설명
/*
[전투 코드를 아는 곳]
안내 쪽에서 전투와 스킬 상황을 읽는 곳은 여기 하나다. 조건과 단계는 이 클래스의 값만 본다.
전투 매니저는 CCombatUIBinder가 Bind로 넘겨 준다. 캠프에서는 넘겨받지 않으므로 Combat이 null이다.

[승리한 순간]
전투 쪽은 승리하면 바로 승리 창을 요청하거나, 설정에 따라 같은 층이나 다음 층을 그 자리에서 시작한다.
승리에 나올 안내가 있으면(HoldVictory) 전투 쪽이 다음 층을 시작하지 않고 승리 창을 요청하도록 설정을 잠시 바꾸고 시간을 멈춘다.
CCombatUIBinder는 IsVictoryHeld인 동안 받은 요청을 들고 있다가, 안내가 끝나면(OnVictoryReleased) 그대로 승리 창을 연다.
승리 알림은 층 기록과 해금보다 먼저 오므로, 그 순간 아직 해금되지 않은 id가 곧 새로 열릴 기능이다.
*/
#endregion
/// <summary>
/// 지금 씬의 상황(전투, 처치 수, 스킬 사용, 승리)을 안내에 알려 주고, 캠프 복귀 같은 요청을 대신 전한다.
/// 사용 방법
///  - GuideUI 프리팹에 있다. 전투에서는 CCombatUIBinder가 Bind를 부른다.
///  - 전투가 시작되면 OnBattleStarted, 이기거나 지거나 나가면 OnBattleEnded가 온다.
/// </summary>
public class CGuideSceneLink : MonoBehaviour
{
    #region 상수
    // 대기 시간이 0이면 전투 쪽이 승리 창을 요청하지 않으므로, 승리 안내 동안 대신 쓰는 대기 시간(초)
    private const int HoldDelaySeconds = 5;
    #endregion

    #region 인스펙터
    [Tooltip("캠프 복귀를 알리는 이벤트 채널 (EventChannel_StageFlow)")]
    [SerializeField] private CStageFlowEventChannelSO _flowEvents;
    [Tooltip("캠프에서만 연결한다")]
    [SerializeField] private CGachaScreen _gachaScreen;
    [Tooltip("캠프에서만 연결한다. 설정을 연 동안 안내를 미룬다")]
    [SerializeField] private CCampMenu _campMenu;
    #endregion

    #region 내부 변수
    private CSkillSlotController _skills;   // 구독 중인 스킬 슬롯 (늦게 생길 수 있어 계속 확인)
    private bool _isLeaving;                // 캠프로 돌아가는 중인지
    private Camera _worldCamera;            // 처음 쓸 때 찾음
    #endregion

    #region 프로퍼티
    public CCombatManager Combat { get; private set; }
    public int FloorIndex => Combat != null ? Combat.CurrentFloorIndex : -1;
    public int SkillCount { get; private set; }
    public bool IsArmorBroken { get; private set; }
    public bool HasWon { get; private set; }
    // 방금 승리로 처음 열리는 기능. 없으면 null
    public string NewUnlockId { get; private set; }
    // 전투의 일시정지 메뉴나 캠프의 설정이 열려 있는지
    public bool IsMenuOpen => (CPauseMenu.Instance != null && CPauseMenu.Instance.IsPaused)
        || (_campMenu != null && _campMenu.IsOpen);
    // 승리 안내가 나오는 동안 true. 승리 창을 열지 않는다
    public bool IsVictoryHeld { get; private set; }

    // 구역과 적을 비추는 카메라. 없으면 null
    public Camera WorldCamera
    {
        get
        {
            if (_worldCamera == null)
            {
                _worldCamera = FindWorldCamera();
            }

            return _worldCamera;
        }
    }

    public int KillCount
    {
        get
        {
            if (Combat == null || Combat.CurrentStage == null)
            {
                return 0;
            }

            return Mathf.RoundToInt(Combat.Progress * Combat.CurrentStage.TargetKillCount);
        }
    }
    #endregion

    #region 이벤트
    public event Action OnBattleStarted;
    public event Action OnBattleEnded;
    // 승리 안내가 끝나 승리 창을 열어도 될 때
    public event Action OnVictoryReleased;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_flowEvents == null)
        {
            Debug.LogError("[GuideSceneLink] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        if (Combat == null)
        {
            return;
        }

        Combat.OnStageStarted += HandleStageStarted;
        Combat.OnStageCleared += HandleStageCleared;
        Combat.OnStageFailed += HandleStageFailed;
        Combat.OnStageRetreated += HandleStageRetreated;
    }

    private void OnDisable()
    {
        SetSkills(null);
        CCombatTimeScale.RemovePause(this);

        if (Combat == null)
        {
            return;
        }

        Combat.OnStageStarted -= HandleStageStarted;
        Combat.OnStageCleared -= HandleStageCleared;
        Combat.OnStageFailed -= HandleStageFailed;
        Combat.OnStageRetreated -= HandleStageRetreated;
    }

    private void Update()
    {
        if (Combat == null)
        {
            return;
        }

        if (_skills != CSkillSlotController.Instance)
        {
            SetSkills(CSkillSlotController.Instance);
        }

        if (!IsArmorBroken)
        {
            IsArmorBroken = HasBrokenArmor(Combat.ActiveEnemies);
        }
    }
    #endregion

    /// <summary>
    /// 전투 매니저를 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    public void Bind(CCombatManager combatManager)
    {
        // 참조만 저장, 구독은 OnEnable에서
        Combat = combatManager;
    }

    /// <summary>
    /// 살아 있고 몸통 가운데가 화면 안에 보이는 적인지
    /// </summary>
    public bool IsEnemyVisible(CEnemyController enemy)
    {
        if (WorldCamera == null || enemy == null || !enemy.IsAlive)
        {
            return false;
        }

        Collider body = enemy.GetComponentInChildren<Collider>();

        if (body == null)
        {
            return false;
        }

        // 화면 안이면 x와 y가 0~1, 카메라 앞이면 z가 양수
        Vector3 point = WorldCamera.WorldToViewportPoint(body.bounds.center);
        return point.z > 0f && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
    }

    /// <summary>
    /// 화면에 보이는 적 중 가장 먼저 나온 적. 없으면 null
    /// </summary>
    public CEnemyController FindVisibleEnemy()
    {
        if (Combat == null || !Combat.IsCombatActive)
        {
            return null;
        }

        for (int i = 0; i < Combat.ActiveEnemies.Count; i++)
        {
            if (IsEnemyVisible(Combat.ActiveEnemies[i]))
            {
                return Combat.ActiveEnemies[i];
            }
        }

        return null;
    }

    #region 승리 안내
    /// <summary>
    /// 승리 안내가 끝날 때까지 다음 층과 승리 창을 미룬다. (OnBattleEnded 안에서 부름)
    /// </summary>
    public void HoldVictory()
    {
        IsVictoryHeld = true;
        CCombatTimeScale.AddPause(this);
        Combat.SetAutoAdvance(true);

        if (CCombatSettings.AutoAdvanceDelay <= 0)
        {
            Combat.SetAutoAdvanceDelay(HoldDelaySeconds);
        }
    }

    /// <summary>
    /// 미뤄 둔 승리 창을 이어서 열게 한다. 캠프로 돌아가는 중이면 아무것도 하지 않는다.
    /// </summary>
    public void ReleaseVictory()
    {
        if (!IsVictoryHeld || _isLeaving)
        {
            return;
        }

        IsVictoryHeld = false;
        HasWon = false;
        NewUnlockId = null;
        CCombatTimeScale.RemovePause(this);
        OnVictoryReleased?.Invoke();
    }

    /// <summary>
    /// 이번 전투에서 번 재화를 정산하고 캠프로 돌아간다.
    /// </summary>
    public void ReturnToCamp()
    {
        if (_isLeaving)
        {
            return;
        }

        // 정산과 씬 이동은 일시정지 메뉴의 캠프 복귀와 같다
        _isLeaving = Combat != null && CCampReturn.TryReturn(_flowEvents);
    }
    #endregion

    #region 소환 화면
    public void LockSummon(int bannerIndex)
    {
        if (_gachaScreen != null)
        {
            _gachaScreen.LockBanner(bannerIndex);
        }
    }

    public void UnlockSummon()
    {
        if (_gachaScreen != null)
        {
            _gachaScreen.UnlockBanner();
        }
    }
    #endregion

    #region 전투 알림
    private void HandleStageStarted(CStageDataSO stage)
    {
        // 승리 안내 중에 전투 쪽이 다시 시작한 층은 새 전투로 보지 않음
        if (IsVictoryHeld)
        {
            return;
        }

        HasWon = false;
        NewUnlockId = null;
        IsArmorBroken = false;
        SkillCount = 0;
        OnBattleStarted?.Invoke();
    }

    private void HandleStageCleared(CStageDataSO stage, int gold)
    {
        HasWon = true;
        NewUnlockId = GetNewUnlockId(stage);
        OnBattleEnded?.Invoke();
    }

    private void HandleStageFailed(CStageDataSO stage, int gold)
    {
        OnBattleEnded?.Invoke();
    }

    private void HandleStageRetreated(CStageDataSO stage, int gold)
    {
        // 승리 안내에서 캠프로 돌아갈 때 오는 알림은 새로 끝난 전투가 아님
        if (!IsVictoryHeld)
        {
            OnBattleEnded?.Invoke();
        }
    }

    private void HandleSlotCast(int slotIndex, CSkillData skill)
    {
        SkillCount++;
    }
    #endregion

    // 3D 구역을 누르는 카메라 → 메인 카메라 → 화면에 바로 그리는 첫 카메라 순으로 찾는다
    private Camera FindWorldCamera()
    {
        PhysicsRaycaster raycaster = FindObjectOfType<PhysicsRaycaster>();

        if (raycaster != null)
        {
            return raycaster.GetComponent<Camera>();
        }

        if (Camera.main != null)
        {
            return Camera.main;
        }

        for (int i = 0; i < Camera.allCameras.Length; i++)
        {
            if (Camera.allCameras[i].targetTexture == null)
            {
                return Camera.allCameras[i];
            }
        }

        return null;
    }

    private string GetNewUnlockId(CStageDataSO stage)
    {
        CStageProgressManager progress = CStageProgressManager.Instance;

        if (progress == null || string.IsNullOrEmpty(stage.UnlockFeatureId) || progress.IsFeatureUnlocked(stage.UnlockFeatureId))
        {
            return null;
        }

        return stage.UnlockFeatureId;
    }

    private void SetSkills(CSkillSlotController skills)
    {
        if (_skills != null)
        {
            _skills.OnSlotCast -= HandleSlotCast;
        }

        _skills = skills;

        if (_skills != null)
        {
            _skills.OnSlotCast += HandleSlotCast;
        }
    }

    private bool HasBrokenArmor(IReadOnlyList<CEnemyController> enemies)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null && enemies[i].IsArmorBroken)
            {
                return true;
            }
        }

        return false;
    }
}
