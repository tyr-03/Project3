using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 진행도는 CCombatManager.OnProgressChanged, 층은 OnStageStarted를 받아 그린다.
- 웨이브, 엘리트, 보스가 나오는 진행도에 해골 아이콘을 놓는다. 지나간 아이콘도 그대로 둔다.

[아이콘 위치를 정하는 규칙]
- 웨이브: 전투 쪽(CCombatManager)이 호드를 시작하는 규칙과 같다.
  HordeTriggerProgresses에 값이 있으면 그 목록만 쓰고, 비어 있으면 HordeTriggerProgress 하나를 쓴다.
- 엘리트, 보스: ScriptedWaves에서 몸집이 커진 적(IsGiant)이 있는 웨이브다. 둘을 가르는 규칙은 CGiantWaveRule에 있다.

[아이콘이 겹칠 때]
가까워서 겹치는 아이콘은 한 묶음으로 만들어 나란히 놓는다. 묶음의 가운데는 원래 위치들의 평균이다.
묶음이 옆 묶음과 또 겹치면 합친다.
*/
#endregion
/// <summary>
/// 전투 HUD 위쪽 가운데 층 표시(B3F)와 적 처치 진행도 바, 웨이브, 엘리트, 보스 아이콘 표시.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. CCombatUIBinder가 Bind(전투 매니저)로 넘겨 주면 진행도, 층 번호, 아이콘을 스스로 그린다.
///  - 층이 바뀌는 것도 스스로 알아채므로 다른 코드에서 부를 것은 없다.
/// </summary>
public class CStageProgressBar : MonoBehaviour
{
    /// <summary>
    /// 진행도 바에 놓는 아이콘 종류. 같은 위치면 이 순서대로 왼쪽부터 놓는다.
    /// </summary>
    private enum EMarkerType
    {
        Wave,
        Elite,
        Boss
    }

    #region 내부 타입
    /// <summary>아이콘 종류별 모양</summary>
    [Serializable]
    private struct MarkerStyle
    {
        public Sprite icon;
        [Tooltip("그림에서 실제로 보이는 너비의 절반. 겹치는지 볼 때 쓴다")]
        public float halfWidth;
        [Tooltip("바 가운데에서 위로 올리는 정도")]
        public float offsetY;
    }

    /// <summary>놓을 아이콘 하나</summary>
    private struct StageMarker
    {
        public EMarkerType type;
        public float progress;
    }

    /// <summary>나란히 놓을 아이콘 묶음</summary>
    private struct MarkerGroup
    {
        public int first;       // 묶음의 첫 아이콘 번호
        public int count;
        public float center;    // 원래 위치들의 평균
        public float width;     // 아이콘 너비와 사이 간격을 모두 더한 값
    }
    #endregion

    #region 상수
    // {0}에 층 번호 (12 → "B12F")
    private const string FloorFormat = "B{0}F";
    private const string PercentFormat = "{0}%";
    #endregion

    #region 인스펙터
    [SerializeField] private Image _progressFill;      // Image Type: Filled, Horizontal
    [SerializeField] private TMP_Text _floorLabel;      // "B12F"
    [SerializeField] private TMP_Text _percentLabel;    // "73%"
    [Tooltip("채움 끝의 흰 선 (진행도 바의 자식, 없어도 됨). 앵커 x를 진행도로 옮긴다")]
    [SerializeField] private RectTransform _fillEdge;

    [Header("웨이브, 엘리트, 보스 아이콘")]
    [Tooltip("아이콘의 부모. 왼쪽 끝이 진행도 0, 오른쪽 끝이 진행도 1이다")]
    [SerializeField] private RectTransform _markerRoot;
    [Tooltip("복사해서 쓸 아이콘 (꺼 둔다)")]
    [SerializeField] private Image _markerTemplate;
    [SerializeField] private float _markerGap = 8.0f;   // 나란히 놓을 때 아이콘 사이 간격
    [SerializeField] private MarkerStyle _waveStyle;
    [SerializeField] private MarkerStyle _eliteStyle;
    [SerializeField] private MarkerStyle _bossStyle;
    #endregion

