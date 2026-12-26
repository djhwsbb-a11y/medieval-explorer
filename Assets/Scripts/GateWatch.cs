using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    // The guard has a permanent duty post, independent of the distance at which his rig is visible.
    public sealed class GateWatch
    {
        public static readonly List<GateWatch> posts=new List<GateWatch>();
        public static readonly string[] Lines={"清晨五點半升閘，夜裡十點落閘。","落閘時請退到石槽外面。","夜間停止通行，按住 T 可等到清晨。"};
        public const float Dawn=5.5f, Closing=22;
        public Vector3 center, normal, across, post;
        public float half, lift, amount, crank, working;
        public bool occupied;
        public Transform grille, axle;
        public BoxCollider barrier;
        public Vector3 Grip => axle.TransformPoint(new Vector3(.24f,0,.14f));
        bool ready, warned, hold, notified;
        float nextSound;
        public bool Contains(Vector3 p,float padding)
        {
            var v=p-center;
            return Mathf.Abs(v.y)<4.5f && Mathf.Abs(Vector3.Dot(v,normal))<.54f+padding && Mathf.Abs(Vector3.Dot(v,across))<half+padding;
        }
        static Transform Make(MB m,string name,Vector3 pos,Quaternion yaw)
        {
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(G.world,false);o.transform.SetPositionAndRotation(pos,yaw);
            o.GetComponent<MeshFilter>().sharedMesh=m.Build(name);o.GetComponent<MeshRenderer>().sharedMaterial=G.mat;
            return o.transform;
        }
        public static void Spawn(Transform root, Mat at)
        {
            var g=new GateWatch(); posts.Add(g);
            g.center=root.TransformPoint(at.t);
            g.normal=root.TransformVector(at.z).normalized;g.across=root.TransformVector(at.x).normalized;
            g.half=root.TransformVector(at.x).magnitude*.5f;
            float height=root.TransformVector(at.y).magnitude;
            g.lift=height-.92f;
            var rot=Quaternion.LookRotation(g.normal);
            var m=new MB();
            // Forged square-section bars, tapered teeth, bronze collars and double-sided boss rivets.
            int n=Mathf.CeilToInt(g.half/.59f);
            for(int i=-n;i<=n;i++)
            {
                float x=(g.half-.07f)*i/n;
                float bottom=(i&1)==0?0:.12f;
                m.Tint(i%3==0?0x393b3c:0x474446);
                m.BoxB(x,.66f,0,.154f,height-.54f,.163f,L.Metal);
                m.Taper(new Vector3(x,bottom,0),new Vector3(x,.60f,0),.014f,.02f,.265f,.236f,L.Metal);
                m.Taper(new Vector3(x,.59f,0),new Vector3(x,.74f,0),.268f,.24f,.156f,.158f,L.Metal);
                m.Tint(0x937245);m.Box(x,.77f,0,.193f,.084f,.199f,L.Metal);
            }
            int rows=Mathf.CeilToInt(height/.89f);
            for(int row=0;row<rows;row++)
            {
                float y=1+row*(height-1.22f)/(rows-1);
                bool strap=row%4==0;
                m.Tint(strap?0x594a3f:0x343538);
                m.Box(0,y,0,g.half*2,strap?.215f:.125f,.211f,L.Metal);
                for(int i=-n;i<=n;i++)
                {
                    m.Tint(strap?0xbd9964:0x747575);
                    m.Blob((g.half-.07f)*i/n,y,0,.064f,.062f,.157f,0,0,1,L.Metal,true);
                }
            }
            g.grille=Make(m,"鍛鐵升降閘",g.center,rot);
            g.barrier=g.grille.gameObject.AddComponent<BoxCollider>();
            g.barrier.size=new Vector3(g.half*2,height,.28f);
            g.barrier.center=Vector3.up*(height*.5f);
            var block=new MaterialPropertyBlock();block.SetFloat("_GateTop",g.center.y+height+.15f);
            g.grille.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            var side=g.center+g.across*(g.half-.54f)+g.normal*1.02f;
            g.post=side+g.normal*.64f+g.across*.18f;
            g.post.y=Mathf.Max(g.center.y,WorldMap.Height(g.post.x,g.post.z));
            side.y=g.post.y;
            m=new MB();m.Tint(0x554233);m.BoxB(0,-.14f,0,.32f,1.5f,.32f,L.Plank);
            m.Tint(0x403e3b);m.BoxB(0,.08f,0,.4f,.18f,.4f,L.Metal);m.BoxB(0,1,0,.4f,.26f,.4f,L.Metal);
            Make(m,"絞盤座",side,rot);
            m=new MB();m.Tint(0x956c42);
            for(int i=0;i<8;i++){
                m.Push(Mat.RZ(i*45));m.Box(0,.14f,0,.04f,.27f,.06f,L.Metal);
                m.Box(0,.277f,0,.245f,.041f,.068f,L.Metal);m.Pop();
            }
            m.Tint(0x614330);m.Box(.24f,0,.1f,.055f,.055f,.23f,L.Plank);
            g.axle=Make(m,"守衛絞盤",side+Vector3.up*1.135f+g.normal*.225f,rot);
        }
        public void Duty(float dt)
        {
            float hr=G.sky.hour;
            bool day=hr>=Dawn&&hr<Closing;
            Vector3 p=G.player.transform.position;
            bool near=(p-center).sqrMagnitude<32*32;
            bool blocked=occupied||Contains(p,G.player.mount?2.4f:.46f);
            occupied=false;
            if(!day && !blocked)
            {
                foreach(var a in G.mounts)if(a && Contains(a.transform.position,1.2f)){blocked=true;break;}
                foreach(var e in Enemies.active)if(!e.Dead && Contains(e.pos,.62f)){blocked=true;break;}
            }
            if(!ready){amount=day||blocked?1:0;ready=true;Pose();}
            if(hr<21.75f)warned=false;
            if(day || !near)notified=false;
            else if(!notified && amount<.01f && G.Playing)
            {notified=true;G.hud.Hint("守衛將在清晨五點半升閘　　按住 T 等待");}
            if(near && !warned && hr>=21.75f && hr<Closing){warned=true;G.hud.Toast("守衛高喊「十點落閘，請儘速通行！」");}
            bool wait=blocked&&!day && amount>0;
            if(wait&&!hold&&near)G.hud.Toast("守衛已停下絞盤，請先離開閘門下方");
            hold=wait;
            float before=amount;
            if(!wait)amount=Mathf.MoveTowards(amount,day?1:0,dt/(day?6f:5f));
            bool turn=before!=amount;
            working=Mathf.MoveTowards(working,turn?1:0,dt*4);
            if(!turn)return;
            crank+=1080*(amount-before); Pose();
            if(near && (before==0||before==1))G.hud.Toast(day?"守衛正在升起鐵閘":"守衛正在放下鐵閘");
            nextSound-=dt;
            if(nextSound<=0){G.sfx.At(G.sfx.mail,center+Vector3.up*2,.5f,.66f,28);nextSound=.36f;}
            if(amount==0||amount==1)G.sfx.At(G.sfx.thud,center,.7f,.6f,32);
        }
        void Pose()
        {
            grille.position=center+Vector3.up*(amount*lift);
            axle.rotation=Quaternion.LookRotation(normal)*Quaternion.Euler(0,0,crank);
        }
    }
    public partial class HumanAnim
    {
        public void Crank(GateWatch gate)
        {
            float k=gate.working;
            if(k<=0)return;
            var a=r.t["armR"];var f=r.t["foreR"];var h=r.t["handR"];
            var goal=gate.Grip;
            var wrist=goal+gate.normal*.058f+Vector3.up*.02f;
            Solve(a,f,h,Vector3.Lerp(h.position,wrist,k),-gate.across-Vector3.up);
            h.rotation=Quaternion.Slerp(h.rotation,Quaternion.LookRotation(Vector3.up,gate.normal),k);
        }
    }
}
