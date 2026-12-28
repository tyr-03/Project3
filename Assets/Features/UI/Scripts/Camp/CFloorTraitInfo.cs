using System.Collections.Generic;

#region 상세 설명
/*
[층 특징을 읽는 규칙]
- 웨이브: 지속 시간이 있으면 있다. 시작 진행도 목록이 비어 있으면 진행도 값 하나를 쓴다.
- 엘리트: 정해진 웨이브에 나오는 큰 좀비(IsGiant)
- 보스: 보스 웨이브(CGiantWaveRule)에 나오는 큰 좀비. 이 웨이브의 큰 좀비는 엘리트로 치지 않는다.
한 층에 여러 마리가 있으면 맨 앞의 하나를 쓴다.
*/
#endregion
/// <summary>
/// 층 데이터에서 웨이브, 엘리트, 보스가 있는지와 그 내용을 읽어 둔다.
/// 사용 방법
///  - new CFloorTraitInfo(층 데이터)로 만들고 Has(특징)로 있는지, 나머지 프로퍼티로 내용을 읽는다.
/// </summary>
public class CFloorTraitInfo
{
    #region 상수
    private const float PercentScale = 100.0f;
    private const string PercentFormat = "{0:0}%";
    private const string PercentSeparator = ", ";
    #endregion

    #region 내부 변수
    private readonly CStageDataSO _stage;
    private FormationSpawnUnit _elite;
    private FormationSpawnUnit _boss;
    private float _eliteProgress;
    private float _bossProgress;
    #endregion

    #region 프로퍼티
    public float WaveDuration => _stage.HordeDuration;
    #endregion

    public CFloorTraitInfo(CStageDataSO stage)
    {
        _stage = stage;
        IReadOnlyList<ScriptedWaveData> waves = stage.ScriptedWaves;

        for (int i = 0; i < waves.Count; i++)
        {
            FormationSpawnUnit giant = FindGiant(waves[i]);

            if (giant == null)
            {
                continue;
            }

            if (CGiantWaveRule.IsBossWave(waves[i]))
            {
                if (_boss == null)
                {
                    _boss = giant;
                    _bossProgress = waves[i].TriggerProgress;
                }
            }
            else if (_elite == null)
            {
                _elite = giant;
                _eliteProgress = waves[i].TriggerProgress;
            }
        }
    }

    public bool Has(EFloorTrait trait)
    {
        return trait == EFloorTrait.Wave ? _stage.HordeDuration > 0.0f : GetUnit(trait) != null;
    }

    /// <summary>
    /// 엘리트나 보스로 나오는 적. 없으면 null
    /// </summary>
    public FormationSpawnUnit GetUnit(EFloorTrait trait)
    {
        switch (trait)
        {
            case EFloorTrait.Elite:
                return _elite;

            case EFloorTrait.Boss:
                return _boss;

            default:
                return null;
        }
    }

    /// <summary>
    /// 나타나는 진행도 글자. 웨이브가 여러 번이면 모두 적는다.
    /// </summary>
    public string GetProgressText(EFloorTrait trait)
    {
        switch (trait)
        {
            case EFloorTrait.Elite:
                return ToPercent(_eliteProgress);

            case EFloorTrait.Boss:
                return ToPercent(_bossProgress);

            default:
                return GetWaveProgressText();
        }
    }

    private string GetWaveProgressText()
    {
        IReadOnlyList<float> progresses = _stage.HordeTriggerProgresses;

        if (progresses.Count == 0)
        {
            return ToPercent(_stage.HordeTriggerProgress);
        }

        string text = ToPercent(progresses[0]);

        for (int i = 1; i < progresses.Count; i++)
        {
            text += PercentSeparator + ToPercent(progresses[i]);
        }

        return text;
    }

    private string ToPercent(float progress)
    {
        return string.Format(PercentFormat, progress * PercentScale);
    }

    private FormationSpawnUnit FindGiant(ScriptedWaveData wave)
    {
        for (int i = 0; i < wave.Units.Count; i++)
        {
            if (wave.Units[i].EnemyData != null && CGiantWaveRule.IsGiant(wave.Units[i]))
            {
                return wave.Units[i];
            }
        }

        return null;
    }
}
