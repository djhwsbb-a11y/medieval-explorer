using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public partial class SB
    {
        public readonly List<Doors.Socket> doors = new List<Doors.Socket>();
        public void Door(Mat at, int style) => doors.Add(new Doors.Socket { at = m * at, style = style });
    }

    // Store the hinge transforms during world generation. Reuse the same meshes for every doorway.
    public static class Doors
    {
        public struct Socket { public Mat at; public int style; }
        sealed class Entry
        {
            public Vector3 origin, forward, side, size;
            public Quaternion yaw;
            public int style; public string building; public int first,end;
            public bool open, moving;
            public float direction=1, fraction;
            public Transform right,left;
            public bool Double => style==0||style==9;
            public float Half => size.x * (Double ? .954f : .534f);
            public void Pose()
            {
                float a=direction*(Double?96:100)*Mathf.SmoothStep(0,1,fraction);
                right.rotation=yaw*Quaternion.Euler(0,a,0);
                if(left)left.rotation=yaw*Quaternion.Euler(0,-a,0);
            }
        }
        static readonly List<Entry> all=new List<Entry>(), active=new List<Entry>(), moving=new List<Entry>();
        static readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
        static readonly Stack<Transform> pool=new Stack<Transform>();
        static Vector3 last;
        static Entry near;
        static float next;
        public static int Count => all.Count;
        public static void Reset()
        {
            GateWatch.posts.Clear(); all.Clear(); active.Clear(); moving.Clear(); pool.Clear(); meshes.Clear();
            near=null; next=0;distanceMesh=null;faces=null;visibleFaces.Clear();
            G.interacts.Add(new Interact{pos=Find, radius=2.75f, priority=.4f, label=()=>near==null?null:
                (near.Double?(near.open?"關閉大門":"開啟大門"):(near.open?"關門":"開門")), act=Toggle});
        }
        public static void Register(Transform root,List<Socket> list)
        {
            foreach(var s in list)
            {
                if(s.style==-1){GateWatch.Spawn(root,s.at);continue;}
                var m=s.at; var z=root.TransformVector(m.z); var x=root.TransformVector(m.x);
                all.Add(new Entry{building=root.name,origin=root.TransformPoint(m.t),forward=z.normalized,side=x.normalized,
                    size=new Vector3(x.magnitude,root.TransformVector(m.y).magnitude,z.magnitude),
                    yaw=Quaternion.LookRotation(z),style=s.style,open=s.style==0,fraction=s.style==0?1:0});
            }
        }
        // Far doors share one lightweight mesh. When a leaf is pooled the arch
        // still reads as a closed door. The state follows each individual hinge.
        static Mesh distanceMesh;
        static readonly List<int> visibleFaces=new List<int>();
        static List<int> faces;
        static void RefreshDistanceMesh()
        {
            if(!distanceMesh){
                var b=new MB(); b.solid=false;
                foreach(var d in all){
                    if(d.Double)continue;
                    d.first=b.t.Count;
                    var a=d.side*d.Half; var basePos=d.origin;
                    Vector3 P(float x,float y)=>basePos+a*x+Vector3.up*(y*d.size.y);
                    b.Face(P(-1,0),P(-1,1.80f),P(1,1.80f),P(1,0),d.forward,L.Door,true);
                    b.Tint(0x6c492f);
                    b.Face(P(-1,1.80f),P(-.56f,2.18f),P(.56f,2.18f),P(1,1.80f),d.forward,L.Plank);
                    b.White();d.end=b.t.Count;
                }
                faces=b.t;
                distanceMesh=b.Build("遠處的拱門");
                var g=new GameObject("遠景門扇",typeof(MeshFilter),typeof(MeshRenderer));
                g.transform.SetParent(G.world,false);
                g.GetComponent<MeshFilter>().sharedMesh=distanceMesh;
                var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=G.mat;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            visibleFaces.Clear();
            foreach(var d in all)
                if(!d.Double&&!d.open&&!d.right)
                    for(int j=d.first;j<d.end;j++)visibleFaces.Add(faces[j]);
            distanceMesh.SetTriangles(visibleFaces,0,false);
        }

        public static bool BlocksEntry(Vector3 p)
        {
            foreach(var d in all){
                var v=p-d.origin;
                if(Mathf.Abs(v.y)>2.5f || v.sqrMagnitude>49)continue;
                float depth=Vector3.Dot(v,d.forward);
                if(depth>=-.5f&&depth<2.68f&&Mathf.Abs(Vector3.Dot(v,d.side))<d.Half+.76f)return true;
            }
            return false;
        }
        static Transform Leaf(Entry d,int sign)
        {
            int key=d.style*2+(sign<0?1:0);
            if(!meshes.TryGetValue(key,out var mesh))
            {
                var mb=new MB();
                var model=Mod.Get("wld_"+(d.Double?"gate":"Door_"+d.style+"_Round"));
                mb.Put(model,Mat.S(sign,1,1));
                mesh=mb.Build(d.Double?"城門":"拱門"); meshes[key]=mesh;
            }
            Transform leaf;
            if(pool.Count>0) leaf=pool.Pop();
            else
            {
                leaf=new GameObject("門扇",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider)).transform;
                leaf.SetParent(G.world,false);
                leaf.GetComponent<MeshRenderer>().sharedMaterial=G.mat;
            }
            leaf.GetComponent<MeshFilter>().sharedMesh=mesh;
            leaf.localScale=d.size;
            leaf.position=d.origin+sign*d.Half*d.side;
            var box=leaf.GetComponent<BoxCollider>();
            box.center=new Vector3(-sign*(d.Double?.478f:.532f),d.Double?1.34f:1.126f,0);
            box.size=d.Double?new Vector3(.966f,2.63f,.112f):new Vector3(1.058f,2.20f,.103f);
            leaf.gameObject.SetActive(true);
            return leaf;
        }
        static void Sleep(Transform t){if(!t)return;t.gameObject.SetActive(false);pool.Push(t);}
        public static void Tick(float dt)
        {
            var p=G.player.transform.position;
            next-=dt;
            if(next<=0 || (p-last).sqrMagnitude>64)
            {
                next=.4f; last=p;bool changed=!distanceMesh;
                foreach(var d in all)
                {
                    float sq=(d.origin-p).sqrMagnitude;
                    if(!d.right && (d.Double || sq<78*78))
                    {
                        d.right=Leaf(d,1); if(d.Double)d.left=Leaf(d,-1);
                        d.Pose(); active.Add(d);changed=true;
                    }
                    else if(d.right && !d.Double && !d.moving && sq>92*92)
                    {
                        Sleep(d.right);d.right=null;active.Remove(d);changed=true;
                    }
                }
                if(changed)RefreshDistanceMesh();
            }
            for(int i=moving.Count-1;i>=0;i--)
            {
                var d=moving[i];
                if(!d.open && Blocked(d,p))d.open=true;
                float goal=d.open?1:0;
                d.fraction=Mathf.MoveTowards(d.fraction,goal,dt/(d.Double?1.48f:.56f));d.Pose();
                if(d.fraction!=goal)continue;
                d.moving=false; moving.RemoveAt(i);
                if(!d.open)G.sfx.At(G.sfx.thud,d.origin+Vector3.up,d.Double?.42f:.19f,d.Double?.7f:.95f,16);
            }
        }
        static bool Blocked(Entry d,Vector3 p)
        {
            var v=p-d.origin;
            float depth=Vector3.Dot(v,d.forward)*d.direction;
            if(Mathf.Abs(v.y)>1.95f || depth<-.43f || Mathf.Abs(Vector3.Dot(v,d.side))>d.Half+.29f)return false;
            float u=Vector3.Dot(v,d.side);
            float x=d.Half-(d.Double?Mathf.Abs(u):u), reach=d.Half*(d.Double?1:2)+.34f;
            return x*x+depth*depth<reach*reach;
        }
        static Vector3 Find()
        {
            near=null;
            var best=Vector3.one*50000;
            if(!G.player || G.player.mount || G.player.combat.dead || Resting.Active)return best;
            var p=G.player.transform.position; float min=999;
            foreach(var d in active)
            {
                var v=p-d.origin;
                if(d.moving || Mathf.Abs(v.y)>1.22f || v.sqrMagnitude>90)continue;
                float x=Mathf.Clamp(Vector3.Dot(v,d.side),-d.Half,d.Half);
                var q=d.origin+d.side*x;
                float sq=(q-p).sqrMagnitude;
                if(sq>=min || sq>(d.Double?7.2f:5.40f))continue;
                if(Physics.Linecast(p+Vector3.up*1.2f,q+Vector3.up*1.2f,out var hit,1,QueryTriggerInteraction.Ignore) &&
                    hit.transform!=d.right && hit.transform!=d.left)continue;
                min=sq;near=d;best=q+Vector3.up*.5f;
            }
            return best;
        }
        static void Toggle()
        {
            var d=near;
            if(d==null || d.moving)return;
            var p=G.player.transform.position;
            if(d.open && Blocked(d,p)){G.hud.Toast("請先退到門扇外側");return;}
            if(!d.open)d.direction=Vector3.Dot(p-d.origin,d.forward)>0?-1:1;
            d.open=!d.open;d.moving=true;moving.Add(d);
            G.sfx.At(G.sfx.chestOpen,d.origin+Vector3.up,d.Double?.45f:.26f,d.Double?.67f:.93f,16);
        }
    }
}
