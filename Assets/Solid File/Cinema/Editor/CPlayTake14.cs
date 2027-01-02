using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Reflection;
using Object=UnityEngine.Object;

public static class CPlayTake14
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
        slot="_Film14_"+Guid.NewGuid().ToString("N").Substring(0,8);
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
        var cam=new GameObject("Take14").AddComponent<Camera>();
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
        bool last=dir.EndsWith("end");
        CEnemyController Add(string type,float x,float z,float hp,float speedMod,float scale){
            var mob=AssetDatabase.LoadAssetAtPath<CEnemyDataSO>("Assets/Features/Enemy/Data/EnemyData_"+type+".asset");
            var mod=EnemySpawnModifier.Default;mod.HpMultiplier=hp;mod.ScaleMultiplier=scale;mod.MoveSpeedMultiplier=speedMod;mod.OverrideLaneOffsetZ=true;mod.LaneOffsetZ=z;
            spawn.Invoke(stage,new object[]{mob,new Vector3(x,0,z+.5f),mod});
            var e=stage.ActiveEnemies.Last();
            e.OnEnemyDied+=a=>Log("dead "+n+" "+a.name+" "+a.transform.position);
            return e;
        }
        var walker=last?Add("Boss_ChemCyborg",-.28f,0,1.05f,1,1.34f):Add("Male",-5.4f,-.68f,.68f,1,1);
        var runner=walker;
        if(!last){
            runner=Add("Runner",-9.2f,.45f,.082f,1,1);
            Add("Tank",-10.45f,-1.58f,1,1,1);
            Add("Male",-8.9f,1.86f,1,.91f,1);
        }
        var shots=Object.FindObjectsOfType<CWeaponShooter>();
        var hero=walker.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":Head"));
        var wt=walker.transform;
        var endFrame=last?171:275;
        Directory.CreateDirectory(dir+"/hud");
        for(;n<endFrame;n++){
            yield return end;timer.SetValue(stage,-100f);
            if(!stage||stage.State==ECombatState.Fail)break;
            if(!last){
                if(n==18)Add("Runner",-12,-1.68f,.53f,.89f,1);
                if(n==42)Add("Male",-12.3f,.28f,.51f,.91f,1);
                if(n==67)Add("Runner",-12.1f,1.75f,.57f,.96f,1);
                if(n==105)Add("Tank",-12.4f,-.68f,1,1,1);
                if(n<=150)foreach(var w in shots)w.SetCanFire(n>=150);
                if(n==210)Log("bomb "+CSkillSystem.Instance.TryCastSlot(0));
            }else{
                if(n==41)Log("bolt "+CSkillSystem.Instance.TryCastSlot(0));
                Object.FindObjectOfType<CPlayerController>()?.Heal(40);
            }
            if(n%10==0&&walker&&runner)Log(n+" "+wt.position+" "+walker.CurrentHp+" run "+runner.transform.position+" "+runner.CurrentHp);
            if(n>120||last){
                var tx=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(dir,"hud",n.ToString("D4")+".jpg"),tx.EncodeToJPG(96));Object.Destroy(tx);
            }
            if(!last&&n>=148)continue;
            var p=wt.position;
            float k=n/42f;
            Vector3 eye=new Vector3(2.1f-.7f*k,1.02f,.42f);
            Vector3 aim=p+new Vector3(.05f,1.05f,.43f);float lens=30;
            if(n>=42){k=(n-42)/43f;eye=p+new Vector3(2.2f-.62f*k,1.46f,-.51f+.34f*k);aim=Vector3.Lerp(p+Vector3.up*1.46f,hero.position,.68f);lens=28-k*5;}
            if(n>=85){k=(n-85)/63f;eye=new Vector3(3.5f+1.29f*k,1.12f+.36f*k,.31f+.19f*k);aim=new Vector3(-3,1.13f+.35f*k,.51f);lens=36+17*k;}
            if(last){k=Mathf.Clamp01((n-36)/75f);eye=new Vector3(3.35f,1.05f-k*.46f,-1.59f+k*.76f);aim=new Vector3(.9f,1.27f-k*.65f,.47f);lens=49+k*8;}
            var canv=stage.ActiveEnemies.SelectMany(a=>a.GetComponentsInChildren<Canvas>()).Where(c=>c.enabled).ToArray();foreach(var c in canv)c.enabled=false;
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=lens;
            var old=RenderTexture.active;cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=old;
            foreach(var c in canv)if(c)c.enabled=true;
            File.WriteAllBytes(Path.Combine(dir,n.ToString("D4")+".jpg"),tex.EncodeToJPG(96));
        }
        Object.Destroy(cam.gameObject);Object.Destroy(tex);rt.Release();Object.Destroy(rt);
        CCombatSettings.BattleSpeed=speed;CCombatSettings.AutoCast=auto;Log("done "+n);Time.captureFramerate=0;
        EditorApplication.isPlaying=false;
    }
}
