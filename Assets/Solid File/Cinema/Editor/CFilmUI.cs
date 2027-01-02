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
public static class CFilmUI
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
        if(dir.EndsWith("hud")){yield return Hud();yield break;}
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
        var lab=zones.First(z=>!z.isGunMode);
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
        for(int i=1;i<4;i++)pm.Equip(i,Data(cast[i]).Id);
        pm.Inventory.NotifyChanged();
        var panel=Field<CGachaResultPanel>(gacha,"_resultPanel");
        var up=lab.parts.OfType<CUpgradePart>().First();
        var formation=lab.parts.OfType<CFormationPart>().First();
        var gs=slots.First(x=>x.Screen==gacha);
        Time.captureFramerate=30;
        for(int i=0;i<497;i++)
        {
            if(i==4)gacha.Open(gs);
            if(i==34||i==45||i==55)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(Field<CGachaPullButton>(gacha,"_singleButton").Button.gameObject);
            if(i==65)
            {
                int cost=(int)Invoke(gacha,"GetCost",false);
                panel.Open(new List<CGachaResult>{new CGachaResult{displayName=beta.displayName,grade=beta.grade,portrait=beta.icon,illust=beta.fullIllust,isNew=true}},"다시 1회",cost,true,null);
            }
            if(i==143){panel.Close();gacha.Close();}
            if(i==170)manage.Open(lab.slot);
            if(i==201)Invoke(manage,"DoSwitchPart",Array.IndexOf(lab.parts,formation));
            if(i==228)Invoke(formation,"HandleCardClicked",beta.Id);
            if(i==241 && CFormationReader.GetSlotCompanion(0)!=beta.Id)Invoke(formation,"PlaceCard",0,beta.Id,true);
            if(i==273){Invoke(formation,"EnterSkillMode");Invoke(formation,"SelectSkillSlot",0);}
            if(i==307)Invoke(formation,"HandleSkillPicked",1);
            if(i==354)Invoke(formation,"ExitSkillMode");
            if(i==358)Invoke(manage,"DoSwitchPart",Array.IndexOf(lab.parts,up));
            if(i==362)Invoke(up,"HandleCardClicked",beta.Id);
            if(i==390)Invoke(up,"OnClickAction");
            if(i==415||i==421||i==427||i==433)Invoke(One<CLevelUpPopup>(),"HandlePlusRepeat");
            if(i==448)Invoke(One<CLevelUpPopup>(),"OnClickConfirm");
            yield return new WaitForEndOfFrame();
            var tx=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir,"Camp_"+i.ToString("D4")+".jpg"),tx.EncodeToJPG(96));Object.Destroy(tx);
            if(i%30==0)Note(i+" "+manage.SelectedId+" "+pm.Inventory.Get(beta.Id).Level);
        }
        Time.captureFramerate=0;Note("camp done");
        yield return Hud();
    }
    public static void HudOnly(string folder){dir=folder;CSaveLoadManager.Instance.StartCoroutine(Hud());}
    static IEnumerator Hud()
    {
        var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
        var cam=new GameObject("Film HUD").AddComponent<Camera>();cam.enabled=false;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;cam.cullingMask=1<<30;
        cam.targetTexture=target;cam.orthographic=true;cam.orthographicSize=5;
        var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/UI/Prefabs/Combat/CombatHUD.prefab"));
        obj.SetActive(true);
        foreach(Transform t in obj.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
        var canvas=obj.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;
        foreach(var n in new[]{"WaveBanner","HitVignette","TargetPriority","NextFloor"})obj.transform.Find(n)?.gameObject.SetActive(false);
        yield return null;yield return null;
        var hp=obj.GetComponentInChildren<CHpBar>(true);
        var stage=obj.GetComponentInChildren<CStageProgressBar>(true);
        var bar=obj.GetComponentInChildren<CSkillSlotBar>(true);
        var views=obj.GetComponentsInChildren<CSkillSlotView>(true);
        Note("slots "+views.Length);
        var controls=obj.GetComponentInChildren<CCombatControlBar>(true);
        typeof(CCombatControlBar).GetField("_isFast",lookup).SetValue(controls,false);
        Invoke(controls,"DrawSpeed");
        var tx=new Texture2D(1920,1080,TextureFormat.RGBA32,false);
        foreach(int floor in new[]{0,9,10})
        {
            stage.SetStage(CStageProgressManager.Instance.GetStageByFloor(floor));
            for(int i=0;i<views.Length;i++)
            {
                var d=Data(floor==0?"Tutorial":cast[i]);
                var info=new SkillSlotInfo{Index=i,Companion=d,Skill=d.skill,Star=d.StartStar,Level=6};
                var icon=i==0?d.skill.starUnlocks[0].icon:(Sprite)Invoke(bar,"FindSkillIcon",info);
                views[i].SetSlot(floor==0&&i>0?default(SkillSlotInfo):info,icon);
            }
            for(int j=0;j<28;j++)
            {
                Invoke(hp,"HandleHpChanged",floor==10&&j>0&&j!=27?64f:110f,110f);
                Invoke(stage,"HandleProgressChanged",(floor==0?.52f:floor==10?.84f:.35f)+j*.004f);
                float cd=Data(floor==0?"Tutorial":cast[0]).SkillCooldown;
                if(j==0||j>25){views[0].SetCooldown(.8f,1f);views[0].SetCooldown(0,0);}
                else views[0].SetCooldown(1-(j-1)*.15f/cd,cd-(j-1)*.15f);
                Canvas.ForceUpdateCanvases();
                var prev=RenderTexture.active;cam.Render();RenderTexture.active=target;
                tx.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=prev;
                File.WriteAllBytes(Path.Combine(dir,"HUD_"+floor+"_"+j+".png"),tx.EncodeToPNG());
            }
        }
        Object.Destroy(obj);Object.Destroy(cam.gameObject);Object.Destroy(tx);target.Release();Object.Destroy(target);
        Note("HUD done");
    }
}
