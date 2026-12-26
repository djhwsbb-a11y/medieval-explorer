using UnityEngine;

namespace Medieval
{
    public partial class HumanAnim
    {
        // 僅校正本地玩家的最終骨架，保留原始動作資料、傷害判定與武器實際長度。
        bool firstPersonLastFrame;
        Quaternion bladeBend = Quaternion.identity;
        Vector3 rightBrace, leftBrace;
        static readonly Vector3 BladeAxis = new Vector3(0, -.06975647f, .99756405f);

        void EndFirstPerson()
        {
            cutT = 9;
            fpBlendLeft = 0;
            firstPersonLastFrame = false;
            fpK = Focus = inspK = 0;
            inspT = -1;
            rightBrace = leftBrace = kick = fpKick = Vector3.zero;
            bladeBend = Quaternion.identity;
            sway = Vector2.zero;
            if (glintR && gb != null) { glintR.SetPropertyBlock(null); gb = null; }
            if (shield && !shOn)
            {
                shOn = true;
                r.Active("shieldH", armed);
                r.Active("shieldB", !armed);
            }
        }

        // 牆和傢俱在 Default 層。敵人以戰鬥半徑和實際高度判定，不依賴渲染器或額外 Collider。
        static bool Sweep(Vector3 start, Vector3 dir, float reach, float radius, out float distance, out Vector3 normal)
        {
            distance = reach;
            normal = Vector3.zero;
            if (Physics.SphereCast(start, radius, dir, out var hit, reach, 1, QueryTriggerInteraction.Ignore))
            {
                distance = hit.distance;
                normal = hit.normal;
            }
            float horizontal = dir.x * dir.x + dir.z * dir.z;
            if (horizontal > .0001f)
            {
                foreach (var f in Enemies.active)
                {
                    if (f.Dead || f.asleep) continue;
                    float x = start.x - f.pos.x, z = start.z - f.pos.z;
                    float rad = f.radius + radius, dot = x * dir.x + z * dir.z;
                    float sq = x * x + z * z - rad * rad;
                    if (dot >= 0 || sq < 0) continue;
                    float det = dot * dot - horizontal * sq;
                    if (det < 0) continue;
                    float t = (-dot - Mathf.Sqrt(det)) / horizontal;
                    float y = start.y + t * dir.y - f.pos.y;
                    if (t < 0 || t >= distance || y < -radius || y > f.height + radius) continue;
                    distance = t;
                    normal = new Vector3(x + dir.x * t, 0, z + dir.z * t).normalized;
                }
            }
            return distance < reach;
        }

        // 刀刃沿接觸面偏轉，鉛直刺向牆面時優先收至高架勢，離開後彈回原本的握姿。
        static Vector3 Slide(Vector3 from, Vector3 axis, float length, float radius, Vector3 up)
        {
            if (!Sweep(from, axis, length, radius, out float dist, out var n)) return axis;
            float approach = Vector3.Dot(n, axis);
            if (approach >= 0) return axis;
            float depth = Mathf.Clamp(approach * dist / length + .012f, -.9999f, 0);
            var tangent = axis - n * approach;
            if (tangent.sqrMagnitude < .0025f)
            {
                tangent = Vector3.ProjectOnPlane(up, n);
                if (tangent.sqrMagnitude < .0025f) tangent = Vector3.Cross(n, Vector3.right);
            }
            return n * depth + tangent.normalized * Mathf.Sqrt(1 - depth * depth);
        }

        // 手套、護腕和握把一同收回。移開障礙時讓肌肉逐漸放鬆，接觸時立即止住。
        static Vector3 Brace(Vector3 origin, Vector3 target, float radius, ref Vector3 offset, float dt)
        {
            var d = target - origin;
            float l = d.magnitude;
            if (l > .001f && Sweep(origin, d / l, l + .025f, radius, out float dist, out _))
                offset = d * (Mathf.Max(.015f, dist - .025f) / l - 1);
            else
                offset *= Mathf.Exp(-19 * dt);
            return target + offset;
        }

        static Vector3 ClearSegment(Vector3 v, Vector3 start, Vector3 axis, float length, float radius, Vector3 fallback)
        {
            Vector3 gap = v - (start + axis * Mathf.Clamp(Vector3.Dot(v - start, axis), 0, length));
            if (gap.sqrMagnitude >= radius * radius) return v;
            var n = gap.sqrMagnitude < .0001f ? fallback : gap.normalized;
            return v + n * radius - gap;
        }

        static void ShiftArm(Transform a, Transform f, Transform h, Vector3 wrist, Quaternion rotation, Vector3 fallback)
        {
            if ((wrist - h.position).sqrMagnitude > .000001f)
            {
                var pole = f.position - (a.position + h.position) * .5f;
                Solve(a, f, h, wrist, pole.sqrMagnitude > .0004f ? pole : fallback);
            }
            h.rotation = rotation;
        }

