using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [SK] 버프 / 회복 화면 테두리 효과
///  - 버프(BuffEdge): CSkillSystem.OnBuffStarted / OnBuffEnded를 구독하고, 걸린 버프가 하나라도 남아 있으면 유지
///  - 회복(HealEdge): CSkillSystem.OnPlayerHealed를 구독하고, 실제로 회복될 때마다 _healDuration 동안 켬
/// 연동 방법
///  - 프리팹: Skill/Prefabs/SkillBuffScreenEdge. 전투 씬에 놓으면 켜지고, 빼면 테두리 효과가 사라짐
///  - 테두리 모양 / 밝기 / 깜빡임은 ScreenEdge의 BuffEdge / HealEdge 프리팹(CScreenEdgeEffect)에서 조정
/// </summary>
public class CSkillBuffScreenEdge : MonoBehaviour
{
    #region 인스펙터
    [Header("버프")]
    [SerializeField] private CScreenEdgeEffect _edge;

    [Tooltip("테두리를 켜지 않을 버프 (비우면 모든 시간제 버프에 켜짐)")]
    [SerializeField] private SkillEffectType[] _ignoredBuffs = new SkillEffectType[0];

    [Header("회복")]
    [SerializeField] private CScreenEdgeEffect _healEdge;

    [Tooltip("회복 테두리를 유지하는 시간 (초). 이후 서서히 사라짐")]
    [SerializeField, Min(0f)] private float _healDuration = 1f;
    #endregion

    #region 내부 변수
    private readonly HashSet<SkillEffectType> _activeBuffs = new HashSet<SkillEffectType>();
    private CSkillSystem _boundSkillSystem;
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        if (_edge == null || _healEdge == null)
        {
            Debug.LogError("[SkillBuffScreenEdge] 테두리 효과(_edge / _healEdge)가 연결되지 않았습니다.", this);
            enabled = false;
            return;
        }

        Bind();
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Update()
    {
        // 씬 로드 순서에 따라 CSkillSystem이 늦게 생길 수 있어 바인딩을 계속 확인
        if (!ReferenceEquals(_boundSkillSystem, CSkillSystem.Instance))
        {
            Unbind();
            Bind();
        }
    }
    #endregion

    #region 커스텀 (private)
    private void Bind()
    {
        _boundSkillSystem = CSkillSystem.Instance;

        if (_boundSkillSystem == null)
        {
            return;
        }

        _boundSkillSystem.OnBuffStarted += HandleBuffStarted;
        _boundSkillSystem.OnBuffEnded += HandleBuffEnded;
        _boundSkillSystem.OnPlayerHealed += HandlePlayerHealed;

        // 연결 전에 이미 걸려 있던 버프 반영
        foreach (SkillEffectType type in CSkillSystem.TimedBuffs)
        {
            if (_boundSkillSystem.IsTimedBuffActive(type))
            {
                HandleBuffStarted(type);
            }
        }
    }

    private void Unbind()
    {
        // 파괴된 뒤에도 구독은 풀 수 있도록 유니티 null이 아닌 참조로 확인
        if (!ReferenceEquals(_boundSkillSystem, null))
        {
            _boundSkillSystem.OnBuffStarted -= HandleBuffStarted;
            _boundSkillSystem.OnBuffEnded -= HandleBuffEnded;
            _boundSkillSystem.OnPlayerHealed -= HandlePlayerHealed;
        }

        _boundSkillSystem = null;
        _activeBuffs.Clear();

        if (_edge != null)
        {
            _edge.End(this);
        }
    }

    private void HandleBuffStarted(SkillEffectType type)
    {
        if (System.Array.IndexOf(_ignoredBuffs, type) >= 0)
        {
            return;
        }

        _activeBuffs.Add(type);
        _edge.Begin(this);
    }

    private void HandleBuffEnded(SkillEffectType type)
    {
        _activeBuffs.Remove(type);

        if (_activeBuffs.Count == 0)
        {
            _edge.End(this);
        }
    }

    private void HandlePlayerHealed(float healed)
    {
        _healEdge.Show(_healDuration);
    }
    #endregion
}
