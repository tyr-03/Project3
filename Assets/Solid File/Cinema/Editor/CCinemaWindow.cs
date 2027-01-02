using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// 전투 씬을 격리해서 렌더링한다. 원본 씬의 시간과 플레이 상태는 사용하지 않는다.
public sealed class CCinemaWindow : EditorWindow
{
    private int _first = 0;
    private int _last = 565;
    private int _frame = 154;
    private float _light = 1f;
    private string _directory;
    private CCinemaCapture _capture;
    private int _next;
    private int _end;

    [MenuItem("Genesis Lab/Cinema/Shot Desk")]
    private static void Open()
    {
        GetWindow<CCinemaWindow>("Shot Desk");
    }

    private void OnEnable()
    {
        _directory = Path.GetFullPath("Captures/Cinema06");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Stage   /   1920 × 1080   /   60 fps", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("접근 0 / 발 102 / 얼굴 154 / 무리 258 / 추월 360 / 공격 456", MessageType.Info);
        using (new EditorGUI.DisabledScope(_capture != null))
        {
            _frame = EditorGUILayout.IntSlider("확인 프레임", _frame, 0, 565);
            _first = EditorGUILayout.IntSlider("시작", _first, 0, 565);
            _last = EditorGUILayout.IntSlider("끝 포함", _last, _first, 565);
            _light = EditorGUILayout.Slider("연출 조명", _light, 0.1f, 2f);
            if (GUILayout.Button(_directory))
            {
                string folder = EditorUtility.OpenFolderPanel("촬영 위치", _directory, "");
                if (!string.IsNullOrEmpty(folder)) _directory = folder;
            }
            if (GUILayout.Button("한 장 확인")) Begin(Path.Combine(_directory,"Preview"), _frame, _frame, _light);
            if (GUILayout.Button("범위 촬영")) Begin(_directory, _first, _last, _light);
        }
        if (_capture == null) return;
        EditorGUILayout.LabelField(string.Format("촬영 중  {0}", _next));
        if (GUILayout.Button("중지")) OnDisable();
    }

    public static void Record(string folder, int first, int last)
    {
        GetWindow<CCinemaWindow>("Shot Desk").Begin(folder, first, last, 1f);
    }

    private void Begin(string folder, int first, int last, float light)
    {
        if (_capture != null || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("촬영 중이거나 에디터가 준비되지 않았습니다.");
        if (first < 0 || last > 565 || first > last) throw new ArgumentOutOfRangeException();
        _next = first;
        _end = last;
        _capture = new CCinemaCapture(folder, 1920, light);
        EditorApplication.update += Tick;
    }

    private void Tick()
    {
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                OnDisable();
                return;
            }
            for(int i=0;i<4&&_next<=_end;i++)_capture.Draw(_next++);
            if (_next > _end) OnDisable();
            Repaint();
        }
        catch
        {
            OnDisable();
            throw;
        }
    }

    private void OnDisable()
    {
        EditorApplication.update -= Tick;
        _capture?.Dispose();
        _capture = null;
    }
}

public sealed partial class CCinemaCapture : IDisposable
{
    private sealed class Actor
    {
        public Animator animator;
        public AnimationClip clip;
        public Transform root;
        public Mesh surface;
        public Transform display;

        public void Freeze()
        {
            // 편집기 갱신 주기에 관계없이 이 프레임의 변형 메시를 두 패스에 공용으로 사용한다.
            skin.BakeMesh(surface);
            display.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
        }
        public Vector3 origin;
        public float phase;
        public SkinnedMeshRenderer skin;
        public bool runner;
        public float speed;
        public float rate;
        public AnimationClip strike;
        private Transform[] _joints;
        private Quaternion[] _turns;
        private Vector3[] _positions;
        private const int Plant = 548;

        public void Prepare()
        {
            skin = root.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name != "DistanceMesh");
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                renderer.updateWhenOffscreen = true;
            foreach (var group in root.GetComponentsInChildren<LODGroup>()) group.ForceLOD(0);
            if (!strike) return;
            _joints = root.GetComponentsInChildren<Transform>().Where(t => t.name.Contains("mixamorig")).ToArray();
            _turns = new Quaternion[_joints.Length];
            _positions = new Vector3[_joints.Length];
        }

