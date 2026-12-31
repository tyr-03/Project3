/// <summary>
/// 성급 하나에 열리는 스킬의 상태
/// </summary>
public enum ESkillState
{
    Selectable,     // 고를 수 있는 액티브
    Using,          // 쓰고 있는 액티브
    Passive,        // 적용 중인 패시브
    Replaced,       // 같은 효과가 더 높은 성급에서 열려 대체된 패시브
    Locked          // 성급이 모자라 잠김
}
