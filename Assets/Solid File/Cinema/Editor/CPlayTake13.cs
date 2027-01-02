using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Reflection;
using Object=UnityEngine.Object;

public static class CPlayTake13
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
        var unit=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/Enemy/Art/Enemy_Boss_ChemCyborg.prefab"));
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
        for(;n<283;n++){
            yield return end;timer.SetValue(stage,-100f);
            if(live){
                if(n>124)break;
                if(n==41)Log("bolt "+CSkillSystem.Instance.TryCastSlot(0));
                var tx=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(dir,n.ToString("D4")+".jpg"),tx.EncodeToJPG(96));Object.Destroy(tx);continue;
            }
            if(n<72||n>199)continue;
            string motion=n<72?"walking_2_inplace":n<167?"Charged_Ground_Slam":n<203?"Hit_Reaction":"Skill_01";
            var clip=anim.runtimeAnimatorController.animationClips.First(x=>x.name==motion);
            float sec=n<72?n/30f%clip.length:n<167?(n-72-Mathf.Clamp(n-124,0,5)*.68f)/30f:n<203?(n-167)/32f:(n-203)/30f;
            clip.SampleAnimation(anim.gameObject,Mathf.Min(sec,clip.length-.01f));
            var p=new Vector3(-1.1f+Mathf.Min(n,72)*.025f,0,.45f);
            unit.transform.SetPositionAndRotation(p,Quaternion.Euler(0,90,0));
            skin.BakeMesh(mesh);mesh.GetVertices(verts);var up=Quaternion.Inverse(skin.transform.rotation)*Vector3.up;float low=999;
            foreach(var v in verts)low=Mathf.Min(low,Vector3.Dot(up,v));
            p.y=-.19f-skin.transform.position.y-low;if(n>=72&&n<167)p.y=-.188f;unit.transform.position=p;
            edge.transform.position=p+new Vector3(-1.42f,2.34f,1.25f);edge.transform.LookAt(head);
            var h=head.position;
            if(n%4==0)Log(n+" "+p+" H"+h+" hand"+hand.position);
            var mark=new Vector3(1.38f,-.15f,.245f);
            lamp.intensity=0;
            if(n==124){
                var burst=Object.Instantiate(stone,n==124?mark:h+new Vector3(.12f,-.33f,0),Quaternion.identity);
                burst.transform.localScale=Vector3.one*(n==124?.35f:.19f);
                Object.Destroy(burst,1.3f);
            }
            if(n>=124&&n<139||n>=167&&n<173){int tick=n>=167?n-167:n-124;lamp.transform.position=n>=167?h+Vector3.right*.6f:mark+Vector3.up*.59f;lamp.color=new Color(1,.48f,.19f);lamp.intensity=9*Mathf.Exp(-tick*.43f);}
            float k=n/72f;
            Vector3 eye=p+new Vector3(3.36f-1.81f*k,.55f+1.12f*k,-1.3f+k*.98f);
            Vector3 aim=Vector3.Lerp(p+Vector3.up*1.26f,h,k*.95f);
            float lens=46-k*20;
            if(n>=72){k=(n-72)/52f;eye=p+new Vector3(2.48f,.44f,-1.14f+k*.49f);aim=p+new Vector3(.29f,1.37f,.03f);lens=45;}
            if(n>=114){k=(n-114)/50f;eye=new Vector3(2.92f,.195f,-.89f-k*.49f);aim=p+new Vector3(.59f,.63f,-.12f);lens=52;}
            if(n>=167){k=(n-167)/36f;eye=new Vector3(3.34f,1.47f,.59f+k*.45f);aim=Vector3.Lerp(p+Vector3.up*1.48f,h,.36f);lens=35+k*6;}
            if(n>=203){k=(n-203)/80f;eye=new Vector3(3.82f-k*1.32f,.77f+k*.65f,-.76f+1.27f*k);aim=Vector3.Lerp(p+Vector3.up*1.55f,h,.39f);lens=46-k*11;}
            if(n>=124&&n<139)aim+=new Vector3(0,.16f*Mathf.Cos((n-124)*2.5f),.084f*Mathf.Sin(n*2))*Mathf.Exp(-(n-124)*.25f);
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=lens;
            if(n>=114&&n<167)File.AppendAllText(dir+"/cam.csv",string.Join(",",n,eye.x,eye.y,eye.z,aim.x,aim.y,aim.z,lens)+"\n");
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