        public void Sample(int f)
        {
            float clock = f / 60f;
            float u = Mathf.Repeat(phase + clock * rate, clip.length);
            clip.SampleAnimation(animator.gameObject, u);
            float travel = (f - 359) / 60f;
            if (strike && f > Plant - 10)
            {
                // 원본 달리기의 마지막 디딤에서 공격 클립으로 전환한다.
                for (int j = 0; j < _joints.Length; j++)
                {
                    _turns[j] = _joints[j].localRotation;
                    _positions[j] = _joints[j].localPosition;
                }
                float progress = Mathf.Clamp01((f - Plant + 10) / 10f);
                float blend = Mathf.SmoothStep(0, 1, progress);
                strike.SampleAnimation(animator.gameObject, Mathf.Max(0, (f - Plant) / 60f));
                for (int j = 0; j < _joints.Length; j++)
                {
                    var t = _joints[j];
                    t.localRotation = Quaternion.Slerp(_turns[j], t.localRotation, blend);
                    t.localPosition = Vector3.Lerp(_positions[j], t.localPosition, blend);
                }
                travel = (Plant - 10 - 359 + 10 * progress * (1f - .5f * progress)) / 60f;
            }
            root.SetPositionAndRotation(origin + Vector3.right * (speed * travel), Quaternion.Euler(0,90,0));
        }

