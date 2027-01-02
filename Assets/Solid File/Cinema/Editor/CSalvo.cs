using UnityEngine;
using System.Collections.Generic;

public sealed partial class CCinemaCapture
{
    private readonly List<Transform> _lines = new();
    private int _used;
    private Material _gold,_ice,_hot,_ember;
    private Light _port,_starboard,_strike;
    private void Stroke(Vector3 a,Vector3 b,float size,Material finish)
    {
        if((a-b).sqrMagnitude<.000001f)return;
        if(_used==_lines.Count)_lines.Add(Block(a,Vector3.one,finish,0,"Sphere"));
        var r=_lines[_used++];
        r.GetComponent<MeshRenderer>().sharedMaterial=finish;
        r.gameObject.SetActive(true);
        r.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a));
        r.localScale=new Vector3(size,size,Vector3.Distance(a,b));
    }
    private void Sparks(Vector3 at,float dt,int count,float scale,int seed)
    {
        if(dt<0||dt>11)return;
        for(int k=0;k<count;k++)
        {
            float r=k*17.42f+seed;
            float age=dt+.45f;
            float life=4+6*Mathf.Abs(Mathf.Sin(r*3.9f));
            if(age>=life)continue;
            var v=new Vector3(.055f+.08f*Mathf.Cos(r*1.75f),.035f+.12f*Mathf.Sin(r),.15f*Mathf.Cos(r))*scale;
            Vector3 arc(float t)=>at+v*t-Vector3.up*(.009f*t*t);
            var head=arc(age);
            if(head.y>-.17f)Stroke(arc(age-.9f),head,.016f*scale*(1-age/life),age<2?_hot:k%2==0?_ember:_gold);
        }
    }
    private void Cover(int n,Vector3 boss)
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
                if(dt<0||dt>12||index>=1434&&index<1476||n>=1530)continue;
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
        int tick=n-(big?1491:931);
        Vector3 target=big?boss+new Vector3(.53f,1.73f,0):new Vector3(-5.08f,1.03f,1.43f);
        if(tick>=-7&&tick<35)
        {
            for(int j=0;j<7;j++)
            {
                float a=tick-j*2;
                Vector3 end=target+new Vector3(.15f*Mathf.Sin(j),.21f*Mathf.Sin(j*8),.27f*Mathf.Cos(j*5));
                Vector3 from=new Vector3(4.5f,2.1f+.26f*Mathf.Cos(j),-1.21f+.35f*Mathf.Sin(j));
                Vector3 Pos(float f)=>Vector3.Lerp(from,end,f)+new Vector3(0,.54f,.58f*Mathf.Sin(j*11))*Mathf.Sin(Mathf.PI*f);
                if(a>=0&&a<9)
                {
                    for(int i=0;i<6;i++)
                    {
                        float p=(a+1-i*.57f)/9;
                        if(p<=0)break;
                        Stroke(Pos(Mathf.Max(0,p-.067f)),Pos(p),(.038f-.0059f*i)*(big?.72f:1),i<2?_hot:i<4?_gold:_ember);
                    }
                }
                Sparks(end,a-8,17,1.04f,j*6);
            }
            if(tick>=8&&tick<=24)
            {
                var d=tick-8;
                _strike.transform.position=target+Vector3.right*.65f;
                _strike.intensity=13*Mathf.Exp(-.13f*d)+2;
                _camera.transform.Rotate(Mathf.Cos(d*1.9f)*1.45f*Mathf.Exp(-.24f*d),0,0);
            }
        }
        if(n>=1408&&n<1440)
        {
            float u=(n-1408)/32f;
            Lens(boss+new Vector3(2.57f-.43f*u,.39f,2.48f),boss+new Vector3(.46f,1.67f-.33f*u,0),52+u*9);
            _rifle.gameObject.SetActive(false);
            _flash.intensity=0;
        }
        if(n>=1440&&n<1467)
        {
            float t=n-1440;
            for(int i=0;i<26;i++)
            {
                var v=new Vector3(Mathf.Cos(i*7.4f),0,Mathf.Sin(i*7.4f));
                var a=new Vector3(3.15f,-.14f,.15f)+v*(.07f*t);
                Sparks(a,t-i%5,3,1.4f,i);
            }
            _camera.transform.position+=Vector3.right*(.26f*(1-Mathf.Exp(-t)) *Mathf.Exp(-.12f*t));
        }
        if(n>=1530)
        {
            float t=(n-1530)/64f;
            Lens(boss+new Vector3(3.48f-1.32f*t,.57f+.7f*t,-1.75f+1.63f*t),boss+Vector3.up*(1.65f+.4f*t),54-14*t);
            _port.transform.position=boss+new Vector3(-1,2,-1);_port.intensity=4+7*t;
        }
        for(int i=_used;i<_lines.Count;i++)_lines[i].gameObject.SetActive(false);
    }
}