        Mesh contactMesh;
        readonly System.Collections.Generic.List<Vector3> contactVertices=new System.Collections.Generic.List<Vector3>();
        Vector3 PalmPoint(Transform held,Vector3 along)
        {
            // Stay between guard and point. The right hand yields as the palm moves out.
            float length=BladeLen*held.lossyScale.y;
            float start=Mathf.Min(.225f*scale,length*.55f);
            float end=Mathf.Min(.481f*scale,length*.78f);
            return held.position+along*Mathf.Lerp(start,end,Stroke(inspT));
        }
        void TouchFlat(Transform cam, Transform held, Transform shoulder,Transform elbow,Transform wrist)
        {
            if(handL==null || !handL.smr || !PalmSword || bow)return;
            float w=Support(inspT)*inspK;
            if(w<=0)return;
            float contact=MJ(7.36f,8.04f,inspT)*(1-MJ(10.16f,10.87f,inspT))*inspK;
            var axis=held.TransformDirection(BladeAxis);
            var across=Vector3.ProjectOnPlane(held.up,axis).normalized;
            var normal=Vector3.Cross(axis,across).normalized;
            var centre=PalmPoint(held,axis);
            // 掌根先承重，手指稍後順著劍面轉動，離刃後再鬆開手腕。
            float sweep=MJ(7.73f,9.86f,inspT)-.82f*MJ(10.21f,11.49f,inspT);
            var fingers=(across+axis*(-.16f+.25f*sweep)).normalized;
            var q=Quaternion.LookRotation(Vector3.ProjectOnPlane(axis,fingers),-fingers);
            var aim=centre-(fingers*(.055f+.009f*sweep)+normal*(.024f+.058f*(1-contact)))*scale;
            // 托住時保留刀面切線，離開後手背微轉，避免整隻手保持一塊平板。
            float ease = MJ(10.17f,10.97f,inspT);
            var roll = Quaternion.AngleAxis(11f*ease-6f*(1-contact)*(1-ease),fingers);
            var blend=Quaternion.Slerp(wrist.rotation,roll*q,w);
            var pole=cam.TransformDirection(new Vector3(-.43f,-1,.05f));
            // Protract the shoulder as the extended palm nears the far end.
            shoulder.position+=cam.forward*(.045f*scale*w);
            float depart=MJ(10.15f,11.04f,inspT);
            var target=Vector3.Lerp(wrist.position,aim,w)
                - (cam.right*(.018f+.008f*depart)+cam.up*.014f)*(scale*4*w*(1-w));
            Solve(shoulder,elbow,wrist,target,pole);
            wrist.rotation=blend;
            // Measure the dressed palm, limited to the strip occupied by the blade.
            var x=handL.smr.transform;
            if(!contactMesh){contactMesh=new Mesh(){name="檢視手套接觸"};contactMesh.MarkDynamic();}
            handL.smr.BakeMesh(contactMesh);
            contactMesh.GetVertices(contactVertices);
            float high=-10;
            var matrix=x.localToWorldMatrix;
            float length=BladeLen*held.lossyScale.y;
            for(int i=0;i<contactVertices.Count;i++){
                var v=matrix.MultiplyPoint3x4(contactVertices[i])-held.position;
                float along=Vector3.Dot(v,axis);
                if(along<0 || along>length)continue;
                float outside=Mathf.Max(0,Mathf.Abs(Vector3.Dot(v,across))-.030f*scale);
                high=Mathf.Max(high,Vector3.Dot(v,normal)-outside*2);
            }
            if(high>-1){
                float offset=Mathf.Clamp(-.0078f*scale-high,-.08f,.045f);
                Vector3 to=wrist.position+normal*offset*(offset>0?contact:w);
                float reach=.995f*((elbow.position-shoulder.position).magnitude+(wrist.position-elbow.position).magnitude);
                Vector3 extension=to-shoulder.position;
                if(extension.magnitude>reach)shoulder.position+=extension.normalized*Mathf.Min(.066f*w,extension.magnitude-reach);
                Solve(shoulder,elbow,wrist,to,pole);
                wrist.rotation=blend;
            }
        }
        void ResolveContact(Transform cam, Transform held, float dt)
        {
            var A = r.t["armR"]; var F = r.t["foreR"]; var H = r.t["handR"];
            var B = r.t["armL"]; var C = r.t["foreL"]; var D = r.t["handL"];
            var chest = cam.position - cam.up * .12f;
            var right = held ? held.position : H.TransformPoint(BodyMesh.GripR);
            var goal = Brace(chest, right, held ? .132f : .082f, ref rightBrace, dt);
            var left = D.TransformPoint(BodyMesh.GripL);
            bool inspecting = inspK > .01f;
            if (!inspecting && !drawing && !bow && !twoHand)
                goal = ClearSegment(goal, left, Vector3.zero, 0, .154f, cam.right);
            if (held)
            {
                var axis = held.TransformDirection(BladeAxis);
                var fore = (H.position - F.position).normalized;
                // 不讓劍尖回勾穿過自己的右手前臂。
                float dot = Vector3.Dot(axis, fore);
                if (dot < -.72f) axis = Vector3.RotateTowards(axis, fore, Mathf.Acos(dot) - Mathf.Acos(-.72f), 0);
                float length = Mathf.Max(.15f, BladeLen * held.lossyScale.y);
                float radius = weapon == Weapon.Axe || weapon == Weapon.Halberd ? .085f : .036f;
                var desired = Slide(goal, axis, length, radius, cam.up);
                var current = held.TransformDirection(BladeAxis);
                if (Vector3.Dot(current, desired) < .99999f)
                    bladeBend = Quaternion.FromToRotation(current, desired);
                else
                {
                    bladeBend = Quaternion.Slerp(bladeBend, Quaternion.identity, 1 - Mathf.Exp(-24 * dt));
                    if (Quaternion.Angle(bladeBend, Quaternion.identity) > .5f)
                        bladeBend = Quaternion.FromToRotation(current, Slide(goal, bladeBend * current, length, radius, cam.up));
                }
                // 握點固定在掌內，手臂與武器一起退，手腕角度受限。
                var handQ = Quaternion.RotateTowards(Quaternion.identity, bladeBend, 30) * H.rotation;
                var bladeQ = bladeBend * held.rotation;
                var offset = Quaternion.Inverse(H.rotation) * (right - H.position);
                ShiftArm(A, F, H, goal - handQ * offset, handQ, cam.right - cam.up);
                held.rotation = bladeQ;
                if (twoHand && (!drawing || drawU >= .8f)) { LeftGrip(); return; }
                if (inspecting)
                {
                    var along = Vector3.Dot(left - right, current);
                    float touch = MJ(6.83f, 8.35f, inspT) * (1 - MJ(10.29f, 11.59f, inspT));
                    left += (held.position - right + (held.TransformDirection(BladeAxis) - current) * along) * touch;
                }
                else if (!drawing)
                {
                    var edge = held.TransformDirection(BladeAxis);
                    var shaft = held.position - edge * .13f;
                    left = ClearSegment(left, shaft, edge, length + .13f, .115f, -cam.right);
                    var mid = (C.position + D.position) * .5f;
                    left += ClearSegment(mid, shaft, edge, length + .13f, .105f, -cam.right) - mid;
                }
            }
            else
            {
                bladeBend = Quaternion.identity;
                ShiftArm(A, F, H, H.position + goal - right, H.rotation, cam.right - cam.up);
            }
            bool carryingShield = shield && shOn && armed && r.t["shieldH"].gameObject.activeSelf;
            var shieldT = carryingShield ? r.t["shieldH"] : null;
            var shieldQ = shieldT ? shieldT.rotation : Quaternion.identity;
            var oldLeft = D.TransformPoint(BodyMesh.GripL);
            var shieldOffset = shieldT ? shieldT.position - oldLeft : Vector3.zero;
            var braced = Brace(chest, left + shieldOffset, carryingShield ? .17f : .083f, ref leftBrace, dt) - shieldOffset;
            ShiftArm(B, C, D, D.position + braced - oldLeft, D.rotation, -cam.right - cam.up);
            if(held && inspecting && !carryingShield) TouchFlat(cam,held,B,C,D);
            if (shieldT) shieldT.SetPositionAndRotation(D.TransformPoint(BodyMesh.GripL) + shieldOffset, shieldQ);
        }

        public void FirstPersonArms(Transform cam, bool riding, float dt)
        {
            if (!firstPersonLastFrame) lastCam = cam.rotation;
            firstPersonLastFrame = true;
            PoseFirstPerson(cam, riding, dt);
            r.t.TryGetValue("heldR", out var held);
            bool showing = fpK > .001f && dead <= 0 && roll < 0 && state != 2;
            bool handOnGrip = held && held.gameObject.activeSelf && showing && armed;
            if (showing && !riding && !(bow && armed))
                ResolveContact(cam, handOnGrip ? held : null, dt);
            else
            {
                rightBrace = leftBrace = Vector3.zero;
                bladeBend = Quaternion.identity;
            }
            Glint(cam, held, handOnGrip && inspT >= 0 && atk < 0 && !drawing);
            TrailTick(handOnGrip ? held : null, cam.position);
        }
    }
}
