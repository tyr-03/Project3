using UnityEngine;
using TMPro;

/// <summary>
/// 능력치 그래프와 꼭짓점의 이름. 레벨업으로 오르는 능력치의 이름만 밝게 보여 준다.
/// 사용 방법
///  - UIStatGraph 프리팹에 있다. _nameLabels는 _graph의 꼭짓점과 같은 순서로 연결한다.
///  - Draw로 그래프를 그린다. 이름 밝기를 나누려면 SetGrowing(1레벨 값, 최대 레벨 값)을 부른다.
/// </summary>
public class CStatGraphView : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CStatGraph _graph;
    [SerializeField] private TMP_Text[] _nameLabels;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        for (int i = 0; i < _nameLabels.Length; i++)
        {
            _nameLabels[i].text = CStatText.GetName(_graph.Kinds[i]);
        }
    }
    #endregion

    /// <summary>
    /// 그래프를 그린다. 없는 도형은 null
    /// </summary>
    public void Draw(CStatValues now, CStatValues after, CStatValues limit, CStatValues max)
    {
        _graph.Draw(now, after, limit, max);
    }

    /// <summary>
    /// 두 레벨의 값을 비교해 오르는 능력치의 이름만 밝게 한다.
    /// </summary>
    public void SetGrowing(CStatValues first, CStatValues last)
    {
        for (int i = 0; i < _nameLabels.Length; i++)
        {
            bool isGrowing = first != null && last != null && last.Get(_graph.Kinds[i]) > first.Get(_graph.Kinds[i]);
            _nameLabels[i].color = CUIColors.Get(isGrowing ? EUIColor.Text : EUIColor.SubText);
        }
    }

    /// <summary>
    /// 모든 이름을 밝게 한다. (다른 대상과 비교할 때)
    /// </summary>
    public void LightAll()
    {
        for (int i = 0; i < _nameLabels.Length; i++)
        {
            _nameLabels[i].color = CUIColors.Get(EUIColor.Text);
        }
    }
}
