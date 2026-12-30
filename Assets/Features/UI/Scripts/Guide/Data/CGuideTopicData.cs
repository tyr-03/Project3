using System;
using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
전투나 캠프에서 뜨는 가이드 창과 설정의 튜토리얼 화면이 같은 에셋을 읽는다.
한 줄은 왼쪽 칸의 그림이나 키 하나와 짧은 글이다.
- actionName을 적으면 지금 쓰는 장치의 키를 보여 준다. (예: Gameplay/Auto)
- 비워 두거나 그 장치에 키가 없으면 icon 그림을 보여 준다. (예: 패드에는 UI/Click이 없다)
*/
#endregion
/// <summary>
/// 가이드 하나의 내용 (제목, 그림, 설명 줄)
/// 사용 방법
///  - 안내의 가이드 창 단계에 연결하고, GuideDatabase의 가이드 목록에도 넣는다. 한 번 본 것만 설정에 나온다.
/// </summary>
[CreateAssetMenu(fileName = "Topic_", menuName = "UI/Guide/Topic")]
public class CGuideTopicData : ScriptableObject
{
    [Serializable]
    public struct TopicRow
    {
        public Sprite icon;
        [Tooltip("키를 보여 줄 때만 적는다. 예: Gameplay/Auto")]
        public string actionName;
        [TextArea(1, 2)] public string text;
    }

    #region 인스펙터
    [Tooltip("본 기록에 쓰는 이름. 다른 가이드와 겹치지 않게 정한다")]
    [SerializeField] private string _id;
    [SerializeField] private string _title;
    [Tooltip("640x360 비율의 그림")]
    [SerializeField] private Sprite _picture;
    [Tooltip("최대 2줄")]
    [SerializeField] private TopicRow[] _rows;
    #endregion

    #region 프로퍼티
    public string Id => _id;
    public string Title => _title;
    public Sprite Picture => _picture;
    public IReadOnlyList<TopicRow> Rows => _rows;
    #endregion
}
