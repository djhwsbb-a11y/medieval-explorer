using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Medieval
{
    // Continuous field. The first blades in each seed sequence survive all the way
    // to the far mesh. LOD changes remove detail between them, never whole tufts.
    public partial class Vegetation
    {
        readonly Mesh[] blades = new Mesh[3];
        readonly Material[] grassDistance = new Material[3];
        readonly List<Matrix4x4>[] fields = {new List<Matrix4x4>(),new List<Matrix4x4>(),new List<Matrix4x4>()};
        readonly Dictionary<long,Matrix4x4> bladesAt = new Dictionary<long, Matrix4x4>();
        readonly List<Matrix4x4> land = new List<Matrix4x4>();
        int landX=int.MinValue,landZ,landMode;
        const float Step=2f;
        Texture2D growth;
        System.Collections.BitArray covered;
        bool HasGrass(int ix,int iz){
            int gx=(ix+(int)(WorldMap.Half/Step))>>1, gz=(iz+(int)(WorldMap.Half/Step))>>1;
            return (uint)gx<WorldMap.N-1 && (uint)gz<WorldMap.N-1 && covered[gz*WorldMap.N+gx];
        }
        void StartBlades(){
            int n=WorldMap.N;
            growth=new Texture2D(n,n,TextureFormat.R8,false,true){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var cover=new byte[n*n];
            for(int i=0;i<cover.Length;i++){
                var a=WorldMap.W0[i];var b=WorldMap.W1[i];
                float hard=Mathf.Max(Mathf.Max(a.r,a.g),Mathf.Max(a.b,a.a));
                float g=Mathf.Clamp01(1.19f-hard/162f)*Mathf.Clamp01(1.1f-b.a/118f);
                g*=1-.52f*(WorldMap.Forest[i]/255f)-.17f*(b.g/255f);
                g*=Mathf.Clamp01((WorldMap.H[i]-1.15f)*1.65f);
                cover[i]=(byte)(Mathf.Clamp01(g)*255);
            }
            // Bilinear cover cannot exceed any of its four corner samples.
            // Skip fully paved quads before submitting instances, keeping all mixed edges.
            covered=new System.Collections.BitArray(cover.Length);
            for(int z=0;z<n-1;z++)for(int x=0;x<n-1;x++){
                int k=z*n+x;
                if(cover[k]>49||cover[k+1]>49||cover[k+n]>49||cover[k+n+1]>49)covered[k]=true;
            }
            growth.SetPixelData(cover,0);growth.Apply(false,true);
            Shader.SetGlobalTexture("_MeadowCover",growth);
            var shader=Shader.Find("Medieval/Meadow");
            for(int k=0;k<3;k++){
                blades[k]=BladeMesh(k);
                grassDistance[k]=new Material(shader){enableInstancing=true,name="風吹草原 "+k};
                grassDistance[k].SetFloat("_Reach",k==2?35:k==1?56:82);
            }
        }

        static Mesh BladeMesh(int lod){
            // 共用同一段亂數序列，遠近網格的草根與折彎位置相符。
            const int nearCount=384;
            int count=lod==0?nearCount:lod==1?90:20, sections=3-lod;
            var roots=new List<Vector2>(); var pos=new List<Vector3>(); var data=new List<Vector4>();var indices=new List<int>();
            var rng=new Rng(597);
            for(int i=0;i<count;i++){
                // Low discrepancy coverage with jitter. Blades share a root but are free to bend.
                float x=(Mathf.Repeat((i+.5f)*.754877666f+rng.Range(-.025f,.025f),1)-.5f)*Step;
                float z=(Mathf.Repeat((i+.5f)*.569840291f+rng.Range(-.025f,.025f),1)-.5f)*Step;
                float seed=rng.Next(),theta=rng.Range(0,2*Mathf.PI),h=rng.Range(.15f,.42f),bow=rng.Range(.14f,.56f);
                float w=rng.Range(.009f,.021f);
                // 風折的細莖在上段轉向地面，其餘保留高低不一的穗尖。
                float kink=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.66f,.95f,seed));
                Vector3 axis=new Vector3(Mathf.Cos(theta),0,Mathf.Sin(theta));
                Vector3 lean=new Vector3(-axis.z,0,axis.x)*bow*h;
                int start=pos.Count;
                for(int j=0;j<=sections;j++){
                    float t=(float)j/sections;
                    float fold=Mathf.Max(0,t-.58f)*kink;
                    Vector3 at=new Vector3(x,-.047f+h*(t-1.16f*fold),z)+lean*(t*t+.83f*fold);
                    float half=w*(1-t*t);
                    for(int s=0;s<(j==sections?1:2);s++){
                        pos.Add(at);roots.Add(new Vector2(x,z));data.Add(new Vector4((s==0?-1:1)*half,t,(i+.5f)/nearCount,seed));
                    }
                    if(j==sections)break;
                    int o=start+j*2;
                    indices.Add(o);indices.Add(o+2);indices.Add(o+1);
                    if(j+1<sections){indices.Add(o+1);indices.Add(o+2);indices.Add(o+3);}
                }
            }
            var mesh=new Mesh{name="草葉 "+lod};
            mesh.SetVertices(pos);mesh.SetUVs(1,roots);mesh.SetUVs(0,data);mesh.SetTriangles(indices,0);
            mesh.bounds=new Bounds(Vector3.up*.25f,new Vector3(3,1.8f,3));return mesh;
        }

        Matrix4x4 MeadowAt(int ix,int iz){
            long id=((long)ix<<32)^(uint)iz;
            if(bladesAt.TryGetValue(id,out var m))return m;
            if(!HasGrass(ix,iz)){bladesAt[id]=m;return m;}
            float x=(ix+.5f)*Step,z=(iz+.5f)*Step,y=WorldMap.Height(x,z);
            var n=WorldMap.Normal(x,z);
            if(y>.72f && n.y>.60f && Mathf.Abs(x)<WorldMap.Half-1 && Mathf.Abs(z)<WorldMap.Half-1){
                // The 2 m cells are aligned to both triangles of each 4 m terrain quad.
                // Pack the exact two plane slopes and their diagonal correction in the
                // instance matrix. The shader reconstructs each blade base, even at a crest.
                float h00=WorldMap.Height(x-1,z-1), h01=WorldMap.Height(x-1,z+1);
                float h10=WorldMap.Height(x+1,z-1), h11=WorldMap.Height(x+1,z+1);
                int k=(ix*7171 ^ iz*3079 ^ (ix*iz*907))&3;
                var right=k==0?Vector3.right:k==1?Vector3.forward:k==2?Vector3.left:Vector3.back;
                m.SetColumn(0,right);m.SetColumn(2,new Vector3(-right.z,0,right.x));
                m.m10=h10-h00;m.m12=h01-h00;
                m.m01=h11-h10-h01+h00;m.m11=1;m.m21=Mathf.SmoothStep(.02f,1,Mathf.InverseLerp(.60f,.89f,n.y));
                m.SetColumn(3,new Vector4(x,h00,z,1));
            }
            bladesAt[id]=m;return m;
        }

        void DrawBlades(Vector3 cp,int mode){
            if(mode>=3||cp.y-WorldMap.Height(cp.x,cp.z)>90)return;
            int cx=Mathf.FloorToInt(cp.x/6),cz=Mathf.FloorToInt(cp.z/6);
            float range=mode==2?35:mode==1?56:82;
            if(cx!=landX||cz!=landZ||mode!=landMode){
                landX=cx;landZ=cz;landMode=mode;
                land.Clear();if(bladesAt.Count>36000)bladesAt.Clear();
                int r=Mathf.CeilToInt((range+7)/Step);
                for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++){
                    if(i*i+j*j>r*r)continue;
                    var m=MeadowAt(cx*3+i+1,cz*3+j+1);
                    if(m.m33>0)land.Add(m);
                }
            }
            foreach(var group in fields)group.Clear();
            var f=G.cam.cam.transform.forward;
            float cos=Mathf.Cos(Mathf.Min(1.53f,Mathf.Atan(Mathf.Tan(G.cam.cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Sqrt(1+G.cam.cam.aspect*G.cam.cam.aspect))+.11f));
            foreach(var at in land){
                var v=new Vector3(at.m03-cp.x,at.m13-cp.y+.2f,at.m23-cp.z);
                float dist=v.sqrMagnitude;
                if(dist>(range+2)*(range+2)||Vector3.Dot(f,v)+3<cos*Mathf.Sqrt(dist))continue;
                int level=dist<14*14&&mode!=2?0:dist<34*34?1:2;
                fields[level].Add(at);
            }
            var rp=new RenderParams(grassDistance[mode]){
                worldBounds=new Bounds(cp,Vector3.one*(range+4)*2),shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=true,layer=G.LayerGrass,lightProbeUsage=LightProbeUsage.Off};
            for(int i=0;i<3;i++)
                for(int j=0;j<fields[i].Count;j+=900)
                    Graphics.RenderMeshInstanced(rp,blades[i],0,fields[i],Mathf.Min(900,fields[i].Count-j),j);
        }
    }
}
