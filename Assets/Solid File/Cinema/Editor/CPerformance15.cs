using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Reflection;
using Object=UnityEngine.Object;

public static class CPerformance15
{
    static string dir;
    [InitializeOnLoadMethod]
    static void Setup(){
        EditorApplication.playModeStateChanged+=state=>{
            if(!SessionState.GetBool("GL15",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.update+=StartTake;
            if(state==PlayModeStateChange.EnteredEditMode){
                SessionState.SetBool("GL15",false);
                UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("GL15Prev",""));
            }
        };
    }
    public static string Shoot(string folder){
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)return "busy";
        var prev=UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene;
        SessionState.SetString("GL15Prev",prev?AssetDatabase.GetAssetPath(prev):"");
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Title.unity");
        SessionState.SetBool("GL15",true);SessionState.SetString("GL15Dir",folder);
        EditorApplication.isPlaying=true;return "starting";
    }
    static void StartTake(){
        if(!EditorApplication.isPlaying||!CSaveLoadManager.Instance||SceneManager.GetActiveScene().name!="Title")return;
        EditorApplication.update-=StartTake;Begin(SessionState.GetString("GL15Dir",""),10);
    }
    class Rig {
        public GameObject obj; public Animator anim; public Transform head,hips,left,right,spine,chest,arm,other;
        public Transform Bone(string name)=>obj.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":"+name));
        public AnimationClip Clip(string name)=>anim.runtimeAnimatorController.animationClips.First(c=>c.name==name);
        public void Pose(string name,float t){var clip=Clip(name);clip.SampleAnimation(anim.gameObject,t%clip.length);}
        public Rig(string id){
            obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/Enemy/Art/Enemy_"+id+".prefab"));
            foreach(var sc in obj.GetComponentsInChildren<MonoBehaviour>())sc.enabled=false;
            foreach(var canvas in obj.GetComponentsInChildren<Canvas>())canvas.gameObject.SetActive(false);
            foreach(var r in obj.GetComponentsInChildren<SkinnedMeshRenderer>())r.updateWhenOffscreen=true;
            foreach(var l in obj.GetComponentsInChildren<LODGroup>())l.ForceLOD(0);
            anim=obj.GetComponentInChildren<Animator>();anim.fireEvents=false;anim.Rebind();anim.enabled=false;
            head=Bone("Head");hips=Bone("Hips");left=Bone("LeftFoot");right=Bone("RightFoot");spine=Bone("Spine");chest=Bone("Spine2");arm=Bone("RightArm");other=Bone("LeftArm");
            Log(id+" "+string.Join(",",anim.runtimeAnimatorController.animationClips.Select(c=>c.name)));
        }
    }
    static void Plant(Transform foot,Vector3 anchor,Quaternion rot){
        var knee=foot.parent;var thigh=knee.parent;var a=thigh.position;var dir=(anchor-a).normalized;
        float u=Vector3.Distance(a,knee.position),v=Vector3.Distance(knee.position,foot.position);
        float d=Mathf.Clamp((anchor-a).magnitude,.01f,u+v-.0001f),x=(u*u+d*d-v*v)/(2*d);
        var pole=Vector3.ProjectOnPlane(knee.position-a,dir).normalized;
        var goal=a+dir*x+pole*Mathf.Sqrt(Mathf.Max(0,u*u-x*x));
        thigh.rotation=Quaternion.FromToRotation(knee.position-a,goal-a)*thigh.rotation;
        knee.rotation=Quaternion.FromToRotation(foot.position-knee.position,anchor-knee.position)*knee.rotation;
        foot.rotation=rot;
    }
    static float S(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static void Rot(Transform t,float lean,float yaw,float roll=0){t.rotation=Quaternion.Euler(roll,yaw,-lean)*t.rotation;}
    
    static string slot;
    static void Log(string msg)=>File.AppendAllText(dir+"/log.txt",msg+"\n");
    public static string Begin(string folder,int floor)
    {
        if(!EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Title")return "Need Title";
        CFilmUI.View(3);
        var store=CSaveLoadManager.Instance;
        if(!store)return "Loading";
        dir=folder;Directory.CreateDirectory(dir);
        slot="_Film15_"+Guid.NewGuid().ToString("N").Substring(0,8);
        var temp=Path.Combine(Application.persistentDataPath,slot);
        Directory.CreateDirectory(temp);
        var src=Path.Combine(Application.persistentDataPath,"_001");
        if(Directory.Exists(src))foreach(var f in Directory.GetFiles(src,"*.json"))File.Copy(f,Path.Combine(temp,Path.GetFileName(f)));
        typeof(CSaveLoadManager).GetField("_slot",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(store,slot);
        Log(slot);
        store.StartCoroutine(Run(floor));
        return slot;
    }
    static IEnumerator Run(int floor)
    {
        yield return SceneManager.LoadSceneAsync("Camp");
        yield return new WaitForSecondsRealtime(1.6f);
        var pm=CPartyManager.Instance;
        Log("Party "+string.Join(",",pm.Party.slotIds));
        if(floor!=0){
            pm.SetLocked(false);
            for(int j=0;j<4;j++)pm.Unequip(j);
            int k=0;
            foreach(var role in new[]{"Dealer_SSR","Esper_SR","Healer_R","Operator_SR"}){
                var d=AssetDatabase.LoadAssetAtPath<CCompanionData>("Assets/Features/Companion/SO/Companion_"+role+".asset");
                if(!pm.Inventory.Has(d.Id))pm.Inventory.Add(d);
                var o=pm.Inventory.Get(d.Id);
                o.selectedSkillStar=new[]{4,2,1,1}[k];
                pm.Equip(k++,d.Id);
            }
            pm.Inventory.NotifyChanged();
        }
        var speed=CCombatSettings.BattleSpeed;var auto=CCombatSettings.AutoCast;
        CCombatSettings.BattleSpeed=1;CCombatSettings.AutoCast=false;
        CCombatManager.SetPendingFloorIndex(floor);
        yield return SceneManager.LoadSceneAsync("Stage");
        yield return null;
        var stage=Object.FindObjectOfType<CCombatManager>();
        Log("Stage "+stage.CurrentFloorIndex+" "+Screen.width+"x"+Screen.height+" "+string.Join(",",pm.Party.slotIds));
        var end=new WaitForEndOfFrame();
        Time.captureFramerate=30;
        int n=0;
        var cam=new GameObject("Take13").AddComponent<Camera>();
        cam.enabled=false;
        var rt=new RenderTexture(1920,1080,24);
        var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var data=AssetDatabase.LoadAssetAtPath<CStageDataSO>("Assets/Features/Combat/Data/StageData_10F.asset");
        var wave=data.ScriptedWaves.Last();
        var spawn=typeof(CCombatManager).GetMethod("SpawnEnemy",flags);
        var timer=typeof(CCombatManager).GetField("_spawnTimer",flags);
        foreach(var obj in SceneManager.GetActiveScene().GetRootGameObjects())if(obj.name=="Cable")obj.SetActive(false);
        var source=Camera.main;if(!source)source=Camera.allCameras.First();
        cam.CopyFrom(source);cam.enabled=false;cam.targetTexture=rt;cam.nearClipPlane=.045f;cam.useOcclusionCulling=false;
        cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing=true;
        var rim=new GameObject("Emergency").AddComponent<Light>();rim.type=LightType.Spot;rim.range=5;rim.spotAngle=68;rim.color=new Color(.43f,.66f,1);rim.intensity=3.3f;
        var flash=new GameObject("Return fire").AddComponent<Light>();flash.range=3.6f;flash.color=new Color(1,.5f,.17f);
        void Frame(Vector3 eye,Vector3 target,float lens){
            cam.transform.position=eye;cam.transform.LookAt(target);cam.fieldOfView=lens;
            var old=RenderTexture.active;cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(dir,n.ToString("D4")+".jpg"),tex.EncodeToJPG(97));
        }
        foreach(var w in Object.FindObjectsOfType<CWeaponShooter>())w.SetCanFire(false);
        var boss=new Rig("Boss_ChemCyborg");
        var root=boss.obj.transform;
        root.SetPositionAndRotation(new Vector3(.7f,-.188f,.45f),Quaternion.Euler(0,90,0));
        boss.Pose("Combat_Stance",.25f);
        var l=boss.left.position;var r=boss.right.position;var lr=boss.left.rotation;var rr=boss.right.rotation;
        var rest=boss.hips.position;
        for(n=0;n<118;n++){
            yield return end;timer.SetValue(stage,-100f);
            boss.Pose("Combat_Stance",.25f+n*.016f);
            float recoil=S(9,14,n)-S(15,28,n),bend=S(15,39,n)-S(65,102,n),sink=S(13,42,n)-S(57,100,n), lift=S(46,68,n)-S(80,106,n);
            float whiplash=S(11,17,n)-S(17,26,n),follow=S(20,44,n)-S(54,87,n);
            boss.hips.position=rest+new Vector3(-.042f*recoil-.095f*sink,-.052f*recoil-.244f*sink-.012f,.072f*sink);
            Rot(boss.spine,21*bend-18*recoil,-16*recoil+9*bend,7*bend);
            Rot(boss.chest,16*follow-8*recoil,13*bend-13*whiplash,6*recoil);
            Rot(boss.head,-21*whiplash+18*follow-24*lift,-12*recoil+6*lift);
            Rot(boss.arm,-25*whiplash-24*bend,12*bend,14*recoil);
            Rot(boss.other,14*recoil-16*follow,6*bend,-10*bend);
            for(int a=0;a<3;a++){Plant(boss.left,l,lr);Plant(boss.right,r,rr);}
            var h=boss.head.position;
            rim.transform.position=new Vector3(-.74f,2.35f,1.64f);rim.transform.LookAt(h);
            flash.transform.position=h+new Vector3(.86f,.12f,-.26f);flash.intensity=n<9?0:13*Mathf.Exp(-(n-9)*.55f);
            float k=S(0,117,n),j=n<9?0:.055f*Mathf.Exp(-(n-9)*.24f)*Mathf.Cos(2.2f*n);
            var eye=new Vector3(3.48f-.87f*k,.95f-.17f*k,-.94f+.88f*k);
            var aim=Vector3.Lerp(new Vector3(.83f,1.11f-.31f*sink,.43f),h,.29f+.52f*k)+Vector3.up*j;
            if(n%5==0)Log(n+" head "+h+" plant "+(boss.left.position-l).magnitude+" "+(boss.right.position-r).magnitude);
            Frame(eye,aim,41-10*k);
        }
        for(n=278;n<311;n++){
            yield return end;timer.SetValue(stage,-100f);
            float u=(n-278)/30f;
            boss.Pose("Left_Hook_from_Guard",Mathf.Min(.988f,u));
            var fist=boss.Bone("LeftHand").position;
            if(n%2==0)Log("hook "+n+" "+fist);
            Frame(new Vector3(1.95f,1.2f,.74f),Vector3.Lerp(boss.head.position,fist,.26f),66);
        }
        boss.obj.SetActive(false);
        flash.intensity=0;
        var group=new[]{new Rig("Runner"),new Rig("Male"),new Rig("Male"),new Rig("Runner"),new Rig("Tank")};
        float[] xx={-9.15f,-7.35f,-9.4f,-13.9f,-9.2f},zz={-.18f,1.04f,-1.52f,2.05f,.13f};
        var prev=new Vector3[5];var stance=new Transform[5];
        var mesh=new Mesh();var verts=new System.Collections.Generic.List<Vector3>();
        var skin=group[0].obj.GetComponentsInChildren<SkinnedMeshRenderer>().First(a=>a.name!="DistanceMesh");
        var patches=group.Select(x=>{
            var patch=new GameObject("sole");
            patch.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            patch.AddComponent<MeshRenderer>().material=new Material(Shader.Find("Hidden/GenesisLab/CinemaContact"));
            patch.transform.rotation=Quaternion.Euler(90,0,0);
            return patch.transform;
        }).ToArray();
        var bones=group[0].obj.GetComponentsInChildren<Transform>();
        var rot=new Quaternion[bones.Length];var loc=new Vector3[bones.Length];
        for(n=118;n<278;n++){
            yield return end;timer.SetValue(stage,-100f);
            int t=n-118;
            for(int i=0;i<group.Length;i++){
                var actor=group[i];var tr=actor.obj.transform;
                bool run=i==0||i==3;
                var clip=actor.anim.runtimeAnimatorController.animationClips.First(c=>run?c.name=="Running":c.name.ToLower().Contains("walk"));
                float phase=t*(i==0?1:i==3?.87f:i==2?.91f:1)/30f+i*.33f;
                tr.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,90,0));
                clip.SampleAnimation(actor.anim.gameObject,phase%clip.length);
                var foot=actor.left.position.y<actor.right.position.y?actor.left:actor.right;
                float dx=foot==stance[i]?Mathf.Clamp(prev[i].x-foot.position.x,0,run?.18f:.085f):run?.098f:.033f;
                prev[i]=foot.position;stance[i]=foot;
                if(i==0&&t>=94){
                    int f=t-94;
                    if(f==0)for(int a=0;a<bones.Length;a++){rot[a]=bones[a].localRotation;loc[a]=bones[a].localPosition;}
                    actor.Pose("dying_backwards",f/31f);
                    for(int a=0;a<bones.Length;a++){float mix=S(0,9,f);bones[a].localRotation=Quaternion.Slerp(rot[a],bones[a].localRotation,mix);bones[a].localPosition=Vector3.Lerp(loc[a],bones[a].localPosition,mix);}
                    Rot(actor.chest,-13*(S(0,3,f)-S(3,10,f)),15*(S(0,6,f)-S(6,18,f)));
                    dx=.084f*(1-S(0,9,f));
                }
                xx[i]+=dx;
                float y=-.19f;
                if(i==0){
                    skin.BakeMesh(mesh);mesh.GetVertices(verts);var up=Quaternion.Inverse(skin.transform.rotation)*Vector3.up;float low=999;
                    foreach(var v in verts)low=Mathf.Min(low,Vector3.Dot(up,v));
                    var bottom=skin.transform.position.y+low;
                    y-=t<94?Mathf.Min(.047f,bottom):bottom;
                }
                tr.position=new Vector3(xx[i],y,zz[i]);
                float flat=i==0?S(122,140,t):0;
                patches[i].position=new Vector3(xx[i]-.41f*flat,-.181f,zz[i]);
                patches[i].localScale=new Vector3(.94f+flat*1.3f,.56f+flat*.14f,1);
            }
            var p=group[0].head.position;
            rim.transform.position=p+new Vector3(-1.5f,1.2f,1.6f);rim.transform.LookAt(p);
            flash.transform.position=p+new Vector3(.89f,.04f,.31f);flash.intensity=t<94?0:8*Mathf.Exp(-(t-94)*.58f);
            var aim2=new Vector3(Mathf.Min(-.15f,xx[0]),1.04f-.42f*S(96,139,t),.3f-.29f*S(77,130,t));
            var eye2=new Vector3(3.67f,.89f,-.5f+S(0,158,t)*1.1f);
            if(t%5==0)Log(t+" run "+p+" x "+xx[0]);
            Frame(eye2,aim2,25+16*S(42,126,t));
        }
        Object.Destroy(mesh);Object.Destroy(cam.gameObject);Object.Destroy(tex);rt.Release();Object.Destroy(rt);
        CCombatSettings.BattleSpeed=speed;CCombatSettings.AutoCast=auto;Log("done "+n);Time.captureFramerate=0;EditorApplication.isPlaying=false;
    }
}
