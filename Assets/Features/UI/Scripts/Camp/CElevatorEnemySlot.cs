using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[슬롯은 지우고 만들지 않는다]
엘리베이터 화면에 슬롯을 정해진 개수만큼 미리 깔아 두고, 층을 바꿀 때마다 내용만 바꾼다.
한 칸은 적 종류(EEnemyType) 하나다. 같은 종류의 적은 화면이 한 칸으로 묶어서 넘긴다.
  공개  : 적 그림 칸, 적 종류 이름, 출현 비중
  나머지: "+" 표시, "그 외 특수 좀비 N종", 모은 종류의 출현 비중 합
  미공개: "?" 표시, 이름 대신 "???", 비중 숨김
  그 층에 없는 칸은 화면이 꺼 둔다(SetActive(false)).
공개할지 말지는 화면이 정한다. (지금 기준: 클리어한 층이면 공개)
*/
#endregion
/// <summary>
/// 엘리베이터 화면 상세의 출현 적 한 칸. 공개 / 나머지 모음 / 미공개 세 가지로 채운다.
/// 사용 방법
///  - UIElevator 프리팹의 출현 적 칸마다 붙어 있다. 화면(CElevatorScreen)이 ShowEnemy / ShowOthers / ShowHidden을 부른다.
/// </summary>
public class CElevatorEnemySlot : MonoBehaviour
{
    #region 상수
    private const string HiddenName = "???";
    private const string RateFormat = "{0:0}%";     // "출현 비중" 글자는 프리팹에 따로 있다 (비중 칸 아래)
    private const string NormalName = "일반 좀비";
    private const string RunnerName = "러너 좀비";
    private const string TankName = "탱커 좀비";
    private const string RangedName = "원거리 좀비";
    private const string UnknownName = "좀비";
    private const string OthersFormat = "그 외 특수 좀비 {0}종";
    #endregion

    #region 인스펙터
    [Tooltip("미공개일 때 켜는 \"?\" 표시")]
    [SerializeField] private GameObject _hiddenMark;
    [Tooltip("나머지 칸일 때 켜는 \"+\" 표시")]
    [SerializeField] private GameObject _othersMark;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _rateLabel;

    [Header("종류별 겉모습 (없어도 됨)")]
    [Tooltip("적 그림 칸. 공개일 때만 켠다")]
    [SerializeField] private Image _art;
    [Tooltip("EEnemyType 순서(Normal, Runner, Tank, Ranged). 그림이 없는 종류는 비워 둔다")]
    [SerializeField] private Sprite[] _typeArts;
    [Tooltip("EEnemyType 순서. 비중 숫자와 그림 칸 아래 줄 색")]
    [SerializeField] private Color[] _typeColors;
    [SerializeField] private Color _othersColor = Color.white;
    [Tooltip("그림 칸 아래 색 줄 (없어도 됨)")]
    [SerializeField] private Graphic _toneLine;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_hiddenMark == null || _othersMark == null || _nameLabel == null || _rateLabel == null)
        {
            Debug.LogError("[ElevatorEnemySlot] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 적을 공개해서 보여 준다.
    /// </summary>
    /// <param name="type">적 종류</param>
    /// <param name="ratePercent">그 종류의 출현 비중 합 (0~100)</param>
    public void ShowEnemy(EEnemyType type, float ratePercent)
    {
        // 그림은 적 실루엣(UIEnemy*). 원거리 좀비는 그림이 없어 빈 칸
        // TODO: [요청 · 적 담당] 원거리 좀비(Ranged) 모습이 정해지면 실루엣 그림 추가
        _hiddenMark.SetActive(false);
        _othersMark.SetActive(false);
        _nameLabel.text = GetTypeName(type);
        _rateLabel.text = string.Format(RateFormat, ratePercent);
        _rateLabel.gameObject.SetActive(true);

        int index = (int)type;
        ApplyLook(Pick(_typeArts, index), PickColor(index, _othersColor));
    }

    /// <summary>
    /// 칸에 다 못 넣은 나머지 종류를 한 칸으로 모아 보여 준다.
    /// </summary>
    /// <param name="typeCount">모은 종류 수</param>
    /// <param name="ratePercent">모은 종류의 출현 비중 합 (0~100)</param>
    public void ShowOthers(int typeCount, float ratePercent)
    {
        _hiddenMark.SetActive(false);
        _othersMark.SetActive(true);
        _nameLabel.text = string.Format(OthersFormat, typeCount);
        _rateLabel.text = string.Format(RateFormat, ratePercent);
        _rateLabel.gameObject.SetActive(true);
        ApplyLook(null, _othersColor);
    }

    /// <summary>
    /// 아직 공개하지 않은 적으로 보여 준다.
    /// </summary>
    public void ShowHidden()
    {
        _hiddenMark.SetActive(true);
        _othersMark.SetActive(false);
        _nameLabel.text = HiddenName;
        _rateLabel.gameObject.SetActive(false);
        ApplyLook(null, _othersColor);
    }

    // 그림 칸과 색을 바꾼다 (연결 안 된 부품은 건너뜀)
    private void ApplyLook(Sprite art, Color tone)
    {
        if (_art != null)
        {
            _art.sprite = art;
            _art.enabled = art != null;
        }

        if (_toneLine != null)
        {
            _toneLine.color = tone;
        }

        _rateLabel.color = tone;
    }

    private Color PickColor(int index, Color fallback)
    {
        return _typeColors != null && index >= 0 && index < _typeColors.Length ? _typeColors[index] : fallback;
    }

    private static Sprite Pick(Sprite[] sprites, int index)
    {
        return sprites != null && index >= 0 && index < sprites.Length ? sprites[index] : null;
    }

    private string GetTypeName(EEnemyType type)
    {
        switch (type)
        {
            case EEnemyType.Normal:
                return NormalName;

            case EEnemyType.Runner:
                return RunnerName;

            case EEnemyType.Tank:
                return TankName;

            case EEnemyType.Ranged:
                return RangedName;

            default:
                return UnknownName;
        }
    }
}
