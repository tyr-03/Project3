using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

#region 상세 설명
/*
- 문장을 { } 기준으로 나눠서 글자 조각과 아이콘 조각을 순서대로 만든다. 가로 배치는 HorizontalLayoutGroup이 맡는다.
*/
#endregion
/// <summary>
/// 키 아이콘이 들어간 한 줄 문장. (프리팹 UIInputPromptLabel)
/// 사용 방법
///  - 문장에 키 대신 {액션 이름}을 쓴다. 예: "{Menu/Back} 취소", 방향은 "{UI/Navigate:up} 위로"
///  - 인스펙터에 문장을 적거나 코드에서 SetFormat(문장)을 부른다. 장치 그룹 고정은 SetGroup(그룹).
/// </summary>
public class CInputPromptLabel : MonoBehaviour
{
    #region 상수
    // '{'와 '}'에서 자름
    private static readonly char[] BraceSeparators = { '{', '}' };

    // {액션:방향}의 구분 문자
    private const char PartSeparator = ':';
    #endregion

    #region 인스펙터
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private string _format = "{Menu/Back} 취소";

    [Header("조각 프리팹")]
    // 조각마다 복제해 자식으로 붙임
    [SerializeField] private CInputPromptIcon _iconPrefab;
    [SerializeField] private TMP_Text _textPrefab;
    #endregion

    #region 내부 변수
    private string _group = string.Empty;   // 아이콘에 넘길 장치 그룹. 비어 있으면 지금 장치를 따른다.
    private bool _isBuilt;                   // 이미 한 번 만들었는지. Start에서 중복으로 만들지 않으려고.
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
        // Start보다 먼저 SetFormat이 불렸으면 이미 만들어져 있음
        if (!_isBuilt)
        {
            Build();
        }
    }
    #endregion

    /// <summary>
    /// 문장을 바꾸고 다시 만든다.
    /// </summary>
    /// <param name="format">{액션 이름}이 들어간 문장 (예: "{Menu/Back} 닫기")</param>
    public void SetFormat(string format)
    {
        _format = format;
        Build();
    }

    /// <summary>
    /// 아이콘이 보여 줄 장치 그룹을 고정한다. 빈 문자열이면 지금 장치를 따른다. (키 설정 화면의 탭)
    /// </summary>
    public void SetGroup(string group)
    {
        // 이후 Build로 만드는 아이콘에도 적용되도록 저장
        _group = group;

        // 이미 만든 아이콘에도 적용
        foreach (CInputPromptIcon icon in GetComponentsInChildren<CInputPromptIcon>())
        {
            icon.SetGroup(group);
        }
    }

    /// <summary>
    /// _format 문장을 글자·아이콘 조각으로 나눠 자식으로 만든다. (기존 조각은 지움)
    /// </summary>
    private void Build()
    {
        if (!enabled)
        {
            return;
        }

        _isBuilt = true;

        // 이전 조각 삭제 (뒤에서부터)
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        // "{Menu/Back} 취소" → ["", "Menu/Back", " 취소"] : 짝수 번째는 글자, 홀수 번째는 액션 이름
        string[] parts = _format.Split(BraceSeparators);

        for (int i = 0; i < parts.Length; i++)
        {
            // 빈 조각은 건너뜀 ({로 시작하면 첫 조각이 빈 문자열)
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

    /// <summary>
    /// "{ }" 안의 글자로 아이콘 조각 하나를 만든다. "액션:방향"이면 둘로 나눈다.
    /// </summary>
    /// <param name="token">예: "Menu/Back" 또는 "UI/Navigate:up"</param>
    private void CreateIcon(string token)
    {
        string actionName = token;
        string partName = string.Empty;
        int separatorIndex = token.IndexOf(PartSeparator);

        if (separatorIndex >= 0)
        {
            // ':' 앞은 액션 이름, 뒤는 방향
            actionName = token.Substring(0, separatorIndex);
            partName = token.Substring(separatorIndex + 1);
        }

        // 부모의 자식으로 복제 (HorizontalLayoutGroup이 가로 배치)
        CInputPromptIcon icon = Instantiate(_iconPrefab, transform);
        icon.SetGroup(_group);
        icon.Setup(_inputActions, actionName, partName, false);
    }
}
