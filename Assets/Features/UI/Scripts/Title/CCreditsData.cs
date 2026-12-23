using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 크레딧 화면에 보여 줄 내용 (부문 제목과 역할·이름 줄). 화면 모양은 프리팹, 내용은 이 에셋에서 바꾼다.
/// 사용 방법
///  - Create > Genesis Lab > UI > Credits Data로 만들고 CCreditsPanel의 _data에 연결한다.
///  - 인명은 지금 자리 표시용(홍길동)이다. 확정되면 이 에셋의 이름 칸만 바꾸면 된다.
/// </summary>
[CreateAssetMenu(fileName = "CreditsData", menuName = "Genesis Lab/UI/Credits Data")]
public class CCreditsData : ScriptableObject
{
    [Serializable]
    public class Row
    {
        public string role;     // 예: 총괄 디렉터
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
