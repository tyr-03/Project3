using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[왼쪽 상세]
강화와 알파 장비 화면의 왼쪽을 그린다. 두 화면이 같은 틀을 쓰므로 공통 화면(CCampManageScreen)이 하나만 갖고 파트가 빌려 쓴다.
- 동료: 전신 그림 위에 능력치 그래프
- 총기: 돌아가는 3D 모델과 왼쪽 아래의 능력치 그래프. 모델이 보일 때만 뒤에 옅은 빛을 깐다. 모델이 없는 총기는 그림으로 대신한다.
- 정보 칸: 등급, 이름, 성급. 그 아래의 레벨과 버튼은 파트가 갖는다.
*/
#endregion
/// <summary>
/// 고른 동료나 총기의 그림, 능력치 그래프, 이름, 성급
/// 사용 방법
///  - UICampManage 프리팹의 Detail에 있다. 파트가 Screen.Detail로 받아 Draw와 Graph를 쓴다.
/// </summary>
public class CItemDetailView : MonoBehaviour
{
    #region 인스펙터
    [Header("그림")]
    [SerializeField] private Image _portrait;
    [Tooltip("3D 모델을 띄울 미리보기 (없으면 그림만 보여 준다)")]
    [SerializeField] private CModelPreview _modelPreview;
    [Tooltip("3D 모델이 보이는 그림")]
    [SerializeField] private RawImage _modelPicture;
    [Tooltip("3D 모델 뒤에 깔아 윤곽을 살리는 빛. 밝기는 이 그림의 불투명도로 조절한다")]
    [SerializeField] private Image _modelBackLight;
    [Tooltip("권총 모델의 크기 비율. 길이가 짧아 칸에 맞추면 다른 총보다 커 보이므로 줄인다")]
    [SerializeField, Range(0.1f, 1f)] private float _pistolScale = 0.68f;
    [Tooltip("그림 위에 버튼을 띄울 때 그림의 밝기")]
    [SerializeField, Range(0f, 1f)] private float _dimmedBrightness = 0.45f;

    [Header("능력치 그래프")]
    [SerializeField] private CStatGraphView _companionGraph;
    [SerializeField] private CStatGraphView _gunGraph;

    [Header("정보 칸")]
    [SerializeField] private GameObject _infoPanel;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private CStarView _starView;
    #endregion

    #region 내부 변수
    private bool _isGun;
    #endregion

    #region 프로퍼티
    // 지금 대상에 맞는 그래프
    public CStatGraphView Graph => _isGun ? _gunGraph : _companionGraph;
    #endregion

    /// <summary>
    /// 대상을 그린다. null이면 모두 비운다.
    /// </summary>
    /// <param name="entry">그릴 동료나 총기</param>
    /// <param name="nextStar">돌파 뒤 성급. 돌파를 보여 주지 않으면 지금 성급</param>
    public void Draw(CUpgradeEntry entry, int nextStar)
    {
        bool hasEntry = entry != null;
        _isGun = hasEntry && entry.gunType.HasValue;
        _infoPanel.SetActive(hasEntry);
        _companionGraph.gameObject.SetActive(hasEntry && !_isGun);
        _gunGraph.gameObject.SetActive(hasEntry && _isGun);
        DrawPicture(entry);

        if (!hasEntry)
        {
            return;
        }

        _gradeLabel.text = entry.grade.ToString();
        _gradeLabel.color = CGradeColors.Get(entry.grade);
        _nameLabel.text = entry.displayName;
        _starView.Draw(entry.star, nextStar);
    }

    /// <summary>
    /// 그림 위에 버튼을 띄우는 동안 그림을 어둡게 할지 정한다.
    /// </summary>
    public void SetPictureDimmed(bool isDimmed)
    {
        float brightness = isDimmed ? _dimmedBrightness : 1f;
        Color color = new Color(brightness, brightness, brightness, 1f);
        _portrait.color = color;
        _modelPicture.color = color;
        color.a = _modelBackLight.color.a;
        _modelBackLight.color = color;
    }

    /// <summary>
    /// 3D 모델을 치운다. 상세를 쓰지 않는 파트로 넘어가거나 화면을 닫을 때 부른다. (전용 카메라가 계속 찍지 않게)
    /// </summary>
    public void HideModel()
    {
        _modelBackLight.enabled = false;

        if (_modelPreview != null && _modelPreview.IsShowing)
        {
            _modelPreview.Hide();
        }
    }

    // 모델이 있고 미리보기를 쓸 수 있으면 3D 모델, 아니면 그림
    private void DrawPicture(CUpgradeEntry entry)
    {
        bool canShowModel = entry != null && entry.previewModel != null && _modelPreview != null && _modelPreview.isActiveAndEnabled;

        if (canShowModel)
        {
            float gunScale = entry.gunType == GunType.Pistol ? _pistolScale : 1f;
            _modelPreview.Show(entry.previewModel, _isGun, entry.combatPrefab, gunScale);
            _modelBackLight.enabled = true;
            _portrait.enabled = false;
            return;
        }

        HideModel();
        _portrait.enabled = entry != null && entry.portrait != null;
        _portrait.sprite = entry != null ? entry.portrait : null;
    }
}
