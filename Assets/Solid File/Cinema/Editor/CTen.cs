using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;

public sealed partial class CCinemaCapture
{
    private static readonly float[] gait10={1.07f,.99f,.85f,.79f,1.18f,1.11f};
    private static readonly float[] offset10={0,.09f,.41f,.54f,.89f,.31f};
    private static readonly int[] gap10={0,5,13,17,26};
    private static readonly string[] falls10={"Female/Shot_in_the_Back_and_Fall","Runner/dying_backwards","Boss/falling_down","Male/Electrocuted_Fall","Runner/dying_backwards","Boss_Hulking/Dead"};
    private static void Fall10(Actor a,int i,float h)
    {
        var c=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Features/Enemy/Animations/"+falls10[i]+".anim");
        float w=Mathf.SmoothStep(0,1,h*new[]{5f,6f,4.5f,7f,6f,5f}[i]);
        var bones=a.skin.bones;
        var p=bones.Select(b=>b.localPosition).ToArray();
        var size=bones.Select(b=>b.localScale).ToArray();
        float sec=new[]{.16f,.12f,.02f,.19f,0,.08f}[i]+h*new[]{1.34f,1.13f,1.07f,1.69f,.95f,1.36f}[i];
        React10(a,c,sec,w);
        for(int j=0;j<bones.Length;j++){bones[j].localScale=size[j];bones[j].localPosition=p[j];}
    }
    private bool FirstTake10=>_directory.EndsWith("breach");
    private readonly int[] order10={1,0,2,3,4};
    private Material _bolt10,_blue10;
    private Light _arcA10,_arcB10;
    private static void React10(Actor a,AnimationClip clip,float sec,float blend)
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
    readonly System.Collections.Generic.List<LineRenderer> ribbons10=new();
    int ribbonIndex10;
    private void Arc10(Vector3 src,Vector3 dst,int seed,float width,bool branch)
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
        if(ribbonIndex10==ribbons10.Count)ribbons10.Add(Create<LineRenderer>());
        var ribbon=ribbons10[ribbonIndex10++];
        ribbon.enabled=true;ribbon.sharedMaterial=_blue10;ribbon.useWorldSpace=true;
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
                Arc10(d,d+(axis*.82f+side*Rnd()+up*Rnd())*Mathf.Min(.44f,len*.27f),seed+i,width*.29f,true);
            prev=d;
        }
    }
    private void Lightning10(int n,Vector3 boss)
    {
        bool big=n>=1363;
        int tick=n-(big?1495:947);
        if(!_arcA10)
        {
            _arcA10=Lamp(Vector3.zero,new Color(.29f,.47f,1),0);
            _arcB10=Lamp(Vector3.zero,new Color(.53f,.77f,1),0);
            _arcA10.range=6;_arcB10.range=5;
            _bolt10=Finish(new Color(1,1,1),true);
            _blue10=new Material(Shader.Find("Hidden/GenesisLab/Plasma9"));_props.Add(_blue10);
        }
        _arcA10.intensity=_arcB10.intensity=0;
        var src=new Vector3(3.96f,1.19f,-1.78f);
        if(tick>=-9&&tick<0)
        {
            _arcA10.transform.position=src;
            _arcA10.intensity=5*Mathf.Pow((tick+13)/13f,2);
            
        }
        for(int j=0;j<(big?1:5);j++)
        {
            int t=tick-gap10[j];
            var dst=big?boss+new Vector3(.54f,1.75f,.15f):_actors[order10[j]].root.position+new Vector3(.12f,1.2f,0);
            if(t>=0&&t<(big?15:8))
            {
                var end=Vector3.Lerp(src,dst,Mathf.Min(1,(t+1)/3f));
                Arc10(src,end,n/2+j,.016f*(1-.035f*t),false);
                _arcA10.transform.position=Vector3.Lerp(src,end,.67f);
                _arcA10.intensity=2+1*Mathf.Cos(t*3);
            }
            if(t>=2&&t<25)
            {
                _arcB10.transform.position=dst+Vector3.right*.48f;
                _arcB10.intensity=(big?8:7)*Mathf.Exp(-.23f*(t-2));
                Sparks(dst,t-2,17,1.08f,8*j);
                if(t<16){
                    var ground=new Vector3(dst.x,-.14f,dst.z);
                    Arc10(dst,ground+new Vector3(.12f,0,.32f),n/2+j,.009f,false);
                    Arc10(dst,dst+new Vector3(.17f,.38f,-.34f),n/3,.011f,true);
                    if(big)Arc10(dst,ground+new Vector3(.34f,0,-.48f),n,.014f,false);
                }
                if(j==0)_camera.transform.Rotate(1.48f*Mathf.Sin(t*2)*Mathf.Exp(-.24f*(t-2)),0,0);
            }
            src=dst;
        }
    }
    private void Cross10(int n,Vector3 boss)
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
            Lens(new Vector3(-.05f-k*1.17f,.91f+k*.57f,1.87f-k*.23f),new Vector3(-5.30f,1.10f,.74f-k*.85f),46);
            _rifle.gameObject.SetActive(false);_flash.intensity=0;
        }
        ribbonIndex10=0;foreach(var r in ribbons10)r.enabled=false;Lightning10(n,boss);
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
    private bool set10;
    private Material lamp10,steel10,tail10;
    private void StageTen(bool boss)
    {
        if(set10)return;
        set10=true;
        var metal=Finish(new Color(.125f,.162f,.18f));
        steel10=Finish(new Color(.27f,.31f,.32f));
        var dark=Finish(new Color(.035f,.052f,.062f));
        var stripe=Finish(new Color(.77f,.38f,.06f));
        lamp10=Finish(boss?new Color(1,.23f,.03f):new Color(.18f,.87f,1),true);
        foreach(var a in _alarms){a.color=boss?new Color(1,.19f,.025f):new Color(.07f,.51f,.96f);}
        foreach(int sign in new[]{-1,1})
        for(int i=0;i<6;i++)
        {
            float x=4.5f-i*3.42f;
            float z=sign*3.06f;
            void Part(float dx,float y,float dz,float w,float h,float d,Material mat)
            {Block(new Vector3(x+dx,y,z+dz*sign),new Vector3(w,h,d),mat);}
            Part(0,1.46f,0,.32f,3.32f,.46f,metal);
            Part(.17f,1.45f,-.225f,.052f,3.2f,.086f,dark);
            Part(0,2.72f,-.26f,.19f,.39f,.03f,lamp10);
            Part(0,.17f,-.08f,.42f,.68f,.51f,dark);
            Part(0,.47f,-.08f,.427f,.063f,.522f,stripe);
            Part(0,3.04f,-1.52f,.32f,.27f,3.26f,metal);
            Part(0,2.90f,-1.81f,.074f,.034f,1.98f,lamp10);
            Part(-1.65f,-.177f,-.91f,3.12f,.014f,.048f,boss?stripe:steel10);
            if(i%2==0) Lamp(new Vector3(x,2.45f,z*.78f),boss?new Color(1,.29f,.035f):new Color(.13f,.63f,1),2.65f);
            if(boss){
                if(i==1&&sign<0||i==3&&sign>0)continue;
                Part(-1.67f,1.38f,.28f,2.98f,3.11f,.46f,dark);
                for(int j=0;j<12;j++) Part(-1.67f,.03f+j*.218f,-.003f,2.78f,.128f,.15f,metal);
                Part(-1.67f,2.68f,-.048f,2.49f,.065f,.1f,lamp10);
                for(int j=0;j<2;j++) Part(-.43f-j*2.49f,1.28f,-.096f,.057f,2.47f,.08f,stripe);
            }else{
                if((i+(sign>0?0:1))%3==0||i==0)continue;
                for(int j=0;j<2;j++){
                    if(j==1&&i%2==1)continue;
                    var at=new Vector3(x-.92f-j*1.51f,1.41f,sign*3.45f);
                    Block(at,new Vector3(1.22f,1.56f,1.22f),metal,0,"Cylinder");
                    foreach(float y in new[]{-.96f,.76f,.96f,1.29f,-1.28f})
                        Block(at+Vector3.up*y,new Vector3(1.26f,.036f,1.26f),y==.76f?lamp10:steel10,0,"Cylinder");
                    Part(-.92f-j*1.51f,1.31f,-.22f,.043f,1.37f,.055f,lamp10);
                }
            }
        }
    }
    private readonly System.Collections.Generic.Dictionary<Transform,Vector3> stance10=new();
    private void PlantTen(Actor a)
    {
        var feet=a.skin.bones.Where(b=>b.name.EndsWith("ToeBase")).ToArray();
        if(feet.Length<2)return;
        var foot=feet.OrderBy(f=>f.position.y).First();
        float y=foot.position.y;
        if(y<-.10f && stance10.TryGetValue(foot,out var old)){
           var d=old-foot.position;d.y=0;
           if(d.magnitude<.116f)a.root.position+=d*.83f;
        }
        foreach(var f in feet)if(f!=foot||y>-.10f)stance10.Remove(f);else stance10[f]=f.position;
        if(y<-.19f||(!a.runner&&y<-.08f))a.root.position+=Vector3.up*Mathf.Clamp(-.155f-y,-.038f,.064f);
    }
    private void BarrageTen(int n)
    {
        if(n<1022)return;
        foreach(var fx in _fx.Values)fx.SetActive(false);
        _used=0;
        const string comet="6795531b2ad890246a47816714b40274", fire="e5a86cce42f738b498451962af6854f8";
        if(!_ember){_ember=Finish(new Color(1,.29f,.042f),true);_hot=Finish(new Color(1,1,.76f),true);_gold=Finish(new Color(1,.58f,.04f),true);_ice=_hot;}
        float shake=0;
        Vector3 center=new Vector3(-.84f,-.145f,.35f);
        for(int i=0;i<5;i++){
           bool big=i==4;
           float clock=n<=1070?n:1070+(n-1070)*.36f;
           float f=clock-1022-(big?42:i*7.5f);
           if(f<0)continue;
           var p=big?center:new Vector3(new[]{-.10f,-1.77f,-2.58f,.68f}[i],-.15f,new[]{1.39f,-1.21f,1.06f,-.39f}[i]);
           var v=new Vector3(-.25f,.95f,(i%2==0?.2f:-.22f));
           Effect(comet,"stone"+i,f/30f,1.38f,p+Vector3.up*(big?2.65f:2.12f),big?3f:.90f);
           if(f<6){
              var end=p+v*(6-f)*.53f;
              if(!tail10){tail10=new Material(Shader.Find("Hidden/GenesisLab/MeteorTen"));_props.Add(tail10);}
              Stroke(end-v*.41f,end+v*3.48f,big?2.56f:1.10f,tail10);
              for(int q=0;q<15;q++){
                  float ang=q*1.85f+f*.38f;
                  var offset=(big?.48f:.22f)*new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang))*(.44f+q*.058f);
                  var a=end+offset+v*(Mathf.Repeat(q*.573f+f*.24f,1.74f));
                  Stroke(a,a+v*(.10f+.022f*q),big?.026f:.012f,q%3==0?_hot:_gold);
              }
              _shock.transform.position=end+Vector3.right*.65f;
              _shock.intensity=big?15:4;
           }else{
              float age=f-6;
              Effect(fire,"break"+i,age/30f,1.72f,p,big?2.50f:.68f);
              Sparks(p+Vector3.up*.21f,age,big?48:12,big?2.52f:1.14f,71+i);
              shake+=Mathf.Exp(-age*(big?.40f:.48f))*(big?3.55f:.74f);
              if(big){_shock.transform.position=p+new Vector3(.84f,1.23f,.12f);_shock.intensity=47*Mathf.Exp(-age*.16f);}
           }
        }
        if(n>=1032){
           _rifle.gameObject.SetActive(false);
           float k=(n-1032)/78f;
           float power=Mathf.SmoothStep(0,1,(n-1070)/38f);
           Lens(new Vector3(3.25f+1.31f*k-.97f*power,.55f+.47f*k-.32f*power,2.27f-1.45f*k-.52f*power),center+Vector3.up*(1.21f-.11f*power),59+6*k-11*power);
        }
        _camera.transform.Rotate(shake*Mathf.Cos(n*1.87f),shake*.31f*Mathf.Sin(n),shake*.44f*Mathf.Cos(n*2.43f));
        for(int i=_used;i<_lines.Count;i++)_lines[i].gameObject.SetActive(false);
    }
    private Animator flankTen;
    private Transform muzzleTen;
    private ParticleSystem flashTen;
    private void SecondTen(int n,Vector3 mark)
    {
        if(!flankTen){
           var pf=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/Player/Gun/PF_Shotgun.prefab");
           var gun=(GameObject)PrefabUtility.InstantiatePrefab(pf,_scene);
           flankTen=gun.GetComponent<Animator>();
           foreach(var b in gun.GetComponentsInChildren<Behaviour>(true))if(b!=flankTen)b.enabled=false;
           flankTen.fireEvents=false;flankTen.cullingMode=AnimatorCullingMode.AlwaysAnimate;flankTen.Rebind();
           muzzleTen=gun.GetComponentsInChildren<Transform>(true).First(z=>z.name=="Muzzle");
           flashTen=gun.GetComponentsInChildren<ParticleSystem>(true).First();
           foreach(var r in gun.GetComponentsInChildren<SkinnedMeshRenderer>())r.updateWhenOffscreen=true;
        }
        int age=n-874;
        var cl=flankTen.runtimeAnimatorController.animationClips.First(c=>c.name.ToLower().Contains("fire"));
        cl.SampleAnimation(flankTen.gameObject,Mathf.Clamp(age/30f,0,cl.length-.01f));
        Vector3 pos=new Vector3(5.29f,1.5f,2.05f);
        var dir=Quaternion.LookRotation(mark-pos);
        flankTen.transform.SetPositionAndRotation(pos+dir*new Vector3(.11f,-1.48f,.055f),dir);
        flashTen.gameObject.SetActive(age>=0&&age<=6);
        if(age>=0&&age<=6){
           flashTen.transform.position=muzzleTen.position+dir*Vector3.forward*.09f;
           flashTen.Simulate(.015f+age/30f,true,true,false);
           _starboard.transform.position=muzzleTen.position;_starboard.intensity=6*Mathf.Exp(-age*.9f);
           if(age<2)Stroke10(muzzleTen.position,mark);
        }
    }
    private void SupportTen(int n)
    {
        if(n<858||n>=900)return;
        float u=(n-858)/42f;
        var pos=new Vector3(5.63f,1.46f,1.26f);
        var mark=_actors[1].root.position+Vector3.up*1.15f;
        var dir=Quaternion.LookRotation(mark-pos);
        int age=(n-861)%18;
        if(age>=5&&age<10)age-=5;
        bool active=n>=861&&age>=0&&age<5;
        float kick=active?Mathf.Exp(-age*.91f):0;
        _rifle.gameObject.SetActive(true);
        var clip=_rifle.runtimeAnimatorController.animationClips.First(x=>x.name=="KA74-fire");
        clip.SampleAnimation(_rifle.gameObject,active?age/30f:.065f);
        _rifle.transform.SetPositionAndRotation(pos+dir*new Vector3(.11f,-1.48f,.055f-.05f*kick),dir*Quaternion.Euler(-kick*3,0,0));
        _burst.transform.position=_muzzle.position+dir*Vector3.forward*.085f;
        _burst.gameObject.SetActive(active);
        if(active)_burst.Simulate(.017f+age/30f,true,true,false);
        _flash.transform.position=_muzzle.position+Vector3.up*.09f;
        _flash.intensity=kick*4;
        Lens(pos+dir*new Vector3(.32f+.07f*u,.053f+.046f*u,.054f),Vector3.Lerp(_muzzle.position,mark,.039f+.054f*u),54);
        if(active&&age<2)Stroke10(_muzzle.position,mark);
        SecondTen(n,_actors[0].root.position+Vector3.up*1.15f);
    }
    private void Stroke10(Vector3 a,Vector3 b)
    {
        Stroke(Vector3.Lerp(a,b,.04f),Vector3.Lerp(a,b,.29f),.008f,_gold);
    }
    private void Fight10(int n)
    {
        int f=n*2;
        Pulse(f);
        foreach(var door in _doors)door.panel.position=door.start+Vector3.up*3.1f;
        bool final=n>=1131;
        if(!FirstTake10)StageTen(final);
        bool firing=n<360 || (n>=900&&n<1131) || (n>=1363&&n<1550);
        int start=n<360?283:n<1131?900:1363;
        float t=(n-start)/30f;
        float u=(n-746)/30f;
        int beat=(n-start)%26;
        int age=beat%5; if((FirstTake10&&(n<962||n>=1022))||(!FirstTake10&&n>=927&&n<1004)||(n>=1408&&n<1478)||n>=1485){beat=20;age=5;}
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
            float speed=(a.runner?2.1f:1.05f)*gait10[i];
            float time=(n-900)/30f;
            var p=a.root.position;
            int link=Array.IndexOf(order10,i);
            int hit=FirstTake10?new[]{1071,1030,1046,1073,1070,1072}[i]:link>=0?949+gap10[link]:5000;
            float h=Mathf.Max(0,(n-hit)/30f);
            float walk=time-h;
            if(FirstTake10&&hit>=1070)h*=.36f;
            float slow=FirstTake10?0:Mathf.Clamp(walk-(7+i*.75f)/30f,0,2f);
            float stride=(walk-.4f*slow)*gait10[i]+.032f*Mathf.Sin(walk*3+i);
            if(!FirstTake10)stride+=.47f;
            a.clip.SampleAnimation(a.animator.gameObject,Mathf.Repeat(a.phase+offset10[i]+stride*(a.runner?.48f:.71f),a.clip.length));
            p.x=(a.runner?-8.1f-(i==1?0:i==2?2.3f:4.68f):-6.34f-i*.77f)+(a.runner?2.1f:1.05f)*stride;
            p.z+=.127f*Mathf.Sin(walk*1.44f+i*1.65f);
            if(i==5)p.x-=1.21f;
            if(n>=hit)
            {
                Fall10(a,i,FirstTake10&&hit>=1070?Mathf.Min(.59f,h):h);
                float transfer=Mathf.SmoothStep(0,1,h*1.6f);
                p.x+=transfer*new[]{.63f,-.78f,-.49f,-.09f,-.36f,.55f}[i];
                p.z+=transfer*new[]{.22f,.21f,-.36f,.18f,-.14f,.12f}[i];
                a.root.rotation=Quaternion.Euler(0,90+transfer*new[]{-21,16,-35,12,29,53}[i],0);
            }
            if(FirstTake10 && hit>=1070 && n>=hit){
              float r=Mathf.SmoothStep(0,1,Mathf.Clamp01(h*2.83f));
              float side=i%2==0?-1:1;
              p+=new Vector3(i==0?-.12f:-.94f,.0f,side*1.26f)*r;
              a.root.rotation=Quaternion.AngleAxis((i==0?-62f:side*39f)*r,new Vector3(.51f,0,.93f))*a.root.rotation;
            }
            if(FirstTake10&&hit>=1070&&h>.25f){
                var head=a.skin.bones.FirstOrDefault(b=>b.name.EndsWith("Head"));
                var foot=a.skin.bones.FirstOrDefault(b=>b.name.EndsWith("Foot"));
                if(head&&foot){
                    var d=(head.position-foot.position).normalized;
                    var flat=Vector3.ProjectOnPlane(d,Vector3.up).normalized;
                    if(flat.sqrMagnitude>.1f)a.root.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(d,flat),Mathf.SmoothStep(0,1,(h-.25f)*3.4f))*a.root.rotation;
                }
            }
            a.root.position=p;
            if(n>=hit){Settle(a);if(FirstTake10&&hit>=1070)a.root.position+=Vector3.up*(.24f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(h*1.96f)));}else {a.Ground(_sample,_points);PlantTen(a);}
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
            if(FirstTake10)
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
        else if(n<823)Lens(new Vector3(-3.12f-u*.36f,2.42f-u*.51f,1.82f-u*.52f),new Vector3(-11,.85f,0),46);
        else if(n<900)Lens(new Vector3(_actors[1].root.position.x+1.27f,.82f,3.06f),_actors[1].root.position+Vector3.up*1.18f,61);
        else if(n<1209)Lens(bp+new Vector3(2.6f,.14f,-1.12f+(n-1131)*.013f),bp+Vector3.up*.67f,37);
        else if(n<1286)Lens(bp+new Vector3(4.56f-(n-1209)*.025f,.57f,1.68f),bp+Vector3.up*1.55f,47);
        else if(n<1363)Lens(bp+new Vector3(1.85f,1.85f,.64f-(n-1286)*.018f),bp+Vector3.up*2.21f,38);
        else Lens(bp+new Vector3(3.79f-(n-1530)*.035f,.58f,-.95f),bp+Vector3.up*1.58f,54);
        _rifle.gameObject.SetActive(firing);
        _flash.intensity=shot?4.7f*kick:0;
        Volley(n>=1440&&n<1480?n-1:n,shot,subject+Vector3.up*1.3f);
        foreach(var line in _shafts)line.gameObject.SetActive(false);
        if(!FirstTake10)
        {
            if(!final||n<1439||n>=1480){foreach(var fx in _fx.Values)fx.SetActive(false);if(!shot)_shock.intensity=0;}
            Cross10(n,bp);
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
                React10(a,dead,dt+.19f,Mathf.SmoothStep(0,1,dt*5));
                a.root.position+=new Vector3(-.67f,0,.48f)*Mathf.SmoothStep(0,1,dt*1.57f);
            }
            if(dt>.12f)Settle(a);a.Freeze();
            if(n>=962&&n<=967){_shock.transform.position=new Vector3(4.55f,1.33f,1.46f);_shock.color=new Color(1,.48f,.15f);_shock.intensity=5*Mathf.Exp(-12*dt);}
        }
        if(FirstTake10)BarrageTen(n);else SupportTen(n);
        foreach(var pair in _shadows)
        {
            pair.patch.gameObject.SetActive(pair.foot.gameObject.activeInHierarchy && pair.foot.position.y<.16f);
            pair.patch.position=new Vector3(pair.foot.position.x,-.181f,pair.foot.position.z);
            pair.patch.localScale=new Vector3(.71f,.38f,1);
        }
    }
    public void Shot10(int n)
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
                var a=_actors[i];a.rate=(a.runner?.88f:.96f)*gait10[i];a.phase=offset10[i];
                a.speed=new[]{1.418f,3.94f,3.41f,1.17f,1.58f,3.79f}[i];
                a.Sample(n);PlantTen(a);a.Freeze();
            }
        }
        else Fight10(n);
        var old=RenderTexture.active;
        try{
            _camera.Render();RenderTexture.active=_target;
            _pixels.ReadPixels(new Rect(0,0,_target.width,_target.height),0,0,false);
            File.WriteAllBytes(Path.Combine(_directory,"Film_"+n.ToString("D4")+".jpg"),_pixels.EncodeToJPG(96));
        }finally{RenderTexture.active=old;}
    }

    public static void ShootTen(string root){Finish10(root,0);}
    public static void Finish10(string root,int from,int stop=8)
    {
        if(_reel!=null)throw new InvalidOperationException();
        int[] first={0,958,900,1363,300,781,858,1153},last={66,1110,1010,1546,542,822,899,1350};
        int i=from,n=first[from];
        void Next()
        {
            try
            {
                if(_reel==null)
                {
                    _reel=new CCinemaCapture(Path.Combine(root,new[]{"pod","breach","chain","titan","approach","hall","hall","boss"}[i]),1920,1,i==0);
                    if(i>0){_reel.Cast();if(n>=600)_reel.Fight10(n);else {_reel._boss.root.gameObject.SetActive(false);_reel._boss.display.gameObject.SetActive(false);_reel._rifle.gameObject.SetActive(false);}}
                }
                for(int j=0;j<4&&n<=last[i];j++){if(i==7&&n==1173)n=1251;if(i==7&&n==1286)n=1316;_reel.Shot10(n);n+=i==4?2:1;}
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
