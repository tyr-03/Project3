using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 캠프 씬에서 게임 단축키(Gameplay 맵)를 C# 이벤트로 알리는 용도
/// 사용 방법
///  - 캠프 씬의 오브젝트에 붙이고 액션 참조를 연결한다.
///  - 어디서든 CCampInputHandler.Instance로 접근해 OnSlot(번호) / OnAuto / OnTarget / OnSpeed / OnNextFloor를 구독한다.
/// </summary>
// 구독하는 UI가 OnEnable에서 바로 Instance를 찾을 수 있게 먼저 깨어난다
[DefaultExecutionOrder(-100)]
public class CCampInputHandler : CGameplayInputHandler
{
    #region 싱글톤
    // 값은 Awake에서 넣고, 파괴될 때 OnDestroy에서 비운다.
    public static CCampInputHandler Instance { get; private set; }
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        // 싱글톤
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        base.Awake();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    // started: 누르기 시작한 순간 (길게 누르기를 기다리지 않음)
    protected override void BindNextFloor(InputAction action, bool isBind)
    {
        if (isBind)
        {
            action.started += HandleNextFloorStarted;
        }
        else
        {
            action.started -= HandleNextFloorStarted;
        }
    }

    private void HandleNextFloorStarted(InputAction.CallbackContext context)
    {
        RaiseNextFloor();
    }
}
