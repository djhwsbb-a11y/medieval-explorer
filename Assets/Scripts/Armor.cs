using System;
using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 盔甲與衣物的精細零件：鍛打甲片、頭盔、破布披肩。全部用身體的 T 字姿勢座標製作，再綁到骨架上
    public static partial class Models
    {
        /// 遠處的 NPC 用比較省的面數
        [ThreadStatic] static bool coarse;
        /// 參數曲面：有厚度、有磨亮的邊、可以開孔
        public static void Par(MB b, Func<float, float, Vector3> f, int nu, int nv, int layer, float thick = .004f, float us = 1, int edge = -1, Func<float, float, bool> hole = null, bool wrap = false, float v0 = -1, float v1 = -1)
        {
            if (coarse) { nu = Math.Max(Math.Min(nu, 4), (int)(nu * .58f)); nv = Math.Max(Math.Min(nv, 2), (int)(nv * .6f)); }
            int W = nu + 1, H = nv + 1; var p = new Vector3[W * H]; var n = new Vector3[W * H]; var c = new Vector3(); for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { p[j * W + i] = f(i / (float)nu, j / (float)nv); c += p[j * W + i]; } c *= 1f / p.Length; float s = 0;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
                {
                    int l = i > 0 ? i - 1 : wrap ? nu - 1 : 0, r = i < nu ? i + 1 : wrap ? 1 : nu; var du = p[j * W + r] - p[j * W + l]; var dv = p[Math.Min(nv, j + 1) * W + i] - p[Math.Max(0, j - 1) * W + i]; var q = Vector3.Cross(dv, du); float m = q.magnitude; n[j * W + i] = m > 1e-9f ? q / m : new Vector3(0, 1, 0); s += Vector3.Dot(n[j * W + i], (p[j * W + i] - c).normalized);
                }
            float sg = s < 0 ? -1 : 1; bool rev = s < 0; float lu = 0, lv = 0; int mj = nv / 2, mi = nu / 2; for (int i = 0; i < nu; i++) lu += (p[mj * W + i + 1] - p[mj * W + i]).magnitude; for (int j = 0; j < nv; j++) lv += (p[(j + 1) * W + mi] - p[j * W + mi]).magnitude; float sd = (p[0].x * 7.3f + p[0].y * 3.1f + p[0].z * 5.7f); sd -= (float)Math.Floor(sd);
            var t = b.tint; Color32 C(float k) { return new Color32((byte)Math.Min(255, t.r * k), (byte)Math.Min(255, t.g * k), (byte)Math.Min(255, t.b * k), b.sway); } Color32 out_ = C(1), in_ = C(.40f), ed = edge >= 0 ? new Color32((byte)(edge >> 16), (byte)(edge >> 8), (byte)edge, b.sway) : C(1.28f);
            int Add(Vector3 x, Vector3 nn, int i, int j, Color32 q) { b.v.Add(b.m.P(x)); b.n.Add(b.m.D(nn).normalized); float vv = v0 >= 0 ? v0 + (v1 - v0) * j / nv : j / (float)nv * lv * us + sd; b.uv.Add(new Vector4(i / (float)nu * lu * us + (v0 >= 0 ? sd : 0), vv, layer, b.emis)); b.c.Add(q); return b.v.Count - 1; }
            void Tr(int x, int y, int z, bool fl) { b.t.Add(x); b.t.Add(fl ? z : y); b.t.Add(fl ? y : z); if (b.solid) { b.solidT.Add(x); b.solidT.Add(fl ? z : y); b.solidT.Add(fl ? y : z); } }
            int o0 = b.v.Count; for (int k = 0; k < W * H; k++) Add(p[k], n[k] * sg, k % W, k / W, out_); int i0 = b.v.Count; for (int k = 0; k < W * H; k++) Add(p[k] - n[k] * (sg * thick), n[k] * -sg, k % W, k / W, in_);
            bool On(int i, int j) { if (i < 0 || i >= nu) { if (!wrap) return false; i = (i + nu) % nu; } if (j < 0 || j >= nv) return false; return hole == null || !hole((i + .5f) / nu, (j + .5f) / nv); }
            void Edge(int k0, int k1, bool fl) { var a = p[k0]; var d = p[k1]; var x = a - n[k0] * (sg * thick); var y = d - n[k1] * (sg * thick); var e = (d - a).normalized; var nn = Vector3.Cross(e, n[k0] * sg); if (fl) nn = nn * -1f; int q0 = Add(a, nn, k0 % W, k0 / W, ed), q1 = Add(d, nn, k1 % W, k1 / W, ed), q2 = Add(y, nn, k1 % W, k1 / W, ed), q3 = Add(x, nn, k0 % W, k0 / W, ed); Tr(q0, q1, q2, false); Tr(q0, q2, q3, false); Tr(q0, q1, q2, true); Tr(q0, q2, q3, true); }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                {
                    if (!On(i, j)) continue; int a = j * W + i, d = a + 1, e = a + W, g = e + 1; // Cross(dv,du) 朝外 → a,e,g / a,g,d
                    Tr(o0 + a, o0 + e, o0 + g, rev); Tr(o0 + a, o0 + g, o0 + d, rev); Tr(i0 + a, i0 + e, i0 + g, !rev); Tr(i0 + a, i0 + g, i0 + d, !rev);
                    if (!On(i, j - 1)) Edge(a, d, false); if (!On(i, j + 1)) Edge(e, g, true); if (!On(i - 1, j)) Edge(a, e, true); if (!On(i + 1, j)) Edge(d, g, false);
                }
        }
        static float Ds(float d) { return (float)Math.Sin(d * Math.PI / 180); }
        static float Dc(float d) { return (float)Math.Cos(d * Math.PI / 180); }
        static float Sx(float a, float b, float x) { return Skin.S(a, b, x); }
        static float Mx(float a, float b, float t) { return a + (b - a) * t; }
        static float Sq(float x) { return x * x; }
        /// 分段曲線
        static float Cv(float t, params float[] k) { int n = k.Length - 1; float x = Math.Max(0, Math.Min(.9999f, t)) * n; int i = (int)x; x -= i; x = x * x * (3 - 2 * x) * .5f + x * .5f; return k[i] + (k[i + 1] - k[i]) * x; }
        public static int Grim(int c, float sat, float val, float warm = 0) { float r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, l = r * .3f + g * .59f + b * .11f; int Q(float x, float w) { return (int)Math.Max(0, Math.Min(255, (l + (x - l) * sat) * val * w)); } return Q(r, 1 + warm) << 16 | Q(g, 1) << 8 | Q(b, 1 - warm); }
        /// 整套衣物壓成灰暗的中世紀染料色；皮膚與頭髮不動
        static Look Weathered(Look s)
        {
            var k = s.Clone(); int Cl(int c) { return c < 0 ? c : Grim(c, .46f, .74f, .03f); } k.top = Cl(k.top); k.pants = Grim(k.pants, .5f, .92f, .02f); k.boots = Grim(k.boots, .7f, 1.15f); k.tabard = Cl(k.tabard); k.cape = Cl(k.cape); k.fur = k.fur < 0 ? -1 : Grim(k.fur, .6f, .9f); k.shield = Cl(k.shield); k.shield2 = Grim(k.shield2, .5f, .68f); k.metal = Grim(k.metal, .6f, .70f);
            k.trim = Grim(k.trim, .52f, .58f, .02f); return k;
        }
        static BoneWeight One(int b) { return new BoneWeight { boneIndex0 = b, weight0 = 1 }; }
        static void Rivet(MB b, Vector3 p, float r) { b.Blob(p.x, p.y, p.z, r, r, r, 1, 0, 1, L.Metal); }
        static void Buckle(MB b, Vector3 p, float w, float h, float rz, int tint) { b.Tint(tint); b.Push(Mat.T(p) * Mat.RZ(rz)); b.Box(-w / 2, 0, 0, .006f, h, .010f, L.Metal); b.Box(w / 2, 0, 0, .006f, h, .010f, L.Metal); b.Box(0, h / 2, 0, w, .006f, .010f, L.Metal); b.Box(0, -h / 2, 0, w, .006f, .010f, L.Metal); b.Box(w * .1f, 0, .004f, w * .9f, .005f, .006f, L.Metal); b.Pop(); }

        /// 手臂截面（中心 y、z，半徑 y、z）
        static Vector4 ArmRing(Skin sk, int reg, float ax) { var m = sk.m; var q = m.pc ?? m.p; float y0 = 9, y1 = -9, z0 = 9, z1 = -9; for (int i = 0; i < q.Length; i++) { if (m.reg[i] != reg || Math.Abs(Math.Abs(q[i].x) - ax) > .020f) continue; y0 = Math.Min(y0, q[i].y); y1 = Math.Max(y1, q[i].y); z0 = Math.Min(z0, q[i].z); z1 = Math.Max(z1, q[i].z); } if (y0 > 5) return new Vector4(1.441f, -.045f, .05f, .05f); return new Vector4((y0 + y1) / 2, (z0 + z1) / 2, (y1 - y0) / 2 + sk.bulk, (z1 - z0) / 2 + sk.bulk); }
        static Vector4 LegRing(Skin sk, int s, float y) { var m = sk.m; var q = m.pc ?? m.p; float x0 = 9, x1 = -9, z0 = 9, z1 = -9; for (int i = 0; i < q.Length; i++) { if (Math.Abs(q[i].y - y) > .020f || q[i].x * s <= 0 || sk.Arm(i)) continue; x0 = Math.Min(x0, q[i].x); x1 = Math.Max(x1, q[i].x); z0 = Math.Min(z0, q[i].z); z1 = Math.Max(z1, q[i].z); } if (x0 > 5) return new Vector4(.089f * s, .02f, .05f, .05f); return new Vector4((x0 + x1) / 2, (z0 + z1) / 2, (x1 - x0) / 2 + sk.bulk, (z1 - z0) / 2 + sk.bulk); }

        /// 套在手臂上的一片甲：a0→a1 沿手臂往外；ph 是開口角度；fl 外張
        static void ArmPlate(Skin sk, int reg, int bone, float a0, float a1, float off, float fl, int tint, int layer = L.Metal, float span = 150, int nv = 3, int edge = -1, float mid = 90, float pinch = 0)
        {
            if(a0>=sk.Sh+.055f)span=180;
            fl=Mathf.Min(fl,.003f);pinch=0;
            int s = reg == 1 ? -1 : 1; var r0 = ArmRing(sk, reg, a0); var r1 = ArmRing(sk, reg, a1); var rm = ArmRing(sk, reg, (a0 + a1) / 2);
            sk.Free(b => { b.Tint(tint); Par(b, (u, v) => { float ph = mid + (u * 2 - 1) * span; float w = v * v * (3 - 2 * v); Vector4 r = v < .5f ? r0 + (rm - r0) * (v * 2) : rm + (r1 - rm) * (v * 2 - 1); float o = off + fl * w * w + pinch * (float)Math.Pow(Math.Max(0, Dc(ph - mid)), 14); return new Vector3(s * (a0 + (a1 - a0) * v), r.x + Ds(ph) * (r.z + o), r.y + Dc(ph) * (r.w + o)); }, span > 170 ? 20 : 16, nv, layer, .005f, 1, edge, null, span >= 180); }, p => One(bone));
        }
        static void LegPlate(Skin sk, int s, int bone, float y0, float y1, float off, float fl, int tint, int layer = L.Metal, float span = 180, int nv = 4, float keel = .006f, int edge = -1, float mid = 90)
        {
            span=180;keel=Mathf.Min(keel,.002f);fl=Mathf.Min(fl,.003f);
            var rr = new Vector4[nv + 1]; for (int i = 0; i <= nv; i++) rr[i] = LegRing(sk, s, y0 + (y1 - y0) * i / nv);
            sk.Free(b => { b.Tint(tint); Par(b, (u, v) => { float ph = mid + (u * 2 - 1) * span; var r = rr[(int)Math.Round(v * nv)]; float o = off + fl * v * v + keel * (float)Math.Pow(Math.Max(0, Ds(ph)), 10); return new Vector3(r.x + Dc(ph) * (r.z + o), y0 + (y1 - y0) * v, r.y + Ds(ph) * (r.w + o)); }, 18, nv, layer, .005f, 1, edge, null, span >= 180); }, p => One(bone));
        }

        // 手甲欄位優先於套裝。手指、掌面與前臂共用同一套材質和色調。
        static int HandArmor(Look k)
        {
            int slot = Wardrobe.At(k.parts,3);
            // 聖騎士與黑暗騎士的手甲在整套、混搭時都沿用鎖甲的霧面鍛鋼。
            if (slot==1 || slot==2 || k.full!=null) return 2;
            return k.armor;
        }

        static int HandSteel(Look k)
        {
            int slot = Wardrobe.At(k.parts,3);
            if (slot==2 || slot==0 && k.full=="c_darkknight") return 0x535965;
            if (slot==1 || slot==0 && k.full=="c_paladin") return 0xb0b4ba;
            return k.metal;
        }

        static void Gauntlet(Skin s, BodyMesh h, Look k, int lod)
        {
            int steel=HandSteel(k), shadow=Mix(steel,0x151b24,.47f);
            bool detail=lod==0;
            int surface=HandArmor(k)==2 ? L.Mail : L.Metal;
            // 全包內甲保持原網格蒙皮。掌側做薄，握柄與撫劍不額外墊高。
            s.paint=(i,t)=>{
                float finger=h.sock[i];
                float seam=finger<0 ? 0 : Skin.S(.14f,.035f,Math.Abs(finger-Mathf.Round(finger)));
                return Mix(t,0x101722,.38f*seam);
            };
            s.Shell(i=>1,i=>.00155f,surface,shadow,-1,-1,-1,0,false,.51f);
            s.paint=null;
            // 掌骨甲順著掌緣包到虎口、手腕。掌內平滑，不讓甲邊頂入握柄。
            s.Shell(i=>h.sock[i]>=0 ? -.004f : Math.Min(.027f-h.p[i].y,(h.blush[i]+.64f)*.013f),
                i=>.0027f+.0024f*Skin.S(-.65f,.47f,h.blush[i])
                    +.0013f*Skin.S(-.027f,.012f,h.p[i].y),
                surface,steel,-1,-1,-1,0,detail,.48f);
            // 指腹下層為深色鋼，三段外甲繞過指側，末節連到指尖，關節留窄縫。
            for (int j=0;j<3;j++)
            {
                int segment=j;
                s.Shell(i=>{
                    float code=h.sock[i];
                    if (code<0) return -.003f;
                    float f=code%4-segment;
                    float band=Math.Min(f-(segment==0 ? -.02f : .035f),segment==2 ? 1.1f-f : .968f-f);
                    float cover=segment==2 ? Skin.S(.58f,.95f,f) : 0;
                    return Math.Min((h.blush[i]+.66f+.46f*cover)*.009f,band*.022f);
                },i=>.00235f+(.00175f-.00027f*segment)*Skin.S(-.64f,.45f,h.blush[i]),
                    surface,segment==1 ? Mix(steel,shadow,.23f) : steel,-1,-1,-1,0,detail,.47f);
            }
        }

        static void Vambraces(Skin sk,Look look,int leather,int trim)
        {
            int armor=HandArmor(look);
            bool metal=armor==3, mail=armor==2;
            if(armor==0)return;
            var tris=sk.mb.t; var points=sk.mb.v;
            float start=sk.El+.046f;
            bool Old(int i){var p=points[i];return Mathf.Abs(p.x)>start && p.y>1.19f;}
            int write=0;
            for(int i=0;i<tris.Count;i+=3)
            {
                int a=tris[i],b=tris[i+1],c=tris[i+2];
                if(Old(a)||Old(b)||Old(c))continue;
                tris[write++]=a;tris[write++]=b;tris[write++]=c;
            }
            tris.RemoveRange(write,tris.Count-write);
            int shade=metal || mail ? HandSteel(look) : leather;
            int surface=metal ? L.Metal : mail ? L.Mail : L.Leather;
            for(int side=1;side<=2;side++)
            {
                int bone=side==1?Motion.ForeL:Motion.ForeR;
                int sign=side==1?-1:1;
                var a=sk.m.joint[bone]; var b=sk.m.joint[side==1?Motion.HandL:Motion.HandR];
                float size=Mathf.Clamp(1+sk.bulk*6,.91f,1.15f);
                float end=sk.Wr-(metal || mail ? .038f : .008f);
                void Tube(float x0,float x1,int tint,int layer,float delta,int samples)
                {
                    sk.Free(m=>{
                        m.Tint(tint);
                        Par(m,(u,v)=>{
                            float x=Mathf.Lerp(x0,x1,v);
                            float f=Mathf.InverseLerp(sk.El,sk.Wr,x);
                            var c=Vector3.Lerp(a,b,f);
                            float taper=Skin.S(.12f,1,f);
                            float y=(.052f-.023f*taper)*size+delta;
                            float z=(.050f-.015f*taper)*size+delta;
                            return new Vector3(sign*x,c.y+y*Ds(360*u),c.z+z*Dc(360*u));
                        },24,samples,layer,.0025f,mail ? 2.2f : 1,-1,null,true);
                    },q=>One(bone));
                }
                int inside=metal || mail ? Mix(shade,0x182330,.47f) : 0x493328;
                Tube(sk.El-.012f,sk.Wr+.010f,inside,surface,.0015f,10);
                Tube(sk.El+.016f,end,shade,surface,.008f,9);
                int rim=metal ? Mix(shade,trim,.28f) : Mix(shade,0,.31f);
                Tube(end-.010f,end-.004f,rim,metal?L.Etch:surface,.0094f,2);
                Tube(sk.El+.022f,sk.El+.032f,rim,metal?L.Etch:surface,.0094f,2);
                if (metal || mail)
                {
                    // 交疊腕甲逐段收窄，末端避開掌根旋轉中心。
                    Tube(end-.006f,sk.Wr-.017f,Mix(shade,inside,.27f),surface,.0064f,3);
                    Tube(sk.Wr-.022f,sk.Wr+.002f,shade,surface,.0049f,3);
                }
            }
        }

        /// 肩甲：弧形主片加往下疊的甲片
        static void Pauldron(Skin sk, int reg, int tint, int dark, int lames, float size = 1, bool crest = false, int etch = -1)
        {
            int s = reg == 1 ? -1 : 1, bone = reg == 1 ? Motion.ArmL : Motion.ArmR; float Sh = sk.Sh, cy = 1.441f, cz = -.045f; float R = .098f * size + sk.bulk;
            for (int i = lames - 1; i >= 0; i--) { float a = Sh + .040f + i * .030f; ArmPlate(sk, reg, bone, a, a + .046f, .026f - i * .0022f, .008f, i % 2 == 0 ? dark : tint, L.Metal, 138, 3); }
            sk.Free(b =>
            {
                b.Tint(tint); Par(b, (u, v) => { float ph = 90 + (u * 2 - 1) * Mx(112, 142, v); float t = v; float ax = Mx(Sh - .062f, Sh + .070f, t), r = R * Cv(t, .42f, .80f, .98f, 1.05f, 1.10f); float rd = .010f * (float)Math.Pow(Math.Max(0, Ds(ph)), 18) * (1 - t * .4f); return new Vector3(s * ax, cy + .004f + Ds(ph) * (r * 1.02f + rd), cz + Dc(ph) * r * 1.02f); }, 22, 8, L.Metal, .006f);
                if (etch >= 0) { b.Tint(etch); Par(b, (u, v) => { float ph = 90 + (u * 2 - 1) * 140; float ax = Mx(Sh + .046f, Sh + .074f, v), r = R * Mx(1.085f, 1.135f, v); return new Vector3(s * ax, cy + .004f + Ds(ph) * r * 1.02f, cz + Dc(ph) * r * 1.02f); }, 22, 2, L.Etch, .006f, 4); }
                b.Tint(dark); for (int i = 0; i < 5; i++) { float ph = 90 + (i - 2) * 38; Rivet(b, new Vector3(s * (Sh + .036f), cy + .004f + Ds(ph) * R * 1.055f, cz + Dc(ph) * R * 1.055f), .0058f); }
            }, p => One(bone));
        }
        /// 肘甲：圓片加外側的扇形翼
        static void Couter(Skin sk, int reg, int tint, int dark, float w = 1)
        {
            int s = reg == 1 ? -1 : 1, bone = reg == 1 ? Motion.ForeL : Motion.ForeR; float El = sk.El; var r = ArmRing(sk, reg, El);
            sk.Free(b =>
            {
                b.Tint(tint); Par(b, (u, v) => { float ph = 180 + (u * 2 - 1) * 105, q = v * 2 - 1, h = (float)Math.Sqrt(Math.Max(0, 1 - q * q * .82f)); return new Vector3(s * (El + q * .058f), r.x + Ds(ph) * (r.z * .72f + .036f * h), r.y + Dc(ph) * (r.w * .72f + .042f * h)); }, 16, 8, L.Metal, .005f);
                b.Tint(dark); Rivet(b, new Vector3(s * El, r.x + r.z * .2f, r.y - r.w - .024f), .008f);
            }, p => One(bone));
        }
        static void Poleyn(Skin sk, int s, int tint, int dark)
        {
            int bone = s < 0 ? Motion.ShinL : Motion.ShinR; float y = sk.m.joint[bone].y; var r = LegRing(sk, s, y + .01f); int lg = s < 0 ? Motion.LegL : Motion.LegR;
            LegPlate(sk, s, lg, y + .105f, y + .055f, .022f, .004f, dark, L.Metal, 100, 2, .004f); LegPlate(sk, s, bone, y - .050f, y - .105f, .020f, .004f, dark, L.Metal, 100, 2, .004f);
            sk.Free(b =>
            {
                b.Tint(tint); Par(b, (u, v) => { float ph = 90 + (u * 2 - 1) * 112, q = v * 2 - 1, h = (float)Math.Sqrt(Math.Max(0, 1 - q * q * .8f)); float k = .010f * (float)Math.Pow(Math.Max(0, Ds(ph)), 12); return new Vector3(r.x + Dc(ph) * (r.z * .86f + .030f * h), y + .008f + q * .062f, r.y + Ds(ph) * (r.w * .86f + .034f * h + k)); }, 18, 8, L.Metal, .005f);
            }, p => One(bone));
        }
        /// 鐵靴：從腳背一片疊一片到尖尖的鞋頭
        static void Sabaton(Skin sk, int s, int tint, int dark)
        {
            int bf = s < 0 ? Motion.FootL : Motion.FootR, bt = s < 0 ? Motion.ToeL : Motion.ToeR; var m = sk.m; float zt = m.joint[bt].z; float mx = 0, x0 = 9, x1 = -9; for (int i = 0; i < m.p.Length; i++) if (m.p[i].y < .07f && m.p[i].x * s > 0) { mx = Math.Max(mx, m.p[i].z); if (Math.Abs(m.p[i].z - zt) < .03f) { x0 = Math.Min(x0, m.p[i].x); x1 = Math.Max(x1, m.p[i].x); } } float cx = (x0 + x1) / 2, hw = (x1 - x0) / 2 + .012f, L0 = mx - (-.02f);
            float Hf(float z) { return Cv((z + .02f) / (mx + .035f + .02f), .118f, .098f, .076f, .058f, .044f, .026f); } float Wf(float z) { return hw * Cv((z + .02f) / (mx + .035f + .02f), .78f, .84f, .95f, 1.0f, .86f, .30f); }
            const int N = 6; for (int i = N; i >= 0; i--) { float z0 = -.030f + (mx + .035f + .02f) * i / (N + 1f), z1 = z0 + (mx + .035f) / (N + 1f) + .016f; int j = i; int bone = (z0 + z1) / 2 > zt - .01f ? bt : bf; sk.Free(b => { b.Tint(j % 2 == 0 ? tint : dark); Par(b, (u, v) => { float ph = u * 180, z = Math.Min(mx + .034f, Mx(z0, z1, v)); float o = .007f * v; return new Vector3(cx + Dc(ph) * (Wf(z) + o * .6f), .004f + (float)Math.Pow(Ds(ph), .62) * (Hf(z) + o), z); }, 12, 2, L.Metal, .004f); }, p => One(bone)); }
            sk.Free(b => { b.Tint(dark); Par(b, (u, v) => { float ph = 90 + (u * 2 - 1) * 150; return new Vector3(cx * .94f - Dc(ph) * .055f, Mx(.012f, .135f, v), -.018f - Ds(ph) * (.066f - .008f * v)); }, 12, 3, L.Metal, .004f); }, p => One(bf));
        }
        /// 胸甲與背甲：鼓起的胸膛、中央稜線、收腰，腋下留給裡層
        static void Cuirass(Skin sk, int tint, int dark, int etch, float drop = 0)
        {
            const int NV = 12; float y0 = 1.085f + drop, y1 = 1.475f; var rg = new Vector3[NV + 1]; float wmax = sk.Trunk(1.27f).x; for (int i = 0; i <= NV; i++) { float y = Mx(y0, y1, i / (float)NV); rg[i] = sk.Trunk(y, .026f); rg[i].x = Math.Min(rg[i].x, wmax + .004f); }
            for (int t = 0; t < 2; t++) for (int i = 1; i < NV; i++) rg[i] = rg[i] * .5f + (rg[i - 1] + rg[i + 1]) * .25f;
            float Pw(float x) { return Math.Sign(x) * (float)Math.Pow(Math.Abs(x), .80); }
            Vector3 P(float th, float v, int dir, float o) { float y = Mx(y0, y1, v); var r = rg[(int)Math.Round(v * NV)]; float a = r.x + .021f, mid = -.030f, d = dir > 0 ? r.y - mid + .019f : mid - r.z + .019f; float bulge = dir > 0 ? .024f * Cv(v, .15f, .55f, 1.0f, .95f, .55f, .1f) : .006f; float kl = dir > 0 ? .014f * (float)Math.Pow(Math.Max(0, Dc(th)), 24) * Cv(v, .9f, 1, .8f, .5f, .1f) : 0; return new Vector3(Pw(Ds(th)) * (a + o), y, mid + dir * Pw(Dc(th)) * (d + bulge + kl + o)); }
            float Lim(float v) { return Cv(v, 92, 92, 92, 88, 70, 52, 44, 40); }
            sk.Free(b =>
            {
                for (int d = -1; d <= 1; d += 2) { int q = d; b.Tint(tint); Par(b, (u, v) => P((u * 2 - 1) * Lim(v), v, q, 0), 26, NV, L.Metal, .006f); }
                b.Tint(etch); Par(b, (u, v) => { float t = (u * 2 - 1), vv = 1 - .001f; var c = P(t * Lim(vv), vv, 1, .004f + .006f * v); c.y += -.030f + .034f * v - .012f * (1 - t * t); return c; }, 20, 2, L.Etch, .006f, 4);
                b.Tint(dark); for (int s = -1; s <= 1; s += 2) { for (int i = 0; i < 3; i++) Rivet(b, P(s * 86, .06f + i * .12f, 1, .003f), .0058f); }
                b.Tint(Grim(0x4a3222, .8f, .9f)); for (int s = -1; s <= 1; s += 2) { var a = P(s * 34, .985f, 1, .004f); var e = P(s * 34, .985f, -1, .004f); b.Loft(new[] { a, new Vector3(a.x * 1.06f, a.y + .034f, a.z * .45f + e.z * .1f), new Vector3(e.x * 1.06f, a.y + .036f, e.z * .55f), e }, F(.034f, .036f, .036f, .034f), F(.012f, .012f, .012f, .012f), L.Leather, 6); Buckle(b, a + new Vector3(0, -.010f, .012f), .040f, .030f, 90, dark); }
            }, p => One(Motion.Torso));
        }
        /// 腰部疊甲與垂在大腿前的腿裙甲
        static void Fauld(Skin sk, int tint, int dark, bool tassets, float w = 1)
        {
            for (int j = 0; j < 4; j++) { float yt = 1.120f - j * .040f, yb = yt - .056f; var a = sk.Ring(yt); var c = sk.Ring(yb); int q = j; sk.Free(b => { b.Tint(q % 2 == 0 ? dark : tint); Par(b, (u, v) => { float th = u * 360, x = Math.Max(a.x, Mx(a.x, c.x, v)) / 2 + .018f + .009f * v + q * .002f, z = Math.Max(a.y, Mx(a.y, c.y, v)) / 2 + .020f + .009f * v + q * .002f; return new Vector3(Ds(th) * x, Mx(yt, yb, v), Mx(a.z, c.z, v) + Dc(th) * z); }, 28, 2, L.Metal, .005f, 1, -1, null, true); }, p => One(q < 1 ? Motion.Belly : Motion.Hips)); }
            if (!tassets) return; var r0 = sk.Ring(.93f); var r1 = sk.Ring(.78f); r1.x = Math.Max(r0.x, r1.x); r1.y = Math.Max(r0.y, r1.y);
            sk.Free(b => { for (int s = -1; s <= 1; s += 2) for (int j = 2; j >= 0; j--) { b.Tint(j % 2 == 0 ? tint : dark); float ya = .965f - j * .075f, yb = ya - .098f; int q = s; float jj = j; Par(b, (u, v) => { float y = Mx(ya, yb, v), t = Sx(.95f, .74f, y); float th = 34 + (u * 2 - 1) * Mx(27, 21, t); float x = Mx(r0.x, r1.x, t) / 2 + .040f + .010f * v + .030f * t, z = Mx(r0.y, r1.y, t) / 2 + .042f + .010f * v + .036f * t; float pt = jj == 2 ? .028f * Dc((u * 2 - 1) * 90) * v : 0; return new Vector3(q * Ds(th) * x, y - pt, r0.z + Dc(th) * z); }, 10, 3, L.Metal, .005f); } }, Skin.Skirt);
        }
        /// 頸甲
        static void Gorget(Skin sk, int tint, int dark)
        {
            sk.Free(b => { b.Tint(tint); Par(b, (u, v) => { float th = u * 360, r = Cv(v, .150f, .112f, .092f, .086f); return new Vector3(Ds(th) * r, Mx(1.462f, 1.560f, v) - .018f * Dc(th) * (1 - v), -.022f + Dc(th) * r * Mx(.86f, 1.0f, v)); }, 24, 5, L.Metal, .005f, 1, -1, null, true); b.Tint(dark); Par(b, (u, v) => { float th = u * 360, r = .090f + .008f * v; return new Vector3(Ds(th) * r, 1.548f + .022f * v, -.022f + Dc(th) * r); }, 24, 1, L.Etch, .005f, 4, -1, null, true); }, p => One(Motion.Torso));
        }

        static Func<Vector3, BoneWeight> NearW(Skin sk) { var m = sk.m; var q = m.pc ?? m.p; return p => { int bi = 0; float bd = 1e9f; for (int i = 0; i < q.Length; i++) { if (q[i].y < 1.0f || m.reg[i] == 5) continue; float d = (q[i] - p).sqrMagnitude; if (d < bd) { bd = d; bi = i; } } return new BoneWeight { boneIndex0 = m.b[bi, 0], weight0 = m.w[bi, 0], boneIndex1 = m.b[bi, 1], weight1 = m.w[bi, 1], boneIndex2 = m.b[bi, 2], weight2 = m.w[bi, 2] }; }; }
        /// 披肩：厚布一圈圈堆在脖子與肩膀上，下緣撕裂
        static void Mantle(Skin sk, int tint, float lay, float size, bool torn, int seed, int trim, bool open, int cl = L.Cloth)
        {
            var m = sk.m; var q = m.pc ?? m.p; float bo = sk.bulk; const int A = 40; const int R = 11; var g = new Vector3[(A + 1) * (R + 1)];
            // 由身體外形往外找肩線：每個方向從脖子往外走，貼著肩膀落下
            float Top(float x, float z) { float t = -1, w = 0; for (int i = 0; i < q.Length; i++) { if (m.reg[i] == 5 || q[i].y < 1.18f || m.n[i].y < -.2f) continue; float d = Sq(q[i].x - x) + Sq(q[i].z - z); if (d > .0016f) continue; float k = 1 - d / .0016f; if (q[i].y > t - .02f) { t = Math.Max(t, q[i].y); } w += k; } return t; }
            for (int i = 0; i <= A; i++)
            {
                float th = open ? Mx(24, 336, i / (float)A) : i * 360f / A, sx = Ds(th), cz = Dc(th); float y = 1.545f; float L_ = (.215f + .075f * Math.Abs(sx) + (cz < 0 ? .03f : 0)) * size; for (int j = 0; j <= R; j++)
                {
                    float t = j / (float)R; float rx = Mx(.074f, .235f * size, t), rz = Mx(.078f, .158f * size, t); float x = sx * rx, z = -.022f + cz * rz + (cz > 0 ? .012f * t : 0); float h = Top(x, z); if (h < 0 || h > 1.56f) h = y - .030f - .030f * t; h = Math.Min(h, y + .004f); if (j > 0) h = Math.Max(h, y - .062f); y = j == 0 ? 1.548f : h;
                    float fold = (float)(Math.Sin(th * .0524 * 1.0 + t * 9 + seed) * .5 + Math.Sin(th * .1222 - t * 13 + seed * 2) * .35 + Math.Sin(th * .2269 + t * 6) * .25); float up = .012f + lay + .010f * fold * (1 - .3f * t) + .020f * (float)Math.Exp(-Sq(t / .20f)) + .010f * (float)Math.Pow(Math.Max(0, Math.Sin(t * 16 + sx * 1.2f + cz * .8f)), 3) * (1 - t);
                    g[j * (A + 1) + i] = new Vector3(x + sx * (up * .55f + lay * .6f + bo), y + up, z + cz * (up * .55f + lay * .6f + bo));
                }
            }
            for (int pass = 0; pass < 2; pass++) { var c = (Vector3[])g.Clone(); for (int j = 1; j <= R; j++) for (int i = 0; i <= A; i++) { int l = open ? Math.Max(0, i - 1) : (i + A - 1) % A, r = open ? Math.Min(A, i + 1) : (i + 1) % A; g[j * (A + 1) + i] = c[j * (A + 1) + i] * .5f + (c[j * (A + 1) + l] + c[j * (A + 1) + r]) * .17f + (c[(j - 1) * (A + 1) + i] + c[Math.Min(R, j + 1) * (A + 1) + i]) * .08f; } }
            Vector3 G(float u, float v) { return g[(int)Math.Round(v * R) * (A + 1) + (int)Math.Round(u * A)]; } var wf = NearW(sk);
            float An(float u) { return open ? Mx(24, 336, u) : u * 360; }
            sk.Free(b =>
            {
                b.Tint(tint); Par(b, G, A, R, cl, .010f, 1, Mix(tint, 0, .25f), null, !open); Vector3 E(float u) { return G(u, 1); }
                if (torn) for (int k = 0; k < 2; k++) { int kk = k; float ln = .135f * (1 - k * .28f) * size; b.Tint(k == 0 ? tint : Mix(tint, 0, .22f)); Par(b, (u, v) => { var e = E(u); float th = An(u), f = .008f * (float)Math.Sin(th * .21 + kk * 2 + seed) * v, o = (kk == 0 ? .004f : -.004f) + .012f * v + f; return new Vector3(e.x + Ds(th) * o, e.y + .006f - ln * v * (1 + .12f * (float)Math.Sin(th * .087 + seed)), e.z + Dc(th) * o); }, A, 3, L.Rag, .003f, 1, -1, null, !open, .98f, .08f); }
                else { b.Tint(trim >= 0 ? trim : tint); Par(b, (u, v) => { var e = E(u); float th = An(u); return new Vector3(e.x + Ds(th) * (.003f + .004f * v), e.y + .008f - .030f * v, e.z + Dc(th) * (.003f + .004f * v)); }, A, 1, cl, .012f, 1, -1, null, !open); }
            }, wf);
        }
        /// 破布條下襬
        static void Tatters(Skin sk, int tint, float y0, float y1, float add, float a0, float a1, int seed, float flare, int layer = L.Rag, int nu = 14)
        {
            var r0 = sk.Ring(y0); var rr = new Vector3[6]; float mw = 0, md = 0; for (int i = 0; i < 6; i++) { var r = sk.Ring(Mx(y0, y1, i / 5f)); mw = Math.Max(mw, r.x); md = Math.Max(md, r.y); rr[i] = new Vector3(mw / 2 + add + flare * (i / 5f), md / 2 + add + flare * 1.1f * (i / 5f), r.z); }
            sk.Free(b => { b.Tint(tint); Par(b, (u, v) => { float th = Mx(a0, a1, u); var r = rr[(int)Math.Round(v * 5)]; float f = .013f * v * (float)Math.Sin(th * .16 + seed) + .007f * v * (float)Math.Sin(th * .41 + seed * 2); return new Vector3(Ds(th) * (r.x + f), Mx(y0, y1, v), r.z + Dc(th) * (r.y + f)); }, nu, 5, layer, .004f, 1, -1, null, false, layer == L.Rag ? .97f : -1, layer == L.Rag ? .04f : -1); }, Skin.Skirt);
        }

        // ================= 頭盔（真實頭部尺寸：耳寬 .094、鼻尖 .116、後腦 -.109、頭頂 .242） =================
        /// 鎖甲頭套：可留臉
        static void Coif(MB b, int metal, bool face, float low = -.085f)
        {
            b.Tint(metal); Par(b, (u, v) => { float th = u * 360, y = Mx(low, .236f, v); float rx = Cv(v, .165f, .120f, .104f, .106f, .110f, .106f, .092f, .030f), zf = Cv(v, .100f, .090f, .112f, .124f, .122f, .112f, .088f, .030f), zb = Cv(v, .140f, .112f, .108f, .116f, .124f, .120f, .100f, .034f); float z = Dc(th) > 0 ? zf : zb; return new Vector3(Ds(th) * rx, y, Dc(th) * z); }, 28, 18, L.Mail, .004f, 2.2f, -1, face ? (u, v) => { float th = Math.Abs((u + .5f) % 1f - .5f) * 360, y = Mx(low, .236f, v); return Sq(th / 44) + Sq((y - .092f) / .078f) < 1; } : (Func<float, float, bool>)null, true);
        }
        static void Skull(MB b, int tint, float yb, float grow, float comb, float point, int layer = L.Metal, Func<float, float> low = null)
        {
            b.Tint(tint); Par(b, (u, v) => { float th = u * 360, y0 = low != null ? low(th) : yb; float a = v * 90; float h = .262f + point + grow - .128f; float y = v < .3f ? Mx(y0, .128f, v / .3f) : .128f + h * Ds((v - .3f) / .7f * 90); float k = v < .3f ? 1 : (float)Math.Pow(Math.Max(0, Dc((v - .3f) / .7f * 90)), point > .03f ? .92 : .72); float cb = comb * (float)Math.Exp(-Sq(Ds(th) * 9)) * (v < .3f ? .5f : 1) * (k > .05f ? 1 : .6f); float z = Dc(th) > 0 ? .124f : .124f; return new Vector3(Ds(th) * (.111f + grow) * k, y + cb * (1 - k), Dc(th) * (z + grow) * k + (k > .05f ? Math.Sign(Dc(th)) * cb * k : 0) + .002f); }, 40, 14, layer, .005f, 1, -1, null, true);
        }
        static void Band(MB b, int tint, float y, float h, float g, int layer = L.Etch, float a0 = -180, float a1 = 180) { b.Tint(tint); Par(b, (u, v) => { float th = Mx(a0, a1, u); return new Vector3(Ds(th) * (.111f + g), y + h * v, Dc(th) * (.124f + g) + .002f); }, 36, 1, layer, .006f, 4, -1, null, a1 - a0 > 359); }
        /// 流浪騎士：長尾盔、下巴護甲，外面纏著破布
        static void WandererHelm(MB b, Look k)
        {
            int m = k.metal, md = Mix(m, 0x15161a, .35f), cl = k.cape >= 0 ? k.cape : 0x4a4640; Coif(b, Mix(m, 0x101010, .2f), false);
            float Low(float th) { float a = Math.Abs(th > 180 ? th - 360 : th); return Cv(a / 180, .112f, .110f, .086f, .052f, .028f, .016f); }
            b.Tint(m); Par(b, (u, v) => { float th = u * 360; float a = Math.Abs(th > 180 ? th - 360 : th); float y0 = Low(th); float w = Math.Min(1, v / .42f), t = Math.Max(0, (v - .42f) / .58f); float fl = Sx(110, 180, a) * .040f * Sq(1 - w); float y = v < .42f ? Mx(y0, .150f, w) : .150f + .122f * Ds(t * 90); float c = (float)Math.Pow(Math.Max(0, Dc(t * 90)), .78); float cb = .010f * (float)Math.Exp(-Sq(Ds(th) * 8)); float br = .012f * Sx(75, 20, a) * (float)Math.Exp(-Sq((v - .20f) / .10f)); return new Vector3(Ds(th) * (.114f + fl * .4f) * c, y + cb * (1 - c), Dc(th) * (.128f + fl + cb + br) * c + .002f); }, 44, 18, L.Metal, .006f, 1, -1, (u, v) => { float th = Math.Abs((u + .5f) % 1f - .5f) * 360; return th > 9 && th < 62 && v > .11f && v < .225f; }, true);
            b.Tint(0x050506); Par(b, (u, v) => { float th = (u * 2 - 1) * 66; return new Vector3(Ds(th) * .104f, Mx(.095f, .165f, v), Dc(th) * .117f); }, 14, 1, L.Flat, .002f);
            b.Tint(md); Par(b, (u, v) => { float th = (u * 2 - 1) * 118; float kl = .026f * (float)Math.Exp(-Sq(Ds(th) * 3.2f)); float f = Cv(v, .034f, .012f, .006f, .004f); return new Vector3(Ds(th) * (.110f + f), Mx(-.052f, .108f, v) - .016f * Dc(th) * (1 - v), Dc(th) * (.118f + f + kl * Cv(v, .4f, 1, .9f, .35f)) + .002f); }, 30, 9, L.Metal, .005f, 1, -1, (u, v) => { float th = (u * 2 - 1) * 118; float a = Math.Abs(th); return v > .52f && v < .80f && a > 14 && a < 50 && ((int)(a / 7.87f)) % 2 == 0; });
            b.Tint(m); for (int s = -1; s <= 1; s += 2) { b.Blob(s * .121f, .118f, -.004f, .010f, .016f, .016f, 1, 0, 1, L.Metal); }
            // 纏布：斜斜繞三圈，後面垂下兩條
            float Rs(float y) { float q = Math.Max(0, Math.Min(.97f, (y - .150f) / .122f)); return (float)Math.Pow(Math.Sqrt(1 - q * q), .78); }
            for (int j = 0; j < 4; j++) { float yj = .170f + j * .020f, til = (j % 2 == 0 ? 1 : -1) * (.010f + j * .002f); int q = j; b.Tint(Mix(cl, j % 2 == 0 ? 0xffffff : 0x000000, .07f)); Par(b, (u, v) => { float th = u * 360, w = (v - .5f); float n = .0035f * (float)Math.Sin(th * .14 + q * 2) + .0025f * (float)Math.Sin(th * .37 + q); float y = yj + w * .040f + til * Ds(th + q * 70) + n, r = Rs(y), o = .002f + .011f * Dc(w * 170) + n; return new Vector3(Ds(th) * (.114f * r + o), y, Dc(th) * (.129f * r + o + .004f) + .002f); }, 32, 5, L.Cloth, .004f, 1, -1, null, true); }
            b.sway = 3; for (int j = 0; j < 2; j++) { int q = j; b.Tint(Mix(cl, 0, .12f * j)); Par(b, (u, v) => new Vector3(-.052f + q * .046f + (u - .5f) * Mx(.040f, .070f, v) + .018f * v * (q == 0 ? -1 : 1), .186f - (.27f - q * .07f) * v, -.134f - .030f * Ds(v * 150) - .010f * (float)Math.Sin(u * 5 + q)), 5, 8, L.Rag, .003f, 1, -1, null, false, .95f, .10f); } b.sway = 0;
        }
        /// 王國騎士：有尖嘴面甲的全罩盔
        static void Armet(MB b, Look k, bool dark)
        {
            int m = k.metal, md = Mix(m, 0x15161a, .32f); Skull(b, m, -.020f, 0, dark ? .016f : .010f, dark ? .034f : .006f, L.Metal, th => { float a = Math.Abs(th > 180 ? th - 360 : th); return Cv(a / 180, .150f, .138f, .030f, -.030f, -.036f, -.036f); });
            b.Tint(0x050506); Par(b, (u, v) => { float th = (u * 2 - 1) * 74; return new Vector3(Ds(th) * .103f, Mx(.02f, .165f, v), Dc(th) * .117f); }, 14, 2, L.Flat, .002f);
            // 面甲：眼縫、稜線、呼吸孔
            float sn = dark ? .072f : .052f; b.Tint(dark ? m : Mix(m, 0xffffff, .05f)); Par(b, (u, v) => { float th = (u * 2 - 1) * 92, y = Mx(-.012f, .186f, v); float nose = sn * (float)Math.Exp(-Sq(Ds(th) * 2.5f)) * Cv(v, .10f, .62f, 1, .74f, .30f, .06f); float lip = .010f * (float)Math.Exp(-Sq((v - .735f) / .05f)); return new Vector3(Ds(th) * (.1165f + lip), y - .010f * Dc(th) * (1 - v), Dc(th) * (.130f + nose + lip) + .002f); }, 46, 24, L.Metal, .005f, 1, -1, (u, v) => { float th = (u * 2 - 1) * 92, a = Math.Abs(th); if (a > 6 && a < 60 && v > .66f && v < .705f) return true; return v > .26f && v < .55f && a > 12 && a < 46 && ((int)((a + v * 14) / 4f)) % 3 == 0; });
            Band(b, k.trim, -.030f, .022f, .003f, L.Etch, 76, 284); for (int s = -1; s <= 1; s += 2) { b.Tint(md); b.Push(Mat.T(s * .120f, .150f, .004f) * Mat.RZ(-90 * s)); b.Cyl(0, 0, 0, .020f, .016f, .010f, 10, L.Metal, L.Metal); b.Pop(); }
            b.Tint(md); Par(b, (u, v) => { float th = u * 360, r = Cv(v, .150f, .118f, .108f); return new Vector3(Ds(th) * r, Mx(-.082f, -.018f, v) - .018f * Dc(th) * (1 - v), Dc(th) * (r + .010f)); }, 26, 3, L.Metal, .005f, 1, -1, null, true);
            if (dark) { for (int i = 0; i < 9; i++) { float th = (i - 4) * 30; float h = .070f - Math.Abs(i - 4) * .009f; b.Tint(m); b.Loft(P(Ds(th) * .117f, .182f, Dc(th) * .130f, Ds(th) * .124f, .182f + h * .6f, Dc(th) * .138f, Ds(th) * .120f, .182f + h * 1.35f, Dc(th) * .132f), F(.026f, .016f, .002f), F(.010f, .007f, .002f), L.Metal, 5); } Band(b, k.trim, .172f, .020f, .008f); }
            else { b.Tint(md); b.Loft(P(0, .262f, -.050f, 0, .292f, -.066f), F(.020f, .014f), F(.020f, .014f), L.Metal, 7); b.sway = 5; int pc = k.cape >= 0 ? k.cape : 0x5a2a2c; for (int i = 0; i < 7; i++) { b.Tint(Mix(pc, i % 2 == 0 ? 0x000000 : 0xffffff, .10f)); float x = (i - 3) * .006f; b.Loft(P(x, .284f, -.064f, x * 1.6f, .350f - i % 3 * .012f, -.100f - i * .004f, x * 2.2f, .318f - i % 3 * .02f, -.190f - i % 2 * .02f, x * 2.6f, .200f - i % 3 * .03f, -.232f - i % 2 * .02f, x * 2.6f, .090f + i % 4 * .02f, -.226f), F(.014f, .030f, .034f, .026f, .004f), F(.014f, .026f, .026f, .020f, .004f), L.Fur, 5); } b.sway = 0; }
        }
        /// 聖殿騎士：平頂大盔
        static void GreatHelm(MB b, Look k)
        {
            int m = k.metal, md = Mix(m, 0x15161a, .32f); Coif(b, md, false); float Rx(float y) { return Cv((y + .03f) / .285f, .122f, .124f, .123f, .118f, .108f); } float Rz(float y) { return Cv((y + .03f) / .285f, .140f, .143f, .140f, .132f, .120f); }
            b.Tint(0x050506); Par(b, (u, v) => { float th = (u * 2 - 1) * 70; return new Vector3(Ds(th) * .108f, Mx(.0f, .17f, v), Dc(th) * .122f); }, 12, 1, L.Flat, .002f);
            b.Tint(m); Par(b, (u, v) => { float th = u * 360, y = Mx(-.030f, .130f, v); float kl = .014f * (float)Math.Exp(-Sq(Ds(th) * 5)) * (Dc(th) > 0 ? 1 : 0); return new Vector3(Ds(th) * Rx(y), y - .022f * Math.Max(0, Dc(th)) * (1 - v), Dc(th) * (Rz(y) + kl) + .004f); }, 44, 12, L.Metal, .006f, 1, -1, (u, v) => { float th = Math.Abs((u + .5f) % 1f - .5f) * 360; float y = Mx(-.030f, .130f, v); return (u < .25f || u > .80f) && y > .010f && y < .075f && th > 13 && th < 46 && ((int)(th / 8.18f) + (int)(v * 12)) % 2 == 0; }, true);
            b.Tint(md); Par(b, (u, v) => { float th = u * 360, y = Mx(.146f, .252f, v); float kl = .014f * (float)Math.Exp(-Sq(Ds(th) * 5)) * (Dc(th) > 0 ? 1 : 0); return new Vector3(Ds(th) * (Rx(y) + .004f), y, Dc(th) * (Rz(y) + .004f + kl) + .004f); }, 44, 5, L.Metal, .006f, 1, -1, null, true); // 上半
            Par(b, (u, v) => { float th = Mx(64, 296, u), y = Mx(.126f, .150f, v); return new Vector3(Ds(th) * (Rx(y) + .002f), y, Dc(th) * (Rz(y) + .002f) + .004f); }, 28, 1, L.Metal, .006f);
            b.Tint(m); Par(b, (u, v) => { float th = u * 360, y = .252f + .012f * Ds(v * 90); float q = 1 - v; return new Vector3(Ds(th) * Rx(.25f) * q, y, Dc(th) * Rz(.25f) * q + .004f); }, 30, 4, L.Metal, .004f, 1, -1, null, true);
            b.Tint(k.trim); Par(b, (u, v) => new Vector3((u - .5f) * .024f, Mx(-.040f, .250f, v), Cv(v, .162f, .166f, .163f, .152f, .140f) + .006f - .10f * Sq(u - .5f) * .1f), 3, 8, L.Etch, .006f, 4); for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 2; j++) { int q = s, jj = j; Par(b, (u, v) => { float th = q * Mx(3, 78, u), y = (jj == 0 ? .142f : .122f) + .012f * v; return new Vector3(Ds(th) * (Rx(y) + .008f), y, Dc(th) * (Rz(y) + .010f + .014f * (float)Math.Exp(-Sq(Ds(th) * 5))) + .004f); }, 12, 1, L.Etch, .005f, 4); }
            b.Tint(m); for (int i = 0; i < 14; i++) { float th = i * 25.7f + 12; Rivet(b, new Vector3(Ds(th) * (Rx(.235f) + .006f), .236f, Dc(th) * (Rz(.235f) + .006f) + .004f), .0055f); }
        }
        /// 鼻盔／衛兵盔：尖頂、鼻樑、鎖甲頭套
        static void NasalHelm(MB b, Look k, bool spectacle)
        {
            int m = k.metal, md = Mix(m, 0x15161a, .32f); Coif(b, md, true); Skull(b, m, .150f, .004f, .004f, spectacle ? .012f : .040f, L.Metal); Band(b, spectacle ? k.trim : md, .146f, .026f, .008f);
            b.Tint(md); for (int i = 0; i < 4; i++) { float th = i * 90 + (spectacle ? 0 : 45); Par(b, (u, v) => { float h = .262f + (spectacle ? .012f : .040f) + .004f - .128f, t = Mx(.12f, 1f, v), kk = (float)Math.Pow(Math.Max(0, Dc(t * 90)), spectacle ? .72 : .92); float q = (u - .5f) * .024f; var dir = new Vector3(Ds(th), 0, Dc(th)); var sd = new Vector3(Dc(th), 0, -Ds(th)); return new Vector3(dir.x * .120f * kk, .128f + h * Ds(t * 90) + .003f, dir.z * .133f * kk + .002f) + sd * q; }, 2, 9, L.Metal, .005f); }
            b.Tint(m); Par(b, (u, v) => new Vector3((u - .5f) * Cv(v, .034f, .026f, .022f, .026f), Mx(.066f, .165f, v), Cv(v, .136f, .137f, .135f, .134f) - .3f * Sq(u - .5f) * .03f), 4, 6, L.Metal, .006f);
            if (spectacle) for (int s = -1; s <= 1; s += 2) { int q = s; b.Tint(m); Par(b, (u, v) => { float an = u * 360; float r = Mx(.026f, .040f, v); float x = q * .043f + Ds(an) * r * 1.12f; return new Vector3(x, .126f + Dc(an) * r * .86f, .133f - Sq(x) * 3.6f); }, 20, 1, L.Metal, .007f, 1, -1, null, true); }
        }
        /// 厚布兜帽
        static void Hood(MB b, int c, bool torn)
        {
            b.Tint(c); Par(b, (u, v) => { float th = Mx(52, 308, u); float a = Math.Abs(th - 180) / 128f; float y = Mx(-.095f, .272f, v), dome = Sx(.62f, 1, v); float k = (float)Math.Sqrt(Math.Max(0, 1 - Sq(dome) * .98f)); float rx = Cv(v, .176f, .138f, .122f, .124f, .126f, .122f, .112f, .10f), zb = Cv(v, .150f, .128f, .130f, .140f, .150f, .156f, .150f, .13f); float f = .006f * (float)Math.Sin(th * .20 + v * 7) + .004f * (float)Math.Sin(th * .45 - v * 11); float z = Dc(th) > 0 ? .118f : zb; float fr = Sx(.80f, 1, a) * .022f * Sx(.15f, .5f, v); return new Vector3(Ds(th) * (rx + f) * k, y + (Dc(th) < 0 ? .012f * v : 0), Dc(th) * (z + f) * k + fr + (dome > 0 ? .030f * dome * (1 - k) : 0)); }, 34, 20, L.Cloth, .010f, 1, Mix(c, 0, .30f));
            b.Tint(c); Par(b, (u, v) => { float x = (u * 2 - 1); float th = x * 62; float y = .272f - .080f * Sq(Math.Abs(x)) * 1.0f - .010f * v; return new Vector3(Ds(th) * .112f * Mx(.35f, 1.0f, Math.Abs(x)), y, Mx(.030f, .134f - .014f * x * x, v)); }, 16, 4, L.Cloth, .010f, 1, Mix(c, 0, .30f));
            b.Tint(Mix(c, 0, .55f)); Par(b, (u, v) => { float th = Mx(60, 300, u); return new Vector3(Ds(th) * .108f, Mx(-.02f, .235f, v), Dc(th) * .112f); }, 18, 4, L.Cloth, .002f);
        }
    }
}
