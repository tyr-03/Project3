using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Reflection;
using Object=UnityEngine.Object;

public static class CLinked16
{
    static string dir,slot;
    [InitializeOnLoadMethod]
    static void Setup(){
        EditorApplication.playModeStateChanged+=state=>{
            if(!SessionState.GetBool("GL16",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.update+=StartTake;
            if(state==PlayModeStateChange.EnteredEditMode){
                SessionState.SetBool("GL16",false);
                UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("GL16Prev",""));
            }
        };
    }
    public static string Shoot(string folder){
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)return "busy";
        var prev=UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene;
        SessionState.SetString("GL16Prev",prev?AssetDatabase.GetAssetPath(prev):"");
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Title.unity");
        SessionState.SetBool("GL16",true);SessionState.SetString("GL16Dir",folder);
        EditorApplication.isPlaying=true;return "starting";
    }
    static void StartTake(){
        if(!EditorApplication.isPlaying||!CSaveLoadManager.Instance||SceneManager.GetActiveScene().name!="Title")return;
        EditorApplication.update-=StartTake;Begin(SessionState.GetString("GL16Dir",""),0);
    }
    static void Log(string msg)=>File.AppendAllText(dir+"/log.txt",msg+"\n");
    public static string Begin(string folder,int floor)
    {
        if(!EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Title")return "Need Title";
        CFilmUI.View(3);
        var store=CSaveLoadManager.Instance;
        if(!store)return "Loading";
        dir=folder;Directory.CreateDirectory(dir);
        slot="_Film16_"+Guid.NewGuid().ToString("N").Substring(0,8);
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
        Directory.CreateDirectory(dir+"/hud");
        Directory.CreateDirectory(dir+"/cine");
        UnityEngine.Random.InitState(481);
        var guns=Object.FindObjectsOfType<CWeaponShooter>();
        int death=-1,first=-1;
        CEnemyController Add(string id,float x,float z,float hp,float rate){
            var d=AssetDatabase.LoadAssetAtPath<CEnemyDataSO>("Assets/Features/Enemy/Data/EnemyData_"+id+".asset");
            var mod=EnemySpawnModifier.Default;mod.HpMultiplier=hp;mod.MoveSpeedMultiplier=rate;mod.ScaleMultiplier=1;mod.OverrideLaneOffsetZ=true;mod.LaneOffsetZ=z;
            spawn.Invoke(stage,new object[]{d,new Vector3(x,0,z+.5f),mod});
            var e=stage.ActiveEnemies.Last();
            e.OnEnemyDied+=a=>Log("down "+n+" "+a.name+" "+a.transform.position);
            var an=e.GetComponentInChildren<Animator>();an.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var speedField=typeof(CEnemyController).GetField("_baseAnimSpeed",flags);
            if(speedField!=null)speedField.SetValue(e,id=="Runner"?.82f:rate*.92f);
            foreach(var lod in e.GetComponentsInChildren<LODGroup>())lod.ForceLOD(0);
            return e;
        }
        var runner=Add("Runner",-11.85f,-.34f,.008f,1.04f);
        var lead=Add("Male",-7.85f,1.09f,1.1f,.86f);
        Add("Male",-10.46f,-1.77f,1.3f,.98f);
        Add("Tank",-12.5f,.51f,1,.91f);
        Add("Runner",-14.7f,2.14f,.86f,.82f);
        runner.OnEnemyDied+=a=>death=n;
        var skins=stage.ActiveEnemies.Select(e=>e.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name!="DistanceMesh")).ToArray();
        var roots=skins.Select(s=>s.bones.First(b=>b.name.EndsWith(":Hips"))).ToArray();
        var groundMesh=new Mesh();var verts=new System.Collections.Generic.List<Vector3>();
        var f=-1;
        void Ground(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera camera){
            if(f==Time.frameCount||!stage)return;
            f=Time.frameCount;
            foreach(var proj in Object.FindObjectsOfType<CProjectile>()){
                foreach(var rend in proj.GetComponentsInChildren<Renderer>()){
                    if(rend is TrailRenderer trail){trail.widthMultiplier=.008f;trail.time=.022f;}
                    else rend.enabled=false;
                }
            }
            for(int k=0;k<skins.Length;k++){
                var s=skins[k];if(!s||!roots[k]||!s.gameObject.activeInHierarchy)continue;
                s.BakeMesh(groundMesh);groundMesh.GetVertices(verts);
                var up=Quaternion.Inverse(s.transform.rotation)*Vector3.up;float low=999;
                foreach(var v in verts)low=Mathf.Min(low,Vector3.Dot(v,up));
                float bottom=s.transform.position.y+low;
                float dy=-.187f-bottom;
                if((k==0&&death<0)||k==4)dy+=Mathf.Clamp(bottom-.047f,0,.11f);
                roots[k].position+=Vector3.up*Mathf.Clamp(dy,-.52f,.25f);
                if(k==0&&n%2==0)Log("sole "+n+" "+bottom+" "+dy);
            }
        }
        foreach(var gun in guns){
            Log("gun "+gun.name+" "+gun.ProjectileSpeed);
            gun.SetCanFire(false);
            gun.OnFired+=()=>{Log("fire "+n+" "+gun.name);if(first<0)first=n;};
        }
        var bones=runner.GetComponentsInChildren<Transform>();
        var head=bones.First(b=>b.name.EndsWith(":Head"));
        var foot=bones.First(b=>b.name.EndsWith(":LeftFoot"));
        var foot2=bones.First(b=>b.name.EndsWith(":RightFoot"));
        var shadow= new GameObject("Contact");
        shadow.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        shadow.AddComponent<MeshRenderer>().material=new Material(Shader.Find("Hidden/GenesisLab/CinemaContact"));
        shadow.transform.rotation=Quaternion.Euler(90,0,0);
        var shotLight=new GameObject("Return").AddComponent<Light>();shotLight.range=3.4f;shotLight.color=new Color(1,.55f,.22f);shotLight.intensity=0;
        var oldAsync=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        Log("camera "+source.transform.position+" "+source.fieldOfView);
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=Ground;
        try{
        for(n=0;n<302;n++){
            yield return end;
            timer.SetValue(stage,-100f);
            if(!stage||stage.State==ECombatState.Fail)break;
            if(Time.timeScale<.01f){var guide=Object.FindObjectOfType<CGuidePlayer>();if(guide)guide.SkipCurrent();}
            if(n<=113)foreach(var w in guns)w.SetCanFire(n==113);
            if(n==191)Log("cast "+n+" "+CSkillSystem.Instance.TryCastSlot(0));
            if(n==155)Add("Male",-11,-.32f,.65f,.83f);
            if(n>=193){
                shadow.SetActive(false);
                var frame=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(dir,"hud",n.ToString("D4")+".jpg"),frame.EncodeToJPG(97));Object.Destroy(frame);continue;
            }
            var p=runner?runner.transform.position:new Vector3(-1.24f,0,.03f);
            shadow.SetActive(runner&&runner.gameObject.activeInHierarchy);
            shadow.transform.position=new Vector3(p.x-.24f,-.184f,p.z);
            shadow.transform.localScale=new Vector3(.98f,.56f,1);
            if(runner&&lead&&foot&&n%3==0)Log("track "+n+" "+p.ToString("F3")+" "+lead.transform.position.ToString("F3")+" "+foot.position.ToString("F3")+" "+foot2.position.ToString("F3")+" hp="+runner.CurrentHp);
            if(n>=88){
                var tx=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(dir,"hud",n.ToString("D4")+".jpg"),tx.EncodeToJPG(97));Object.Destroy(tx);
            }
            if(n>220)continue;
            var focus=death<0?p:new Vector3(-1.3f,0,.35f);
            var eye=new Vector3(3.87f,.88f,-.06f);
            var aim=new Vector3(p.x,1.05f,.46f);
            float lens=24+Mathf.SmoothStep(0,16,n/139f);
            if(n>=41&&n<63){eye=p+new Vector3(1.52f,.012f,-1.23f);aim=p+new Vector3(.1f,.19f,.01f);lens=29;}
            if(n>=89&&n<118){float k=(n-89)/29f;eye=p+new Vector3(2.4f-.74f*k,1.43f,-.63f+.34f*k);aim=Vector3.Lerp(p+Vector3.up*1.24f,head.position,.65f);lens=26-5*k;}
            if(n>=118){float k=Mathf.Clamp01((n-118)/76f);eye=new Vector3(3.92f,.96f+.51f*k,.12f+.38f*k);aim=new Vector3(-1.7f,1.02f+.28f*k,.43f);lens=39+13*k;}
            if(death>=0){shotLight.transform.position=new Vector3(-.5f,1.2f,.3f);shotLight.intensity=4*Mathf.Exp(-(n-death)*.55f);}
            var cs=stage.ActiveEnemies.SelectMany(a=>a.GetComponentsInChildren<Canvas>()).Where(c=>c.enabled).ToArray();foreach(var c in cs)c.enabled=false;
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=lens;
            var old=RenderTexture.active;cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=old;
            foreach(var c in cs)if(c)c.enabled=true;
            File.WriteAllBytes(Path.Combine(dir,"cine",n.ToString("D4")+".jpg"),tex.EncodeToJPG(97));
        }
        }finally{
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=Ground;
        Object.Destroy(groundMesh);
        ShaderUtil.allowAsyncCompilation=oldAsync;
        Object.Destroy(cam.gameObject);Object.Destroy(tex);rt.Release();Object.Destroy(rt);
        CCombatSettings.BattleSpeed=speed;CCombatSettings.AutoCast=auto;Log("done "+n);Time.captureFramerate=0;EditorApplication.isPlaying=false;}
    }
}
