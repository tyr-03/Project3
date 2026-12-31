using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 장치 하나의 "컨트롤 이름 → 아이콘" 표 데이터. 장치마다 에셋을 하나씩 만들어 인스펙터에서 채운다.
/// 사용 방법
///  - 컨트롤 이름은 Input System 이름을 그대로 쓴다. (예: q, space, leftButton, buttonSouth, leftStick/up)
///  - UI는 이 표를 직접 쓰지 않고 CInputIconDatabase를 통해 찾는다.
/// </summary>
[CreateAssetMenu(fileName = "InputIconData", menuName = "InputData/Input Icon Data")]
public class CInputIconData : ScriptableObject
{
    [Serializable]
    public class CEntry
    {
        public string ControlPath;  // 컨트롤 이름 (예: buttonSouth)
        public Sprite Icon;         // SolidOutline 스프라이트
    }

    #region 인스펙터
    // 확인용
    [SerializeField] private EInputDeviceType _deviceType;

    // 인스펙터에서 채우는 원본 목록
    [SerializeField] private List<CEntry> _entries = new List<CEntry>();
    #endregion

    #region 내부 변수
    private Dictionary<string, Sprite> _lookup;
    #endregion

    #region 프로퍼티
    // 이 표가 담당하는 장치 종류
    public EInputDeviceType DeviceType => _deviceType;
    #endregion

    /// <summary>
    /// 컨트롤 이름으로 아이콘을 찾는다. 없으면 null.
    /// </summary>
    /// <param name="controlPath">Input System 컨트롤 이름 (예: buttonSouth)</param>
    public Sprite FindIcon(string controlPath)
    {
        if (string.IsNullOrEmpty(controlPath))
        {
            return null;
        }

        // 처음 필요할 때 생성
        if (_lookup == null)
        {
            BuildLookup();
        }

        Sprite icon;
        return _lookup.TryGetValue(controlPath, out icon) ? icon : null;
    }

    /// <summary>
    /// 인스펙터 목록(_entries)을 Dictionary(_lookup)로 옮긴다. 비어 있거나 중복인 줄은 건너뛴다.
    /// </summary>
    private void BuildLookup()
    {
        // 대소문자가 달라도 같은 키로 봄
        _lookup = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        foreach (CEntry entry in _entries)
        {
            // 덜 채운 줄 무시
            if (string.IsNullOrEmpty(entry.ControlPath) || entry.Icon == null)
            {
                continue;
            }

            // 중복 키는 Add에서 예외가 나므로 경고만 남김
            if (_lookup.ContainsKey(entry.ControlPath))
            {
                Debug.LogWarning("[CInputIconData] 같은 컨트롤 이름이 두 번 있습니다: " + entry.ControlPath, this);
                continue;
            }

            _lookup.Add(entry.ControlPath, entry.Icon);
        }
    }

    // 인스펙터에서 표를 고치면 갱신
#if UNITY_EDITOR
    private void OnValidate()
    {
        _lookup = null;
    }
#endif
}
