using System;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

/// <summary>
/// 알파 강화 벌집의 육각형 칸 하나 (아이콘, 이름, 지금 값). 고르기와 누르기를 알린다.
/// 사용 방법
///  - 벌집 칸 오브젝트에 붙이고 _stat에 이 칸의 능력치를 정한다. 알파 강화 파트(CAlphaUpgradePart)가 Draw를 부르고 이벤트를 받는다.
///  - 칸 사이의 이동은 Button의 Navigation(Explicit)으로 정한다. 색과 테두리는 같이 붙은 CUICellView가 맡는다.
/// </summary>
[RequireComponent(typeof(Button), typeof(CUICellView))]
public class CAlphaStatCell : MonoBehaviour, ISelectHandler
{
    #region 인스펙터
    [SerializeField] private StatType _stat;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _valueLabel;
    [Tooltip("최대 레벨일 때 값 옆에 켜는 글자")]
    [SerializeField] private GameObject _maxMark;
    #endregion

    #region 내부 변수
    private CancellationTokenSource _upgradedCts;   // 금색 표시를 중간에 끊는 토큰 (다시 강화하거나 꺼질 때)
    #endregion

    #region 프로퍼티
    public StatType Stat => _stat;
    #endregion

    #region 이벤트
    // 커서가 이 칸에 왔을 때
    public event Action<CAlphaStatCell> OnSelected;
    public event Action<CAlphaStatCell> OnClicked;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_icon == null || _nameLabel == null || _valueLabel == null || _maxMark == null)
        {
            Debug.LogError("[AlphaStatCell] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        GetComponent<Button>().onClick.AddListener(OnClickCell);
    }

    private void OnDisable()
    {
        CancelUpgraded();
        _valueLabel.color = CUIColors.Get(EUIColor.Text);
    }
    #endregion

    /// <summary>
    /// 칸을 채운다.
    /// </summary>
    /// <param name="canUpgrade">지금 강화할 수 있는지. 아니면 어둡게 하고 커서가 와도 테두리만 켠다</param>
    public void Draw(string statName, string value, Sprite icon, bool isMax, bool canUpgrade)
    {
        CUICellView cell = GetComponent<CUICellView>();
        _nameLabel.text = statName;
        _valueLabel.text = value;
        _icon.sprite = icon;
        _maxMark.SetActive(isMax);
        cell.SetBlocked(!canUpgrade);
        cell.SetDimmed(!canUpgrade);
    }

    /// <summary>
    /// 강화 창이 열려 커서가 떠나도 고른 칸으로 보이게 한다.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        GetComponent<CUICellView>().SetSelected(isSelected);
    }

    /// <summary>
    /// 강화한 직후 값을 잠깐 금색으로 보여 준다.
    /// </summary>
    public void ShowUpgraded(float seconds)
    {
        CancelUpgraded();
        _upgradedCts = new CancellationTokenSource();
        ShowUpgradedAsync(seconds, _upgradedCts.Token, this.GetCancellationTokenOnDestroy()).Forget();
    }

    private async UniTask ShowUpgradedAsync(float seconds, CancellationToken localToken, CancellationToken destroyToken)
    {
        using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(localToken, destroyToken);

        _valueLabel.color = CUIColors.Get(EUIColor.Highlight);
        // 게임이 멈춰 있어도 흐르는 시간으로 기다림
        await UniTask.Delay(TimeSpan.FromSeconds(seconds), ignoreTimeScale: true, cancellationToken: linkedCts.Token);
        _valueLabel.color = CUIColors.Get(EUIColor.Text);
    }

    private void CancelUpgraded()
    {
        if (_upgradedCts == null)
        {
            return;
        }

        _upgradedCts.Cancel();
        _upgradedCts.Dispose();
        _upgradedCts = null;
    }

    public void OnSelect(BaseEventData eventData)
    {
        OnSelected?.Invoke(this);
    }

    private void OnClickCell()
    {
        OnClicked?.Invoke(this);
    }
}
