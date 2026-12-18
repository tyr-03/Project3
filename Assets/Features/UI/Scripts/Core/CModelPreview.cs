using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[3D 모델을 UI에 띄우는 원리]
전용 카메라가 생성 위치의 모델만 찍어 RenderTexture(그림 파일처럼 쓰는 텍스처)에 담고,
RawImage가 그 텍스처를 보여 준다. 메인 화면과 섞이지 않게 생성 위치는 맵에서 멀리 두고,
전용 카메라는 미리보기 레이어만 찍는다.

- RenderTexture는 Awake에서 이 부품마다 따로 만든다. → 가챠·장비 창이 동시에 떠도 서로 덮어쓰지 않는다.
- 배경은 알파 0 단색이라 RawImage 뒤의 UI가 비쳐 보인다. 전용 카메라의 Post Processing은 꺼 둔다. (켜면 배경이 검게 나올 수 있음)
- 모델이 없을 때는 카메라와 RawImage를 꺼서 찍는 비용을 없앤다.
TODO: [확인 · UI · 팀 공용 설정] 미리보기 레이어 이름 정하기
      예: "UIPreview" 레이어 추가 후 _previewLayer 대신 LayerMask.NameToLayer("UIPreview") 사용
      연결: 지금은 비어 있는 30번을 이름 없이 쓴다
*/
#endregion
/// <summary>
/// 3D 모델을 전용 카메라로 찍어 RawImage에 보여 주는 부품 (가챠, 장비 세팅 등)
/// 사용 방법
///  - 생성 위치, 전용 카메라, RawImage를 연결하고 Show(프리팹) / Hide()를 부른다. 생성 위치·카메라는 UIPreviewStage 프리팹을 씬에 두고 연결한다.
///  - 생성 위치는 맵에서 멀리 두고, 카메라는 그 위치를 바라보게 배치한다.
/// </summary>
public class CModelPreview : MonoBehaviour
{
    #region 인스펙터
    [Header("모델 생성 위치 / 전용 카메라 / 띄울 RawImage")]
    [SerializeField] private Transform _spawnPoint;
    [SerializeField] private Camera _previewCamera;
    [SerializeField] private RawImage _targetImage;

    [Header("텍스처 크기 (RawImage 크기와 비율을 맞춘다)")]
    [SerializeField] private Vector2Int _textureSize = new Vector2Int(512, 512);

    [Header("미리보기 레이어 번호 (메인 카메라와 나누는 용도)")]
    [SerializeField, Range(0, 31)] private int _previewLayer = 30;

    [Header("모델 회전값 (Y축)")]
    [SerializeField] private float _modelRotation = 180f;

    [Tooltip("초당 Y축으로 도는 각도. 0이면 돌지 않는다 (총기 진열처럼 천천히 돌릴 때)")]
    [SerializeField, Range(0f, 180f)] private float _spinSpeed = 0f;
    #endregion

    #region 내부 변수
    private GameObject _gunLighting;
    private RenderTexture _texture;
    private GameObject _currentModel;
    private GameObject _currentPrefab;   // 지금 띄운 모델의 원본 (같은 모델을 다시 만들지 않기 위해)
    #endregion

