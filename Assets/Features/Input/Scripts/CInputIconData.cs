using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 장치 하나의 "컨트롤 이름 → 아이콘" 표 데이터. 장치마다 에셋을 하나씩 만들어 인스펙터에서 채운다.
/// - 컨트롤 이름은 Input System 이름을 그대로 쓴다. (예: q, space, leftButton, buttonSouth, leftStick/up)
/// - 표에 없는 키는 CInputIconDatabase이 Generic 표에서 다시 찾고, 그래도 없으면 글자로 보여 준다.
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
    [SerializeField] private EInputDeviceType _deviceType;
    [SerializeField] private List<CEntry> _entries = new List<CEntry>();
    #endregion

    #region 내부 변수
    // 처음 찾을 때 한 번 만든다. 대소문자를 구분하지 않는다.
    private Dictionary<string, Sprite> _lookup;
    #endregion

    #region 프로퍼티
    public EInputDeviceType DeviceType => _deviceType;
    #endregion

    /// <summary>
    /// 컨트롤 이름으로 아이콘을 찾는다. 없으면 null.
    /// </summary>
    public Sprite FindIcon(string controlPath)
    {
        if (string.IsNullOrEmpty(controlPath))
        {
            return null;
        }

        if (_lookup == null)
        {
            BuildLookup();
        }

        Sprite icon;
        return _lookup.TryGetValue(controlPath, out icon) ? icon : null;
    }

    private void BuildLookup()
    {
        _lookup = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        foreach (CEntry entry in _entries)
        {
            if (string.IsNullOrEmpty(entry.ControlPath) || entry.Icon == null)
            {
                continue;
            }

            if (_lookup.ContainsKey(entry.ControlPath))
            {
                Debug.LogWarning("[CInputIconData] 같은 컨트롤 이름이 두 번 있습니다: " + entry.ControlPath, this);
                continue;
            }

            _lookup.Add(entry.ControlPath, entry.Icon);
        }
    }

    // 인스펙터에서 표를 고치면 다음에 찾을 때 다시 만든다.
    private void OnValidate()
    {
        _lookup = null;
    }
}
