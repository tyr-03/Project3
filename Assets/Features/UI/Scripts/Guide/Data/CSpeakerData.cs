using System;
using UnityEngine;

/// <summary>
/// 말하는 사람의 표정
/// </summary>
public enum ESpeakerExpression
{
    [InspectorName("기본")]
    Neutral,
    [InspectorName("미소")]
    Smile,
    [InspectorName("걱정")]
    Concern,
    [InspectorName("의심")]
    Doubt,
    [InspectorName("질책")]
    Reprimand,
    [InspectorName("놀람")]
    Surprise
}

/// <summary>
/// 대사창에서 서는 자리
/// </summary>
public enum ESpeakerSide
{
    [InspectorName("왼쪽")]
    Left,
    [InspectorName("오른쪽")]
    Right
}

/// <summary>
/// 말하는 사람 하나의 이름, 자리, 표정 그림
/// 사용 방법
///  - 대사(CDialogueData)와 말풍선 단계에 연결한다. 그림은 GetCard(대사창), GetFace(말풍선)로 받는다.
/// </summary>
[CreateAssetMenu(fileName = "Speaker_", menuName = "UI/Guide/Speaker")]
public class CSpeakerData : ScriptableObject
{
    [Serializable]
    private struct ExpressionArt
    {
        public ESpeakerExpression expression;
        public Sprite card;     // 대사창
        public Sprite face;     // 말풍선
    }

    #region 인스펙터
    [SerializeField] private string _displayName;
    [SerializeField] private ESpeakerSide _side;
    [SerializeField] private ExpressionArt[] _arts;
    #endregion

    #region 프로퍼티
    public string DisplayName => _displayName;
    public ESpeakerSide Side => _side;
    #endregion

    /// <summary>
    /// 대사창에 쓰는 큰 그림. 그 표정이 없으면 첫 그림
    /// </summary>
    public Sprite GetCard(ESpeakerExpression expression)
    {
        int index = FindArt(expression);
        return index >= 0 ? _arts[index].card : null;
    }

    /// <summary>
    /// 말풍선에 쓰는 얼굴 그림. 그 표정이 없으면 첫 그림
    /// </summary>
    public Sprite GetFace(ESpeakerExpression expression)
    {
        int index = FindArt(expression);
        return index >= 0 ? _arts[index].face : null;
    }

    private int FindArt(ESpeakerExpression expression)
    {
        if (_arts == null || _arts.Length == 0)
        {
            Debug.LogWarning("[SpeakerData] 표정 그림이 없습니다: " + name, this);
            return -1;
        }

        for (int i = 0; i < _arts.Length; i++)
        {
            if (_arts[i].expression == expression)
            {
                return i;
            }
        }

        return 0;
    }
}
