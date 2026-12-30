using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 크레딧 화면에 보여 줄 내용 (부문 제목과 역할, 이름 줄). 화면 모양은 프리팹, 내용은 이 에셋에서 바꾼다.
/// </summary>
[CreateAssetMenu(fileName = "CreditsData", menuName = "ScriptableObjects/UI/Credits Data")]
public class CCreditsData : ScriptableObject
{
    [Serializable]
    public class Row
    {
        public string role;     // 예: 팀장
        public string name;     // 예: 홍길동
    }

    [Serializable]
    public class Section
    {
        public string title;    // 예: 제작진
        public List<Row> rows = new List<Row>();
    }

    public List<Section> sections = new List<Section>();
}
