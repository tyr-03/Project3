using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대사창에서 차례로 넘기는 대사 묶음
/// 사용 방법
///  - 줄마다 말하는 사람, 표정, 글을 채우고 안내의 대사창 단계에 연결한다.
///  - 두 사람이 번갈아 말하면 먼저 말한 사람도 어둡게 남는다. 한 사람만 말하면 혼자 보인다.
/// </summary>
[CreateAssetMenu(fileName = "Dialogue_", menuName = "UI/Guide/Dialogue")]
public class CDialogueData : ScriptableObject
{
    [Serializable]
    public struct DialogueLine
    {
        public CSpeakerData speaker;
        public ESpeakerExpression expression;
        [TextArea(2, 3)] public string text;
    }

    #region 인스펙터
    [SerializeField] private DialogueLine[] _lines;
    #endregion

    #region 프로퍼티
    public IReadOnlyList<DialogueLine> Lines => _lines;
    #endregion
}