    #region 프로퍼티
    public bool IsShowing => _currentModel != null;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_spawnPoint == null || _previewCamera == null || _targetImage == null)
        {
            Debug.LogError("[ModelPreview] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _texture = new RenderTexture(_textureSize.x, _textureSize.y, 24, RenderTextureFormat.ARGB32);
        _texture.name = "ModelPreview_" + name;

        // 미리보기 레이어만, 투명 배경으로 텍스처에 찍기
        _previewCamera.targetTexture = _texture;
        _previewCamera.cullingMask = 1 << _previewLayer;
        _previewCamera.clearFlags = CameraClearFlags.SolidColor;
        _previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);

        _targetImage.texture = _texture;
        _targetImage.raycastTarget = false;

        SetVisible(false);
    }

    private void Update()
    {
        // 일시정지 화면에서도 돌도록 unscaledDeltaTime
        if (_currentModel != null && _spinSpeed > 0f)
        {
            _currentModel.transform.Rotate(0f, _spinSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        }
    }

    private void OnDestroy()
    {
        ClearModel();

        if (_gunLighting != null) Destroy(_gunLighting);

        if (_texture != null)
        {
            _texture.Release();
            Destroy(_texture);
            _texture = null;
        }
    }
    #endregion

    /// <summary>
    /// 프리팹을 생성 위치에 만들어 RawImage에 보여 준다. 이전 모델은 지운다.
    /// 이미 같은 프리팹을 띄우고 있으면 그대로 둔다. (화면을 다시 그릴 때마다 모델이 새로 생기지 않게)
    /// </summary>
    /// <param name="modelPrefab">보여 줄 모델 프리팹</param>
    public void Show(GameObject modelPrefab, bool isGun = false)
    {
        if (!enabled || modelPrefab == null)
        {
            return;
        }

        if (_currentModel != null && _currentPrefab == modelPrefab)
        {
            return;
        }

        ClearModel();

        _currentPrefab = modelPrefab;
        _currentModel = Instantiate(modelPrefab, _spawnPoint);
        _currentModel.transform.localPosition = Vector3.zero;
        _currentModel.transform.localRotation = Quaternion.Euler(0f, _modelRotation, 0f);

        SetLayerRecursively(_currentModel.transform, _previewLayer);
        if (isGun) FrameGun();
        SetVisible(true);
    }

    // 총기는 원본 크기가 달라도 같은 칸에 들어오도록 회전 반경과 높이를 기준으로 맞춘다.
    private void FrameGun()
    {
        Renderer[] parts = _currentModel.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) return;

        Bounds bounds = parts[0].bounds;
        foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);

        float distance = Vector3.Distance(_previewCamera.transform.position, _spawnPoint.position);
        float halfHeight = distance * Mathf.Tan(_previewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
        float radius = new Vector2(bounds.extents.x, bounds.extents.z).magnitude;
        if (radius > 0f && bounds.extents.y > 0f)
        {
            float scale = Mathf.Min(halfHeight * _previewCamera.aspect * 0.75f / radius,
                                    halfHeight * 0.65f / bounds.extents.y);
            _currentModel.transform.localScale *= scale;
            _currentModel.transform.position += (_spawnPoint.position - bounds.center) * scale;
        }

        SetGunLighting(true);
    }

    // 미리보기 카메라를 기준으로 배치해 모델만 회전하게 한다.
    private void SetGunLighting(bool visible)
    {
        if (visible && _gunLighting == null)
        {
            _gunLighting = new GameObject("GunPreviewLighting");
            _gunLighting.transform.SetParent(_previewCamera.transform, false);
            AddGunLight("Key", new Vector3(-0.85f, 1.05f, 0.65f), new Color(1f, .93f, .84f), 2.8f);
            AddGunLight("Fill", new Vector3(1.05f, 0.12f, 0.55f), new Color(.76f, .86f, 1f), 1.55f);
            AddGunLight("Rim", new Vector3(.35f, .75f, 2.85f), new Color(.78f, .88f, 1f), 3.1f);
        }
        if (_gunLighting != null) _gunLighting.SetActive(visible);
    }

    private void AddGunLight(string lightName, Vector3 position, Color color, float intensity)
    {
        var lamp = new GameObject(lightName).AddComponent<Light>();
        lamp.transform.SetParent(_gunLighting.transform, false);
        lamp.transform.localPosition = position;
        lamp.type = LightType.Point;
        lamp.shadows = LightShadows.None;
        lamp.cullingMask = 1 << _previewLayer;
        lamp.range = 3.5f;
        lamp.color = color;
        lamp.intensity = intensity;
    }

    /// <summary>모델을 지우고 RawImage와 카메라를 끈다.</summary>
    public void Hide()
    {
        ClearModel();
        SetVisible(false);
    }

    private void ClearModel()
    {
        if (_currentModel != null)
        {
            Destroy(_currentModel);
            _currentModel = null;
        }

        SetGunLighting(false);
        _currentPrefab = null;
    }

    private void SetVisible(bool isVisible)
    {
        _previewCamera.enabled = isVisible;
        _targetImage.enabled = isVisible;
    }

    /// <summary>
    /// 자식까지 모두 같은 레이어로 바꾼다. (전용 카메라에만 찍히게)
    /// </summary>
    private static void SetLayerRecursively(Transform root, int layer)
    {
        Transform[] all = root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < all.Length; i++)
        {
            all[i].gameObject.layer = layer;
        }
    }
}
