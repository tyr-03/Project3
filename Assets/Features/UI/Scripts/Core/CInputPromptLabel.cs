using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 키 아이콘이 들어간 한 줄 문장. (프리팹 UIInputPromptLabel)
/// - 문장에 키 대신 {액션 이름}을 쓴다. 예: "{Menu/Back} 취소", "{Combat/Auto} 자동 전투"
/// - 방향 입력은 {액션:방향}으로 쓴다. 예: "{UI/Navigate:up} 위로"
/// - 문장을 { } 기준으로 나눠서 글자 조각과 아이콘 조각을 순서대로 만든다. 가로 배치는 HorizontalLayoutGroup이 맡는다.
/// - 한 줄 문장만 지원한다. (여러 줄로 넘어가는 긴 문장은 아직 지원하지 않음)
/// </summary>
public class CInputPromptLabel : MonoBehaviour
{
    #region 상수
    private static readonly char[] BraceSeparators = { '{', '}' };
    private const char PartSeparator = ':';
    #endregion

    #region 인스펙터
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private string _format = "{Menu/Back} 취소";

    [Header("조각 프리팹")]
    [SerializeField] private CInputPromptIcon _iconPrefab;
    [SerializeField] private TMP_Text _textPrefab;
    #endregion

    #region 내부 변수
    private string _group = string.Empty;
    private bool _isBuilt;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_inputActions == null || _iconPrefab == null || _textPrefab == null)
        {
            Debug.LogError("[CInputPromptLabel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void Start()
    {
        if (!_isBuilt)
        {
            Build();
        }
    }
    #endregion

    /// <summary>
    /// 문장을 바꾸고 다시 만든다.
    /// </summary>
    public void SetFormat(string format)
    {
        _format = format;
        Build();
    }

    /// <summary>
    /// 아이콘이 보여 줄 장치 그룹을 고정한다. 빈 문자열이면 지금 쓰는 장치를 따른다. (키 설정 화면의 탭)
    /// </summary>
    public void SetGroup(string group)
    {
        _group = group;

        foreach (CInputPromptIcon icon in GetComponentsInChildren<CInputPromptIcon>())
        {
            icon.SetGroup(group);
        }
    }

    private void Build()
    {
        if (!enabled)
        {
            return;
        }

        _isBuilt = true;

        // 이전 조각을 지운다.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        // "{Menu/Back} 취소" → ["", "Menu/Back", " 취소"] : 짝수 번째는 글자, 홀수 번째는 액션 이름
        string[] parts = _format.Split(BraceSeparators);

        for (int i = 0; i < parts.Length; i++)
        {
            if (string.IsNullOrEmpty(parts[i]))
            {
                continue;
            }

            if (i % 2 == 0)
            {
                TMP_Text text = Instantiate(_textPrefab, transform);
                text.text = parts[i];
            }
            else
            {
                CreateIcon(parts[i]);
            }
        }

        Debug.Log("[CInputPromptLabel] 문장 생성: " + _format, this);
    }

    private void CreateIcon(string token)
    {
        string actionName = token;
        string partName = string.Empty;
        int separatorIndex = token.IndexOf(PartSeparator);

        if (separatorIndex >= 0)
        {
            actionName = token.Substring(0, separatorIndex);
            partName = token.Substring(separatorIndex + 1);
        }

        CInputPromptIcon icon = Instantiate(_iconPrefab, transform);
        icon.SetGroup(_group);
        icon.Setup(_inputActions, actionName, partName, false);
    }
}