    #region 내부 변수
    private CCombatManager _combatManager;  // Binder가 넘겨 줌 (씬 참조는 Binder 한 곳에서 연결)
    private readonly List<StageMarker> _markers = new List<StageMarker>();      // 이번 스테이지의 아이콘 (진행도 순서)
    private readonly List<MarkerGroup> _groups = new List<MarkerGroup>();       // 위치를 정할 때 쓰는 묶음
    private readonly List<Image> _markerImages = new List<Image>();             // 만들어 둔 아이콘 (층이 바뀌어도 다시 씀)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // _fillEdge는 없어도 되는 항목이라 제외
        if (_progressFill == null || _floorLabel == null || _percentLabel == null || _markerRoot == null || _markerTemplate == null
            || _waveStyle.icon == null || _eliteStyle.icon == null || _bossStyle.icon == null)
        {
            Debug.LogError("[StageProgressBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _markerTemplate.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        // Binder가 Bind로 넘겨 준 참조를 구독 (참조가 없으면 아무것도 안 함)
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }
    #endregion

    /// <summary>
    /// 진행도를 받을 전투 매니저를 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    /// <param name="combatManager">씬의 전투 매니저</param>
    public void Bind(CCombatManager combatManager)
    {
        // 참조만 저장, 구독은 OnEnable에서
        _combatManager = combatManager;
    }

    // 스테이지 시작과 진행도 구독 (중복 방지 -= 후 +=), 켜지는 순간의 상태로 한 번 그림
    private void Subscribe()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnStageStarted -= HandleStageStarted;
        _combatManager.OnStageStarted += HandleStageStarted;
        _combatManager.OnProgressChanged -= HandleProgressChanged;
        _combatManager.OnProgressChanged += HandleProgressChanged;
        SetStage(_combatManager.CurrentStage);
        HandleProgressChanged(_combatManager.Progress);
    }

