using System;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[3D 모델을 UI에 띄우는 원리]
전용 카메라가 생성 위치의 모델만 찍어 RenderTexture(그림 파일처럼 쓰는 텍스처)에 담고,
RawImage가 그 텍스처를 보여 준다. 메인 화면과 섞이지 않게 생성 위치는 맵에서 멀리 두고,
전용 카메라는 미리보기 레이어만 찍는다.

- RenderTexture는 Awake에서 이 부품마다 따로 만든다. → 가챠, 장비 창이 동시에 떠도 서로 덮어쓰지 않는다.
- 배경은 알파 0 단색이라 RawImage 뒤의 UI가 비쳐 보인다. 전용 카메라의 Post Processing은 꺼 둔다. (켜면 배경이 검게 나올 수 있음)
- 모델이 없을 때는 카메라와 RawImage를 꺼서 찍는 비용을 없앤다.
- 끌어 돌리기: RawImage에 CModelPreviewDrag를 붙이면 마우스 왼쪽으로 좌우로 끌어 모델을 Y축으로 돌린다.
  끄는 동안은 자동 회전(_spinSpeed)을 멈추고, 놓으면 그 방향에서 다시 돈다.
- ↺ 버튼을 누르면 처음 방향으로 되돌리고 자동 회전을 멈춘다. 멈춘 동안 버튼은 눌린 모습이다.
  한 번 더 누르거나 다른 모델을 띄우면 다시 돈다.
  _dragSpeed가 0이면 RawImage가 마우스를 받지 않는다. (뒤의 UI를 가리지 않게)
- 미리보기 레이어는 30번 UIPreview다. (Tags and Layers) 다른 오브젝트를 이 레이어에 두지 않는다.
*/
#endregion
/// <summary>
/// 3D 모델을 전용 카메라로 찍어 RawImage에 보여 주는 부품 (가챠, 장비 세팅 등)
/// 사용 방법
///  - 생성 위치, 전용 카메라, RawImage를 연결하고 Show(프리팹) / Hide()를 부른다. 생성 위치, 카메라는 UIPreviewStage 프리팹을 씬에 두고 연결한다.
///  - 생성 위치는 맵에서 멀리 두고, 카메라는 그 위치를 바라보게 배치한다.
/// </summary>
public class CModelPreview : MonoBehaviour
{
    #region 상수
    // 전투 총 프리팹에서 총 모델이 모여 있는 곳
    private const string CombatModelRootPath = "Geo";
    #endregion

    // 총기를 비추는 조명 하나. 위치는 미리보기 카메라 기준
    [Serializable]
    private class GunLight
    {
        public string name;
        public Vector3 position;
        public Color color;
        public float intensity;
    }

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

    [Tooltip("끌어 돌릴 때 마우스 1픽셀당 도는 각도. 0이면 끌어 돌리지 않는다 (RawImage에 CModelPreviewDrag 필요)")]
    [SerializeField, Range(0f, 2f)] private float _dragSpeed = 0.4f;

    [Tooltip("모델을 처음 방향으로 되돌려 멈추고, 다시 누르면 돌리는 ↺ 버튼 (없어도 됨, 모델이 보일 때만 켬)")]
    [SerializeField] private Button _resetButton;

    [Header("총기 미리보기")]
    [Tooltip("총기가 칸에서 차지하는 비율 (가로 / 세로)")]
    [SerializeField, Range(0f, 1f)] private float _gunFillWidth = 0.75f;
    [SerializeField, Range(0f, 1f)] private float _gunFillHeight = 0.65f;
    [SerializeField] private float _gunLightRange = 3.5f;
    [SerializeField] private GunLight[] _gunLights =
    {
        new GunLight { name = "Key", position = new Vector3(-0.85f, 1.05f, 0.65f), color = new Color(1f, 0.93f, 0.84f), intensity = 2.8f },
        new GunLight { name = "Fill", position = new Vector3(1.05f, 0.12f, 0.55f), color = new Color(0.76f, 0.86f, 1f), intensity = 1.55f },
        new GunLight { name = "Rim", position = new Vector3(0.35f, 0.75f, 2.85f), color = new Color(0.78f, 0.88f, 1f), intensity = 3.1f }
    };
    #endregion

