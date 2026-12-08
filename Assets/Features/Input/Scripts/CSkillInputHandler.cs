using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 스킬 1~4 입력을 이벤트로 전달한다. (Skill 맵)
/// TODO: 스킬 슬롯 UI를 만들 때 OnSkill을 구독해 해당 슬롯의 스킬을 사용하도록 연결한다. (CSkillSystem.TryCastSlot 참고)
/// </summary>
public class CSkillInputHandler : MonoBehaviour
{
    #region 싱글톤
    public static CSkillInputHandler Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Tooltip("스킬 1 ~ 4 순서대로 연결")]
    [SerializeField] private InputActionReference[] _skillActions;
    #endregion

    #region 이벤트
    /// <summary>
    /// 눌린 스킬 슬롯 번호 (0 ~ 3)
    /// </summary>
    public event Action<int> OnSkill;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;

        #region NullCheck
        if (_skillActions == null || _skillActions.Length == 0 || Array.IndexOf(_skillActions, null) >= 0)
        {
            Debug.LogError("[SkillInputHandler] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        for (int i = 0; i < _skillActions.Length; i++)
        {
            _skillActions[i].action.performed += OnSkillPerformed;
            _skillActions[i].action.Enable();
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < _skillActions.Length; i++)
        {
            _skillActions[i].action.performed -= OnSkillPerformed;
            _skillActions[i].action.Disable();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    private void OnSkillPerformed(InputAction.CallbackContext context)
    {
        for (int i = 0; i < _skillActions.Length; i++)
        {
            if (context.action == _skillActions[i].action)
            {
                OnSkill?.Invoke(i);
                return;
            }
        }
    }
}
