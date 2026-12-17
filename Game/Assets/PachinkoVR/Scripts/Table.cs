using UnityEngine;
using System.Collections.Generic;

namespace PachinkoVR {
public sealed class Table {
    public const float BallRadius=.011f;
    struct Edge { public Vector2 a,d; public float inv,r; }
    readonly List<Edge> edges=new List<Edge>();
    public Vector2 p,v;
    public float impact,age;
    void Add(Vector2 a,Vector2 b,float radius){
        var d=b-a;
        edges.Add(new Edge{a=a,d=d,inv=d.sqrMagnitude>0?1/d.sqrMagnitude:0,r=BallRadius+radius});
    }
    // Test a whole walking segment against the same round pins as the marble.
    public bool ClearOfPegs(Vector2 from,Vector2 to,float radius){
        var d=to-from;
        float inv=d.sqrMagnitude>0?1/d.sqrMagnitude:0;
        foreach(var edge in edges){
            if(edge.inv!=0)continue;
            var offset=edge.a-from;
            var closest=offset-d*Mathf.Clamp01(Vector2.Dot(offset,d)*inv);
            float gap=edge.r-BallRadius+radius;
            if(closest.sqrMagnitude<gap*gap)return false;
        }
        return true;
    }
    public Table(){
        var last=new Vector2(.283f,.33f);
        void Rail(float x,float z){
            var next=new Vector2(x,z);
            Add(last,next,.0035f); last=next;
        }
        for(int i=0;i<=32;i++) Rail(.193f+.09f*Mathf.Cos(i*Mathf.PI/64),-.215f-.09f*Mathf.Sin(i*Mathf.PI/64));
        for(int i=0;i<=16;i++) Rail(-.19f-.09f*Mathf.Sin(i*Mathf.PI/32),-.215f-.09f*Mathf.Cos(i*Mathf.PI/32));
        Rail(-.28f,.24f);
        Add(new Vector2(-.28f,-.143f),new Vector2(-.259f,-.114f),.0035f);
        Add(new Vector2(-.28f,.014f),new Vector2(-.259f,.045f),.0035f);
        Add(new Vector2(.251f,.264f),new Vector2(.251f,-.218f),.003f);
        for(int j=0;j<7;j++) for(int i=0;i<12-j%2;i++){
            var a=new Vector2(-.246f+.021f*(j%2)+.042f*i,-.186f+.056f*j);
            Add(a,a,j==0?.005f:.0034f);
        }
        for(int i=1;i<12;i++) Add(new Vector2(-.267f+.042f*i,.1805f),new Vector2(-.267f+.042f*i,.262f),.0025f);
    }
    public void Shoot(float pull){
        p=new Vector2(.267f,.308f);
        v=new Vector2(0,-2.65f*pull);
        age=impact=0;
    }
    // Fixed 2 ms steps keep the fastest shot below one ball radius per step.
    public int Step(){
        age+=.002f;
        v.y+=.002f*.63f;
        v*=.9998f;
        p+=v*.002f;
        foreach(var e in edges){
            var offset=p-e.a;
            if(e.inv==0 && Mathf.Abs(offset.y)>e.r) continue;
            var n=offset-e.d*Mathf.Clamp01(Vector2.Dot(offset,e.d)*e.inv);
            if(n.sqrMagnitude>=e.r*e.r) continue;
            var dist=n.magnitude;
            if(dist<.000001f) continue;
            n/=dist;
            p+=n*(e.r-dist);
            float speed=-Vector2.Dot(v,n);
            if(speed>0){
                impact=Mathf.Max(speed,impact);
                v+=n*(1.68f*speed);
            }
        }
        if(p.y>=.211f && p.x<.25f) return Mathf.Clamp(Mathf.RoundToInt((p.x+.246f)/.042f),0,11);
        if(age>14 || (v.y>0 && p.y>=.308f)) return -2;
        return -1;
    }
}
}
