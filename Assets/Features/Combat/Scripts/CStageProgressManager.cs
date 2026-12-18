using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전체 층 목록, 클리어 층과 컨텐츠 해금 상태를 보관 저장 요청하는 매니저
/// 씬이 바뀌어도 남으므로 캠프에서도 층 목록과 진행 상태를 읽을 수 있다
/// </summary>
public class CStageProgressManager : MonoBehaviour
{
	#region Singleton
	public static CStageProgressManager Instance { get; private set; }
	#endregion

	#region Inspector
	[Header("Event Channel")]
	[SerializeField] private CStageFlowEventChannelSO _flowEvents;

	[Header("Stages")]
	[SerializeField] private List<CStageDataSO> _stages = new List<CStageDataSO>();
	#endregion

	#region Fields
	private int _highestClearedFloor = -1;
	private readonly List<string> _unlockedFeatureIds = new List<string>();
	#endregion

	#region Properties
	public int HighestClearedFloor => _highestClearedFloor;
	public int NextChallengeFloor => _highestClearedFloor + 1;
	public IReadOnlyList<string> UnlockedFeatureIds => _unlockedFeatureIds;
	public IReadOnlyList<CStageDataSO> Stages => _stages;
	#endregion

	#region Events
	public event Action<int> OnHighestClearedFloorChanged;
	public event Action<string> OnFeatureUnlocked;
	public event Action OnSaveRequested;
    #endregion

    private void Awake()
    {
        if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        LoadSavedProgress();
    }

    private void OnEnable()
    {
        if (_flowEvents != null)
		{
			_flowEvents.OnStageResult += HandleStageResult;
		}
    }

    private void OnDisable()
    {
        if (_flowEvents != null)
		{
			_flowEvents.OnStageResult -= HandleStageResult;
		}
    }

    private void OnDestroy()
    {
        if (Instance == this)
		{
			Instance = null;
		}
    }

	#region Public API - Queries
	/// <summary>
	/// 층 번호로 층 데이터 찾기 (없으면 null)
	/// </summary>
	public CStageDataSO GetStageByFloor(int floorIndex)
	{
		for (int i = 0; i < _stages.Count; i++)
		{
			if (_stages[i] != null && _stages[i].FloorIndex == floorIndex)
			{
				return _stages[i];
			}
		}

		return null;
	}

	public bool IsFloorCleared(int floorIndex)
	{
		return floorIndex <= _highestClearedFloor;
	}

	public bool IsFeatureUnlocked(string featureId)
	{
		if (string.IsNullOrEmpty(featureId))
		{
			return false;
		}

		return _unlockedFeatureIds.Contains(featureId);
	}

	/// <summary>
	/// 캠프 씬에서 전투 이동 버튼 클릭 시 진입할 기본 층 계산기
	/// </summary>
	public int GetEntryFloorIndex(int maxDefinedFloor)
	{
		return Mathf.Clamp(_highestClearedFloor + 1, 0, Mathf.Max(0, maxDefinedFloor));
	}
	#endregion

	#region Public API - Save & Load
	public CStageProgressSaveData CreateSaveData()
	{
		return new CStageProgressSaveData
		{
			highestClearedFloor = _highestClearedFloor,
			unlockedFeatureIds = new List<string>(_unlockedFeatureIds)
		};
	}

	public void ApplyData(CStageProgressSaveData data)
	{
		_unlockedFeatureIds.Clear();

		if (data == null)
		{
			_highestClearedFloor = -1;
			return;
		}

		_highestClearedFloor = data.highestClearedFloor;

		if (data.unlockedFeatureIds != null)
		{
			for (int i = 0; i < data.unlockedFeatureIds.Count; i++)
			{
				string featureId = data.unlockedFeatureIds[i];
				if (!string.IsNullOrEmpty(featureId) && !_unlockedFeatureIds.Contains(featureId))
				{
					_unlockedFeatureIds.Add(featureId);
				}
			}
		}
	}
	#endregion

	/// <summary>
	/// 저장된 스테이지 진행(CStageSaveData)을 불러와 최고 층과 해금 목록에 반영
	/// 저장은 층 클리어 때 CSaveLoadControllerStage가 같은 데이터로 한다
	/// </summary>
	private void LoadSavedProgress()
	{
		if (CSaveLoadDatas.Instance == null || CSaveLoadManager.Instance == null)
		{
			Debug.LogWarning("[StageProgressManager] CSaveLoadDatas 또는 CSaveLoadManager가 없어 저장된 진행을 불러오지 않습니다.");
			return;
		}

		CStageSaveData saveData = CSaveLoadDatas.Instance.StageSaveData;
		CSaveLoadManager.Instance.LoadData(saveData);

		if (saveData.HighestClearedFloor > _highestClearedFloor)
		{
			_highestClearedFloor = saveData.HighestClearedFloor;
			OnHighestClearedFloorChanged?.Invoke(_highestClearedFloor);
		}

		IReadOnlyList<string> savedIds = saveData.UnlockedFeatureIds;
		if (savedIds == null)
		{
			return;
		}

		for (int i = 0; i < savedIds.Count; i++)
		{
			if (!string.IsNullOrEmpty(savedIds[i]) && !_unlockedFeatureIds.Contains(savedIds[i]))
			{
				_unlockedFeatureIds.Add(savedIds[i]);
			}
		}
	}

	private void HandleStageResult(StageResultData result)
	{
		if (!result.IsCleared)
		{
			return;
		}

		bool isDirty = false;

		if (result.FloorIndex > _highestClearedFloor)
		{
			_highestClearedFloor = result.FloorIndex;
			isDirty = true;
			OnHighestClearedFloorChanged?.Invoke(_highestClearedFloor);
			Debug.Log($"[StageProgressManager] 최고 클리어 층 갱신: {_highestClearedFloor}F");
		}

		if (!string.IsNullOrEmpty(result.UnlockFeatureId) && !_unlockedFeatureIds.Contains(result.UnlockFeatureId))
		{
			_unlockedFeatureIds.Add(result.UnlockFeatureId);
			isDirty = true;
			OnFeatureUnlocked?.Invoke(result.UnlockFeatureId);
			Debug.Log($"[StageProgressManger] 신규 컨텐츠 해금: {result.UnlockFeatureId}");
		}

		if (isDirty)
		{
			OnSaveRequested?.Invoke();
		}
	}
}
