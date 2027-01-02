using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Reflection;
using Object=UnityEngine.Object;

public static class CPlayTake11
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
        slot="_Film11_"+Guid.NewGuid().ToString("N").Substring(0,8);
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
        if(floor==0){CCombatSettings.BattleSpeed=1;CCombatSettings.AutoCast=false;}
        CCombatManager.SetPendingFloorIndex(floor);
        yield return SceneManager.LoadSceneAsync("Stage");
        yield return null;
        var stage=Object.FindObjectOfType<CCombatManager>();
        Log("Stage "+stage.CurrentFloorIndex+" "+Screen.width+"x"+Screen.height+" "+string.Join(",",pm.Party.slotIds));
        var end=new WaitForEndOfFrame();
        Time.captureFramerate=30;
        int n=0;
        int horde=-1;
        int boss=-1;
        stage.OnBossSpawned+=()=>{boss=n;Log("boss "+n);};
        stage.OnHordeStarted+=x=>{horde=n;Log("wave "+n);};
        bool cast=false;
        var sys=CSkillSystem.Instance;
        int tail=0;
        for(int i=0;i<2450;i++){
            yield return end;
            if(!stage||stage.State==ECombatState.Fail)break;
            if(Time.timeScale<.01f){
               var guide=Object.FindObjectOfType<CGuidePlayer>();
               if(guide)guide.SkipCurrent();
               if(!stage.IsCombatActive&&n>30)break;
               if(i%40==0)Log("pause "+n);
               continue;
            }
            if(stage.State==ECombatState.Horde&&horde<0)horde=n;
            if(n%30==0)Log(n+" "+stage.State+" "+stage.ActiveEnemies.Count+" "+stage.Progress.ToString("F2")+" cd "+sys.GetCooldownRemaining(0)+" x"+Time.timeScale);
            if(floor==0&&!cast&&((horde>=0&&n-horde>=85)||n>=425)){
                cast=sys.TryCastSlot(0);if(cast){Log("Bomb "+n);tail=n+100;}
            }
            if(floor!=0){
              if(n==161||n==810)Log("slow "+sys.TryCastSlot(1));
              if(n==223||n==527||n==858||n==1144||n==1492)Log("bolt "+sys.TryCastSlot(0));
              if(n==315||n==897||n==1211||n==1541)Log("heal "+sys.TryCastSlot(2));
            }
            if(floor==0&&n>=140||floor!=0&&n>=316){
                var tx=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir,n.ToString("D4")+".jpg"),tx.EncodeToJPG(96));Object.Destroy(tx);
            }
            n++;
            if((tail>0&&n>tail)||(floor==0&&n>580)||(floor==9&&n>951)||(boss>=0&&n-boss>376))break;
        }
        CCombatSettings.BattleSpeed=speed;CCombatSettings.AutoCast=auto;Log("done "+n);Time.captureFramerate=0;
        EditorApplication.isPlaying=false;
    }
}
