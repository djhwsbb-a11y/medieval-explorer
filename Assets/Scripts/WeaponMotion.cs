using UnityEngine;

namespace Medieval
{
    public partial class HumanAnim
    {
        public bool sheathing;
        Pose drawPose;
        float drawWeight;

        // MDraw 的第 0 格已握住劍柄。先伸手到鞘口，再切入動捕。
        // MSheath 的第 28 格回到鞘口，後段留給手鬆開，腳仍使用移動姿勢。
        void BlendDrawPose()
        {
            drawWeight = 0;
            if (!drawing || bow || atk >= 0) return;
            if (!Motion.All.TryGetValue(sheathing ? "MSheath" : "MDraw", out var m)) return;
            drawPose ??= new Pose();
            float u = drawU;
            float sample = sheathing ? Mathf.InverseLerp(.93f, .30f, u) * .74f + .26f * (1 - MJ(.06f, .30f, u)) : Mathf.InverseLerp(.30f, .96f, u);
            m.Sample(sample, drawPose);
            drawWeight = MJ(.02f, .29f, u) * (1 - MJ(.83f, 1, u));
            float k = drawWeight * (drawBack ? .52f : 1);
            p.Blend(drawPose, .68f * k, Motion.Belly, Motion.Head);
            p.Blend(drawPose, .62f * k, Motion.Head, Motion.ArmL);
            p.Blend(drawPose, .84f * k, Motion.ArmL, Motion.LegL);
        }

        // 第一人稱把動捕的手肘與手掌換到眼睛座標，再讓 IK 對準實際佩劍位置。
        void GuideDraw(Transform cam, ref Vector3 pole, ref Vector3 grip)
        {
            if (drawWeight < .001f || drawPose == null) return;
            FK(drawPose);
            var upper = fkP[Motion.ArmR];
            var elbow = fkP[Motion.ForeR];
            var wrist = fkP[Motion.HandR];
            var hint = elbow - (upper + wrist) * .5f;
            var where = wrist - fkP[Motion.Torso] + fkR[Motion.HandR] * GripLocal(false) - new Vector3(0, .35f, .02f);
            where.x = Mathf.Clamp(where.x, -.16f, .45f);
            where.y = Mathf.Clamp(where.y, -.5f, .02f);
            where.z = Mathf.Clamp(where.z + .18f, .12f, .48f);
            if (hint.sqrMagnitude > .0001f)
                pole = Vector3.Slerp(pole, cam.TransformDirection(hint.normalized), drawWeight * .56f);
            float k = drawWeight * MJ(.34f, .54f, drawU) * (1 - MJ(.68f, .97f, drawU));
            grip = Vector3.Lerp(grip, cam.TransformPoint(where * r.root.lossyScale.y), k * (drawBack ? .26f : .55f));
        }

        Vector3 GripLocal(bool left)
        {
            if (r.t.TryGetValue("heldR", out var sword))
            {
                var v = sword.localPosition;
                return left ? new Vector3(-v.x, v.y, v.z) : v;
            }
            if (r.t.TryGetValue("heldL", out var longbow))
            {
                var v = longbow.localPosition;
                return left ? v : new Vector3(-v.x, v.y, v.z);
            }
            return left ? BodyMesh.GripL : BodyMesh.GripR;
        }

        // 在左右腕各自可達的球內，尋找最接近右手動捕位置的共同握點。
        // 若先投影至單一球仍不可達，最近點必在兩球相交的圓上。
        static Vector3 CommonGrip(Vector3 requested, Vector3 a, float ra, Vector3 b, float rb)
        {
            var p = a + Vector3.ClampMagnitude(requested - a, ra);
            if ((p - b).sqrMagnitude <= rb * rb) return p;
            p = b + Vector3.ClampMagnitude(requested - b, rb);
            if ((p - a).sqrMagnitude <= ra * ra) return p;
            float d = Vector3.Distance(a, b);
            if (d < .001f) return a;
            var axis = (b - a) / d;
            if (d >= ra + rb) return a + axis * ra;
            float along = (ra * ra + d * d - rb * rb) / (2 * d);
            var c = a + axis * along;
            var side = Vector3.ProjectOnPlane(requested - c, axis);
            if (side.sqrMagnitude < .000001f) side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < .000001f) side = Vector3.Cross(axis, Vector3.right);
            return c + side.normalized * Mathf.Sqrt(Mathf.Max(0, ra * ra - along * along));
        }