    #region 내부 변수
    private GameObject _gunLighting;
    private RenderTexture _texture;
    private GameObject _currentModel;
    private GameObject _currentPrefab;   // 지금 띄운 모델의 원본 (같은 모델을 다시 만들지 않기 위해)
    private GameObject _currentCombatPrefab;    // 지금 띄운 총기의 재질을 가져온 전투 프리팹
    private bool _isDragging;            // 끌어 돌리는 중이면 자동 회전을 멈춘다
    private bool _isSpinStopped;         // ↺로 멈춘 상태. 다시 누르면 풀린다
    private CUICellView _resetCell;      // ↺ 버튼의 눌린 모습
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
        // 끌어 돌리기를 쓸 때만 마우스를 받는다
        _targetImage.raycastTarget = _dragSpeed > 0f;

        if (_resetButton != null)
        {
            _resetButton.onClick.AddListener(OnClickReset);
            _resetCell = _resetButton.GetComponent<CUICellView>();
        }

        SetVisible(false);
    }

    private void Update()
    {
        // 일시정지 화면에서도 돌도록 unscaledDeltaTime
        if (_currentModel != null && _spinSpeed > 0f && !_isDragging && !_isSpinStopped)
        {
            _currentModel.transform.Rotate(0f, _spinSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        }
    }

    private void OnDestroy()
    {
        ClearModel();

        if (_gunLighting != null)
        {
            Destroy(_gunLighting);
        }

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
    /// <param name="isGun">총기면 true. 크기를 칸에 맞추고 총기 조명을 켠다</param>
    /// <param name="combatPrefab">등급별 재질을 가져올 전투 총 프리팹. 없으면 모델의 재질을 그대로 쓴다</param>
    /// <param name="gunScale">칸에 맞춘 총기 크기에 곱하는 값. 짧은 총이 너무 커 보이지 않게 줄일 때 쓴다</param>
    public void Show(GameObject modelPrefab, bool isGun = false, GameObject combatPrefab = null, float gunScale = 1f)
    {
        if (!enabled || modelPrefab == null)
        {
            return;
        }

        // 총기는 등급이 달라도 모델 프리팹이 같으므로 재질을 가져올 프리팹까지 비교한다
        if (_currentModel != null && _currentPrefab == modelPrefab && _currentCombatPrefab == combatPrefab)
        {
            return;
        }

        ClearModel();

        _currentPrefab = modelPrefab;
        _currentCombatPrefab = combatPrefab;
        _currentModel = Instantiate(modelPrefab, _spawnPoint);
        _currentModel.transform.localPosition = Vector3.zero;
        _currentModel.transform.localRotation = Quaternion.Euler(0f, _modelRotation, 0f);

        SetLayerRecursively(_currentModel.transform, _previewLayer);

        if (combatPrefab != null)
        {
            CopyGunMaterials(combatPrefab.transform);
        }

        if (isGun)
        {
            FrameGun(gunScale);
        }

        SetVisible(true);
    }

    // 전투 총 프리팹에서 켜져 있는 총의 재질을 이름이 같은 부품에 입힌다. (전투의 CPlayerWeaponView와 같은 방식)
    private void CopyGunMaterials(Transform combatGun)
    {
        Transform modelRoot = combatGun.Find(CombatModelRootPath);

        if (modelRoot == null)
        {
            return;
        }

        foreach (Transform gun in modelRoot)
        {
            // 프리팹에는 모든 총이 들어 있고 그 프리팹의 총만 켜져 있다
            if (!gun.gameObject.activeSelf)
            {
                continue;
            }

            foreach (Transform sourcePart in gun)
            {
                Transform targetPart = _currentModel.transform.Find(sourcePart.name);

                if (targetPart != null
                    && sourcePart.TryGetComponent(out Renderer sourceRenderer)
                    && targetPart.TryGetComponent(out Renderer targetRenderer))
                {
                    targetRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
                }
            }
        }
    }

    // 총기는 원본 크기가 달라도 같은 칸에 들어오도록 회전 반경과 높이를 기준으로 맞춘다.
    private void FrameGun(float gunScale)
    {
        Renderer[] parts = _currentModel.GetComponentsInChildren<Renderer>();

        if (parts.Length == 0)
        {
            return;
        }

        Bounds bounds = parts[0].bounds;

        foreach (Renderer part in parts)
        {
            bounds.Encapsulate(part.bounds);
        }

        float distance = Vector3.Distance(_previewCamera.transform.position, _spawnPoint.position);
        float halfHeight = distance * Mathf.Tan(_previewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
        float radius = new Vector2(bounds.extents.x, bounds.extents.z).magnitude;
        if (radius > 0f && bounds.extents.y > 0f)
        {
            float scale = Mathf.Min(halfHeight * _previewCamera.aspect * _gunFillWidth / radius,
                                    halfHeight * _gunFillHeight / bounds.extents.y) * gunScale;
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

            foreach (GunLight gunLight in _gunLights)
            {
                AddGunLight(gunLight);
            }
        }

        if (_gunLighting != null)
        {
            _gunLighting.SetActive(visible);
        }
    }

    private void AddGunLight(GunLight gunLight)
    {
        Light lamp = new GameObject(gunLight.name).AddComponent<Light>();
        lamp.transform.SetParent(_gunLighting.transform, false);
        lamp.transform.localPosition = gunLight.position;
        lamp.type = LightType.Point;
        lamp.shadows = LightShadows.None;
        lamp.cullingMask = 1 << _previewLayer;
        lamp.range = _gunLightRange;
        lamp.color = gunLight.color;
        lamp.intensity = gunLight.intensity;
    }

    /// <summary>
    /// 지금 띄운 모델을 처음 방향으로 되돌리고 자동 회전을 멈춘다. (그림 칸의 ↺ 버튼)
    /// </summary>
    public void ResetRotation()
    {
        if (_currentModel != null)
        {
            _currentModel.transform.localRotation = Quaternion.Euler(0f, _modelRotation, 0f);
            _isSpinStopped = true;
            RefreshResetButton();
        }
    }

    /// <summary>끌기를 시작하거나 끝낸다. 끄는 동안은 자동 회전을 멈춘다. (CModelPreviewDrag가 부름)</summary>
    public void SetDragging(bool isDragging)
    {
        _isDragging = isDragging;
    }

    /// <summary>마우스가 좌우로 움직인 픽셀만큼 모델을 Y축으로 돌린다. (CModelPreviewDrag가 부름)</summary>
    public void RotateByDrag(float deltaX)
    {
        if (_currentModel != null && _dragSpeed > 0f)
        {
            // 오른쪽으로 끌면 모델 앞면이 오른쪽으로 돌아가게
            _currentModel.transform.Rotate(0f, -deltaX * _dragSpeed, 0f, Space.World);
        }
    }

    // ↺ 버튼: 처음 방향으로 되돌려 멈추고, 이미 멈췄으면 다시 돌린다
    private void OnClickReset()
    {
        if (_isSpinStopped)
        {
            _isSpinStopped = false;
            RefreshResetButton();
            return;
        }

        ResetRotation();
    }

    // 멈춘 동안 ↺ 버튼을 눌린 모습으로 둔다
    private void RefreshResetButton()
    {
        if (_resetCell != null)
        {
            _resetCell.SetSelected(_isSpinStopped);
        }
    }

    /// <summary>모델을 지우고 RawImage와 카메라를 끈다.</summary>
    public void Hide()
    {
        ClearModel();
        SetVisible(false);
    }

    private void ClearModel()
    {
        _isDragging = false;
        _isSpinStopped = false;

        if (_currentModel != null)
        {
            Destroy(_currentModel);
            _currentModel = null;
        }

        SetGunLighting(false);
        _currentPrefab = null;
        _currentCombatPrefab = null;
    }

    private void SetVisible(bool isVisible)
    {
        _previewCamera.enabled = isVisible;
        _targetImage.enabled = isVisible;

        if (_resetButton != null)
        {
            _resetButton.gameObject.SetActive(isVisible);
            RefreshResetButton();
        }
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
