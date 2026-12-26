using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    // 只註冊一個附近座位的互動，依所在格子找椅子或床，不逐幀掃描每一戶。
    public static class Resting
    {
        public struct Spot
        {
            public Vector3 pos, forward;
            public bool bed; public int kind; public float height;
            public Spot(Mat at, bool bed,int kind=-1,float height=0)
            {
                pos = at.t;
                forward = at.z.normalized;
                this.bed = bed; this.kind=kind;this.height=height*at.y.magnitude;
            }
        }
        static readonly Dictionary<Vector2Int, List<Spot>> cells = new Dictionary<Vector2Int, List<Spot>>();
        static Spot nearest, current;
        static Player owner;
        static float time, health;
        static bool wasFirst;
        static Vector3 source;
        static Quaternion rotation;
        static readonly Interact stand = new Interact { label = () => "起身", pos = () => current.pos, act = RequestRise };
        static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / 6), Mathf.FloorToInt(p.z / 6));
        public static bool Active => owner && owner == G.player;
        public static Vector3 Focus => current.bed ? current.pos+Vector3.up*.36f : owner.rig.root.position+Vector3.up*Mathf.Lerp(1.34f,current.height+.49f,owner.anim.seatBlend);

        public static void Reset()
        {
            cells.Clear();
            owner = null;
            G.interacts.Add(new Interact
            {
                pos = Find, radius = 1.64f, priority = -.15f,
                label = () => nearest.bed ? "躺下休息" : "坐下", act = Start
            });
        }

        public static void Register(Transform root, List<Spot> seats)
        {
            foreach (var local in seats)
            {
                var w = local;
                w.pos = root.TransformPoint(local.pos);
                w.height*=root.lossyScale.y;
                w.forward = root.TransformDirection(local.forward).normalized;
                var cell = Cell(w.pos);
                if (!cells.TryGetValue(cell, out var list)) cells.Add(cell, list = new List<Spot>());
                list.Add(w);
            }
        }

        static Vector3 Find()
        {
            var p = G.player;
            if (!p || !p.body.grounded || p.body.water || p.combat.dead || p.combat.Attacking || p.combat.Rolling || p.mount || Enemies.Fight)
                return Vector3.one * 50000;
            Vector3 eye = p.transform.position + Vector3.up * .5f, best = Vector3.one * 50000;
            var c = Cell(eye);
            float sq = 1.64f * 1.64f;
            for (int u = c.x - 1; u <= c.x + 1; u++)
                for (int v = c.y - 1; v <= c.y + 1; v++)
                {
                    if (!cells.TryGetValue(new Vector2Int(u, v), out var list)) continue;
                    foreach (var seat in list)
                    {
                        var d = seat.pos - eye;
                        if (d.sqrMagnitude >= sq || Mathf.Abs(d.y) > .62f) continue;
                        if (Physics.Linecast(eye + Vector3.up * .73f, seat.pos + Vector3.up * .68f, 1, QueryTriggerInteraction.Ignore)) continue;
                        sq = d.sqrMagnitude;
                        best = seat.pos;
                        nearest = seat;
                    }
                }
            return best;
        }

        // Walk around the seat back, line up, turn, brace the feet and lower onto the seat.
        // The path is traversed backwards on exit so the controller never starts inside furniture.
        static Vector3 approach, bend, basePoint;
        static float firstLeg, walkTime, turnTime, finish, stride;
        static Quaternion facing;
        static bool leaving;
        static void Plan()
        {
            basePoint=current.pos-Vector3.up*current.height;
            var right=Vector3.Cross(Vector3.up,current.forward);
            var offset=source-basePoint;
            var side=Vector3.Dot(offset,right)<0?-1:1;
            float depth=Vector3.Dot(offset,current.forward);
            stride=Mathf.Clamp(owner.rig.root.lossyScale.y*.397f,.355f,.438f);
            if(current.kind==4) stride=.564f;
            approach=basePoint+current.forward*stride;
            facing=Quaternion.LookRotation(current.forward);
            bend=source;
            if(depth<(current.kind==4?.59f:.245f))
            {
                float width=current.kind==1?1.34f:current.kind==2?.57f:current.kind==4?1.19f:.47f;
                // Pick the nearer end of the bench and keep the walk outside the backrest.
                float clear=current.kind==4?.97f:stride;
                bend=basePoint+right*side*width+current.forward*clear;
                corner=basePoint+right*side*width+current.forward*Mathf.Min(depth,stride);
            }
            else corner=source;
            firstLeg=Vector3.Distance(source,corner);
            secondLeg=firstLeg+Vector3.Distance(corner,bend);
            float length=secondLeg+Vector3.Distance(bend,approach);
            walkTime=Mathf.Max(.16f,length/1.43f);
            turnTime=walkTime+.39f;finish=turnTime+1.06f;
            leaving=false;
        }
        static Vector3 corner;
        static float secondLeg;
        static Vector3 WalkPoint(float t)
        {
            float length=secondLeg+Vector3.Distance(bend,approach);
            float f=Mathf.Clamp01(t/walkTime);
            float s=length*(.68f*f+.32f*f*f*(3-2*f));
            if(s<firstLeg)return Vector3.Lerp(source,corner,s/firstLeg);
            if(s<secondLeg)return Vector3.Lerp(corner,bend,(s-firstLeg)/(secondLeg-firstLeg));
            return Vector3.Lerp(bend,approach,(s-secondLeg)/Mathf.Max(.0001f,length-secondLeg));
        }
        static void RequestRise(){if(current.bed) End(owner);else leaving=true;}
        static bool SitTick(Player p,float dt)
        {
            time=Mathf.Clamp(time+(leaving?-dt:dt),0,finish);
            if(leaving && time<=0){End(p);return true;}
            var root=p.rig.root;
            var target=WalkPoint(time);
            float u=Mathf.Clamp01((time-turnTime)/(finish-turnTime));
            float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.91f,u));
            float lean=Mathf.Sin(Mathf.PI*u);
            // Knees stay over the planted feet while the pelvis travels back.
            target-=current.forward*(stride*settle);
            Vector3 velocity=Vector3.zero;
            Quaternion yaw=facing;
            if(time<turnTime)
            {
                Vector3 travel=WalkPoint(time+.12f)-WalkPoint(time-.12f);travel.y=0;
                if(travel.sqrMagnitude<.0001f)travel=approach-bend;
                travel.y=0;
                if(travel.sqrMagnitude>.0001f)
                {
                    var walkYaw=Quaternion.LookRotation(travel);
                    yaw=Quaternion.Slerp(walkYaw,facing,Mathf.SmoothStep(0,1,Mathf.InverseLerp(walkTime-.06f,turnTime,time)));
                    if(time<walkTime)velocity=(target-root.position)/Mathf.Max(.001f,dt);
                }
                yaw=Quaternion.Slerp(rotation,yaw,Mathf.SmoothStep(0,1,time/.25f));
            }
            yaw=Quaternion.RotateTowards(root.rotation,yaw,420*dt);
            if(leaving && time<.26f)yaw=Quaternion.Slerp(rotation,yaw,time/.26f);
            root.SetPositionAndRotation(target,yaw);
            p.anim.idle=u>.46f?"Sit":"Idle";
            p.anim.seatHeight=current.height;
            p.anim.seatBlend=settle;
            p.anim.seatLean=lean;
            p.anim.seatStep=stride;p.anim.seatOut=current.kind==4?.045f:0;
            p.anim.Tick(dt,velocity,yaw.eulerAngles.y,HumanAnim.Mode.Ground,false);
            return true;
        }

        static void Start()
        {
            var p = G.player;
            if (p.combat.Attacking || p.combat.Rolling || p.mount || Enemies.Fight) return;
            owner = p;
            health = p.combat.hp;
            time = 0;
            source = p.rig.root.position;
            rotation = p.rig.root.rotation;
            current = nearest;
            if(!current.bed) Plan();
            wasFirst = G.cam.firstPerson;
            G.cam.firstPerson = false;
            p.rig.FirstPerson(false);
            p.rig.ViewModel(false);
            p.Draw(false);
            p.EndDraw();
            p.rig.Active("stow", false); p.rig.Active("sheath",false);
            p.rig.Active("shieldB", false);
            p.body.vel = Vector3.zero;
            p.anim.souls = false;
            p.anim.fp = false;
            p.anim.lookPitch = p.anim.lookYaw = 0;
            p.anim.idle = current.bed ? "FoldArms" : "Idle";
            p.current = stand;
            G.hud.Hint("E 或移動起身　　按住 T 快轉時間");
        }

        public static void End(Player p)
        {
            if (!p || p != owner) return;
            p.rig.root.localPosition = Vector3.zero;
            p.rig.root.localRotation = Quaternion.identity;
            p.anim.seatLean=p.anim.seatStep=p.anim.seatBlend=0;p.anim.seatHeight=p.anim.seatOut=0; p.anim.souls = true;
            p.anim.idle = "Idle";
            p.Draw(false);
            p.rig.Active("sheath",true); G.cam.firstPerson = wasFirst;
            p.rig.FirstPerson(wasFirst);
            p.rig.ViewModel(wasFirst);
            p.current = null;
            owner = null;
            G.sky.skip = false;
        }

        public static bool Tick(Player p, float dt)
        {
            if (owner != p) return false;
            if (p.combat.dead || p.combat.hp < health || Enemies.Fight || G.hud.state == Hud.State.Gear || p.mount)
            {
                End(p);
                return false;
            }
            if (G.Playing)
            {
                G.cam.LookInput();
                if (Input.GetKeyDown(KeyCode.E) || ((current.bed || time>=finish) && Player.MoveInput().sqrMagnitude > .02f) ||
                    Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.V) || Input.GetMouseButtonDown(0))
                {
                    RequestRise();
                    if(!Active)return true;
                }
            }
            G.sky.skip = G.Playing && (current.bed || (!leaving && time>=finish)) && Input.GetKey(KeyCode.T);
            if(!current.bed)return SitTick(p,dt);
            time += dt;
            float k = Mathf.SmoothStep(0, 1, time / .65f);
            var bedYaw = Quaternion.LookRotation(current.forward)*Quaternion.Euler(-90,0,0);
            var dest = current.pos + Vector3.up * .155f + current.forward * .90f;
            p.rig.root.SetPositionAndRotation(Vector3.Lerp(source,dest,k),Quaternion.Slerp(rotation,bedYaw,k));
            p.anim.Tick(dt,Vector3.zero,bedYaw.eulerAngles.y,HumanAnim.Mode.Ground,false);
            return true;
        }
    }
}
