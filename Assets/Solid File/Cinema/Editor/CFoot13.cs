using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Reflection;
using Object=UnityEngine.Object;

public static class CFoot13
{
    static string dir;
    static string slot;
    static void Log(string msg)=>File.AppendAllText(dir+"/log.txt",msg+"\n");
    public static string Begin(string folder,int floor)
    {
        if(!EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Title")return "Need Title";
        CFilmUI.View(3);
        var store=CSaveLoadManager.Instance;
        if(!store)return "Loading";
        dir=folder;Directory.CreateDirectory(dir);
        slot="_Film13_"+Guid.NewGuid().ToString("N").Substring(0,8);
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
        var unit=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/Enemy/Art/Enemy_Runner.prefab"));
        foreach(var comp in unit.GetComponentsInChildren<MonoBehaviour>(true))comp.enabled=false;
        foreach(var c in unit.GetComponentsInChildren<Canvas>())c.gameObject.SetActive(false);
        var anim=unit.GetComponentInChildren<Animator>();
        anim.fireEvents=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;anim.Rebind();anim.enabled=false;
        var skin=unit.GetComponentsInChildren<SkinnedMeshRenderer>().First(a=>a.name!="DistanceMesh");
        foreach(var r in unit.GetComponentsInChildren<SkinnedMeshRenderer>())r.updateWhenOffscreen=true;
        foreach(var lod in unit.GetComponentsInChildren<LODGroup>())lod.ForceLOD(0);
        var head=unit.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":Head"));
        var hand=unit.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":RightHand"));
        var mesh=new Mesh();var verts=new System.Collections.Generic.List<Vector3>();
        var lamp=new GameObject("strike").AddComponent<Light>();lamp.type=LightType.Point;lamp.range=5;lamp.intensity=0;
        var edge=new GameObject("cold edge").AddComponent<Light>();edge.type=LightType.Spot;edge.range=6;edge.spotAngle=62;edge.color=new Color(.48f,.69f,.9f);edge.intensity=3;
        bool live=dir.EndsWith("counter");
        if(live){
            unit.SetActive(false);
            var mob=AssetDatabase.LoadAssetAtPath<CEnemyDataSO>("Assets/Features/Enemy/Data/EnemyData_Boss_ChemCyborg.asset");
            var mod=EnemySpawnModifier.Default;mod.HpMultiplier=4.5f;mod.ScaleMultiplier=1.34f;mod.MoveSpeedMultiplier=1;
            spawn.Invoke(stage,new object[]{mob,new Vector3(-.28f,0,.52f),mod});
        }
        var stone=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath("e5a86cce42f738b498451962af6854f8"));
        foreach(var clip in anim.runtimeAnimatorController.animationClips)Log(clip.name+" "+clip.length);
        var patch=new GameObject("foot occlusion");
        patch.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        patch.AddComponent<MeshRenderer>().material=new Material(Shader.Find("Hidden/GenesisLab/CinemaContact"));
        patch.transform.rotation=Quaternion.Euler(90,0,0);
        var running=anim.runtimeAnimatorController.animationClips.First(c=>c.name=="Running");
        var feet=unit.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(":LeftFoot")||t.name.EndsWith(":RightFoot")).ToArray();
        float ground=-.19f;
        foreach(var hit in Physics.RaycastAll(new Vector3(-1,1,0),Vector3.down,3))Log("floor "+hit.collider.name+" "+hit.point);
        Vector3 last=Vector3.zero;Transform planted=null;float xx=-2.5f;
        for(;n<63;n++){
            yield return end;timer.SetValue(stage,-100f);
            running.SampleAnimation(anim.gameObject,(n/36f)%running.length);
            unit.transform.SetPositionAndRotation(new Vector3(0,0,.54f),Quaternion.Euler(0,90,0));
            skin.BakeMesh(mesh);mesh.GetVertices(verts);var up=Quaternion.Inverse(skin.transform.rotation)*Vector3.up;float low=999;
            foreach(var v in verts)low=Mathf.Min(low,Vector3.Dot(up,v));
            float b=skin.transform.position.y+low;
            var foot=feet.OrderBy(t=>t.position.y).First();var local=foot.position;
            float dx=foot==planted?Mathf.Clamp(last.x-local.x,.06f,.149f):.10f;
            xx+=dx;last=local;planted=foot;
            float air=Mathf.Clamp(b-.05f,0,.12f);
            unit.transform.position=new Vector3(xx,ground-b+air,.54f);
            var pos=foot.position;
            patch.transform.position=new Vector3(pos.x+.075f,ground+.008f,pos.z);
            patch.transform.localScale=new Vector3(.51f-air,.265f,1);
            Log(n+" "+pos+" "+b+" "+air+" "+xx);
            var eye=new Vector3(xx+1.54f,ground+.182f,-.62f);
            cam.transform.position=eye;cam.transform.LookAt(new Vector3(xx+.05f,ground+.345f,.54f));cam.fieldOfView=29;
            var old=RenderTexture.active;cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(dir,n.ToString("D4")+".jpg"),tex.EncodeToJPG(96));
        }
        Object.Destroy(mesh);
        Object.Destroy(cam.gameObject);Object.Destroy(tex);rt.Release();Object.Destroy(rt);
        CCombatSettings.BattleSpeed=speed;CCombatSettings.AutoCast=auto;Log("done "+n);Time.captureFramerate=0;
        EditorApplication.isPlaying=false;
    }
}
