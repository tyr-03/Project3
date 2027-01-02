using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;

public sealed partial class CCinemaCapture
{
    private static readonly float[] gait9={1.07f,.99f,.85f,.79f,1.18f,1.11f};
    private static readonly float[] offset9={0,.09f,.41f,.54f,.89f,.31f};
    private static readonly int[] gap9={0,5,13,17,26};
    private static readonly string[] falls9={"Female/Shot_in_the_Back_and_Fall","Runner/dying_backwards","Boss/falling_down","Male/Electrocuted_Fall","Male/Hit_Reaction","Boss_Hulking/Dead"};
    private static void Fall9(Actor a,int i,float h)
    {
        var c=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Features/Enemy/Animations/"+falls9[i]+".anim");
        float w=Mathf.SmoothStep(0,1,h*new[]{5f,6f,4.5f,7f,6f,5f}[i]);
        var bones=a.skin.bones;
        var p=bones.Select(b=>b.localPosition).ToArray();
        var size=bones.Select(b=>b.localScale).ToArray();
        float sec=new[]{.16f,.12f,.02f,.19f,0,.08f}[i]+h*new[]{1.34f,1.13f,1.07f,1.69f,.95f,1.36f}[i];
        React9(a,c,sec,w);
        for(int j=0;j<bones.Length;j++){bones[j].localScale=size[j];bones[j].localPosition=p[j];}
    }
    private bool FirstTake9=>_directory.EndsWith("breach");
    private readonly int[] order9={1,0,2,3,4};
    private Material _bolt9,_blue9;
    private Light _arcA9,_arcB9;
    private static void React9(Actor a,AnimationClip clip,float sec,float blend)
    {
        var bones=a.skin.bones;
        var turns=bones.Select(b=>b.localRotation).ToArray();
        var pos=bones.Select(b=>b.localPosition).ToArray();
        clip.SampleAnimation(a.animator.gameObject,Mathf.Min(clip.length-.01f,sec));
        for(int i=0;i<bones.Length;i++)
        {
            bones[i].localRotation=Quaternion.Slerp(turns[i],bones[i].localRotation,blend);
            bones[i].localPosition=Vector3.Lerp(pos[i],bones[i].localPosition,blend);
        }
    }
    readonly System.Collections.Generic.List<LineRenderer> ribbons9=new();
    int ribbonIndex;
    private void Arc9(Vector3 src,Vector3 dst,int seed,float width,bool branch)
    {
        Vector3 prev=src;
        var rng=new System.Random(seed*131+Mathf.RoundToInt(src.z*210));
        float Rnd()=>2f*(float)rng.NextDouble()-1;
        var axis=(dst-src).normalized;
        float len=(dst-src).magnitude;
        int count=branch?5:Mathf.Clamp(Mathf.CeilToInt(len*12),14,66);
        float amp=Mathf.Min(len*.07f,.23f);
        var side=Vector3.Cross(axis,new Vector3(.3f,1,.5f)).normalized;
        var up=Vector3.Cross(axis,side);
        var curve=(side*Rnd()+up*Rnd())*amp;
        var step=Vector3.zero;
        if(ribbonIndex==ribbons9.Count)ribbons9.Add(Create<LineRenderer>());
        var ribbon=ribbons9[ribbonIndex++];
        ribbon.enabled=true;ribbon.sharedMaterial=_blue9;ribbon.useWorldSpace=true;
        ribbon.positionCount=count+1;ribbon.SetPosition(0,src);
        ribbon.startWidth=width*14;ribbon.endWidth=width*(branch?.9f:9f);
        ribbon.numCornerVertices=3;ribbon.numCapVertices=3;
        for(int i=1;i<=count;i++)
        {
            float p=i/(float)count;
            step=step*.58f+(side*Rnd()+up*Rnd())*amp*.47f;
            var d=Vector3.Lerp(src,dst,p)+(curve+step)*Mathf.Sin(p*Mathf.PI);
            var v=(d-prev)*.075f;
            float thick=width*(1-.52f*p)*(1+.18f*Rnd());
            ribbon.SetPosition(i,d);
            if(!branch && i<count-2 && rng.NextDouble()<.105)
                Arc9(d,d+(axis*.82f+side*Rnd()+up*Rnd())*Mathf.Min(.44f,len*.27f),seed+i,width*.29f,true);
            prev=d;
        }
    }
    private void Lightning9(int n,Vector3 boss)
    {
        bool big=n>=1363;
        int tick=n-(big?1495:947);
        if(!_arcA9)
        {
            _arcA9=Lamp(Vector3.zero,new Color(.29f,.47f,1),0);
            _arcB9=Lamp(Vector3.zero,new Color(.53f,.77f,1),0);
            _arcA9.range=6;_arcB9.range=5;
            _bolt9=Finish(new Color(1,1,1),true);
            _blue9=new Material(Shader.Find("Hidden/GenesisLab/Plasma9"));_props.Add(_blue9);
        }
        _arcA9.intensity=_arcB9.intensity=0;
        var src=new Vector3(3.96f,1.19f,-1.78f);
        if(tick>=-9&&tick<0)
        {
            _arcA9.transform.position=src;
            _arcA9.intensity=5*Mathf.Pow((tick+13)/13f,2);
            
        }
        for(int j=0;j<(big?1:5);j++)
        {
            int t=tick-gap9[j];
            var dst=big?boss+new Vector3(.54f,1.75f,.15f):_actors[order9[j]].root.position+new Vector3(.12f,1.2f,0);
            if(t>=0&&t<(big?15:8))
            {
                var end=Vector3.Lerp(src,dst,Mathf.Min(1,(t+1)/3f));
                Arc9(src,end,n/2+j,.016f*(1-.035f*t),false);
                _arcA9.transform.position=Vector3.Lerp(src,end,.67f);
                _arcA9.intensity=2+1*Mathf.Cos(t*3);
            }
            if(t>=2&&t<25)
            {
                _arcB9.transform.position=dst+Vector3.right*.48f;
                _arcB9.intensity=(big?8:7)*Mathf.Exp(-.23f*(t-2));
                Sparks(dst,t-2,17,1.08f,8*j);
                if(t<16){
                    var ground=new Vector3(dst.x,-.14f,dst.z);
                    Arc9(dst,ground+new Vector3(.12f,0,.32f),n/2+j,.009f,false);
                    Arc9(dst,dst+new Vector3(.17f,.38f,-.34f),n/3,.011f,true);
                    if(big)Arc9(dst,ground+new Vector3(.34f,0,-.48f),n,.014f,false);
                }
                if(j==0)_camera.transform.Rotate(1.48f*Mathf.Sin(t*2)*Mathf.Exp(-.24f*(t-2)),0,0);
            }
            src=dst;
        }
    }
    private void Cross9(int n,Vector3 boss)
    {
        if(!_port)
        {
            _port=Lamp(Vector3.zero,new Color(1,.54f,.17f),0);
            _starboard=Lamp(Vector3.zero,new Color(.46f,.77f,1),0);
            _strike=Lamp(Vector3.zero,new Color(1,.5f,.12f),0);
            _gold=Finish(new Color(1,.69f,.24f),true);
            _ice=Finish(new Color(.66f,.91f,1),true);
            _hot=Finish(new Color(1,1,.86f),true);
            _ember=Finish(new Color(1,.32f,.045f),true);
        }
        _used=0;
        _port.intensity=_starboard.intensity=_strike.intensity=0;
        bool big=n>=1131;
        int start=big?1363:900;
        for(int side=0;side<2;side++)
        {
            int sign=side==0?-1:1;
            var lamp=side==0?_port:_starboard;
            var origin=new Vector3(4.9f,side==0?1.19f:1.52f,.54f+1.55f*sign);
            lamp.transform.position=origin;
            for(int j=0;j<18;j++)
            {
                int index=start+(side==0?4:12)+j/2*(side==0?21:31)+j%2*(side==0?5:8);
                int dt=n-index;
                if(dt<0||dt>12||index>=1406&&index<1475||index>=927&&index<996||index>=1484||n>=1530)continue;
                Vector3 mark=big?boss+new Vector3(.4f,1.65f+.28f*Mathf.Sin(j),.32f*Mathf.Cos(j)): _actors[side==0?4:3].root.position+new Vector3(.16f,1.32f+.12f*Mathf.Sin(j),.1f*Mathf.Cos(j));
                if(dt<3)
                {
                    float p=dt*.333f;
                    var a=Vector3.Lerp(origin,mark,p);
                    var b=Vector3.Lerp(origin,mark,p+.34f);
                    Stroke(a,b,big?.013f:.019f,side==0?_gold:_ice);
                    Stroke(Vector3.Lerp(a,b,.83f),b,.024f,_hot);
                    if(dt==0)lamp.intensity=3.5f;
                }
                if(dt==3){_strike.transform.position=mark+Vector3.right*.33f;_strike.intensity=3;}
                Sparks(mark,dt-3,9,.78f,j);
            }
        }

        if(n>=952&&n<996)
        {
            float k=(n-952)/44f;
            Lens(new Vector3(-.42f-k*1.44f,.91f+k*.57f,2.57f-k*.44f),new Vector3(-5.30f,1.10f,.74f-k*.85f),46);
            _rifle.gameObject.SetActive(false);_flash.intensity=0;
        }
        ribbonIndex=0;foreach(var r in ribbons9)r.enabled=false;Lightning9(n,boss);
        if(n>=907&&n<952){
           float et=(n-907)/30f;
           for(int j=0;j<6;j++){
              Vector3 pos=_actors[j].root.position;
              Effect("e736f8279a083ec4d820ee609f366d25","slow"+j,et-j*.024f,1.79f,new Vector3(pos.x,-.16f,pos.z),.28f*(1-Mathf.SmoothStep(0,1,(et-1.03f)/.45f)));
           }
           for(int j=0;j<5;j++){
              var pos=_actors[j].root.position;
              for(int q=0;q<6;q++){
                  float turn=et*4.1f+q*2.4f+j*2;
                  float lift=Mathf.Repeat(et*.76f+q*.382f+j*.27f,1);
                  Vector3 a=new Vector3(pos.x+.36f*Mathf.Cos(turn),-.12f+lift*.89f,pos.z+.36f*Mathf.Sin(turn));
                  Stroke(a,a+Vector3.up*.082f,.018f*Mathf.Sin(lift*3.14f),_ice);
              }
           }
           _starboard.transform.position=new Vector3(-4,.5f,.48f);
           _starboard.intensity=3.8f*Mathf.Exp(-et*2f);
           _starboard.color=new Color(.66f,.22f,1);
        }
        if(n>=1460&&n<1495){
           float ht=(n-1460)/30f;
           Effect("e54baf4aa0410914cb5e0714938db856","heal",ht,1.17f,new Vector3(5.11f,.05f,.54f),.82f);
           _port.transform.position=new Vector3(5,1.8f,.54f);
           _port.color=new Color(.12f,1f,.57f);
           _port.intensity=2.3f*Mathf.Exp(-ht*3);
        }
        if(n>=1408&&n<1450)
        {
            float u=(n-1408)/32f;
            Lens(boss+new Vector3(2.12f-.42f*u,.44f,2.48f),boss+new Vector3(.46f,1.53f-.76f*u,0),56+u*4);
            _rifle.gameObject.SetActive(false);
            _flash.intensity=0;
        }
        if(n>=1441&&n<1467)
        {
            float t=n-1441;
            for(int i=0;i<26;i++)
            {
                var v=new Vector3(Mathf.Cos(i*7.4f),0,Mathf.Sin(i*7.4f));
                var a=new Vector3(3.02f,-.14f,.15f)+v*(.07f*t);
                Sparks(a,t-i%5,3,1.4f,i);
            }
            _camera.transform.Rotate(3.7f*Mathf.Cos(t*1.11f)*Mathf.Exp(-.2f*t),0,-1.3f*Mathf.Exp(-.2f*t));_camera.transform.position+=Vector3.right*(.26f*(1-Mathf.Exp(-t)) *Mathf.Exp(-.12f*t));
        }

        if(n>=1500)
        {
            float t=(n-1497)/48f;
            Lens(boss+new Vector3(3.32f-1.27f*t,.86f+.29f*t,1.48f-1.72f*t),boss+Vector3.up*(1.69f+.19f*t),49-6*t);
            _rifle.gameObject.SetActive(false);_flash.intensity=0;
        }
        for(int i=_used;i<_lines.Count;i++)_lines[i].gameObject.SetActive(false);
    }
    private void Fight9(int n)
    {
        int f=n*2;
        Pulse(f);
        foreach(var door in _doors)door.panel.position=door.start+Vector3.up*3.1f;
        bool final=n>=1131;
        bool firing=n<360 || (n>=900&&n<1131) || (n>=1363&&n<1550);
        int start=n<360?283:n<1131?900:1363;
        float t=(n-start)/30f;
        float u=(n-746)/30f;
        int beat=(n-start)%26;
        int age=beat%5; if((FirstTake9&&(n<962||n>=1022))||(!FirstTake9&&n>=927&&n<1004)||(n>=1408&&n<1478)||n>=1485){beat=20;age=5;}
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
            float speed=(a.runner?2.1f:1.05f)*gait9[i];
            float time=(n-900)/30f;
            var p=a.root.position;
            int link=Array.IndexOf(order9,i);
            int hit=FirstTake9?new[]{1069,1031,1046,1061,1078,1073}[i]:link>=0?949+gap9[link]:5000;
            float h=Mathf.Max(0,(n-hit)/30f);
            float walk=time-h;
            float slow=FirstTake9?0:Mathf.Clamp(walk-(7+i*.75f)/30f,0,2f);
            float stride=(walk-.4f*slow)*gait9[i]+.032f*Mathf.Sin(walk*3+i);
            if(!FirstTake9)stride+=.47f;
            a.clip.SampleAnimation(a.animator.gameObject,Mathf.Repeat(a.phase+offset9[i]+stride*(a.runner?.48f:.71f),a.clip.length));
            p.x=(a.runner?-8.1f-(i==1?0:i==2?2.3f:4.68f):-6.34f-i*.77f)+(a.runner?2.1f:1.05f)*stride;
            p.z+=.127f*Mathf.Sin(walk*1.44f+i*1.65f);
            if(i==5)p.x-=1.21f;
            if(n>=hit)
            {
                Fall9(a,i,h);
                float transfer=Mathf.SmoothStep(0,1,h*1.6f);
                p.x+=transfer*new[]{.63f,-.78f,-.49f,-.09f,-.36f,.55f}[i];
                p.z+=transfer*new[]{.22f,.21f,-.36f,.18f,-.14f,.12f}[i];
                a.root.rotation=Quaternion.Euler(0,90+transfer*new[]{-21,16,-35,12,29,53}[i],0);
            }
            a.root.position=p;
            if(n>=hit)Settle(a);else a.Ground(_sample,_points);
            a.Freeze();
        }
        _boss.root.gameObject.SetActive(final);_boss.display.gameObject.SetActive(final);
        Vector3 bp=new Vector3(-6.2f+Mathf.Min(8.24f,(n-1131)*.032f),-.19f,.44f);
        if(final)
        {
            string motion=n<1389?"walking_2_inplace":n<1497?"Charged_Ground_Slam":n<1550?"Hit_Reaction":"Skill_01";
            var c=_boss.animator.runtimeAnimatorController.animationClips.First(x=>x.name==motion);
            float sec=n<1389?(n-1131)/30f%c.length:n<1497?(n-1389-Mathf.Clamp(n-1441,0,5)*.7f)/30f:n<1550?(n-1497)/31f:(n-1530)/62f;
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
            if(FirstTake9)
            {
                target=Vector3.Lerp(new Vector3(4.08f,1.26f,1.43f),new Vector3(-1.1f,1.04f,.52f),Mathf.SmoothStep(0,1,(n-978)/19f));
                eye=new Vector3(5.53f,1.23f+.20f*Mathf.SmoothStep(0,1,(n-958)/42f),1.33f-.79f*Mathf.SmoothStep(0,1,(n-969)/34f));
            }
            else if(!final)target=Vector3.Lerp(target,new Vector3(-5,1.08f,.46f),Mathf.SmoothStep(0,1,(n-933)/15f));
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
        Volley(n>=1440&&n<1480?n-1:n,shot,subject+Vector3.up*1.3f);
        foreach(var line in _shafts)line.gameObject.SetActive(false);
        if(!FirstTake9)
        {
            if(!final||n<1439||n>=1480){foreach(var fx in _fx.Values)fx.SetActive(false);if(!shot)_shock.intensity=0;}
            Cross9(n,bp);
        }
        else
        {
            if(_front==null)_front=Spawn("Runner",.31f,-7.55f,1.43f,3.94f,.89f,true);
            var a=_front;
            a.Sample(544+Mathf.Min(18,2*(n-958)));
            float dt=Mathf.Max(0,(n-962)/30f);
            if(dt>0)
            {
                var dead=a.animator.runtimeAnimatorController.animationClips.First(x=>x.name=="dying_backwards");
                React9(a,dead,dt+.19f,Mathf.SmoothStep(0,1,dt*5));
                a.root.position+=new Vector3(-.67f,0,.48f)*Mathf.SmoothStep(0,1,dt*1.57f);
            }
            a.Freeze();
            if(n>=962&&n<=967){_shock.transform.position=new Vector3(4.55f,1.33f,1.46f);_shock.color=new Color(1,.48f,.15f);_shock.intensity=5*Mathf.Exp(-12*dt);}
        }
        foreach(var pair in _shadows)
        {
            pair.patch.gameObject.SetActive(pair.foot.gameObject.activeInHierarchy && pair.foot.position.y<.16f);
            pair.patch.position=new Vector3(pair.foot.position.x,-.181f,pair.foot.position.z);
            pair.patch.localScale=new Vector3(.71f,.38f,1);
        }
    }
    public void Shot9(int n)
    {
        if(_camp)
        {
            foreach(var person in _people)person.gameObject.SetActive(false);
            float k=n/66f;
            _pod.intensity=1.2f+Mathf.SmoothStep(0,5,k)+6*Mathf.Exp(-Mathf.Abs(n-54)*.21f);
            if(n<30)Lens(new Vector3(32.88f+k*2,1.04f,-30.38f+k),new Vector3(36.86f,1.18f,-29.32f),42);
            else Lens(new Vector3(35.21f+k*.43f,.85f+k*.43f,-30.42f+.72f*k),new Vector3(36.93f,1.25f,-29.33f),47);
        }
        else if(n<600)
        {
            Evaluate(n);
            for(int i=0;i<_actors.Length;i++)
            {
                if(i==1||i==0)continue;
                var a=_actors[i];a.rate=(a.runner?.88f:.96f)*gait9[i];a.phase=offset9[i];
                a.speed=new[]{1.418f,3.94f,3.41f,1.17f,1.58f,3.79f}[i];
                a.Sample(n);a.Freeze();
            }
        }
        else Fight9(n);
        var old=RenderTexture.active;
        try{
            _camera.Render();RenderTexture.active=_target;
            _pixels.ReadPixels(new Rect(0,0,_target.width,_target.height),0,0,false);
            File.WriteAllBytes(Path.Combine(_directory,"Film_"+n.ToString("D4")+".jpg"),_pixels.EncodeToJPG(96));
        }finally{RenderTexture.active=old;}
    }

    public static void ShootNine(string root){Finish9(root,0);}
    public static void Finish9(string root,int from,int stop=7)
    {
        if(_reel!=null)throw new InvalidOperationException();
        int[] first={0,958,900,1363,300,781,858},last={66,1110,1010,1546,542,822,899};
        int i=from,n=first[from];
        void Next()
        {
            try
            {
                if(_reel==null)
                {
                    _reel=new CCinemaCapture(Path.Combine(root,new[]{"pod","breach","chain","titan","approach","hall","hall"}[i]),1920,1,i==0);
                    if(i>0){_reel.Cast();if(n>=600)_reel.Fight9(n);else {_reel._boss.root.gameObject.SetActive(false);_reel._boss.display.gameObject.SetActive(false);_reel._rifle.gameObject.SetActive(false);}}
                }
                for(int j=0;j<4&&n<=last[i];j++){_reel.Shot9(n);n+=i==4?2:1;}
                if(n<=last[i])return;
                _reel.Dispose();_reel=null;
                if(++i<stop){n=first[i];return;}
            }
            catch(Exception ex){Debug.LogException(ex);}
            EditorApplication.update-=Next;_reel?.Dispose();_reel=null;
        }
        EditorApplication.update+=Next;
    }
}
