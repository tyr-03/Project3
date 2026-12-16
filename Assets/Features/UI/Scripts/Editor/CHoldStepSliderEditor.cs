using UnityEditor;
using UnityEditor.UI;

/// <summary>
/// CHoldStepSlider 인스펙터. 기본 Slider 인스펙터는 Slider 칸만 그려서, 아래에 이 슬라이더가 더한 칸(반복 설정)을 붙인다.
/// 사용 방법
///  - Editor 폴더에 두면 자동으로 쓰인다. (게임 빌드에는 들어가지 않음)
/// </summary>
[CustomEditor(typeof(CHoldStepSlider), true)]
[CanEditMultipleObjects]
public class CHoldStepSliderEditor : SliderEditor
{
    private SerializedProperty _navigateAction;
    private SerializedProperty _repeatDelay;
    private SerializedProperty _repeatInterval;
    private SerializedProperty _minRepeatInterval;
    private SerializedProperty _repeatAcceleration;

    protected override void OnEnable()
    {
        base.OnEnable();
        _navigateAction = serializedObject.FindProperty("_navigateAction");
        _repeatDelay = serializedObject.FindProperty("_repeatDelay");
        _repeatInterval = serializedObject.FindProperty("_repeatInterval");
        _minRepeatInterval = serializedObject.FindProperty("_minRepeatInterval");
        _repeatAcceleration = serializedObject.FindProperty("_repeatAcceleration");
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        serializedObject.Update();
        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(_navigateAction);
        EditorGUILayout.PropertyField(_repeatDelay);
        EditorGUILayout.PropertyField(_repeatInterval);
        EditorGUILayout.PropertyField(_minRepeatInterval);
        EditorGUILayout.PropertyField(_repeatAcceleration);
        serializedObject.ApplyModifiedProperties();
    }
}
