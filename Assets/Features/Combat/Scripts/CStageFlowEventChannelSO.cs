using System;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Events/StageFlowEventChannel", fileName = "EventChannel_StageFlow")]
public class CStageFlowEventChannelSO : ScriptableObject
{
	#region Events → UI → Combat (요청)
	public event Action<bool> OnAutoAdvanceChanged;
	public event Action<int> OnAutoAdvanceDelayChanged;
	public event Action OnNextStageRequested;
	public event Action OnRepeatStageRequested;
	public event Action OnPreviousStageRequested;
	public event Action OnRetryStageRequested;
	public event Action OnChallengeNextFloorRequested;
	public event Action OnRetreatToCampRequested;
	#endregion

	#region Events → Combat → UI (알림)
	public event Action<CStageDataSO, bool> OnStageStarted;
	public event Action<float> OnProgressChanged;
	public event Action<int> OnSessionGoldChanged;
	public event Action<float> OnHordeStarted;
	public event Action OnHordeEnded;
	public event Action<int> OnVictoryConfirmRequested;
	public event Action<int, int, int, int> OnDefeatConfirmRequested;
	public event Action<bool> OnRepeatModeChanged;
	#endregion

	#region Events - Combat → Save / Currency (정산)
	public event Action<StageResultData> OnStageResult;
	#endregion

	#region Raise - UI → Combat
	public void RaiseAutoAdvanceChanged(bool enabled)
	{
		OnAutoAdvanceChanged?.Invoke(enabled);
	}

	public void RaiseAutoAdvanceDelayChanged(int seconds)
	{
		OnAutoAdvanceDelayChanged?.Invoke(seconds);
	}

	[ContextMenu("Test/Raise Next Stage")]
	public void RaiseNextStageRequested()
	{
		OnNextStageRequested?.Invoke();
	}

	[ContextMenu("Test/Raise Repeat Stage")]
	public void RaiseRepeatStageRequested()
	{
		OnRepeatStageRequested?.Invoke();
	}

	[ContextMenu("Test/Raise Previous Stage")]
	public void RaisePreviousStageRequested()
	{
		OnPreviousStageRequested?.Invoke();
	}

	[ContextMenu("Test/Raise Retry Stage")]
	public void RaiseRetryStageRequested()
	{
		OnRetryStageRequested?.Invoke();
	}

	[ContextMenu("Test/Raise Challenge Next Floor")]
	public void RaiseChallengeNextFloorRequested()
	{
		OnChallengeNextFloorRequested?.Invoke();
	}

	[ContextMenu("Test/Raise Retreat To Camp")]
	public void RaiseRetreatToCampRequested()
	{
		OnRetreatToCampRequested?.Invoke();
	}
	#endregion

	#region Raise - Combat → UI
	public void RaiseStageStarted(CStageDataSO stage, bool hasNextStage)
	{
		OnStageStarted?.Invoke(stage, hasNextStage);
	}

	public void RaiseProgressChanged(float progress)
	{
		OnProgressChanged?.Invoke(progress);
	}

	public void RaiseSessionGoldChanged(int gold)
	{
		OnSessionGoldChanged?.Invoke(gold);
	}

	public void RaiseHordeStarted(float duration)
	{
		OnHordeStarted?.Invoke(duration);
	}

	public void RaiseHordeEnded()
	{
		OnHordeEnded?.Invoke();
	}

	public void RaiseVictoryConfirmRequested(int delaySeconds)
	{
		OnVictoryConfirmRequested?.Invoke(delaySeconds);
	}

	public void RaiseDefeatConfirmRequested(int floorIndex, int earnGold, int earnedCore, int delaySeconds)
	{
		OnDefeatConfirmRequested?.Invoke(floorIndex, earnGold, earnedCore, delaySeconds);
	}

	public void RaiseRepeatModeChanged(bool isRepeating)
	{
		OnRepeatModeChanged?.Invoke(isRepeating);
	}
	#endregion

	#region Raise - Combat → Save / Currency
	public void RaiseStageResult(StageResultData result)
	{
		OnStageResult?.Invoke(result);
	}
	#endregion
}