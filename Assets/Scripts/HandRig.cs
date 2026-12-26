using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 主角的手：每隻 15 個指節，會放鬆、握緊、張開，並有真人般的細微動作
    public class HandRig
    {
        static Vector3[,] C, G; // 張開與握緊時的關節位置 [手指 0-3 食指~小指、4 拇指, 節]
        public static void Load(byte[] d)
        {
            int o = 4; int nv = BitConverter.ToUInt16(d, o); o += 2; var w = new float[nv, 3]; Buffer.BlockCopy(d, o, w, 0, nv * 12); o += nv * 12; var b = new byte[nv, 3]; Buffer.BlockCopy(d, o, b, 0, nv * 3); o += nv * 3;
            Vector3[,] R() { var q = new Vector3[5, 4]; for (int f = 0; f < 5; f++) for (int j = 0; j < 4; j++) { q[f, j] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); o += 12; } return q; }
            C = R(); G = R(); for (int s = 0; s < 2; s++) { var m = BodyMesh.Hands[0, 0, s]; m.w = w; m.b = b; }
        }

        static readonly float[] ReinGrip = { .84f, .93f, .97f, 1f, .66f };
        static readonly float[] BowGrip = { .60f, .74f, .72f, .95f, .55f };
        readonly Transform[] bone = new Transform[16]; readonly Quaternion[] full = new Quaternion[16]; readonly float[] cur = new float[15], vel = new float[15]; float t, ripple = 4; readonly float seed; public readonly SkinnedMeshRenderer smr;
        public HandRig(Rig rig, Look k, int side, Material mat, Mesh mesh, Vector3 sc)
        {
            var hand = rig.t[side == 0 ? "handR" : "handL"]; seed = side * 7.3f; float mx = side == 0 ? 1 : -1; Vector3 M(Vector3 v) { return new Vector3(v.x * mx * sc.x, v.y * sc.y, v.z * sc.z); } bone[0] = new GameObject("palm").transform; bone[0].SetParent(hand, false); var bp = new Matrix4x4[16]; bp[0] = Matrix4x4.identity;
            for (int f = 0; f < 5; f++)
            {
                var prev = Quaternion.identity; for (int j = 0; j < 3; j++)
                {
                    int i = 1 + f * 3 + j; var c0 = M(C[f, j]); var tr = new GameObject("f" + f + j).transform; tr.SetParent(j == 0 ? bone[0] : bone[i - 1], false); tr.localPosition = j == 0 ? c0 : c0 - M(C[f, j - 1]); bone[i] = tr; bp[i] = Matrix4x4.Translate(-c0);
                    var q = Quaternion.FromToRotation(M(C[f, j + 1]) - c0, M(G[f, j + 1]) - M(G[f, j])); full[i] = Quaternion.Inverse(prev) * q; prev = q;
                }
            }
            var go = new GameObject("手指"); go.transform.SetParent(hand, false); smr = go.AddComponent<SkinnedMeshRenderer>(); mesh.bindposes = bp; smr.sharedMesh = mesh; smr.sharedMaterial = mat; smr.bones = bone; smr.rootBone = bone[0]; smr.localBounds = new Bounds(new Vector3(0, -.08f, 0), Vector3.one * .35f); smr.quality = SkinQuality.Bone4; rig.renderers.Add(smr); for (int f = 0; f < cur.Length; f++) cur[f] = .1f;
        }

        // 每節有自己的反應時間。掌指關節先帶動，中節、指尖依序跟上。
        void Bend(int index, float goal, float frequency, float dt)
        {
            // 臨界阻尼的解析解，低幀率不會因截短時間步長而拖慢手指。
            float error = cur[index] - goal;
            float slope = vel[index] + frequency * error;
            float decay = Mathf.Exp(-frequency * dt);
            cur[index] = goal + (error + slope * dt) * decay;
            vel[index] = (vel[index] - frequency * slope * dt) * decay;
        }

        static float Pulse(float phase, float a, float b, float c, float d)
            => HumanAnim.MJ(a,b,phase) - HumanAnim.MJ(c,d,phase);

        public void Tick(float dt, float grip, float busy, bool holding, float hook = 0,
            bool rein = false, float support = 0, float strokeTime = -1, float pressure = 0)
        {
            t += dt;
            bool inspect = strokeTime >= 0 && !rein && hook <= 0;
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                int order = thumb ? 1 : f;
                float noise = Mathf.PerlinNoise(t*.37f + f*3.1f + seed, f*1.7f) - .5f;
                float g = holding ? 1 + busy*.05f + noise*.02f
                    : grip + (thumb ? -.04f : f*.055f*(1-Mathf.Clamp01(grip))) + noise*.13f;
                if (rein) g = ReinGrip[f] + noise*.03f;
                if (hook > 0) g = Mathf.Lerp(g,BowGrip[f],hook);
                if (holding && !rein && !inspect && busy < .05f)
                {
                    float u = (t-ripple-order*.07f)/.42f;
                    if (u > 0 && u < 1) g -= Mathf.Sin(u*Mathf.PI)*(thumb ? .10f : .20f);
                }

                float fan = 0, tip = 0, thumbRoll = 0;
                if (inspect && holding)
                {
                    // 食指與拇指穩住劍柄，外側三指順著轉刃、托舉、回收依序換力。
                    float phase = strokeTime - order*.078f;
                    float lighten = Pulse(phase,1.64f,2.38f,2.53f,3.43f)
                        + Pulse(phase,4.46f,5.37f,5.55f,6.61f)
                        + Pulse(phase,7.36f,8.47f,8.92f,10.15f)
                        + Pulse(phase,12.53f,13.20f,13.34f,14.15f);
                    float give = pressure * lighten;
                    g -= give * (thumb ? .048f : .038f+.052f*f);
                    tip = -give * (thumb ? .013f : .014f+.009f*f);
                    thumbRoll = 4.8f*give;
                }
                else if (inspect && support > 0)
                {
                    float phase = strokeTime - .075f*order;
                    float touch = Pulse(phase,7.68f,8.37f,8.47f,9.65f);
                    float flick = Pulse(phase,8.74f,9.56f,9.59f,10.32f);
                    float relax = HumanAnim.MJ(10.13f,10.98f,strokeTime+.06f*order);
                    float open = thumb ? -.14f+.067f*touch+.14f*relax
                        : .012f+.014f*f+.047f*touch-.032f*flick+(.10f+.052f*f)*relax;
                    g = Mathf.Lerp(g,open,support);
                    tip = support*(.042f*touch-.02f*flick+.113f*relax);
                    fan = support*(3.3f+1.24f*flick-1.8f*relax);
                    thumbRoll = support*(-5.4f+3.7f*touch+7.4f*relax);
                }

                float speed = holding ? 12f : Mathf.Lerp(7.4f-.36f*f,12f,support);
                for (int j=0;j<3;j++)
                {
                    int at = 3*f+j;
                    float goal = g + tip*(j==0 ? -.32f : j==1 ? .68f : 1f);
                    if (goal < 0 && j>0) goal *= 1.1f;
                    Bend(at,goal,speed*(1-.145f*j),dt);
                    var curl = Quaternion.SlerpUnclamped(Quaternion.identity,full[1+at],cur[at]);
                    if (j==0 && thumb && thumbRoll!=0)
                        curl = Quaternion.AngleAxis(thumbRoll,Vector3.forward)*curl;
                    else if (j==0 && !thumb && fan!=0)
                        curl = Quaternion.AngleAxis((f-1.5f)*fan,Vector3.right)*curl;
                    bone[1+at].localRotation=curl;
                }
            }
            if (t>ripple+1.2f) ripple = t+4+Mathf.PerlinNoise(t,seed)*7;
        }
    }
}
