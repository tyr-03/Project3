using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Reflection;
using Object=UnityEngine.Object;

public static class CPlayTake12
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
        slot="_Film12_"+Guid.NewGuid().ToString("N").Substring(0,8);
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
        var cam=new GameObject("Take12").AddComponent<Camera>();
        cam.enabled=false;
        var rt=new RenderTexture(1920,1080,24);
        var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        for(;n<301;n++){
            yield return end;
            if(!stage||stage.State==ECombatState.Fail)break;
            if(n==5)foreach(var c in Camera.allCameras)Log(c.name+" "+c.transform.position+" "+c.transform.forward+" "+c.fieldOfView);
            if(n%60==0)Log(n+" "+string.Join(";",stage.ActiveEnemies.Take(6).Select(a=>a.name+a.transform.position)));
            if(n%20==0)foreach(var w in Object.FindObjectsOfType<CWeaponShooter>())w.SetCanFire(false);
            if(n<160)continue;
            if(n==160){
                var source=Camera.main;
                if(!source)source=Camera.allCameras.First();
                Log("source "+source.name);
                cam.CopyFrom(source);cam.enabled=false;cam.targetTexture=rt;cam.nearClipPlane=.06f;cam.useOcclusionCulling=false;
                var extra=cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                extra.renderPostProcessing=true;
            }
            foreach(var a in stage.ActiveEnemies)foreach(var c in a.GetComponentsInChildren<Canvas>())c.enabled=false;
            var lead=stage.ActiveEnemies.OrderByDescending(a=>a.transform.position.x).First().transform.position;
            float k=(n-160)/95f;
            Vector3 eye=new Vector3(1.48f+k*.51f,.82f,lead.z-1.65f+k*1.23f);
            Vector3 aim=lead+new Vector3(0,1.04f,0);
            float lens=38;
            if(n>=255){k=(n-255)/90f;eye=new Vector3(2.85f,1.28f,lead.z+.14f);aim=lead+new Vector3(.14f,1.46f,.05f);lens=29;}
            if(n>=345){k=(n-345)/125f;eye=new Vector3(2.36f+k*.86f,.74f+k*.46f,.5f);aim=lead+new Vector3(.12f,1.24f,0);lens=39;}
            if(n>=470){k=(n-470)/76f;eye=new Vector3(1.95f,2.5f,-1.73f+k*1.37f);aim=new Vector3(-3,.83f,.55f);lens=54;}
            if(n==484)CSkillSystem.Instance.TryCastSlot(0);
            if(n>=546){k=(n-546)/64f;eye=new Vector3(2.42f,.68f,1.63f-k*.64f);aim=new Vector3(-2,1.14f,.5f);lens=31;}
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=lens;
            var old=RenderTexture.active;cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(dir,n.ToString("D4")+".jpg"),tex.EncodeToJPG(96));
        }
        Object.Destroy(cam.gameObject);Object.Destroy(tex);rt.Release();Object.Destroy(rt);
        CCombatSettings.BattleSpeed=speed;CCombatSettings.AutoCast=auto;Log("done "+n);Time.captureFramerate=0;
        EditorApplication.isPlaying=false;
    }
}