        // 依實際握把長度調整雙手與前臂扭轉。長柄武器左手在上，大劍左手靠近柄尾。
        void LeftGrip()
        {
            var held = r.t["heldR"];
            var A = r.t["armR"]; var F = r.t["foreR"]; var H = r.t["handR"];
            var B = r.t["armL"]; var C = r.t["foreL"]; var D = r.t["handL"];
            float reachR = (Vector3.Distance(A.position, F.position) + Vector3.Distance(F.position, H.position)) * .996f;
            float reachL = (Vector3.Distance(B.position, C.position) + Vector3.Distance(C.position, D.position)) * .996f;
            float size = held.lossyScale.y;
            var shaft = held.TransformDirection(BladeAxis);
            var offset = shaft * (leftOff * size);
            var rightQ = H.rotation;
            var rightOffset = held.position - H.position;
            var preferred = held.position;
            var leftOffset = GripLocal(true) * size;
            var pos = preferred;
            var q = D.rotation;
            for (int i = 0; i < 3; i++)
            {
                var knuckles = Vector3.ProjectOnPlane(pos + offset - B.position, shaft);
                if (knuckles.sqrMagnitude < .0025f) knuckles = Vector3.ProjectOnPlane(-held.up, shaft);
                q = Quaternion.LookRotation(shaft, -knuckles);
                pos = CommonGrip(preferred, A.position + rightOffset, reachR,
                    B.position + q * leftOffset - offset, reachL);
            }
            var rightWrist = pos - rightOffset;
            var leftWrist = pos + offset - q * leftOffset;
            ShiftArm(A, F, H, rightWrist, rightQ, r.root.right - r.root.up);
            // 手肘偏外，兩手交叉時不從胸甲內穿出去。
            var pole = C.position - (B.position + D.position) * .5f;
            pole = pole.normalized - r.root.right * .65f - r.root.up * .35f;
            Solve(B, C, D, leftWrist, pole);
            var fore = (D.position - C.position).normalized;
            var z = Vector3.ProjectOnPlane(C.forward, fore);
            var hint = Vector3.ProjectOnPlane(shaft, fore);
            if (hint.sqrMagnitude > .0001f && z.sqrMagnitude > .0001f)
                C.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(z, hint, fore) * .9f, fore) * C.rotation;
            D.rotation = q;
        }

        // 長弓沿局部 Z 軸，箭往 -Y。只更新主角實例，保留所有 NPC 共用的原始網格。
        sealed class Longbow
        {
            public Mesh mesh;
            readonly Vector3[] rest, live;
            readonly bool[] stringPoint;
            float lastPull = -1;
            public const float NockZ = .094f, RestY = .168f, Travel = .365f;
            public Longbow(MeshFilter filter)
            {
                mesh = filter.mesh;
                mesh.MarkDynamic();
                rest = mesh.vertices;
                live = new Vector3[rest.Length];
                stringPoint = new bool[rest.Length];
                for (int i = 0; i < rest.Length; i++)
                {
                    var v = rest[i];
                    float z = Mathf.Abs(v.z);
                    // w_longbow 的原點含弓弦重心，握把中心在局部 y = -.091 m。
                    stringPoint[i] = Mathf.Abs(v.x) < .0035f && Mathf.Abs(v.y - .077f) < .003f && z < .60f;
                    v.y += .091f;
                    if (!stringPoint[i])
                    {
                        float grip = 1 - IK.S(.046f, .125f, z);
                        v.x *= 1 - .52f * grip;
                        v.y *= 1 - .48f * grip;
                    }
                    else
                    {
                        // 原始弦中段因簡化網格形成缺口，把兩側末端延伸到搭箭點。
                        float u = Mathf.InverseLerp(.077f, .60f, z);
                        v.z = Mathf.Lerp(NockZ, .60f * Mathf.Sign(v.z), u);
                    }
                    rest[i] = v;
                }
                Pull(0);
            }
            public void Pull(float charge)
            {
                if (Mathf.Abs(lastPull - charge) < .0005f) return;
                lastPull = charge;
                for (int i = 0; i < rest.Length; i++)
                {
                    var v = rest[i];
                    float z = Mathf.Abs(v.z);
                    if (stringPoint[i])
                    {
                        float fraction = Mathf.Clamp01(Mathf.Abs(v.z - NockZ) / (.60f - Mathf.Sign(v.z - NockZ) * NockZ));
                        v.y += Mathf.Lerp(Travel, .077f, fraction) * charge;
                        v.z -= Mathf.Sign(v.z - NockZ) * fraction * .066f * charge * charge;
                    }
                    else
                    {
                        float k = IK.S(.13f, .60f, z);
                        v.y += .077f * k * charge;
                        v.z -= Mathf.Sign(v.z) * .066f * k * charge * charge;
                    }
                    live[i] = v;
                }
                mesh.vertices = live;
                mesh.RecalculateBounds();
            }
        }

        Longbow bowMesh;
        float raised, drawnString, recoil, lastCharge;
        void BowTick(float dt, int st)
        {
            if (!bow || !r.Has("arrow")) return;
            bool active = armed && !drawing && st != 2 && st != 4 && st != 5;
            float charge = active ? Mathf.Clamp01((aim - .02f) / .98f) : 0;
            if (active && lastCharge > .26f && charge < .001f) recoil = lastCharge;
            lastCharge = charge;
            raised = Mathf.MoveTowards(raised, active && aim > .01f ? 1 : 0, dt * (active ? 3.85f : 8));
            drawnString = Mathf.MoveTowards(drawnString, charge, dt * (recoil>0?19:5));
            recoil = Mathf.MoveTowards(recoil, 0, dt * 4.8f);
            if (!armed) { recoil = 0; return; }
            var held = r.t["heldL"];
            if (bowMesh == null && held.TryGetComponent<MeshFilter>(out var filter)) bowMesh = new Longbow(filter);
            float draw=BowTravel(drawnString);
            bowMesh?.Pull(draw);
            held.localRotation = Quaternion.identity;
            var arrow = r.t["arrow"];
            arrow.localPosition = new Vector3(.006f, Longbow.RestY + Longbow.Travel * draw - .52f, Longbow.NockZ);
            if (st == 2 || st == 4 || st == 5 || fp) return;
            AimBow(null, Vector3.zero, 1);
        }

        // Keep the drawing fingers in front of the view plane. World-space archers
        // use the full draw and the same nock coordinate as the animated string.
        float BowTravel(float u) => IK.S(0,1,u)*(fp?.575f:1);
        void AimBow(Transform cam,Vector3 bob,float k)
        {
            var A=r.t["armR"];var F=r.t["foreR"];var H=r.t["handR"];
            var B=r.t["armL"];var C=r.t["foreL"];var D=r.t["handL"];
            var held=r.t["heldL"];
            var frame=cam?cam.rotation:r.root.rotation*Quaternion.Euler(lookPitch,0,0);
            float size=held.lossyScale.y;
            float raise=IK.S(0,1,raised), pull=IK.S(0,1,Mathf.Max(drawnString,recoil));
            float hookWeight=IK.S(.02f,.92f,raised);
            var eye=cam?cam.position:r.t["head"].position+r.root.up*(.066f*size);
            float breathe=.003f*Mathf.Sin(Time.time*2.12f);
            var low=cam?new Vector3(-.167f,-.261f,.426f):new Vector3(-.27f,-.54f,.29f);
            var high=cam?new Vector3(.01f,-.193f+.012f*pull,.525f+.095f*pull):
                         new Vector3(-.048f,-.144f+.023f*pull,.442f+.12f*pull);
            if(cam){
                // Translate the shoulder girdle with the push instead of stretching the forearm.
                B.position+=frame*new Vector3(.039f,.086f,.20f)*(size*raise);
                A.position+=frame*new Vector3(.032f,.11f,.062f)*(size*raise);
            }
            var goal=Vector3.Lerp(low,high,raise)+bob*(1-.91f*raise);
            goal.y+=breathe-.012f*recoil;
            // 獵人長弓：托起弓腹，翻看兩側弓臂，再讓右手靠近弦槽。沒有放箭或傷害事件。
            float examine=cam && Inspecting ? MJ(0,1.6f,inspT)*(1-MJ(4.44f,6.06f,inspT))*inspK : 0;
            float cant=examine*(MJ(.6f,2.42f,inspT)-2*MJ(2.43f,4.36f,inspT));
            goal+=new Vector3(.128f*examine,.135f*examine+.032f*cant,.016f*examine);
            hookWeight=Mathf.Max(hookWeight,examine*MJ(2.66f,3.85f,inspT));
            var ready=eye+frame*(goal*size);
            float raiseDraw=drawing?MJ(.04f,.36f,drawU)*(1-MJ(.43f,.96f,drawU)):0;
            var grip=Vector3.Lerp(ready,r.t["torso"].TransformPoint(new Vector3(-.21f,.24f,-.15f)),raiseDraw);
            var up=frame*Vector3.Slerp(new Vector3(-.62f,.72f,.1f),new Vector3(-.19f,1,.06f),raise);
            var line=frame*Vector3.Lerp(new Vector3(-.19f,-.24f,1),new Vector3(cam?-.226f:-.131f,.035f-.07f*recoil,1),raise);
            up+=frame*new Vector3(.52f*examine+.78f*cant,0,0);
            line+=frame*new Vector3(.38f*cant,0,0);
            var orientation=Quaternion.LookRotation(up,-line);
            Two(B,C,D,grip,frame*new Vector3(-.82f,-.68f,-.39f),orientation,k,14);
            held.rotation=Quaternion.Slerp(held.rotation,orientation,k);
            var nock=held.TransformPoint(new Vector3(.006f,Longbow.RestY+Longbow.Travel*BowTravel(Mathf.Max(drawnString,recoil)),Longbow.NockZ));
            var target=nock+frame*new Vector3(.021f+.043f*recoil,-.012f,-.068f*recoil)*size;
            var free=eye+frame*((cam?new Vector3(.215f,-.248f,.35f):new Vector3(.28f,-.62f,.09f))*size);
            var wrist=Quaternion.LookRotation(frame*new Vector3(.04f,.97f,.12f),frame*new Vector3(.54f,.08f,-.92f));
            var pole=frame*new Vector3(1,-.74f+raise*(.44f+.46f*pull),-.49f-.47f*pull);
            var at=Vector3.Lerp(free,target,hookWeight);
            Two(A,F,H,at,pole,wrist,k,16);
        }
    }
}
