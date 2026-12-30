using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

#region 상세 설명
/*
- 키 이름이 있는 줄은 지금 쓰는 장치의 키를 보여 준다. 장치나 키 설정이 바뀌면 다시 그린다.
- 그 장치에 키가 없으면(패드에는 마우스 클릭이 없다) 같은 줄의 그림을 대신 보여 준다.
*/
#endregion
/// <summary>
/// 가이드의 그림과 설명 줄. 가이드 창과 설정의 튜토리얼 화면이 같이 쓴다.
/// 사용 방법
///  - UIGuideTopic 프리팹에 있다. Show(가이드)를 부르면 다시 그린다.
/// </summary>
public class CGuideTopicView : MonoBehaviour
{
    [Serializable]
    private struct RowView
    {
        public GameObject root;
        public Image icon;
        public CInputPromptIcon key;
        public TMP_Text label;
    }

    #region 인스펙터
    [SerializeField] private Image _picture;
    [SerializeField] private RowView[] _rows;
    [SerializeField] private InputActionAsset _inputActions;
    #endregion

    #region 내부 변수
    private CGuideTopicData _topic;     // 지금 보여 주는 가이드 (없으면 null)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_picture == null || _rows == null || _rows.Length == 0 || _inputActions == null)
        {
            Debug.LogError("[GuideTopicView] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }

    private void OnEnable()
    {
        CInputDeviceWatcher.OnDeviceChanged += HandleInputChanged;
        CKeyBindingSettings.OnBindingsChanged += HandleInputChanged;
        // 꺼져 있는 동안 바뀌었을 수 있다
        HandleInputChanged();
    }

    private void OnDisable()
    {
        CInputDeviceWatcher.OnDeviceChanged -= HandleInputChanged;
        CKeyBindingSettings.OnBindingsChanged -= HandleInputChanged;
    }
    #endregion

    public void Show(CGuideTopicData topic)
    {
        _topic = topic;
        _picture.sprite = topic.Picture;
        _picture.enabled = topic.Picture != null;

        for (int i = 0; i < _rows.Length; i++)
        {
            bool isUsed = i < topic.Rows.Count;
            _rows[i].root.SetActive(isUsed);

            if (isUsed)
            {
                DrawRow(_rows[i], topic.Rows[i]);
            }
        }
    }

    // 지금 장치에 키가 있으면 키를, 없으면 그림을 보여 준다
    private void DrawRow(RowView view, CGuideTopicData.TopicRow row)
    {
        bool isKey = !string.IsNullOrEmpty(row.actionName);

        if (isKey)
        {
            view.key.Setup(_inputActions, row.actionName, string.Empty, false);
            isKey = view.key.HasKey;
        }

        view.key.gameObject.SetActive(isKey);
        view.icon.enabled = !isKey && row.icon != null;
        view.icon.sprite = row.icon;
        view.label.text = row.text;
    }

    private void HandleInputChanged()
    {
        if (_topic != null)
        {
            Show(_topic);
        }
    }
}
