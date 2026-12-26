using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public partial class SB
    {
        public readonly List<Mat> basins=new List<Mat>();
    }
    public static partial class Structures
    {
        static void Fountain(SB b,float height)
        {
            // Rim radii and heights are relative to this two-tier stone sculpture.
            var at=Mat.T(0,-.05f,0)*Mat.S(height);
            Asset(b,"fountain",at);
            b.basins.Add(b.m*at);
            b.proxy??=new MB(); b.proxy.Push(b.m*at);
            b.proxy.Cyl(0,0,0,.222f,.18f,.11f,24,L.Brick);
            b.proxy.Cyl(0,.065f,0,.137f,.106f,.345f,20,L.Brick);
            b.proxy.Cyl(0,.394f,0,.185f,.354f,.18f,28,L.Brick);
            b.proxy.Cyl(0,.56f,0,.07f,.055f,.44f,16,L.Brick);
            b.proxy.Cyl(0,.75f,0,.125f,.18f,.087f,24,L.Brick);
            b.proxy.Pop();
        }
    }
    public sealed class Cascade:MonoBehaviour
    {
        static Mesh mesh;static Material water;
        float step; int phase;
        public static void Add(Transform root,List<Mat> basins)
        {
            if(basins.Count==0)return;
            if(!water)water=new Material(Shader.Find("Medieval/Cascade"));
            if(!mesh)mesh=WaterMesh();
            foreach(var a in basins)
            {
                var g=new GameObject("雙層石雕噴泉水流",typeof(MeshFilter),typeof(MeshRenderer),typeof(Cascade));
                g.transform.SetParent(root,false);g.transform.localPosition=a.t;g.transform.localScale=Vector3.one*a.y.magnitude;
                g.GetComponent<MeshFilter>().sharedMesh=mesh;var r=g.GetComponent<MeshRenderer>();
                r.sharedMaterial=water;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        static Mesh WaterMesh()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            void Vert(Vector3 p,float u,float a){v.Add(p);uv.Add(new Vector2(u,a));}
            void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
            void Pool(float h,float r)
            {
                int start=v.Count;Vert(Vector3.up*h,0,0);
                for(int i=0;i<=80;i++)
                {
                    float a=2*Mathf.PI*i/80;
                    Vert(new Vector3(Mathf.Cos(a)*r,h,Mathf.Sin(a)*r),0,0);
                    if(i>0)Tri(start,start+i+1,start+i);
                }
            }
            Pool(.554f,.333f);Pool(.825f,.165f);
            // Parametric parabolas. The upper jets land in the small bowl, then the overflow reaches the lower one.
            for(int j=0;j<16;j++)
            {
                var d=Quaternion.Euler(0,j*45,0)*Vector3.forward;
                bool top=j<8;int begin=v.Count;
                for(int k=0;k<=22;k++)
                {
                    float t=k/22f;
                    float radial=top?.014f+.114f*t:.16f+.126f*t;
                    float y=top?.992f+.315f*t-.49f*t*t:.82f+.132f*t-.409f*t*t;
                    var axis=(d*(top?.114f:.126f)+Vector3.up*(top?.315f-.98f*t:.132f-.818f*t)).normalized;
                    var side=Vector3.Cross(d,Vector3.up);
                    var lift=Vector3.Cross(side,axis);
                    float w=(top?.0054f:.009f)*(1-.43f*t);
                    for(int i=0;i<7;i++)
                    {
                        float a=i*(Mathf.PI*2/7);
                        Vert(d*radial+Vector3.up*y+w*(side*Mathf.Cos(a)+lift*Mathf.Sin(a)),1,t+j*.283f);
                        if(k==0)continue;
                        int last=begin+7*(k-1)+i,next=begin+7*(k-1)+(i+1)%7;
                        Tri(last,next,last+7);Tri(next,next+7,last+7);
                    }
                }
            }
            var m=new Mesh{name="雙層噴泉與水池"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();return m;
        }
        void Update()
        {
            if(!G.Ready||!G.fx||Time.deltaTime<=0)return;
            float d2=(transform.position-G.cam.focus).sqrMagnitude;
            if(d2>48*48)return;
            step-=Time.deltaTime;if(step>0)return;
            step=d2<22*22?.049f:.15f;
            phase=(phase+5)%16;bool upper=phase>=8;
            var dir=Quaternion.Euler(0,phase*45,0)*Vector3.forward;
            var spot=transform.TransformPoint(dir*(upper?.125f:.284f)+Vector3.up*(upper?.826f:.555f));
            G.fx.FountainSpray(spot,transform.lossyScale.y);
        }
    }
}
