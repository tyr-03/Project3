using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[강화 사유 상자]
강화 화면 아래 비용 줄 오른쪽에서 강화할 수 없는 이유를 보여 준다.
  - 부족(빨강, !)  : 복제 물질 51개 부족 / 복제 물질을 더 모아 주세요.
  - 막힘(금색, !)  : 레벨 상한 도달 / 성급 강화 후 레벨을 올릴 수 있습니다.
  - 완료(하늘색, ✓): 최대 성급 달성 / 더 이상 성급을 올릴 수 없습니다.
- 어떤 문구를 띄울지는 강화 파트(CUpgradePart, CAlphaUpgradePart)가 고른다. 이 상자는 그리기만 한다.
- 재화가 부족하면 보유 수치 글자도 같은 빨강으로 칠한다(TintOwned). 다시 그리기 전에 RestoreOwned로 원래 색을 돌려놓는다.
*/
#endregion
/// <summary>
/// 강화할 수 없는 이유를 색·아이콘·두 줄 글로 보여 주는 상자
/// 사용 방법
///  - UIUpgradePart의 CostBar 안 ReasonBox에 있다. Show(톤, 제목, 안내) / Hide()
/// </summary>
public class CUpgradeReasonBox : MonoBehaviour
{
    #region 상수
    private const string WarningMark = "!";
    private const string DoneMark = "✓";

    // 강화 파트들이 같이 쓰는 복제 물질 부족 문구
    public const string MaterialShortFormat = "복제 물질 {0}개 부족";
    public const string MaterialShortHint = "복제 물질을 더 모아 주세요.";
    #endregion

    public enum ETone
    {
        Shortage,   // 재화 부족 (빨강)
        Blocked,    // 상한·데이터 없음 (금색)
        Done,       // 최대 달성 (하늘색)
    }

    #region 인스펙터
    [SerializeField] private Image _bar;            // 왼쪽 세로 줄
    [SerializeField] private Image _ring;           // 아이콘 동그라미
    [SerializeField] private TMP_Text _mark;        // 동그라미 안 ! / ✓
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _hint;

    [Header("톤 색 (부족 / 막힘 / 완료)")]
    [SerializeField] private Color _shortageColor = new Color(1f, 0.52f, 0.58f, 1f);
    [SerializeField] private Color _blockedColor = new Color(0.92f, 0.75f, 0.48f, 1f);
    [SerializeField] private Color _doneColor = new Color(0.47f, 0.85f, 1f, 1f);
    #endregion

    #region 내부 변수
    private TMP_Text _tintedOwned;          // 부족 색으로 칠해 둔 보유 수치 (없으면 null)
    private Color _ownedNormalColor;
    #endregion

    /// <summary>
    /// 톤에 맞는 색
    /// </summary>
    private Color GetColor(ETone tone)
    {
        switch (tone)
        {
            case ETone.Blocked:
                return _blockedColor;

            case ETone.Done:
                return _doneColor;

            default:
                return _shortageColor;
        }
    }

    /// <summary>
    /// 상자를 켜고 채운다.
    /// </summary>
    /// <param name="tone">색과 아이콘</param>
    /// <param name="title">굵은 첫 줄</param>
    /// <param name="hint">작은 둘째 줄 (비우면 한 줄)</param>
    public void Show(ETone tone, string title, string hint)
    {
        Color color = GetColor(tone);

        if (_bar != null)
        {
            _bar.color = color;
        }

        if (_ring != null)
        {
            _ring.color = color;
        }

        if (_mark != null)
        {
            _mark.color = color;
            _mark.text = tone == ETone.Done ? DoneMark : WarningMark;
        }

        _title.color = color;
        _title.text = title;
        _hint.text = hint;
        _hint.gameObject.SetActive(!string.IsNullOrEmpty(hint));
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 보유 수치 글자를 부족 색으로 칠한다. 원래 색은 기억해 둔다.
    /// </summary>
    public void TintOwned(TMP_Text ownedLabel)
    {
        _ownedNormalColor = ownedLabel.color;
        _tintedOwned = ownedLabel;
        ownedLabel.color = _shortageColor;
    }

    /// <summary>
    /// 칠해 둔 보유 수치 글자를 원래 색으로 돌린다. 칠한 것이 없으면 아무 일도 없다.
    /// </summary>
    public void RestoreOwned()
    {
        if (_tintedOwned == null)
        {
            return;
        }

        _tintedOwned.color = _ownedNormalColor;
        _tintedOwned = null;
    }
}
