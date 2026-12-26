using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 臉的設定：同一套造型可以生出很多不同長相的人
    public class FaceDef { public bool fem, exact; public int face = -1, skin, hair, hs, beard; public bool hairOn = true, cap, deep; }

    /// 真人頭部：近距離會眨眼、看人、說話、變表情；遠距離換成簡化模型
    public class Face : MonoBehaviour
    {
        // 表情編號，順序與資料一致
        const int Blink = 0, Wide = 1, Squint = 2, BrowUp = 3, BrowDown = 4, BrowSad = 5, Open = 6, Smile = 7, Frown = 8, Grim = 9, Pucker = 10, Press = 11, LookX = 12, LookY = 13, N = 14;
        public static Material matHair; static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); static readonly int SkinC = Shader.PropertyToID("_SkinC"), HairC = Shader.PropertyToID("_HairC");
        static readonly string[] HairM = { "short1", "long", null, "pony", "braid", "bob2", "short2", "jungle", "bun", "fbraid", "short3", "fbraid2", "part", "waves", "tie", "double", "fringe", "curve", "inverted", "ranger", "ribbon", "french", "windswept", "crop", "short4", "artisan", "squire" }, BeardM = { null, "bFull", "bScruff", "bMous", "bFaun", "bViking" }; static readonly int[] PoolF = { 1, 5, 12, 8, 9, 3, 15, 21 }, PoolM = { 0, 22, 6, 10, 24, 6, 23, 7 };
        public static void Reset() { meshes.Clear(); matHair = new Material(G.mat) { name = "毛髮" }; matHair.SetFloat("_Cull", 0); matHair.enableInstancing = false; }
        SkinnedMeshRenderer smr, beard; Renderer far, hair; readonly float[] w = new float[N], goal = new float[N]; HumanAnim anim; float blinkT, blinkK = -1, gazeT, gx, gy, talkT, talkK, pain, cheer, seed; bool near, fpHide, personal; float previousTalk; Transform head; int slot; static int slots;
        public float talk; public Vector3? lookAt; public bool dead, angry, sleep; public void Pain(float k) { pain = Mathf.Max(pain, k); } public void Cheer(float t) { cheer = t; }

        static Mesh Get(string n)
        {
            if (meshes.TryGetValue(n, out var m) && m) return m; var q = Mod.Get(n); var mb = new MB { ts = 1 }; mb.White(); mb.Put(q, Mat.I); m = mb.Build(n); string mo = n.StartsWith("hair_") ? n : n[1] == 'm' ? "hm0" : "hf0"; var k = Mod.Get(mo);
            if (!n.EndsWith("_1") && k.md != null && k.md[0].Length == q.p.Length) for (int i = 0; i < k.md.Length; i++) m.AddBlendShapeFrame("e" + i, 100, k.md[i], k.mn[i], null); m.bounds = new Bounds(new Vector3(0, .05f, 0), Vector3.one * 1.1f); return meshes[n] = m;
        }
        public static Face Attach(Rig rig, FaceDef d, string name)
        {
            var hd = rig.t["head"]; var go = new GameObject("臉") { layer = hd.gameObject.layer }; go.transform.SetParent(hd, false); var f = go.AddComponent<Face>(); f.head = hd; f.personal=d.exact; f.slot = slots++; f.seed = Random.value * 100; string g = d.fem ? "f" : "m"; int fc = d.face >= 0 ? d.face % 5 : Random.value < .14f || d.hair == 0xb8b8b8 || d.hair == 0x6c6864 || d.hair == 0xb8b4ac ? (d.fem ? 4 : 3) : new[] { 0, 1, 2, d.fem ? 3 : 4 }[Random.Range(0, 4)]; // Default to the oval, dark-haired portrait while retaining all five original choices.
            if(d.fem && fc<=1)fc=1-fc;
            string id = "h" + g + fc;
            var pb = new MaterialPropertyBlock(); pb.SetColor(SkinC, Col(d.skin)); pb.SetColor(HairC, Col(d.hair)); Renderer Fix(Renderer r, Material m) { r.sharedMaterial = m; r.SetPropertyBlock(pb); return r; }
            SkinnedMeshRenderer Sk(string n, Material m) { var o = new GameObject(n) { layer = go.layer }; o.transform.SetParent(go.transform, false); var s = o.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = Get(n); s.localBounds = s.sharedMesh.bounds; s.updateWhenOffscreen = false; Fix(s, m); return s; } Renderer St(string n, Material m) { var o = new GameObject(n) { layer = go.layer }; o.transform.SetParent(go.transform, false); o.AddComponent<MeshFilter>().sharedMesh = Get(n); return Fix(o.AddComponent<MeshRenderer>(), m); }
            f.smr = Sk(id, matHair); f.far = St(id + "_1", matHair); int hs = d.hs; if (!d.exact && hs == 0) hs = d.fem ? PoolF[Random.Range(0, PoolF.Length)] : PoolM[Random.Range(0, PoolM.Length)]; if (d.cap) hs = d.fem ? 8 : 24; string hn = d.hairOn && hs >= 0 && hs < HairM.Length ? HairM[hs] : null; if (hn != null) { hn = "hair_" + hn + "_" + g; if (!Mod.Has(hn)) hn = "hair_" + HairM[hs] + (d.fem ? "_m" : "_f"); if (Mod.Has(hn))
                {
                    f.hair = St(hn, matHair);
                    f.hairFilter=f.hair.GetComponent<MeshFilter>();f.hairDetail=f.hairFilter.sharedMesh;
                    if(!d.exact && Mod.Has(hn+"_1"))f.hairLow=Get(hn+"_1");
                    if(!d.cap && f.hair.GetComponent<MeshFilter>().sharedMesh.bounds.min.y<.035f)
                    {
                        f.fibres=pb;f.skeleton=rig;
                        f.backDepth=d.deep?.16f:.122f;
                        f.compliance=hs==14?1:hs==12 || hs==13?.82f:.56f;
                    }
                } }
            if (!d.fem && d.beard > 0 && d.beard < BeardM.Length && Mod.Has("hair_" + BeardM[d.beard] + "_m")) f.beard = Sk("hair_" + BeardM[d.beard] + "_m", matHair); f.blinkT = Random.Range(.5f, 4f); f.near = true; f.Lod(false); return f;
        }
        static Color Col(int c) { return new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); }
        public void Bind(HumanAnim a) { anim = a; }
        MeshFilter hairFilter;
        Mesh hairDetail,hairLow;
        void Lod(bool n)
        {
            if(near==n)return;
            near=n;smr.enabled=n;far.enabled=!n;
            if(hairFilter && hairLow)hairFilter.sharedMesh=n?hairDetail:hairLow;
        }
        /// 第一人稱：自己的頭只留影子
        public void Shadow(bool on) { var m = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; foreach (var r in new[] { smr, far, hair, beard }) if (r) r.shadowCastingMode = m; fpHide = on; }
        // Damped response in head space. The shader pins roots and evaluates both shadow and colour passes.
        static readonly int HairLag=Shader.PropertyToID("_HairLag");
        static readonly int HairFit=Shader.PropertyToID("_HairFit");
        static readonly int HairSpace=Shader.PropertyToID("_HairSpace");
        Rig skeleton;float backDepth;
        MaterialPropertyBlock fibres;
        Vector3 lastPos, lag, lagSpeed;
        float lastYaw, compliance;
        bool tracking;
        void FollowHair(float dt)
        {
            var pos=head.position; float yaw=head.eulerAngles.y;
            var delta=pos-lastPos;float turn=Mathf.DeltaAngle(lastYaw,yaw);
            lastPos=pos;lastYaw=yaw;
            if(!tracking || dt>.14f || delta.sqrMagnitude>.65f || Mathf.Abs(turn)>64)
            {
                tracking=true; lag=lagSpeed=Vector3.zero;
            }
            else
            {
                var v=head.InverseTransformDirection(delta)/Mathf.Max(.008f,dt);
                float spin=turn/Mathf.Max(.008f,dt);
                var target=new Vector3(spin*.000102f-v.x*.005f,-v.y*.002f,Mathf.Clamp(-v.z*.0035f,-.024f,.006f));
                target=Vector3.ClampMagnitude(target,.033f)*compliance;
                lag=Vector3.SmoothDamp(lag,target,ref lagSpeed,.115f,.45f,dt);
            }
            var bones=skeleton.t;
            Vector3 shoulder=(bones["armL"].position+bones["armR"].position)*.5f;
            Quaternion body=Quaternion.LookRotation(Vector3.Cross(bones["armR"].position-bones["armL"].position,skeleton.root.up),skeleton.root.up);
            if(Vector3.Dot(body*Vector3.forward,skeleton.root.forward)<0) body*=Quaternion.Euler(0,180,0);
            var anchor=Quaternion.Inverse(body)*(shoulder-pos)/Mathf.Max(.6f,head.lossyScale.y);
            fibres.SetVector(HairFit,new Vector4(anchor.x,anchor.y,anchor.z,backDepth));
            fibres.SetMatrix(HairSpace,Matrix4x4.Rotate(Quaternion.Inverse(head.rotation)*body));
            fibres.SetVector(HairLag,lag);hair.SetPropertyBlock(fibres);
        }
        void LateUpdate()
        {
            if (!G.Ready || !G.cam) return; var cp = G.cam.cam.transform.position; float d2 = (cp - head.position).sqrMagnitude, z = G.cam.cam.fieldOfView / 60f; int mode=G.hud.save.hairRange; float range=personal?16:mode==1?7:mode==2?4:mode==3?15:11;
            if(near)range+=.7f;
            bool n = d2 * z * z < range * range && !fpHide; Lod(n); if (!n) {
                if(tracking && hair){tracking=false;fibres.SetVector(HairFit,Vector4.zero);fibres.SetVector(HairLag,Vector4.zero);hair.SetPropertyBlock(fibres);}
                return;
            } if (d2 > 25 && (Time.frameCount + slot) % 2 == 0) return; float dt = Time.deltaTime * (d2 > 25 ? 2 : 1); if (dt <= 0) dt = .001f;
            if(fibres!=null && hair)FollowHair(dt);
            System.Array.Clear(goal, 0, N); float t = Time.time + seed; bool atk = false, dz = dead, run = false; if (anim != null) { atk = anim.atk >= 0; dz |= anim.dead > 0; if (anim.flinch > .55f) pain = Mathf.Max(pain, anim.flinch); run = anim.speed > 6; angry |= false; } bool fierce = angry || atk;
            pain = Mathf.MoveTowards(pain, 0, dt * 1.3f); cheer -= dt; talk -= dt;
            // 平時的細微變化：每個人不同步
            goal[BrowUp] = .10f * Mathf.Max(0, Mathf.Sin(t * .37f)); goal[Press] = .14f * Mathf.Max(0, Mathf.Sin(t * .23f + 2)); goal[Smile] = .08f * Mathf.Max(0, Mathf.Sin(t * .17f + 4)); goal[Squint] = G.sky.night < .3f ? .10f : 0;
            if (fierce) { goal[BrowDown] = .85f; goal[Squint] = .45f; goal[Grim] = .22f; goal[Press] = .1f; goal[Smile] = goal[BrowUp] = 0; }
            if (atk) { float a = anim.atk, sh = IK.S(.22f, .38f, a) * (1 - IK.S(.52f, .78f, a)); goal[Open] = .42f * sh; goal[Grim] = .28f + .5f * sh; goal[BrowDown] = 1; }
            if (run) { goal[Open] = Mathf.Max(goal[Open], .10f + .07f * Mathf.Sin(t * 6)); goal[Squint] = .25f; }
            if (cheer > 0) { goal[Smile] = .75f; goal[Squint] = .28f; goal[BrowUp] = .22f; }
            if (talk > 0) { talkT -= dt; if (talkT < 0) { talkT = Random.Range(.06f, .15f); talkK = Random.value < .16f ? 0 : Random.Range(.08f, .36f); goal[Pucker] = 0; } goal[Open] = talkK; goal[Pucker] = .30f * Mathf.Max(0, Mathf.Sin(t * 7.3f)); goal[Smile] = Mathf.Max(goal[Smile], .16f); goal[BrowUp] = .30f * Mathf.Max(0, Mathf.Sin(t * 1.7f)); goal[Press] = 0; }
            if (pain > .05f) { goal[Grim] = Mathf.Max(goal[Grim], .9f * pain); goal[Squint] = Mathf.Max(goal[Squint], pain); goal[BrowDown] = .7f * pain; goal[BrowSad] = .6f * pain; goal[Open] = Mathf.Max(goal[Open], .22f * pain); goal[Blink] = .45f * pain; }
            if (dz) { if(fibres!=null && hair)FollowHair(dt);
            System.Array.Clear(goal, 0, N); goal[Open] = .16f; goal[Blink] = .86f; goal[BrowSad] = .2f; } else if (sleep) { goal[Blink] = 1; }
            // Coordinate eyelids, eyebrows and lips through pauses and syllables.
            bool posing=personal&&G.hud.state==Hud.State.Gear;
            if(!dz && !sleep && !fierce && pain<.05f)
            {
                goal[Wide]=posing?.06f:.035f;
                if(posing){goal[Smile]=.18f+.035f*Mathf.Sin(t*1.08f);goal[Squint]=.025f;goal[Press]=.026f;}
                if(talk>0)
                {
                    float syllable=.5f+.5f*Mathf.Sin(t*15.6f+.9f*Mathf.Sin(t*6.1f));
                    float breath=.5f+.5f*Mathf.Sin(t*4.3f);
                    goal[Pucker]=.24f*syllable*(1-goal[Open]);
                    goal[Smile]=.16f+.12f*breath;
                    goal[BrowUp]=.31f*breath;
                    goal[Press]=.21f*(1-syllable);
                    goal[Open]*=.55f+.46f*syllable;
                    if(previousTalk<=0)blinkT=.16f;
                }
            }
            previousTalk=talk;
            // 眨眼
            blinkT -= dt; if (blinkT < 0) { blinkK = 0; blinkT = Random.value < .15f ? .28f : Random.Range(1.8f, 5.6f); } if (blinkK >= 0) { blinkK += dt / .17f; if (blinkK >= 1) blinkK = -1; else goal[Blink] = Mathf.Max(goal[Blink], Mathf.Sin(blinkK * Mathf.PI) * 1.05f); }
            // 視線：有對象就看著他，沒有就隨意看
            Vector3? tg = posing ? (Vector3?)cp : lookAt; if (tg == null && !fierce && G.player && head.root != G.player.rig?.root.root && (G.player.transform.position - head.position).sqrMagnitude < 30) tg = G.player.transform.position + Vector3.up * 1.6f; if (tg != null) { var l = head.InverseTransformPoint(tg.Value) - new Vector3(0, .14f, .07f); float ya = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, pa = Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg; if (l.z > 0 && Mathf.Abs(ya) < 58) { gx = Mathf.Clamp(ya / 24, -1.15f, 1.15f); gy = Mathf.Clamp(pa / 16, -1, 1); } else { gx *= .9f; gy *= .9f; } } else { gazeT -= dt; if (gazeT < 0) { gazeT = Random.Range(.5f, 2.6f); gx = Random.Range(-.45f, .45f); gy = Random.Range(-.25f, .20f); } }
            if(posing){gx=Mathf.Clamp(gx,-.48f,.48f);gy=Mathf.Clamp(gy,-.25f,.36f);}
            goal[LookX] = gx; goal[LookY] = gy; if (gy < 0) goal[Blink] = Mathf.Max(goal[Blink], -gy * .28f);
            for (int i = 0; i < N; i++) { float k = i == Blink ? 40 : i >= LookX ? 22 : i == Open ? 20 : 8; w[i] = Mathf.Lerp(w[i], goal[i], 1 - Mathf.Exp(-k * dt)); smr.SetBlendShapeWeight(i, w[i] * 100); if (beard && i < beard.sharedMesh.blendShapeCount) beard.SetBlendShapeWeight(i, w[i] * 100); }
        }
    }
}
