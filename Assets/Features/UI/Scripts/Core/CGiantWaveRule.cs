#region 상세 설명
/*
[엘리트와 보스를 가르는 규칙]
- 몸집이 커진 적(IsGiant)이 나오는 정해진 웨이브가 엘리트 아니면 보스다.
- 전투 쪽 데이터에 보스 여부가 없어, 웨이브 이름에 "Boss"나 "보스"가 들어 있으면 보스로 본다.
  지금 이름은 "FinalBoss"와 "튜토리얼 보스"다.
*/
#endregion
/// <summary>
/// 정해진 웨이브가 엘리트인지 보스인지 판정한다. 전투 진행도 바와 엘리베이터가 같은 규칙을 쓴다.
/// 사용 방법
///  - IsGiant(적)로 큰 적인지, IsBossWave(웨이브)로 보스 웨이브인지 확인한다.
/// </summary>
public static class CGiantWaveRule
{
    #region 상수
    private const string BossName = "Boss";
    private const string BossKoreanName = "보스";
    #endregion

    public static bool IsGiant(FormationSpawnUnit unit)
    {
        return unit != null && unit.ToModifier(0.0f).IsGiant;
    }

    /// <summary>
    /// 이 진행도까지 나온 큰 적의 웨이브 중 마지막이 보스 웨이브인지
    /// </summary>
    public static bool IsLastWaveBoss(CStageDataSO stage, float progress)
    {
        ScriptedWaveData last = null;

        for (int i = 0; i < stage.ScriptedWaves.Count; i++)
        {
            ScriptedWaveData wave = stage.ScriptedWaves[i];

            if (wave.TriggerProgress <= progress && (last == null || wave.TriggerProgress >= last.TriggerProgress)
                && wave.Units.Exists(IsGiant))
            {
                last = wave;
            }
        }

        return last != null && IsBossWave(last);
    }

    public static bool IsBossWave(ScriptedWaveData wave)
    {
        string waveName = wave.WaveName;
        return !string.IsNullOrEmpty(waveName) && (waveName.Contains(BossName) || waveName.Contains(BossKoreanName));
    }
}
