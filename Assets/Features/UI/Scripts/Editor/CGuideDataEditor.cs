using System;
using UnityEngine;
using UnityEditor;

#region 상세 설명
/*
[조건과 단계를 골라 붙이는 인스펙터]
SerializeReference 목록은 유니티 기본 인스펙터로는 어떤 자식 클래스를 넣을지 고를 수 없다.
그래서 추가 버튼을 누르면 CGuideCondition(또는 CGuideStep)을 상속한 클래스를 모두 찾아 메뉴로 보여 준다.
새 클래스를 만들면 이 스크립트를 고치지 않아도 메뉴에 나온다. 메뉴 글자는 클래스의 MenuName이다.

- TypeCache.GetTypesDerivedFrom: 그 클래스를 상속한 클래스를 빠르게 찾는 에디터 전용 함수
- 단계 안에 조건 묶음(CGuideConditionList)이 있으면 그 자리에 같은 방식의 목록을 그린다.
*/
#endregion
/// <summary>
/// CGuideData의 인스펙터. 시작 조건과 단계를 추가하고, 순서를 바꾸고, 지운다.
/// </summary>
[CustomEditor(typeof(CGuideData))]
public class CGuideDataEditor : Editor
{
    #region 상수
    private const string AddConditionText = "조건 추가";
    private const string AddStepText = "단계 추가";
    private const string MissingText = "(클래스를 찾을 수 없음)";
    private const float ButtonWidth = 30f;
    #endregion

    #region 내부 변수
    private SerializedProperty _startConditions;
    private SerializedProperty _steps;
    #endregion

    private void OnEnable()
    {
        _startConditions = serializedObject.FindProperty("_startConditions");
        _steps = serializedObject.FindProperty("_steps");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "_startConditions", "_steps");

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("시작 조건", EditorStyles.boldLabel);
        DrawConditions(_startConditions);

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("단계 (위에서부터 차례로)", EditorStyles.boldLabel);
        DrawParts(_steps, typeof(CGuideStep), AddStepText);

        serializedObject.ApplyModifiedProperties();
    }

    // 조건 묶음: 모두 / 하나라도 + 조건 목록
    private void DrawConditions(SerializedProperty conditions)
    {
        EditorGUILayout.PropertyField(conditions.FindPropertyRelative("_match"), new GUIContent("맞아야 하는 조건"));
        DrawParts(conditions.FindPropertyRelative("_conditions"), typeof(CGuideCondition), AddConditionText);
    }

    private void DrawParts(SerializedProperty list, Type baseType, string addText)
    {
        for (int i = 0; i < list.arraySize; i++)
        {
            // 순서가 바뀌거나 지워지면 이번에는 그만 그리고 다음에 다시 그림
            if (DrawPart(list, i))
            {
                break;
            }
        }

        if (GUILayout.Button(addText))
        {
            ShowAddMenu(list, baseType);
        }
    }

    // 하나를 상자로 그린다. 목록이 바뀌었으면 true
    private bool DrawPart(SerializedProperty list, int index)
    {
        SerializedProperty element = list.GetArrayElementAtIndex(index);
        CGuidePart part = element.managedReferenceValue as CGuidePart;
        bool isChanged = false;

        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField((index + 1) + ". " + (part != null ? part.MenuName : MissingText), EditorStyles.boldLabel);

        EditorGUI.BeginDisabledGroup(index == 0);

        if (GUILayout.Button("▲", GUILayout.Width(ButtonWidth)))
        {
            list.MoveArrayElement(index, index - 1);
            isChanged = true;
        }

        EditorGUI.EndDisabledGroup();
        EditorGUI.BeginDisabledGroup(index >= list.arraySize - 1);

        if (GUILayout.Button("▼", GUILayout.Width(ButtonWidth)))
        {
            list.MoveArrayElement(index, index + 1);
            isChanged = true;
        }

        EditorGUI.EndDisabledGroup();

        if (GUILayout.Button("X", GUILayout.Width(ButtonWidth)))
        {
            list.DeleteArrayElementAtIndex(index);
            isChanged = true;
        }

        EditorGUILayout.EndHorizontal();

        if (!isChanged && part != null)
        {
            DrawFields(element);
        }

        EditorGUILayout.EndVertical();
        return isChanged;
    }

    // 클래스 안의 칸을 차례로 그린다. 조건 묶음은 추가 버튼이 있는 목록으로 그린다
    private void DrawFields(SerializedProperty element)
    {
        SerializedProperty field = element.Copy();
        SerializedProperty end = element.GetEndProperty();
        bool hasNext = field.NextVisible(true);

        while (hasNext && !SerializedProperty.EqualContents(field, end))
        {
            if (field.type == typeof(CGuideConditionList).Name)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField(field.displayName, EditorStyles.boldLabel);
                DrawConditions(field.Copy());
            }
            else
            {
                EditorGUILayout.PropertyField(field, true);
            }

            hasNext = field.NextVisible(false);
        }
    }

    private void ShowAddMenu(SerializedProperty list, Type baseType)
    {
        GenericMenu menu = new GenericMenu();
        // 메뉴를 고르는 것은 나중이라 목록을 경로로 기억
        string path = list.propertyPath;

        foreach (Type type in TypeCache.GetTypesDerivedFrom(baseType))
        {
            if (type.IsAbstract)
            {
                continue;
            }

            Type capturedType = type;
            CGuidePart sample = (CGuidePart)Activator.CreateInstance(type);
            menu.AddItem(new GUIContent(sample.MenuName), false, () => AddPart(path, capturedType));
        }

        menu.ShowAsContext();
    }

    private void AddPart(string path, Type type)
    {
        serializedObject.Update();
        SerializedProperty list = serializedObject.FindProperty(path);
        int index = list.arraySize;
        list.InsertArrayElementAtIndex(index);
        list.GetArrayElementAtIndex(index).managedReferenceValue = Activator.CreateInstance(type);
        serializedObject.ApplyModifiedProperties();
    }
}
