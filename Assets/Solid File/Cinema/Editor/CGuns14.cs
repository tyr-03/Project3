using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using Object=UnityEngine.Object;

// 트레일러 촬영 전용. 편집기 플레이 모드의 임시 슬롯만 쓴다.
public static class CGuns14
{
    static string dir;
    static BindingFlags lookup=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static object Invoke(object o,string k,params object[] args)=>o.GetType().GetMethod(k,lookup).Invoke(o,args);
    static T Field<T>(object o,string k)=>(T)o.GetType().GetField(k,lookup).GetValue(o);
    static T One<T>()where T:Component=>Object.FindObjectsOfType<T>(true).First();
    static CCompanionData Data(string key)
    {
        string id="Companion_"+key;
        return AssetDatabase.LoadAssetAtPath<CCompanionData>(AssetDatabase.FindAssets(id+" t:CCompanionData").Select(AssetDatabase.GUIDToAssetPath).First(x=>x.EndsWith("/"+id+".asset")));
    }
    static string[] cast={"Dealer_SSR","Esper_SR","Healer_R","Operator_SR"};
    static void Note(string s)=>File.AppendAllText(dir+"/report.txt",s+"\n");
    public static string View(int index)
    {
        var v=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"),false,null,false);
        v.GetType().GetProperty("selectedSizeIndex",lookup).SetValue(v,index);
        v.Focus();return "view "+index;
    }
    public static string Begin(string folder)
    {
        if(!EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Title")return "Title required";
        var store=CSaveLoadManager.Instance;
        dir=folder;
        Directory.CreateDirectory(dir);
        var slot="_Cinema06_"+Guid.NewGuid().ToString("N").Substring(0,8);
        var src=Path.Combine(Application.persistentDataPath,"_001");
        var temp=Path.Combine(Application.persistentDataPath,slot);
        Directory.CreateDirectory(temp);
        if(Directory.Exists(src))foreach(var file in Directory.GetFiles(src,"*.json"))File.Copy(file,Path.Combine(temp,Path.GetFileName(file)));
        typeof(CSaveLoadManager).GetField("_slot",lookup).SetValue(store,slot);
        Note(temp);
        store.StartCoroutine(Run());
        return slot;
    }
    public static void Again(string folder){dir=folder;CSaveLoadManager.Instance.StartCoroutine(Record());}
    static IEnumerator Run()
    {
        yield return SceneManager.LoadSceneAsync("Camp");
        yield return new WaitForSecondsRealtime(2.2f);
        
        yield return Record();
    }
    static IEnumerator Record()
    {
        if(!Field<string>(CSaveLoadManager.Instance,"_slot").StartsWith("_Cinema06_"))yield break;
        var pm=CPartyManager.Instance;
        var money=CCurrencyManager.Instance;
        var gacha=One<CGachaScreen>();
        var manage=One<CCampManageScreen>();
        var zones=Field<CCampManageZone[]>(manage,"_zones");
        var lab=zones.First(z=>z.isGunMode);
        var slots=Object.FindObjectsOfType<CCampSlot>(true);
        foreach(var z in zones)Note(z.slot.ZoneName+" "+string.Join(",",z.parts.Select(p=>p.GetType().Name)));
        Note(Screen.width+"x"+Screen.height+" "+string.Join(",",slots.Select(x=>x.ZoneName)));
        var progress=CStageProgressManager.Instance;
        var save=progress.CreateSaveData();save.highestClearedFloor=9;
        foreach(var slot in slots)if(!save.unlockedFeatureIds.Contains(slot.UnlockFeatureId))save.unlockedFeatureIds.Add(slot.UnlockFeatureId);
        progress.ApplyData(save);
        One<CCampHub>().RefreshLocks();
        money.AddCore(3600);money.AddMaterial(126000);
        var beta=Data(cast[0]);
        pm.SetLocked(false);
        for(int i=0;i<4;i++)pm.Unequip(i);
        pm.Inventory.owned.Clear();
        foreach(var key in cast.Concat(new[]{"Dealer_R","Esper_C","Healer_SR","Healer_SSR","Operator_C","Dealer_C","Esper_R","Operator_R"}))
        {
            var d=Data(key);
            if(!pm.Inventory.Has(d.Id))pm.Inventory.Add(d);
            var own=pm.Inventory.Get(d.Id);
            own.upgrade.level=1;own.selectedSkillStar=key==cast[0]?4:1;
        }
        for(int i=0;i<4;i++)pm.Equip(i,Data(cast[i]).Id);
        pm.Inventory.NotifyChanged();
        var eq=CEquipmentManager.Instance;
        foreach(var f in Directory.GetFiles("Assets/Features/Equipment/SO","*.asset")){
            var item=AssetDatabase.LoadAssetAtPath<CEquipmentData>(f);
            if(item&&!item.isTutorial&&!eq.Inventory.Has(item.Id))eq.Inventory.Add(item);
        }
        var up=lab.parts.OfType<CUpgradePart>().First();
        var gear=lab.parts.OfType<CAlphaGearPart>().First();
        var formation=lab.parts.OfType<CFormationPart>().First();
        var id="eq_gun_ar_sr";
        foreach(var a in pm.Party.slotIds)eq.UnequipCompanion(a);
        eq.Equip("eq_gun_pistol_c");
        var kit=new[]{"eq_gun_shotgun_ssr","eq_gun_sniper_sr","eq_gun_pistol_r","eq_gun_ar_r"};
        Time.captureFramerate=30;manage.Open(lab.slot);
        for(int i=0;i<258;i++){
            if(i==36)Invoke(manage,"DoSwitchPart",Array.IndexOf(lab.parts,formation));
            if(i==54||i==61||i==68||i==75){int j=(i-54)/7;eq.EquipToCompanion(pm.Party.slotIds[j],kit[j]);}
            if(i==85)Invoke(manage,"DoSwitchPart",Array.IndexOf(lab.parts,gear));
            if(i==95)Invoke(gear,"HandleCardClicked",id);
            if(i==109)Invoke(gear,"Equip",id);
            if(i==134)Invoke(manage,"DoSwitchPart",Array.IndexOf(lab.parts,up));
            if(i==138||i==170||i==202)Invoke(up,"HandleCardClicked",i==138?"eq_gun_shotgun_ssr":i==170?"eq_gun_sniper_sr":id);
            if(i>138&&i<235)foreach(var m in Object.FindObjectsOfType<CModelPreview>()){m.SetDragging(true);m.RotateByDrag(-2.6f);}
            
            yield return new WaitForEndOfFrame();
            if(i<140)continue;
            var tx=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir,i.ToString("D4")+".jpg"),tx.EncodeToJPG(96));Object.Destroy(tx);
            if(i%30==0)Note(i+" "+manage.SelectedId+" "+eq.EquippedGunId);
        }
        Time.captureFramerate=0;Note("done");EditorApplication.isPlaying=false;
    }
}