    private void Unsubscribe()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnStageStarted -= HandleStageStarted;
        _combatManager.OnProgressChanged -= HandleProgressChanged;
    }

    // OnStageStarted 이벤트를 받았을 때
    private void HandleStageStarted(CStageDataSO stageData)
    {
        SetStage(stageData);
    }

    /// <summary>
    /// 층 번호와 웨이브, 엘리트, 보스 아이콘을 그린다.
    /// </summary>
    /// <param name="stageData">시작한 스테이지 데이터 (null이면 무시)</param>
    public void SetStage(CStageDataSO stageData)
    {
        if (stageData == null)
        {
            return;
        }

        _floorLabel.text = string.Format(FloorFormat, stageData.FloorIndex);

        CollectMarkers(stageData);
        BuildGroups();
        DrawMarkers();
    }

    /// <summary>
    /// 진행도가 바뀌면 바와 퍼센트 글자를 고친다.
    /// </summary>
    /// <param name="progress">진행도 (0 ~ 1)</param>
    private void HandleProgressChanged(float progress)
    {
        _progressFill.fillAmount = progress;

        if (_fillEdge != null)
        {
            // 채움 끝에 선을 붙임 (0이면 숨김)
            _fillEdge.gameObject.SetActive(progress > 0.0f);
            _fillEdge.anchorMin = new Vector2(progress, _fillEdge.anchorMin.y);
            _fillEdge.anchorMax = new Vector2(progress, _fillEdge.anchorMax.y);
        }

        // 내림: 99.9%가 "100%"로 보이지 않게
        _percentLabel.text = string.Format(PercentFormat, Mathf.FloorToInt(progress * 100.0f));
    }

    // 스테이지 데이터에서 놓을 아이콘을 모아 진행도 순서로 정렬
    private void CollectMarkers(CStageDataSO stageData)
    {
        _markers.Clear();
        AddWaves(stageData);
        AddGiants(stageData);
        _markers.Sort(CompareMarkers);
    }

    // 웨이브. 목록에 값이 있으면 목록만, 없으면 하나짜리 값
    private void AddWaves(CStageDataSO stageData)
    {
        IReadOnlyList<float> triggers = stageData.HordeTriggerProgresses;

        if (triggers == null || triggers.Count == 0)
        {
            AddMarker(EMarkerType.Wave, stageData.HordeTriggerProgress);
            return;
        }

        for (int i = 0; i < triggers.Count; i++)
        {
            AddMarker(EMarkerType.Wave, triggers[i]);
        }
    }

    // 몸집이 커진 적이 있는 웨이브 (엘리트 또는 보스)
    private void AddGiants(CStageDataSO stageData)
    {
        IReadOnlyList<ScriptedWaveData> waves = stageData.ScriptedWaves;

        if (waves == null)
        {
            return;
        }

        for (int i = 0; i < waves.Count; i++)
        {
            if (HasGiant(waves[i]))
            {
                EMarkerType type = CGiantWaveRule.IsBossWave(waves[i]) ? EMarkerType.Boss : EMarkerType.Elite;
                AddMarker(type, waves[i].TriggerProgress);
            }
        }
    }

    // 0은 쓰지 않는다는 뜻이라 놓지 않음
    private void AddMarker(EMarkerType type, float progress)
    {
        if (progress <= 0.0f)
        {
            return;
        }

        StageMarker marker = new StageMarker();
        marker.type = type;
        marker.progress = progress;
        _markers.Add(marker);
    }

    private static bool HasGiant(ScriptedWaveData wave)
    {
        if (wave == null || wave.Units == null)
        {
            return false;
        }

        for (int i = 0; i < wave.Units.Count; i++)
        {
            if (CGiantWaveRule.IsGiant(wave.Units[i]))
            {
                return true;
            }
        }

        return false;
    }


    // 진행도가 작은 것부터, 같으면 웨이브, 엘리트, 보스 순서
    private static int CompareMarkers(StageMarker a, StageMarker b)
    {
        int result = a.progress.CompareTo(b.progress);
        return result != 0 ? result : a.type.CompareTo(b.type);
    }

    /// <summary>
    /// 아이콘을 왼쪽부터 보면서, 앞 묶음과 겹치면 합친다.
    /// </summary>
    private void BuildGroups()
    {
        _groups.Clear();
        float barWidth = _markerRoot.rect.width;

        for (int i = 0; i < _markers.Count; i++)
        {
            MarkerGroup group = new MarkerGroup();
            group.first = i;
            group.count = 1;
            group.center = _markers[i].progress * barWidth;
            group.width = GetStyle(_markers[i].type).halfWidth * 2.0f;

            // 합친 묶음이 그 앞 묶음과 또 겹칠 수 있어 겹치지 않을 때까지 반복
            while (_groups.Count > 0 && IsOverlapped(_groups[_groups.Count - 1], group))
            {
                group = Merge(_groups[_groups.Count - 1], group);
                _groups.RemoveAt(_groups.Count - 1);
            }

            _groups.Add(group);
        }
    }

    private bool IsOverlapped(MarkerGroup left, MarkerGroup right)
    {
        float needed = left.width * 0.5f + _markerGap + right.width * 0.5f;
        return right.center - left.center < needed;
    }

    private MarkerGroup Merge(MarkerGroup left, MarkerGroup right)
    {
        MarkerGroup merged = new MarkerGroup();
        merged.first = left.first;
        merged.count = left.count + right.count;
        merged.center = (left.center * left.count + right.center * right.count) / merged.count;
        merged.width = left.width + _markerGap + right.width;
        return merged;
    }

    // 묶음마다 왼쪽 끝부터 차례로 아이콘을 놓고, 남는 아이콘은 끔
    private void DrawMarkers()
    {
        for (int i = 0; i < _groups.Count; i++)
        {
            MarkerGroup group = _groups[i];
            float x = group.center - group.width * 0.5f;

            for (int j = group.first; j < group.first + group.count; j++)
            {
                MarkerStyle style = GetStyle(_markers[j].type);
                Image image = GetMarkerImage(j);
                image.sprite = style.icon;
                image.rectTransform.anchoredPosition = new Vector2(x + style.halfWidth, style.offsetY);
                image.gameObject.SetActive(true);
                x += style.halfWidth * 2.0f + _markerGap;
            }
        }

        for (int i = _markers.Count; i < _markerImages.Count; i++)
        {
            _markerImages[i].gameObject.SetActive(false);
        }
    }

    // 번호에 맞는 아이콘. 모자라면 하나 더 만듦
    private Image GetMarkerImage(int index)
    {
        while (_markerImages.Count <= index)
        {
            _markerImages.Add(Instantiate(_markerTemplate, _markerRoot));
        }

        return _markerImages[index];
    }

    private MarkerStyle GetStyle(EMarkerType type)
    {
        switch (type)
        {
            case EMarkerType.Elite:
                return _eliteStyle;

            case EMarkerType.Boss:
                return _bossStyle;

            default:
                return _waveStyle;
        }
    }
}
