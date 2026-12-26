using UnityEngine;

namespace Medieval
{
    public partial class HumanAnim
    {
        // Seat height and depth use world metres. Scale only the rider, not the furniture.
        public float seatHeight,seatBlend,seatStep,seatLean,seatOut; // seatOut 腳再往前伸的距離（王座）
        void Seated()
        {
            float k=seatBlend;
            var root=r.root; float s=root.lossyScale.y;
            var pelvis=r.t["hips"];
            var mid=(r.t["legL"].position+r.t["legR"].position)*.5f;
            var center=root.position+Vector3.up*Mathf.Lerp(.932f*s,seatHeight+.094f*s,k);
            pelvis.position+=center-mid;
            var belly=r.t["belly"];
            belly.rotation=Quaternion.AngleAxis(19f*seatLean,root.right)*belly.rotation;
            void Leg(string name,float side)
            {
                var upper=r.t["leg"+name];var knee=r.t["shin"+name];var ankle=r.t["foot"+name];var toe=r.t["toe"+name];
                Vector3 foot=root.TransformPoint(new Vector3(side*.145f,.104f,(side<0?.385f:.416f)+seatOut))-root.forward*(seatStep*(1-k));
                Solve(upper,knee,ankle,Vector3.Lerp(ankle.position,foot,IK.S(0,.14f,k)),root.forward+root.right*(side*.15f));
                ankle.rotation=Quaternion.Slerp(ankle.rotation,root.rotation*Quaternion.Euler(0,side*8,0),k);
                toe.localRotation=Quaternion.Slerp(toe.localRotation,Quaternion.identity,k);
                if(idle!="Sit" || k<.1f)return;
                var shoulder=r.t["arm"+name];var elbow=r.t["fore"+name];var palm=r.t["hand"+name];
                var onLeg=Vector3.Lerp(upper.position,knee.position,.65f)+root.up*(.123f*s)+root.right*(side*.02f*s);
                var orient=palm.rotation;
                Solve(shoulder,elbow,palm,Vector3.Lerp(palm.position,onLeg,k),-root.forward+root.right*(side*.44f));
                palm.rotation=Quaternion.Slerp(orient,Quaternion.LookRotation(-root.up,-root.forward),k*.74f);
            }
            Leg("L",-1);Leg("R",1);
        }
    }
}