        // BakeMesh 기본 출력은 스케일이 반영되어 있으므로 월드 회전과 위치만 더한다.
        public void Ground(Mesh mesh, System.Collections.Generic.List<Vector3> points)
        {
            if (runner && (!strike || root.position.x < 3.98f)) return;
            skin.BakeMesh(mesh);
            mesh.GetVertices(points);
            Vector3 up = Quaternion.Inverse(skin.transform.rotation) * Vector3.up;
            float bottom = float.MaxValue;
            foreach (var v in points) bottom = Mathf.Min(bottom, Vector3.Dot(v, up));
            float offset = -.193f - skin.transform.position.y - bottom;
            root.position += Vector3.up * Mathf.Clamp(offset, -.08f, .025f);
        }

    }

    private readonly System.Collections.Generic.Dictionary<Material,Material> _copies = new System.Collections.Generic.Dictionary<Material,Material>();

    private Material Dim(Material source)
    {
        if (!source) return null;
        if (_copies.TryGetValue(source, out Material copy)) return copy;
        copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
        foreach (var property in new[] { "_BaseColor", "_Color", "_EmissionColor" })
        {
            if (!copy.HasProperty(property)) continue;
            var color = copy.GetColor(property);
            copy.SetColor(property, new Color(color.r * .425f, color.g * .436f, color.b * .45f, color.a));
        }
        _copies.Add(source, copy);
        return copy;
    }

    private readonly string _directory;
    private readonly Scene _scene;
    private readonly Camera _camera;
    private readonly RenderTexture _target;
    private readonly Texture2D _pixels;
    private readonly Actor[] _actors;
    private readonly Light _key;
    private readonly float _power;
    private readonly Material _contact;
    private readonly System.Collections.Generic.List<(Transform panel, Vector3 start)> _doors = new();
    private readonly Material _depth;
    private readonly Mesh _sample;
    private readonly System.Collections.Generic.List<Vector3> _points = new();
    private readonly System.Collections.Generic.List<(Renderer item, Material[] normal, Material[] depth)> _passes = new();
    private readonly System.Collections.Generic.List<(Transform foot, Transform patch)> _shadows = new();

    public CCinemaCapture(string directory, int width, float power, bool camp=false)
    {
        _directory = Path.GetFullPath(directory);
        if (_directory.StartsWith(Application.dataPath, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Assets 외부에 저장하세요.");
        Directory.CreateDirectory(_directory);
        _power = power; _camp=camp;
        var method = typeof(EditorSceneManager).GetMethod("OpenPreviewScene",
            BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(string) }, null);
        if (method == null) throw new NotSupportedException("Unity 2022.3 preview API required");
        _scene = (Scene)method.Invoke(null, new object[] { camp?"Assets/Scenes/Camp.unity":"Assets/Scenes/Stage.unity" });
        try
        {
            foreach (var root in _scene.GetRootGameObjects())
            {
                if (root.name == "Door")
                {
                    foreach (Transform panel in root.transform)
                        if (panel.position.x < -13) _doors.Add((panel, panel.position));
                }
                if (root.name == "Cable" || root.name == "Player") { root.SetActive(false); continue; }
                if(camp) {foreach(var listener in root.GetComponentsInChildren<AudioListener>())listener.enabled=false;continue;}
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                    r.sharedMaterials = r.sharedMaterials.Select(Dim).ToArray();
                foreach (var l in root.GetComponentsInChildren<Light>()) l.intensity *= .14f;
                foreach (var listener in root.GetComponentsInChildren<AudioListener>()) listener.enabled = false;
            }
            _sample = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            _camera = Create<Camera>();
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _camera.scene = _scene;
            _camera.nearClipPlane = .05f;
            _camera.farClipPlane = 60;
            _target = RenderTexture.GetTemporary(width, width * 9 / 16, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 1);
            _pixels = new Texture2D(width, _target.height, TextureFormat.RGB24, false);
            _camera.targetTexture = _target;
            _contact = new Material(Shader.Find("Hidden/GenesisLab/CinemaContact")) { hideFlags = HideFlags.HideAndDontSave };
            if(camp){Cast();return;}
            _actors = new[]
            {
                Spawn("Male", .58f, -1.84f, .52f, 1.418f, .96f),
                Spawn("Runner", .31f, -7.55f, 1.43f, 3.94f, .89f, true),
                Spawn("Runner", .14f, -9.32f, -.52f, 3.92f, .88f),
                Spawn("Male", .23f, -5.17f, .45f, 1.377f, .93f),
                Spawn("Male", .79f, -4.25f, -1.18f, 1.434f, .97f),
                Spawn("Runner", .55f, -11.44f, 2.16f, 3.89f, .88f)
            };
            Dress();
            _depth = new Material(Shader.Find("Hidden/GenesisLab/CinemaDepth")) { hideFlags = HideFlags.HideAndDontSave };
            foreach (var obj in _scene.GetRootGameObjects())
            foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var materials = r.sharedMaterials;
                if (materials.Length == 0 || materials[0] == _contact) continue;
                _passes.Add((r, materials, Enumerable.Repeat(_depth, materials.Length).ToArray()));
            }
            Lamp(new Vector3(-9, 2.4f, -.45f), new Color(1,.33f,.095f), 1.65f);
            Lamp(new Vector3(-5.8f, 1.68f, 1.85f), new Color(.57f,.74f,1), 3.1f);
            Lamp(new Vector3(-1.3f, 1.3f, -1.5f), new Color(1,.39f,.12f), 2.2f);
            _key = Lamp(new Vector3(-4, 2.8f, -.7f), new Color(1,.88f,.74f), 4);
            _key.type = LightType.Spot;
            _key.spotAngle = 72;
            _key.shadows = LightShadows.Soft;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private T Create<T>() where T : Component
    {
        var obj = new GameObject("Cinema_" + typeof(T).Name);
        SceneManager.MoveGameObjectToScene(obj, _scene);
        return obj.AddComponent<T>();
    }

    private Light Lamp(Vector3 point, Color color, float intensity)
    {
        var lamp = Create<Light>();
        lamp.transform.position = point;
        lamp.type = LightType.Point;
        lamp.range = 6;
        lamp.color = color;
        lamp.intensity = intensity * _power;
        return lamp;
    }

    private Actor Spawn
    (
        string type, float phase, float x, float z, float speed, float rate, bool attack = false
    )
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            string.Format("Assets/Features/Enemy/Art/Enemy_{0}.prefab", type));
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
        obj.SetActive(true);
        foreach (var t in obj.GetComponentsInChildren<Transform>(true))
            if (t.name.Contains("Bar") || t.name.Contains("Canvas") || t.name.Contains("TargetMark"))
                t.gameObject.SetActive(false);
        foreach (var foot in obj.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith("Foot")))
        {
            var patch = Create<MeshRenderer>();
            patch.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            patch.sharedMaterial = _contact;
            patch.transform.rotation = Quaternion.Euler(90,0,0);
            _shadows.Add((foot,patch.transform));
        }
        var animator = obj.GetComponentInChildren<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.fireEvents = false;
        animator.Rebind();
        string motion = type == "Male" ? "Walking" : type=="Runner"?"Running":"walking_2_inplace";
        var actor = new Actor
        {
            runner = type == "Runner", root = obj.transform, animator = animator, phase = phase, speed = speed, rate = rate,
            origin = new Vector3(x, type == "Runner" ? -.217f : -.19f, z),
            strike = attack ? animator.runtimeAnimatorController.animationClips.First(c => c.name == "Left_Hook_from_Guard") : null,
            clip = animator.runtimeAnimatorController.animationClips.First(c => c.name == motion)
        };
        actor.Prepare();
        foreach (var group in obj.GetComponentsInChildren<LODGroup>()) group.enabled = false;
        foreach (var skin in obj.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.enabled = false;
        var display = Create<MeshRenderer>();
        display.sharedMaterials = actor.skin.sharedMaterials;
        actor.surface = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        actor.surface.MarkDynamic();
        display.gameObject.AddComponent<MeshFilter>().sharedMesh = actor.surface;
        actor.display = display.transform;
        return actor;
    }

    private readonly System.Collections.Generic.List<Material> _props = new();
    private readonly System.Collections.Generic.List<Light> _alarms = new();
    private Material _red;
    private Material Finish(Color c, bool emit=false)
    {
        var m = new Material(Shader.Find(emit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
        m.SetColor("_BaseColor",c);
        _props.Add(m);
        return m;
    }
    private Transform Block(Vector3 p,Vector3 size, Material mat,float rot=0,string shape="Cube")
    {
        var r=Create<MeshRenderer>();
        r.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>(shape+".fbx");
        r.sharedMaterial=mat;
        r.transform.SetPositionAndRotation(p,Quaternion.Euler(0,rot,0));
        r.transform.localScale=size;
        return r.transform;
    }
    private void Dress()
    {
        var steel=Finish(new Color(.16f,.19f,.21f));
        var black=Finish(new Color(.04f,.052f,.055f));
        var plaster=Finish(new Color(.43f,.42f,.38f));
        var paper=Finish(new Color(.59f,.57f,.49f));
        _red=Finish(new Color(1,.2f,.07f),true);
        var cold=Finish(new Color(.76f,.92f,1f),true);
        // 촬영용 확장 복도. 원본 모듈 벽과 겹치는 문짝, 후면 칸막이까지 제거한다.
        foreach (var root in _scene.GetRootGameObjects())
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var b=r.bounds;
            if (b.center.x < -13.45f && b.size.x < .62f && b.size.y > .48f && Mathf.Abs(b.center.z)<5)
                r.gameObject.SetActive(false);
        }
        Block(new Vector3(-20,-.314f,0),new Vector3(19,.24f,7.2f),steel);
        Block(new Vector3(-20,3.32f,0),new Vector3(19,.23f,7.2f),black);
        Block(new Vector3(-29,1.5f,0),new Vector3(.25f,3.7f,7.4f),black);
        foreach(float sign in new[]{-1f,1f})
            Block(new Vector3(-20,1.5f,sign*3.53f),new Vector3(19,3.7f,.22f),steel);
        foreach(float x in new[]{-13.77f,-17.5f,-21.2f,-25.3f})
        {
            Block(new Vector3(x,2.94f,0),new Vector3(.48f,.51f,7.14f),black);
            foreach(float side in new[]{-1f,1f})
            {
                Block(new Vector3(x,1.37f,side*3.15f),new Vector3(.52f,3.2f,.68f),steel);
                Block(new Vector3(x+.28f,1.37f,side*2.92f),new Vector3(.06f,3.2f,.18f),black);
                Block(new Vector3(x+.33f,1.61f,side*2.91f),new Vector3(.05f,.65f,.051f),x==-13.77f?_red:cold);
            }
        }
        Lamp(new Vector3(-19.3f,2.65f,.25f),new Color(.22f,.48f,1),4.2f);
        Lamp(new Vector3(-16.8f,1.2f,-2.6f),new Color(1,.12f,.05f),2.1f);
        var rng=new System.Random(551);
        float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
        foreach(float x in new[]{-12.5f,-6.8f,-1.6f,3.65f})
        {
            foreach(float z in new[]{-3.38f,3.38f})
            {
                Block(new Vector3(x,1.53f,z),new Vector3(.22f,3.44f,.18f),steel);
                Block(new Vector3(x,1.46f,z*.966f),new Vector3(.084f,3.28f,.055f),black);
            }
            Block(new Vector3(x,3.13f,0),new Vector3(.24f,.18f,6.86f),steel);
            Block(new Vector3(x,3.015f,0),new Vector3(.13f,.084f,1.68f),black);
            Block(new Vector3(x,2.965f,0),new Vector3(.105f,.032f,1.61f),cold);
            var blue=Lamp(new Vector3(x,2.74f,.25f),new Color(.43f,.74f,1f),1.65f);
            blue.range=3.7f;
            float side=x< -10||x> -4? -1:1;
            Block(new Vector3(x,2.32f,side*3.16f),new Vector3(.44f,.24f,.16f),black);
            Block(new Vector3(x,2.32f,side*3.055f),new Vector3(.35f,.119f,.1f),_red);
            var alarm=Lamp(new Vector3(x,2.36f,side*2.84f),new Color(1,.075f,.018f),5);
            alarm.range=4.25f;_alarms.Add(alarm);
        }
        foreach(float z in new[]{-2.86f,-3.07f,2.97f})
        {
            Block(new Vector3(-4.7f,2.94f,z),new Vector3(.117f,10.45f,.117f),steel,0,"Cylinder").rotation=Quaternion.Euler(0,0,90);
        }
        foreach(float x in new[]{-10.4f,-4.2f,1.9f})
        {
            float side=x< -8?1:-1;
            var rail=Block(new Vector3(x,2.89f,side*2.51f),new Vector3(1.54f,.046f,.37f),black);
            rail.rotation=Quaternion.Euler(12,8,-18);
            for(int j=0;j<5;j++)
                Block(rail.position+rail.right*(j-2)*.305f-rail.up*.035f,new Vector3(.284f,.033f,.32f),steel).rotation=rail.rotation;
            for(int j=0;j<75;j++)
            {
                float w=R(.015f,.13f);
                float h=R(.006f,.035f);
                var chip=Block(new Vector3(x+R(-1.9f,1.9f),-.188f+h*.5f,side*R(1.84f,3.32f)),new Vector3(w,h,w*R(.19f,.76f)),j%3==0?steel:plaster,R(0,180));
                chip.Rotate(R(-9,9),0,R(-10,10));
            }
            for(int j=0;j<10;j++)
                Block(new Vector3(x+R(-1.72f,1.72f),-.181f+j*.0006f,side*R(.39f,2.77f)),new Vector3(.19f,.003f,.28f),j%4==0?steel:paper,R(0,180));
        }
        Lamp(new Vector3(-13.4f,1.6f,0),new Color(.38f,.64f,1),.85f);
    }
    private void Pulse(int f)
    {
        float k = .5f+.5f*Mathf.Cos(f*.0611f);
        k=k*k;
        foreach(var l in _alarms) l.intensity=(.48f+3.45f*k)*_power;
        _red.SetColor("_BaseColor",new Color(.57f+.43f*k,.045f+.26f*k,.012f+.09f*k));
    }

    private void Evaluate(int f)
    {
        if (f < 0 || f > 565) throw new ArgumentOutOfRangeException(nameof(f));
        Pulse(f);
        float open = Mathf.SmoothStep(0, 1, (f - 233) / 33f);
        foreach (var door in _doors) door.panel.position = door.start + Vector3.up * (open * 3.1f);
        for (int i = 0; i < _actors.Length; i++)
        {
            var actor = _actors[i];
            bool visible = actor.origin.x + actor.speed * (f - 359) / 60f > -27f;
            actor.root.gameObject.SetActive(visible);
            actor.display.gameObject.SetActive(visible);
            if (!visible) continue;
            _actors[i].Sample(f);
            actor.Ground(_sample, _points);
            actor.Freeze();
        }
        foreach (var (foot, patch) in _shadows)
        {
            float weight = Mathf.Clamp01(1f - (foot.position.y - .006f) * 4);
            patch.gameObject.SetActive(foot.gameObject.activeInHierarchy && weight > 0);
            patch.position = new Vector3(foot.position.x + .085f, -.182f, foot.position.z);
            patch.localScale = new Vector3(.77f,.37f,1f) * weight;
        }
        Vector3 body = _actors[0].root.position;
        body.y = -.19f;
        float focus = f < 360 ? 0 : 1;
        var subject = Vector3.Lerp(body, _actors[1].root.position, focus);
        _key.transform.position = subject + new Vector3(.85f, 2.45f, -1.52f);
        _key.transform.LookAt(subject + Vector3.up);
        _key.intensity = Mathf.Lerp(6.5f,3.1f,Mathf.SmoothStep(0,1,(f-260)/80f)) * _power;
        Vector3 eye, aim;
        if (f < 102)
        {
            float u = f / 102f;
            eye = new Vector3(-3.35f - 1.33f*u, .65f + .25f*u, 1.25f - .7f*u);
            aim = body + new Vector3(0, 1.02f, 0);
            _camera.fieldOfView = 32;
        }
        else if (f < 154)
        {
            float u = (f - 102) / 52f;
            eye = body + new Vector3(1.28f - .46f*u,.14f,1.05f - .16f*u);
            aim = body + new Vector3(.13f,.271f,0);
            _camera.fieldOfView = 40;
        }
        else if (f < 258)
        {
            float u = (f - 154) / 104f;
            eye = body + new Vector3(1.86f - .84f*u,1.16f + .32f*u,.43f - .71f*u);
            aim = body + new Vector3(.04f,1.545f + .095f*u,.09f*(1-u));
            _camera.fieldOfView = 34 - 4*u;
        }
        else if (f < 360)
        {
            float u = (f - 258) / 102f;
            eye = new Vector3(-1.08f + 2.18f*u,.65f + .86f*u,.7f - .18f*u);
            aim = body + new Vector3(0,1.06f + .124f*u,0);
            _camera.fieldOfView = 43 + 10.13f*u;
        }
        else if (f < 456)
        {
            float u = (f - 360) / 96f;
            Vector3 leader = _actors[1].root.position;
            eye = new Vector3(-5.17f + 5.92f*u,1.15f - .09f*u,2.7f);
            aim = new Vector3(leader.x + .12f, .85f, 1.24f);
            _camera.fieldOfView = 56;
        }
        else
        {
            float u = (f - 456) / 109f;
            eye = new Vector3(4.27f + 1.21f*u, 1.18f, 1.33f);
            aim = new Vector3(_actors[1].root.position.x, .94f + .23f*u, .96f + .415f*u);
            _camera.fieldOfView = 46 + 16*u;
        }
        _camera.transform.position = eye;
        _camera.transform.LookAt(aim);
    }

    public void Draw(int frame)
    {
        Evaluate(frame);
        var previous = RenderTexture.active;
        try
        {
            RenderTexture.active = _target;
            GL.Clear(true, true, Color.black);
            _camera.Render();
            RenderTexture.active = _target;
            _pixels.ReadPixels(new Rect(0,0,_target.width,_target.height),0,0,false);
            string path = Path.Combine(_directory, string.Format("Stage_{0:D4}.jpg", frame));
            File.WriteAllBytes(path, _pixels.EncodeToJPG(98));
            try
            {
                foreach (var p in _passes) p.item.sharedMaterials = p.depth;
                _camera.backgroundColor = Color.white;
                GL.Clear(true, true, Color.white);
                _camera.Render();
                RenderTexture.active = _target;
                _pixels.ReadPixels(new Rect(0,0,_target.width,_target.height),0,0,false);
                File.WriteAllBytes(Path.Combine(_directory, string.Format("Depth_{0:D4}.jpg", frame)), _pixels.EncodeToJPG(98));
            }
            finally
            {
                foreach (var p in _passes) p.item.sharedMaterials = p.normal;
                _camera.backgroundColor = Color.black;
            }
        }
        finally { RenderTexture.active = previous; }
    }

    public void Dispose()
    {
        if (_camera != null) _camera.targetTexture = null;
        if (_target != null) RenderTexture.ReleaseTemporary(_target);
        if (_pixels != null) Object.DestroyImmediate(_pixels);
        if (_actors != null)
            foreach (var actor in _actors)
                if (actor.surface != null) Object.DestroyImmediate(actor.surface);
        if (_boss!=null && _boss.surface!=null)Object.DestroyImmediate(_boss.surface);
        if (_sample != null) Object.DestroyImmediate(_sample);
        foreach(var m in _props) Object.DestroyImmediate(m);
        if (_depth != null) Object.DestroyImmediate(_depth);
        if (_contact != null) Object.DestroyImmediate(_contact);
        foreach (var mat in _copies.Values) Object.DestroyImmediate(mat);
        if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
    }
}
