using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[보여 주는 내용]
- 웨이브: 시작하는 진행도와 지속 시간. 그림은 없다.
- 엘리트, 보스: 그림, 이름, 체력과 공격력 배수(별), 나타나는 진행도
- 아직 깨지 않은 층의 엘리트와 보스는 정체를 감춘다. 모르는 적 그림과 진행도만 보인다.
창은 층 목록 오른쪽에 뜨고, 아래쪽 끝을 커서가 있는 칸에 맞춘다. 가로 위치는 프리팹에서 정한다.
*/
#endregion
/// <summary>
/// 엘리베이터 화면에서 층의 특징(웨이브, 엘리트, 보스)을 설명하는 창
/// 사용 방법
///  - UIElevator 프리팹에 하나 있다. 엘리베이터 화면이 Show / Hide를 부른다.
/// </summary>
public class CElevatorTraitPopup : MonoBehaviour
{
    #region 상수
    private const string WaveText = "웨이브";
    private const string EliteText = "엘리트";
    private const string BossText = "보스";
    private const string NameFormat = "{0} {1}";
    private const string DurationFormat = "{0:0}초";
    private const string NormalName = "좀비";
    private const string RunnerName = "러너";
    private const string TankName = "탱커";
    private const string RangedName = "원거리";
    #endregion

    #region 인스펙터
    [SerializeField] private CEnemyArtData _enemyArt;
    [SerializeField] private CElevatorEnemySlot _picture;
    [SerializeField] private TMP_Text _titleLabel;
    [Tooltip("체력 줄, 공격력 줄. 정체를 아는 엘리트와 보스만 켠다")]
    [SerializeField] private GameObject _hpRow;
    [SerializeField] private GameObject _attackRow;
    [SerializeField] private CStrengthStarView _hpStars;
    [SerializeField] private CStrengthStarView _attackStars;
    [SerializeField] private TMP_Text _progressLabel;
    [Tooltip("지속 시간 줄. 웨이브만 켠다")]
    [SerializeField] private GameObject _durationRow;
    [SerializeField] private TMP_Text _durationLabel;
    #endregion

    #region 내부 변수
    // GetWorldCorners에 넘기는 배열 (재사용)
    private readonly Vector3[] _corners = new Vector3[4];
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_enemyArt == null || _picture == null || _titleLabel == null || _hpRow == null || _attackRow == null
            || _hpStars == null || _attackStars == null || _progressLabel == null || _durationRow == null || _durationLabel == null)
        {
            Debug.LogError("[ElevatorTraitPopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 창을 채우고 띄운다.
    /// </summary>
    /// <param name="info">고른 층의 특징</param>
    /// <param name="trait">보여 줄 특징</param>
    /// <param name="isRevealed">적의 정체를 보여 줄지</param>
    /// <param name="anchor">아래쪽 끝을 맞출 칸</param>
    public void Show(CFloorTraitInfo info, EFloorTrait trait, bool isRevealed, RectTransform anchor)
    {
        FormationSpawnUnit unit = info.GetUnit(trait);
        bool hasUnit = unit != null;
        bool showStats = hasUnit && isRevealed;

        _titleLabel.text = showStats
            ? string.Format(NameFormat, GetTraitName(trait), GetEnemyName(unit.EnemyData.EnemyType))
            : GetTraitName(trait);

        _picture.gameObject.SetActive(hasUnit);
        _hpRow.SetActive(showStats);
        _attackRow.SetActive(showStats);
        _durationRow.SetActive(trait == EFloorTrait.Wave);

        if (hasUnit)
        {
            _picture.Show(isRevealed ? _enemyArt.FindCard(unit.EnemyData) : _enemyArt.Unknown, !isRevealed);
        }

        if (showStats)
        {
            EnemySpawnModifier modifier = unit.ToModifier(0.0f);
            _hpStars.Draw(modifier.HpMultiplier);
            _attackStars.Draw(modifier.AttackMultiplier);
        }

        _progressLabel.text = info.GetProgressText(trait);
        _durationLabel.text = string.Format(DurationFormat, info.WaveDuration);

        anchor.GetWorldCorners(_corners);
        Vector3 position = transform.position;
        position.y = _corners[0].y;
        transform.position = position;

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private string GetTraitName(EFloorTrait trait)
    {
        switch (trait)
        {
            case EFloorTrait.Elite:
                return EliteText;

            case EFloorTrait.Boss:
                return BossText;

            default:
                return WaveText;
        }
    }

    private string GetEnemyName(EEnemyType type)
    {
        switch (type)
        {
            case EEnemyType.Runner:
                return RunnerName;

            case EEnemyType.Tank:
                return TankName;

            case EEnemyType.Ranged:
                return RangedName;

            default:
                return NormalName;
        }
    }
}
