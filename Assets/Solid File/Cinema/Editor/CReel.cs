using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using System.IO;

public sealed partial class CCinemaCapture
{
    private readonly bool _camp;
    private Animator _rifle;
    private Light _flash;
    private Transform _muzzle;
    private ParticleSystem _burst;
    private Actor _boss;
    private Animator[] _people;
    private Light _pod;
    public void Cast()
    {
        if (_camp)
        {
            _people=_scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Animator>())
                .Where(a=>a.runtimeAnimatorController && a.runtimeAnimatorController.animationClips.Length>0).ToArray();
            foreach(var person in _people) {person.fireEvents=false;person.cullingMode=AnimatorCullingMode.AlwaysAnimate;person.Rebind();}
            _pod=Lamp(new Vector3(36.8f,1.2f,-29.9f),new Color(.22f,.88f,1),3);
            Lamp(new Vector3(31.58f,1.75f,-27),new Color(.55f,.82f,1),2);
            Lamp(new Vector3(35.7f,1.84f,-30),new Color(1,.68f,.45f),2);
            Lamp(new Vector3(35.42f,1.8f,-31.25f),new Color(1,.56f,.24f),2);
            return;
        }
        _boss=Spawn("Boss_ChemCyborg",0,0,0,0,1);
        _boss.root.localScale=Vector3.one*1.33f;
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/Player/Gun/PF_KA74.prefab");
        var gun=(GameObject)PrefabUtility.InstantiatePrefab(prefab,_scene);
        gun.SetActive(true);
        _rifle=gun.GetComponent<Animator>();
        _rifle.fireEvents=false;_rifle.cullingMode=AnimatorCullingMode.AlwaysAnimate;_rifle.Rebind();
        foreach(var b in gun.GetComponentsInChildren<Behaviour>(true)) if(b!=_rifle)b.enabled=false;
        _burst=gun.GetComponentsInChildren<ParticleSystem>(true).First();
        foreach(var p in _burst.GetComponentsInChildren<ParticleSystem>(true)){p.gameObject.SetActive(true);p.useAutoRandomSeed=false;p.randomSeed=42;}
        foreach(var r in gun.GetComponentsInChildren<SkinnedMeshRenderer>())r.updateWhenOffscreen=true;
        _muzzle=gun.GetComponentsInChildren<Transform>(true).First(x=>x.name=="Muzzle");
        _flash=Lamp(Vector3.zero,new Color(1,.38f,.077f),0);_flash.range=4;

    }
    private void Lens(Vector3 from,Vector3 to,float fov)
    {
        _camera.transform.position=from;
        _camera.transform.LookAt(to);
        _camera.fieldOfView=fov;
    }
    private void Home(int n)
    {
        foreach(var a in _people)
        {
            var clip=a.runtimeAnimatorController.animationClips[0];
            if(Seventh && a.name=="FemaleResearcher")
            {
                clip=a.runtimeAnimatorController.animationClips.First(x=>x.name=="Talk_with_Right_Hand_Open");
                clip.SampleAnimation(a.gameObject,Mathf.Min(clip.length-.01f,(n-566)/30f+.12f));
            }
            else clip.SampleAnimation(a.gameObject,(n/30f)%clip.length);
        }
        _pod.intensity=1+5*Mathf.SmoothStep(0,1,(n-496)/34f);
        float u;
        if(n<437||n>=1594)
        {
            u=n>=1594?1-(n-1594)/86f:(n-360)/77f;
            Lens(new Vector3(29.024f+.83f*u,1.06f-.19f*u,-34.703f+1.04f*u),new Vector3(34.5f,1.06f,-27),57-6*u);
        }
        else if(n<489)
        {
            u=(n-437)/52f;
            Lens(new Vector3(31.53f+.38f*u,1.28f,-27.39f+.35f*u),new Vector3(32.18f,1.02f,-25.95f),37);
        }
        else if(n<566)
        {
            u=(n-489)/77f;
            Lens(new Vector3(33.2f+1.03f*u,.8f+.26f*u,-30.51f-.27f*u),new Vector3(36.86f,.99f,-29.32f),49-9*u);
        }
        else if(n<617)
        {
            u=(n-566)/51f;
            Lens(new Vector3(35.07f+.47f*u,1.26f,-29.54f-.26f*u),new Vector3(36.29f,.99f,-28.71f),40);
        }
        else if(n<669)
        {
            u=(n-617)/52f;
            Lens(new Vector3(34.42f+.65f*u,.78f,-31.27f),new Vector3(36.71f,1.12f,-32.01f),43-8*u);
        }
        else
        {
            u=(n-669)/77f;
            Lens(new Vector3(33.52f+.98f*u,.93f,-29.88f+1.94f*u),new Vector3(37.16f,1.56f,-25.04f),46-13*u);
        }
    }
    private void Settle(Actor a)
    {
        a.skin.BakeMesh(_sample);
        _sample.GetVertices(_points);
        float y=float.MaxValue;
        var up=Quaternion.Inverse(a.skin.transform.rotation)*Vector3.up;
        foreach(var v in _points)y=Mathf.Min(y,Vector3.Dot(v,up));
        a.root.position+=Vector3.up*(-.19f-a.skin.transform.position.y-y);
    }
    private readonly System.Collections.Generic.Dictionary<string,GameObject> _fx = new();
    private Light _shock;
    private readonly System.Collections.Generic.List<Transform> _shafts=new();
    private void Arrows(int tick,Vector3 dest)
    {
        if(_shafts.Count==0)
        {
            var bright=Finish(new Color(1,.95f,.52f),true);
            var glow=Finish(new Color(.99f,.48f,.095f),true);
            for(int j=0;j<10;j++)
            {
                _shafts.Add(Block(Vector3.zero,Vector3.one,bright,0,"Sphere"));
                _shafts.Add(Block(Vector3.zero,Vector3.one,glow,0,"Sphere"));
            }
        }
        for(int j=0;j<10;j++)
        {
            float d=(tick-j*1.74f)/8f;
            var pos=dest+new Vector3(.42f*Mathf.Sin(j*2.6f),1.04f+.36f*Mathf.Cos(j*3.4f),.47f*Mathf.Sin(j*3.7f));
            var delta=new Vector3(3.4f,2.8f,(j%2==0?1:-1)*(1.54f+.3f*j));
            for(int k=0;k<2;k++)
            {
                var tr=_shafts[2*j+k];
                tr.gameObject.SetActive(d>=0&&d<1.03f);
                tr.position=pos+delta*(1-d+.145f*k);
                tr.rotation=Quaternion.LookRotation(delta);
                tr.localScale=k==0?new Vector3(.045f,.045f,.86f):new Vector3(.022f,.022f,1.52f);
            }
        }
    }
    private void Effect(string guid,string id,float time,float duration,Vector3 at,float scale)
    {
        if(time<0 || time>duration)return;
        if(!_fx.TryGetValue(id,out var obj))
        {
            obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)),_scene);
            foreach(var p in obj.GetComponentsInChildren<ParticleSystem>(true)){p.useAutoRandomSeed=false;p.randomSeed=123u+(uint)_fx.Count;}
            _fx[id]=obj;
        }
        obj.SetActive(true);obj.transform.position=at;obj.transform.localScale=Vector3.one*scale;
        foreach(var p in obj.GetComponentsInChildren<ParticleSystem>())
            p.Simulate(time+.002f,false,true,false);
    }
    private void Volley(int n,bool shot,Vector3 target)
    {
        foreach(var fx in _fx.Values)fx.SetActive(false);
        if(!_shock){_shock=Lamp(Vector3.zero,Color.white,0);_shock.range=5;}
        _shock.intensity=0;
        const string arrow="c8b0ea0c5b17ae44c822ed3d10b9b96c", comet="6795531b2ad890246a47816714b40274",fire="e5a86cce42f738b498451962af6854f8";
        int hit=n<1000?931:1491;
        var mark=n<1000?new Vector3(-5.25f,-.15f,1.43f):new Vector3(2,-.15f,.44f);
        if(!Seventh)Arrows(n-hit,mark);
        if(!Seventh)Effect(arrow,"arrow",(n-hit)/30f,2.15f,mark+Vector3.up*2.9f,.36f);
        if(n>=hit+7&&n<=hit+25){_shock.transform.position=mark+new Vector3(.55f,1.22f,0);_shock.color=new Color(1,.65f,.11f);_shock.intensity=4+2*Mathf.Sin(n*2);}
        float t=(n-1022)/30f;
        Vector3 center=new Vector3(-.3f,-.12f,.45f);
        for(int i=0;i<4;i++)
        {
            float dt=t-.25f*i;
            Vector3 pos=center+new Vector3(-i*.58f,0,(i%2==0?.94f:-.91f));
            Effect(comet,"rain"+i,dt,1.6f,pos+Vector3.up*2.42f,.9f);
            Effect(fire,"blast"+i,dt-.2f,1.03f,pos,.56f);
        }
        Effect(comet,"meteor",t-1.35f,1.73f,center,2.36f);
        Effect(fire,"impact",t-1.55f,1.89f,center,1.82f);
        if(t>=0&&t<3.2f)
        {
            _shock.transform.position=center+Vector3.up*1.45f;_shock.color=new Color(1,.27f,.034f);
            _shock.intensity=t<1.55f?3+3*Mathf.Sin(t*25):32*Mathf.Exp(-(t-1.55f)*4);
        }
        if(n>=1440&&n<1480)
        {
            float h=(n-1440)/30f;
            var at=new Vector3(3.15f,-.16f,.15f);
            Effect(fire,"slam",h,1.4f,at,1.06f);
            _shock.color=new Color(1,.36f,.09f);_shock.intensity=22*Mathf.Exp(-h*5);
            _shock.transform.position=at+Vector3.up;
            _camera.transform.Rotate(new Vector3(6*Mathf.Cos(h*49),1.8f*Mathf.Sin(h*53),3*Mathf.Cos(h*36))*Mathf.Exp(-5*h));
        }
        if(shot && (n<360||n>=1363||n<1022))
        {
            _shock.color=new Color(1,.45f,.19f);_shock.intensity=2.1f;
            _shock.transform.position=target+new Vector3(.5f,0,-.36f);
        }
    }
    private Actor _front;
    private bool Opening=>_directory.Contains("Prologue");
    private bool Seventh=>_directory.Contains("Cinema07")&&!Opening;
    private void Fight(int n)
    {
        int f=n*2;
        Pulse(f);
        foreach(var door in _doors)door.panel.position=door.start+Vector3.up*3.1f;
        bool final=n>=1131;
        bool firing=n<360 || (n>=900&&n<1131) || (n>=1363&&n<1530);
        int start=n<360?283:n<1131?900:1363;
        float t=(n-start)/30f;
        float u=(n-746)/30f;
        int beat=(n-start)%26;
        int age=beat%5; if((n>=1022&&n<1131)||(n>=1437&&n<1478)){beat=20;age=5;}
        bool shot=firing&&beat<15&&age<2;
        float kick=firing&&beat<15?Mathf.Exp(-age*1.18f):0;
        for(int i=0;i<_actors.Length;i++)
        {
            var a=_actors[i];
            bool lead=i==1&&n<360;
            bool active=!final && (n>=746 || i!=2);
            a.root.gameObject.SetActive(active);a.display.gameObject.SetActive(active);
            if(!active)continue;
            int tick=n<360?538+(n-283)*2:(int)(232+u*38);
            a.Sample(Mathf.Min(537,tick));
            if(n>=746)a.clip.SampleAnimation(a.animator.gameObject,(a.phase+(n-746)/30f*(a.runner?.54f:.69f))%a.clip.length);
            var p=a.root.position;
            if(n<360) p.x=lead?3.86f:Mathf.Min(2.48f,p.x-2.5f);
            else
            {
                float elapsed=(n-746)/30f;
                p.x=a.runner?-8.1f-(i==1?0:i==2?2.3f:4.68f)+(elapsed-154/30f)*1.96f:-6.34f-i*.77f+(elapsed-154/30f)*1.05f;
                if(n>=900)p.x=a.runner?-8.1f-(i==1?0:i==2?2.3f:4.68f)+t*2.1f:-6.34f-i*.77f+t*1.05f;
            }
            if(lead || (n>=900&&a.runner&&t>4.3f+(i==1?0:i==2?1.7f:3.15f)))
            {
                var clip=a.animator.runtimeAnimatorController.animationClips.First(x=>x.name=="dying_backwards");
                float death=lead?t+.32f:t-4.3f-(i==1?0:i==2?1.7f:3.15f);
                clip.SampleAnimation(a.animator.gameObject,Mathf.Min(death,clip.length-.01f));
                if(!lead)p.x-=death*2.1f;
            }
            if(Seventh&&i==1&&n>=940&&n<1022){var dead=a.animator.runtimeAnimatorController.animationClips.First(x=>x.name=="dying_backwards");dead.SampleAnimation(a.animator.gameObject,Mathf.Min((n-940)/28f,dead.length-.01f));p.x=-5.3f-Mathf.Min(.94f,(n-940)*.075f);}
            else if(i==1&&n>=940&&n<964)p.x-=.46f*Mathf.Sin((n-940)*.1309f);
            if(n>=1069&&!final)
            {
                float h=(n-1069)/30f;
                var down=a.animator.runtimeAnimatorController.animationClips.First(x=>x.name==(a.runner?"dying_backwards":"Electrocuted_Fall"));
                down.SampleAnimation(a.animator.gameObject,Mathf.Min(down.length-.01f,h*1.24f));
                p.x-=h*(a.runner?2.1f:1.05f)+Mathf.Min(.79f,h*2);
            }
            a.root.position=p; if(lead || n>=1069 || (a.runner&&n>=900)) Settle(a);
            a.Freeze();
        }
        _boss.root.gameObject.SetActive(final);_boss.display.gameObject.SetActive(final);
        Vector3 bp=new Vector3(-6.2f+Mathf.Min(8.24f,(n-1131)*.032f),-.19f,.44f);
        if(final)
        {
            string motion=n<1389?"walking_2_inplace":n<1479?"Charged_Ground_Slam":n<1530?"Hit_Reaction":"Skill_01";
            var c=_boss.animator.runtimeAnimatorController.animationClips.First(x=>x.name==motion);
            float sec=n<1389?(n-1131)/30f%c.length:n<1479?(n-1389)/30f:n<1530?(n-1479)/32f:(n-1530)/62f;
            c.SampleAnimation(_boss.animator.gameObject,Mathf.Min(sec,c.length-.01f));
            _boss.root.SetPositionAndRotation(bp,Quaternion.Euler(0,90,0));Settle(_boss);_boss.Freeze();
        }
        Vector3 subject=final?bp:_actors[0].root.position;
        _key.transform.position=subject+new Vector3(1.4f,2.77f,-1.28f);
        _key.transform.LookAt(subject+Vector3.up*(final?1.64f:1.13f));_key.intensity=final?8:4;
        if(firing)
        {
            var eye=new Vector3(5.53f,1.43f,n<360?1.18f:.54f);
            Vector3 target=final?bp+Vector3.up*1.69f:n<360?new Vector3(2.12f,1.14f,1.43f):_actors[Seventh&&n>=952&&n<1022?2:n<1030?1:n<1082?2:5].root.position+Vector3.up*1.37f;
            if(Seventh&&n>=952&&n<1022)target=Vector3.Lerp(_actors[1].root.position+Vector3.up*1.19f,target,Mathf.SmoothStep(0,1,(n-952)/11f));
            if(n>=1022&&n<1131)target=new Vector3(-1.1f,1.02f,.52f);
            if(n>=1395&&n<1478)target.y-=.37f;
            target.y+=kick*.065f;
            Lens(eye,target,66+kick);
            _camera.transform.Rotate(-kick*1.38f,kick*.39f*Mathf.Sin(n),kick*.73f);
            _rifle.gameObject.SetActive(true);
            var clip=_rifle.runtimeAnimatorController.animationClips.First(x=>x.name=="KA74-fire");
            clip.SampleAnimation(_rifle.gameObject,beat<15?age/30f:.065f);
            _rifle.transform.SetPositionAndRotation(eye+_camera.transform.rotation*new Vector3(.11f,-1.48f,.055f-.064f*kick),_camera.transform.rotation*Quaternion.Euler(-kick*2.9f,0,kick*1.32f));
            _flash.transform.position=_muzzle.position+_camera.transform.forward*.14f;
            _burst.transform.position=_muzzle.position+_camera.transform.forward*.085f;
            _burst.gameObject.SetActive(beat<15);
            if(beat<15)_burst.Simulate(.017f+age/30f,true,true,false);
        }
        else if(n<823)Lens(new Vector3(-3.12f-u*.36f,.36f,1.82f-u*.52f),new Vector3(-12,1.02f,0),38);
        else if(n<900)Lens(new Vector3(_actors[1].root.position.x+1.27f,.82f,3.06f),_actors[1].root.position+Vector3.up*1.18f,61);
        else if(n<1209)Lens(bp+new Vector3(2.6f,.14f,-1.12f+(n-1131)*.013f),bp+Vector3.up*.67f,37);
        else if(n<1286)Lens(bp+new Vector3(4.56f-(n-1209)*.025f,.57f,1.68f),bp+Vector3.up*1.55f,47);
        else if(n<1363)Lens(bp+new Vector3(1.85f,1.85f,.64f-(n-1286)*.018f),bp+Vector3.up*2.21f,38);
        else Lens(bp+new Vector3(3.79f-(n-1530)*.035f,.58f,-.95f),bp+Vector3.up*1.58f,54);
        _rifle.gameObject.SetActive(firing);
        _flash.intensity=shot?4.7f*kick:0;
        Volley(n,shot,subject+Vector3.up*1.3f);
        if(Seventh)Cover(n,bp);
        if(Opening)
        {
            if(_front==null)_front=Spawn("Runner",.31f,-7.55f,1.43f,3.94f,.89f,true);
            var a=_front;
            a.Sample(534);
            var dead=a.animator.runtimeAnimatorController.animationClips.First(x=>x.name=="dying_backwards");
            float dt=(n-958)/30f;
            dead.SampleAnimation(a.animator.gameObject,Mathf.Min(dt+.22f,dead.length-.01f));
            a.root.SetPositionAndRotation(new Vector3(4.08f-.89f*Mathf.Min(1,dt*1.66f),-.19f,.62f+.44f*Mathf.Min(1,dt)),Quaternion.Euler(0,90,0));
            Settle(a);a.Freeze();
            if(dt<.26f){_shock.transform.position=new Vector3(4.7f,1.5f,.26f);_shock.color=new Color(1,.38f,.1f);_shock.intensity=5*Mathf.Exp(-12*dt);}
        }
        foreach(var pair in _shadows)
        {
            pair.patch.gameObject.SetActive(pair.foot.gameObject.activeInHierarchy && pair.foot.position.y<.16f);
            pair.patch.position=new Vector3(pair.foot.position.x,-.181f,pair.foot.position.z);
            pair.patch.localScale=new Vector3(.71f,.38f,1);
        }
    }
    public void Shot(int n)
    {
        if(_camp)Home(n);else {if(n==283||n==746||n==1131||n==1363||n==1530)Fight(n); Fight(n);}
        var old=RenderTexture.active;
        try{
            _camera.Render();RenderTexture.active=_target;
            _pixels.ReadPixels(new Rect(0,0,_target.width,_target.height),0,0,false);
            File.WriteAllBytes(Path.Combine(_directory,"Film_"+n.ToString("D4")+".jpg"),_pixels.EncodeToJPG(96));
        }finally{RenderTexture.active=old;}
    }
    private static CCinemaCapture _reel;
    private static int _cursor,_stop;
    public static void Film(string output,int first,int last)
    {
        if(_reel!=null)throw new InvalidOperationException();
        _cursor=first;_stop=last;
        void Next()
        {
            try{
                bool camp=(_cursor>=360&&_cursor<746)||_cursor>=1594;
                if(_reel==null||_reel._camp!=camp)
                {
                    _reel?.Dispose();_reel=null;
                    _reel=new CCinemaCapture(output,1920,1,camp);if(!camp)_reel.Cast();
                }
                for(int j=0;j<4;j++){ _reel.Shot(_cursor++);if(_cursor>_stop||_cursor==360||_cursor==746||_cursor==1594)break;}
                if(_cursor<=_stop)return;
            }catch(Exception ex){Debug.LogException(ex);}
            EditorApplication.update-=Next;_reel?.Dispose();_reel=null;
        }
        EditorApplication.update+=Next;
    }
}




