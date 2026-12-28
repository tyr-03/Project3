using UnityEngine;
using TMPro;

/// <summary>
/// "Lv. 6 → 21"처럼 지금 값과 바뀐 뒤 값을 한 줄로 보여 준다. 바뀌지 않으면 큰 숫자 하나만 남긴다.
/// 사용 방법
///  - 글자 네 개를 왼쪽부터 나란히 놓고(LayoutGroup) 연결한다. 강화 화면, 레벨업 창, 돌파 창, 스킬 상세정보 창이 Draw를 부른다.
/// </summary>
public class CValueChangeView : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _nowLabel;
    [SerializeField] private GameObject _arrow;
    [SerializeField] private TMP_Text _nextLabel;
    #endregion

    public void Draw(string title, int now, int next)
    {
        Draw(title, now.ToString(), next.ToString());
    }

    public void Draw(string title, string now, string next)
    {
        bool isChanged = now != next;
        _titleLabel.text = title;
        _nowLabel.gameObject.SetActive(isChanged);
        _nowLabel.text = now;
        _arrow.SetActive(isChanged);
        _nextLabel.text = next;
    }
}
