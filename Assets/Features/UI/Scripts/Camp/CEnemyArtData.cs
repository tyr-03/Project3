using System;
using UnityEngine;

/// <summary>
/// 적 데이터마다 엘리베이터 화면에 쓸 그림을 모아 둔 표
/// 사용 방법
///  - 적이 늘면 _entries에 적 데이터와 그림을 한 줄 추가한다.
///  - FindCard(적) / FindBust(적)로 꺼낸다. 표에 없는 적은 정체를 모르는 그림이 나온다.
/// </summary>
[CreateAssetMenu(fileName = "UIEnemyArt", menuName = "ScriptableObjects/UI/EnemyArt")]
public class CEnemyArtData : ScriptableObject
{
    [Serializable]
    private struct EnemyArtEntry
    {
        public CEnemyDataSO enemy;
        [Tooltip("정사각형 그림")]
        public Sprite card;
        [Tooltip("옆으로 넓은 칸에 쓰는 그림")]
        public Sprite bust;
    }

    #region 인스펙터
    [SerializeField] private EnemyArtEntry[] _entries;
    [Tooltip("일반 좀비를 한 칸으로 합칠 때 쓰는 그림")]
    [SerializeField] private Sprite _normalGroup;
    [Tooltip("정체를 모르는 적")]
    [SerializeField] private Sprite _unknown;
    #endregion

    #region 프로퍼티
    public Sprite NormalGroup => _normalGroup;
    public Sprite Unknown => _unknown;
    #endregion

    public Sprite FindCard(CEnemyDataSO enemy)
    {
        for (int i = 0; i < _entries.Length; i++)
        {
            if (_entries[i].enemy == enemy)
            {
                return _entries[i].card;
            }
        }

        return _unknown;
    }

    public Sprite FindBust(CEnemyDataSO enemy)
    {
        for (int i = 0; i < _entries.Length; i++)
        {
            if (_entries[i].enemy == enemy)
            {
                return _entries[i].bust;
            }
        }

        return _unknown;
    }
}
