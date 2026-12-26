using System;
using UnityEngine;

namespace Medieval
{
    public enum Weapon { None, Sword, Axe, Bow, Halberd, Club, Dagger, Lance, Hammer }
    public class Look
    {
        public int skin = 0xecc09a, hair = 0x5a3a24, top = 0x3f6fae, pants = 0x4e4238, boots = 0x4a3020, trim = 0xd8aa48, metal = 0xc6ccd6, tabard = -1, cape = -1, fur = -1, shield = -1, shield2 = 0xf0e0b0;
        public int armor; // 0 布衣 1 皮甲 2 鎖子甲 3 板甲
        public int parts;
        public int hat;   // 0 無 1 草帽 2 鼻盔 3 兜帽 4 大盔 5 王冠 6 羽飾盔 7 羽毛帽 8 毛帽 9 角盔
        public int beard, hairStyle, emblem, style; public float build, tall; public bool exact; // style 1＝流浪騎士；build -1 瘦 ~ 1 壯；exact 髮型照選的做
        public string wm, sm, full; public int arm = 1; /* 武器、盾牌、整套盔甲的真實模型名稱；arm＝武器清單編號 */ public bool female, dress, apron, bag, lantern, strap, hero; public Weapon weapon; public float bulk = 1; public int face = -1;
        public Look Clone() { return (Look)MemberwiseClone(); }
    }

    public static partial class Models
    {
        static string ModFor(Look k) { if (k.wm != null) return k.wm; switch (k.weapon) { case Weapon.Sword: return "w_longsword"; case Weapon.Dagger: return "w_dagger"; case Weapon.Axe: return "w_vikingaxe"; case Weapon.Halberd: return "w_halberd"; case Weapon.Bow: return "w_longbow"; case Weapon.Club: return "w_mace"; default: return null; } }
        /// 武器長度（握點到尖端）
        public static float Reach(Look k) { var n = ModFor(k); return n != null && Mod.Has(n) ? Mod.Get(n).hi.y : .62f; }
        static void Arms(MB b, Look k) { var n = ModFor(k); if (n != null && Mod.Has(n)) { b.White(); b.Put(n); } else WeaponMesh(b, k.weapon, k.metal, k.trim); }
        /// 盾：正面用真實模型，內側保留前臂帶與握把
        static void Shield(MB b, Look k)
        {
            string n = k.sm ?? (k.emblem == 2 ? "s_viking" : k.emblem == 0 ? "s_kite" : "s_heater"); if (!Mod.Has(n)) { ShieldMesh(b, k.shield, k.shield2, k.emblem, k.metal); return; } b.White(); if (k.sm == null && n == "s_heater") b.Tint(Mix(k.shield, 0xffffff, .45f)); if (n == "s_buckler") b.Put(n, 0, 0, .02f); else b.Put(n, 0, n == "s_viking" || n == "s_paladin" ? 0 : -.03f, .045f); if (n == "s_paladin") return;
            b.Tint(0x38281f); b.fine = 3; b.Loft(P(-.085f, .088f, .010f, -.085f, .066f, -.070f, -.085f, .0f, -.100f, -.085f, -.066f, -.070f, -.085f, -.088f, .010f), F(.040f, .040f, .040f, .040f, .040f), F(.009f, .009f, .009f, .009f, .009f), L.Leather, 6); b.Loft(P(.115f, .086f, .010f, .115f, .058f, -.056f, .115f, .0f, -.074f, .115f, -.058f, -.056f, .115f, -.086f, .010f), F(.030f, .030f, .031f, .030f, .030f), F(.018f, .026f, .029f, .026f, .018f), L.Leather, 7); b.fine = 1;
        }
        public static void WeaponMesh(MB b, Weapon w, int metal, int trim)
        {
            // 握把在原點，朝 +Y
            switch (w)
            {
                case Weapon.Sword:
                    b.Tint(0x3a2218); b.Loft2(V(0, -.09f, 0), V(0, .07f, 0), .034f, .034f, .03f, .03f, L.Leather, 6); b.Tint(trim); b.Blob(0, -.125f, 0, .032f, .034f, .032f, 1, 0, 1, L.Metal); b.Loft(P(-.115f, .102f, 0, -.05f, .087f, 0, .05f, .087f, 0, .115f, .102f, 0), F(.022f, .018f, .018f, .022f), F(.022f, .024f, .024f, .022f), L.Metal, 6);
                    b.Tint(metal); b.Loft(P(0, .09f, 0, 0, .55f, 0, 0, .90f, 0, 0, 1.03f, 0), F(.062f, .054f, .044f, .004f), F(.017f, .015f, .012f, .003f), L.Metal, 4, null, -1, 1, false, false, 0, 1, -.1f); b.Tint(Mix(metal, 0x3a4050, .4f)); b.Box(0, .42f, 0, .014f, .62f, .021f, L.Metal); break;
                case Weapon.Dagger: b.Tint(0x3a2218); b.Loft2(V(0, -.06f, 0), V(0, .05f, 0), .03f, .03f, .028f, .028f, L.Leather, 6); b.Tint(trim); b.Box(0, .065f, 0, .12f, .022f, .03f, L.Metal); b.Tint(metal); b.Loft(P(0, .07f, 0, 0, .26f, 0, 0, .36f, 0), F(.042f, .036f, .004f), F(.014f, .012f, .003f), L.Metal, 4, null, -1, 1, false, false, 0, 1, -.1f); break;
                case Weapon.Axe:
                    b.Tint(0x7a5232); b.Loft(P(0, -.22f, 0, 0, .3f, .01f, 0, .74f, 0), F(.036f, .034f, .036f), F(.042f, .038f, .04f), L.Plank, 7); b.Tint(0x3a2218); b.Loft2(V(0, -.16f, 0), V(0, .04f, .003f), .043f, .048f, .043f, .048f, L.Leather, 7);
                    b.Tint(metal); for (int s = -1; s <= 1; s += 2) { b.Quad(V(s * .022f, .56f, .03f), V(s * .022f, .72f, .03f), V(s * .004f, .86f, .25f), V(s * .004f, .44f, .27f), L.Metal); b.Quad(V(s * .004f, .44f, .27f), V(s * .004f, .86f, .25f), V(s * .022f, .72f, .03f), V(s * .022f, .56f, .03f), L.Metal); } b.Box(0, .64f, 0, .062f, .17f, .075f, L.Metal); b.Loft2(V(0, .64f, -.03f), V(0, .64f, -.14f), .05f, .06f, .012f, .012f, L.Metal, 5); break;
                case Weapon.Halberd:
                    b.Tint(0x7a5232); b.Loft(P(0, -.92f, 0, 0, .2f, 0, 0, 1.15f, 0), F(.036f, .036f, .034f), F(.036f, .036f, .034f), L.Plank, 7); b.Tint(metal); b.Loft(P(0, 1.12f, 0, 0, 1.25f, 0, 0, 1.55f, 0), F(.05f, .055f, .004f), F(.02f, .018f, .003f), L.Metal, 4, null, -1, 1, false, false, 0, 1, -.1f);
                    for (int s = -1; s <= 1; s += 2) { b.Quad(V(s * .016f, .92f, .02f), V(s * .016f, 1.12f, .02f), V(s * .003f, 1.20f, .22f), V(s * .003f, .84f, .24f), L.Metal); b.Quad(V(s * .003f, .84f, .24f), V(s * .003f, 1.20f, .22f), V(s * .016f, 1.12f, .02f), V(s * .016f, .92f, .02f), L.Metal); } b.Loft(P(0, 1.02f, -.02f, 0, 1.0f, -.12f, 0, .93f, -.18f), F(.03f, .025f, .004f), F(.05f, .035f, .004f), L.Metal, 5); b.Tint(trim); b.Loft2(V(0, .86f, 0), V(0, .90f, 0), .05f, .05f, .05f, .05f, L.Metal, 7); break;
                case Weapon.Hammer: b.Tint(0x7a5232); b.Loft(P(0, -.12f, 0, 0, .10f, 0, 0, .34f, 0), F(.030f, .028f, .030f), F(.034f, .030f, .032f), L.Plank, 7); b.Tint(0x50545e); b.Box(0, .37f, .01f, .075f, .085f, .19f, L.Metal); b.Box(0, .37f, .115f, .085f, .095f, .03f, L.Metal); break;
                case Weapon.Lance: b.Tint(0xe8e0d0); b.Loft(P(0, -.7f, 0, 0, -.1f, 0, 0, .2f, 0, 0, 2.3f, 0), F(.05f, .05f, .07f, .03f), F(.05f, .05f, .07f, .03f), L.Plank, 8, I(0xb03a40, 0xe8e0d0, 0xb03a40, 0xe8e0d0)); b.Tint(metal); b.Cyl(0, .06f, 0, .11f, .04f, .14f, 9, L.Metal); b.Loft(P(0, 2.28f, 0, 0, 2.5f, 0), F(.05f, .004f), F(.05f, .004f), L.Metal, 6); break;
                case Weapon.Club: b.Tint(0x6a4a30); b.Loft(P(0, -.14f, 0, 0, .3f, .01f, 0, .62f, 0, 0, .88f, .01f), F(.045f, .06f, .12f, .13f), F(.045f, .06f, .12f, .13f), L.Bark, 8); b.Tint(0x9aa0aa); for (int i = 0; i < 9; i++) { float a = i * 2.4f, y = .5f + i * .042f; var o = V((float)Math.Cos(a), 0, (float)Math.Sin(a)); b.Loft2(V(0, y, 0) + o * .05f, V(0, y, 0) + o * .115f, .03f, .03f, .004f, .004f, L.Metal, 4); } break;
                case Weapon.Bow: // 弓身沿 Z，箭朝 -Y
                    b.Tint(0x7a4a28); b.Loft(P(0, .16f, -.66f, 0, -.02f, -.44f, 0, -.07f, -.18f, 0, -.05f, 0, 0, -.07f, .18f, 0, -.02f, .44f, 0, .16f, .66f), F(.014f, .026f, .034f, .038f, .034f, .026f, .014f), F(.016f, .03f, .036f, .044f, .036f, .03f, .016f), L.Plank, 7); b.Tint(0x3a2218); b.Loft2(V(0, -.05f, -.07f), V(0, -.05f, .07f), .044f, .05f, .044f, .05f, L.Leather, 7); break;
            }
        }
        public static void ShieldMesh(MB b, int c1, int c2, int emblem, int metal)
        {
            // 正面朝 +Z，高約 0.8
            Vector3[] o = P(-.27f, .36f, 0, 0, .39f, .035f, .27f, .36f, 0, .275f, .06f, 0, .21f, -.20f, 0, 0, -.44f, .02f, -.21f, -.20f, 0, -.275f, .06f, 0); var ctr = V(0, .02f, .085f);
            for (int i = 0; i < 8; i++) { var p = o[i]; var q = o[(i + 1) % 8]; float mx = (p.x + q.x) / 2, my = (p.y + q.y) / 2; b.Tint(emblem == 1 ? (mx * (my - .02f) > 0 ? c1 : c2) : emblem == 2 ? (mx > 0 ? c1 : c2) : c1); b.Tri(ctr, p, q, V(0, 0, 1), L.Leather); b.Tint(0x4c5056); b.Tri(ctr - V(0, 0, .02f), p - V(0, 0, .02f), q - V(0, 0, .02f), V(0, 0, -1), L.Plank); b.Tint(metal); b.Loft2(p, q, .035f, .05f, .035f, .05f, L.Metal, 5); }
            // 內側：橫木、皮墊、前臂帶與握把
            b.Tint(0x3c3e42); b.Box(0, .20f, -.022f, .40f, .035f, .016f, L.Plank); b.Box(0, -.17f, -.022f, .34f, .035f, .016f, L.Plank); b.Tint(0x46281f); b.Loft(P(-.13f, .005f, -.012f, .0f, .005f, -.024f, .13f, .005f, -.012f), F(.14f, .16f, .13f), F(.020f, .026f, .020f), L.Leather, 8);
            b.Tint(0x38281f); b.fine = 3; b.Loft(P(-.085f, .088f, -.020f, -.085f, .066f, -.085f, -.085f, .0f, -.112f, -.085f, -.066f, -.085f, -.085f, -.088f, -.020f), F(.040f, .040f, .040f, .040f, .040f), F(.009f, .009f, .009f, .009f, .009f), L.Leather, 6); b.Loft(P(.115f, .086f, -.020f, .115f, .058f, -.066f, .115f, .0f, -.078f, .115f, -.058f, -.066f, .115f, -.086f, -.020f), F(.030f, .030f, .031f, .030f, .030f), F(.018f, .026f, .029f, .026f, .018f), L.Leather, 7); b.fine = 1;
            b.Tint(metal); foreach (var (rx, ry) in new[] { (-.085f, .094f), (-.085f, -.094f), (.115f, .092f), (.115f, -.092f), (-.17f, .20f), (.17f, .20f), (-.14f, -.17f), (.14f, -.17f) }) b.Blob(rx, ry, -.030f, .012f, .012f, .009f, 1, 0, 1, L.Metal);
            b.Tint(metal); b.Blob(0, .02f, .104f, .072f, .072f, .034f, 2, 0, 1, L.Metal); if (emblem == 0 || emblem == 3) { b.Tint(c2); b.Loft(P(0, .33f, .020f, 0, .02f, .090f, 0, -.34f, .028f), F(.075f, .075f, .060f), F(.012f, .012f, .012f), L.Flat, 4); b.Loft(P(-.215f, .12f, .024f, 0, .12f, .070f, .215f, .12f, .024f), F(.075f, .075f, .075f), F(.012f, .012f, .012f), L.Flat, 4); }
        }

        public static RigDef Human(Look look)
        {
            var k = Weathered(look); coarse = !k.hero;
            var d = new RigDef(); float B = 1f; bool wan = k.style == 1, plate = k.armor == 3 && !wan, mail = k.armor == 2 && !wan, lea = k.armor == 1 && !wan, fem = k.dress || k.female; int cloth = k.top, dk = Mix(k.top, 0x100c10, .35f); float frame=Mathf.Clamp(k.exact?k.build:-.38f+(k.bulk-1f)*4,-1,1); d.headRatio=1+.041f*frame; var m = BodyMesh.Human(frame, fem); var J = m.joint; d.scale = (fem ? .950f : 1f) * (1 + k.tall * .05f); float bo = (B - 1) * .085f;
            var sk = new Skin(m, bo); d.skin = sk; sk.hero = k.hero; sk.gripR = k.weapon != Weapon.None && k.weapon != Weapon.Bow; sk.gripL = k.weapon == Weapon.Bow || k.shield >= 0 || k.weapon == Weapon.Halberd; float Sh = sk.Sh, El = sk.El, Wr = sk.Wr; float Sm(float a, float b, float x) { return Skin.S(a, b, x); }
            bool glove = HandArmor(k)>0 || k.weapon != Weapon.None; float lay = 0; // 目前最外層厚度
            // ---- 皮膚：脖子與手 ----
            sk.raw = true; sk.mb.emis = (k.full != null || (k.parts & 15)!=0) && k.hat != 0 ? 0 : -1; float nl = k.full != null ? 1.455f : 1.42f; bool coif = (k.full != null || (k.parts & 15)!=0) && k.hat != 0; sk.Shell(i => sk.Arm(i) || k.full != null && m.p[i].x * m.p[i].x + (m.p[i].z + .01f) * (m.p[i].z + .01f) > .0060f ? -1 : Math.Min(m.p[i].y - nl, (coif ? 1.60f : 1.560f) - m.p[i].y), i => coif ? .008f : 0, coif ? L.Mail : L.Flat, coif ? 0x6a6c70 : k.skin, -1, -1, -1, 0, false); sk.mb.emis = 0; if (k.full != null || (k.parts & 0xfffff0)!=0) sk.Shell(i => { float y = m.p[i].y; return sk.Arm(i) ? Wr - .025f - sk.Ax(i) : Math.Min(y - .09f, 1.475f - y); }, i => sk.Arm(i) ? -.014f : m.p[i].z > -.02f ? -.05f : -.018f, L.Quilt, 0x2e2824, -1, -1, -1, 0, false); sk.raw = false; sk.skinV = sk.mb.v.Count;
            // ---- 上衣與褲子 ----
            var mp = m.pc ?? m.p; int mt = k.metal, md = Mix(mt, 0x15161a, .30f), hide = wan ? 0x57442f : 0x66492f, hideD = Mix(hide, 0, .38f), brass = k.trim, quilt = plate ? 0x55504a : mail ? 0x6a6050 : 0x605850;
            float Rad(int i) { float x = mp[i].x, z = mp[i].z + .008f; return (float)Math.Sqrt(x * x + z * z); } float Neck(int i, float y) { float v = y - .30f * (mp[i].z - .02f) - mp[i].y; return mp[i].y > 1.40f && mp[i].y < 1.56f ? Math.Max(v, Rad(i) - (.150f - (y - 1.40f) * .60f)) : v; }
            float Fold(int i, float a) { var p = mp[i]; float ax = Math.Abs(p.x), g = Sm(.16f, .24f, ax) * Sm(1.15f, 1.25f, p.y), b = Sm(.09f, 0, Math.Abs(ax - El)) * g + .5f * Sm(.10f, 0, Math.Abs(ax - Sh)) * g + Sm(.10f, 0, Math.Abs(p.y - 1.08f)) * (1 - g); float A(float t) { return (float)Math.Sin(t); } return a * (.5f + b) * (.5f + .5f * (A(ax * 95 + p.z * 22 + p.y * 14) * g + A(p.y * 95 + p.z * 22 + p.x * 14) * (1 - g))); }
            bool pad = wan || plate; int coat = wan ? k.top : quilt;
            if (pad) sk.Shell(i => sk.Arm(i) ? Wr - .012f - sk.Ax(i) : Math.Min(Neck(i, 1.52f), mp[i].y - .93f), i => (wan ? .015f : .009f) + Fold(i, wan ? .008f : .004f), L.Quilt, coat, -1, -1, hideD, .012f);
            else if (!mail) sk.Shell(i => sk.Arm(i) ? Wr - .012f - sk.Ax(i) : Math.Min(Neck(i, 1.505f), mp[i].y - .93f), i => .010f + Fold(i, .010f), L.Cloth, cloth, -1, -1, k.armor > 0 ? Mix(cloth, 0, .3f) : k.trim, .014f);
            else { sk.Shell(i => sk.Arm(i) ? Math.Min(Wr - .010f - sk.Ax(i), sk.Ax(i) - El + .02f) : -1, i => .009f + Fold(i, .004f), L.Quilt, quilt, -1, -1, hideD, .010f); sk.Shell(i => sk.Arm(i) ? El + .075f - sk.Ax(i) : Math.Min(Neck(i, 1.53f), mp[i].y - .93f), i => .016f + Fold(i, .004f) + (sk.Arm(i) ? .006f * Sm(El, El + .07f, sk.Ax(i)) : 0), L.Mail, k.metal); }
            sk.Shell(i => Math.Min(1.02f - mp[i].y, mp[i].y - .12f), i => .009f + Fold(i, .004f) + .010f * Sm(.62f, .45f, mp[i].y) * (.5f + .5f * (float)Math.Sin(mp[i].y * 90 + mp[i].x * 20)), L.Cloth, k.pants);
            // ---- 靴子 ----
            if (!k.dress)
            {
                float bt = plate ? .20f : .40f; sk.Shell(i => bt - mp[i].y, i => { float y = mp[i].y; return (plate ? .004f : .013f) + .012f * Sm(bt - .05f, bt, y) + .005f * Sm(.05f, 0, y) + .005f * Sm(.26f, .16f, y) * (.5f + .5f * (float)Math.Sin(y * 130 + mp[i].z * 26)); }, L.Leather, k.boots, -1, .001f, plate ? -1 : Mix(k.boots, 0, .3f), .020f); sk.Shell(i => .030f - mp[i].y, i => plate ? .006f : .020f, L.Leather, Mix(k.boots, 0x000000, .55f), -1, 0f);
                if (!plate) for (int s = -1; s <= 1; s += 2) { int q = s; foreach (float y in new[] { .135f, .345f }) { LegPlate(sk, q, q < 0 ? Motion.ShinL : Motion.ShinR, y + .012f, y - .012f, .024f, 0, Mix(k.boots, 0, .4f), L.Leather, 180, 1, 0); var r = LegRing(sk, q, y); sk.Free(b => Buckle(b, new Vector3(r.x + q * (r.z * .72f + .020f), y, r.y + r.w * .72f + .020f), .026f, .030f, 0, md), p => One(q < 0 ? Motion.ShinL : Motion.ShinR)); } }
            }
            else sk.Shell(i => .13f - mp[i].y, i => .008f, L.Leather, k.boots, -1, .001f);
            // ---- 裙襬 ----
            // 有垂褶的布裙：上緣貼腰，越往下摺越深
            void Drape(float yt, float yb, float add, float flare, int layer, int tint, float a0, float a1, float deep, float us, Func<Vector3, BoneWeight> wf, int edge = -1) { const int N = 8; var rr = new Vector3[N + 1]; float mw = 0, mz = 0; for (int i = 0; i <= N; i++) { var r = sk.Ring(Mx(yt, yb, i / (float)N)); mw = Math.Max(mw, r.x); mz = Math.Max(mz, r.y); rr[i] = new Vector3(mw / 2 + add + flare * i / N, mz / 2 + add + flare * 1.12f * i / N, r.z); } bool wr = a1 - a0 > 359; sk.Free(b => { b.Tint(tint); Par(b, (u, v) => { float th = Mx(a0, a1, u); var r = rr[(int)Math.Round(v * N)]; float f = deep * v * ((float)Math.Sin(th * .2094) * .7f + (float)Math.Sin(th * .3491 + 1.3) * .5f); return new Vector3(Ds(th) * (r.x + f), Mx(yt, yb, v), r.z + Dc(th) * (r.y + f)); }, wr ? 48 : (int)Math.Max(8, (a1 - a0) / 8), N, layer, .005f, us, edge, null, wr); }, wf); }
            if (k.dress)
            {
                Drape(1.04f, .10f, .012f, .200f, L.Cloth, k.top, 0, 360, .030f, 1, Skin.Dress, k.trim); if (k.apron) Drape(1.035f, .30f, .026f, .165f, L.Cloth, 0x8a8474, -44, 44, .024f, 1, Skin.Dress);
            }
            else if (!wan)
            {
                float hem = mail ? .60f : lea ? .70f : .70f;
                if (plate || mail) { Drape(1.02f, plate ? .72f : .60f, .016f, .055f, L.Mail, k.metal, 0, 360, .008f, 2.2f, Skin.Skirt); Drape(.80f, plate ? .66f : .545f, .008f, .040f, L.Quilt, quilt, 0, 360, .006f, 1, Skin.Skirt); }
                else { Drape(1.03f, hem, .014f, .070f, L.Cloth, cloth, 0, 360, .016f, 1, Skin.Skirt, Mix(cloth, 0, .3f)); if (lea) for (int s = 0; s < 6; s++) { float c = s * 60 + 30; Drape(1.03f, hem + .055f, .024f, .060f, L.Leather, s % 2 == 0 ? hide : Mix(hide, 0, .14f), c - 28, c + 28, .003f, 1, Skin.Skirt, hideD); } }
                if (k.tabard >= 0) for (int s = 0; s < 2; s++) { float c = s * 180; Drape(1.035f, .66f, .036f, .070f, L.Cloth, k.tabard, c - 46, c + 46, .012f, 1, Skin.Skirt); Tatters(sk, k.tabard, .69f, .44f, .078f, c - 45, c + 45, s * 3 + 1, .040f); }
            }
            // ---- 皮甲 ----
            if (lea)
            {
                sk.Shell(i => sk.Arm(i) ? .178f - sk.Ax(i) : Math.Min(Math.Min(Neck(i, 1.475f), mp[i].y - .99f), .182f - sk.Ax(i)), i => .022f, L.Leather, hide, -1, -1, hideD, .012f); lay = .022f;
                for (int r = 1; r <= 2; r++) { int bone = r == 1 ? Motion.ArmL : Motion.ArmR, fb = r == 1 ? Motion.ForeL : Motion.ForeR; for (int j = 2; j >= 0; j--) ArmPlate(sk, r, bone, Sh - .030f + j * .036f, Sh + .028f + j * .036f, .024f - j * .0015f, .010f, Mix(hide, 0, .10f + j * .07f), L.Leather, 128, 3, hideD); ArmPlate(sk, r, fb, El + .055f, Wr - .020f, .018f, .006f, hide, L.Leather, 172, 5, hideD); foreach (float t in new[] { .28f, .74f }) { float a = Mx(El + .055f, Wr - .020f, t); ArmPlate(sk, r, fb, a - .010f, a + .010f, .023f, 0, hideD, L.Leather, 180, 1); var q = ArmRing(sk, r, a); int sg = r == 1 ? -1 : 1; sk.Free(b => Buckle(b, new Vector3(sg * a, q.x + q.z + .026f, q.y), .026f, .024f, 0, md), p => One(fb)); } }
                for (int j = 0; j < 4; j++) { float y = 1.12f + j * .085f; float z = sk.Front(y) + lay + .004f; sk.Free(b => { b.Tint(hideD); b.Box(0, y, z, .110f, .018f, .008f, L.Leather); Buckle(b, new Vector3(.030f, y, z + .006f), .026f, .030f, 0, md); }, p => One(y < 1.17f ? Motion.Belly : Motion.Torso)); }
            }
            else if (mail || k.weapon != Weapon.None && !plate && !wan) for (int r = 1; r <= 2; r++) { int fb = r == 1 ? Motion.ForeL : Motion.ForeR; ArmPlate(sk, r, fb, El + .085f, Wr - .015f, .020f, .006f, hide, L.Leather, 172, 5, hideD); foreach (float t in new[] { .25f, .75f }) { float a = Mx(El + .085f, Wr - .015f, t); ArmPlate(sk, r, fb, a - .009f, a + .009f, .025f, 0, hideD, L.Leather, 180, 1); } }
            if (mail) { lay = .018f; for (int r = 1; r <= 2; r++) for (int j = 1; j >= 0; j--) ArmPlate(sk, r, r == 1 ? Motion.ArmL : Motion.ArmR, Sh - .034f + j * .044f, Sh + .034f + j * .044f, .028f - j * .003f, .012f, j == 0 ? mt : md, L.Metal, 118, 4); }
            // ---- 手套 ----
            if (glove) sk.Shell(i => sk.Arm(i) ? Math.Min(sk.Ax(i) - (Wr - .050f), Wr - .002f - sk.Ax(i)) : -1, i => .009f + .008f * Sm(Wr + .0f, Wr - .045f, sk.Ax(i)), L.Leather, hide, -1, -1, hideD, .008f);
            // ---- 板甲 ----
            if (plate)
            {
                sk.Shell(i => sk.Arm(i) ? .29f - sk.Ax(i) : Math.Min(Neck(i, 1.52f), mp[i].y - 1.0f), i => .015f, L.Mail, md); lay = .040f;
                Cuirass(sk, mt, md, brass); Fauld(sk, mt, md, true); sk.NeckBegin(); Gorget(sk, mt, md); sk.NeckEnd();
                for (int r = 1; r <= 2; r++)
                {
                    int ar = r == 1 ? Motion.ArmL : Motion.ArmR, sg = r == 1 ? -1 : 1; sk.NeckBegin(); Pauldron(sk, r, mt, md, 3, 1.04f, r == 1, brass); sk.NeckEnd(); ArmPlate(sk, r, ar, Sh + .085f, El - .045f, .019f, .003f, mt, L.Metal, 165, 4); Couter(sk, r, mt, md);
                    ArmPlate(sk, r, ar + 1, El + .050f, Wr - .030f, .019f, .002f, mt, L.Metal, 175, 5, -1, 90, .004f); ArmPlate(sk, r, ar + 1, Wr - .075f, Wr + .006f, .024f, .020f, md, L.Metal, 175, 4, -1, 90, .004f); ArmPlate(sk, r, ar + 1, Wr - .014f, Wr + .008f, .038f, .006f, brass, L.Etch, 175, 1);
                    LegPlate(sk, sg, sg < 0 ? Motion.LegL : Motion.LegR, .800f, .620f, .020f, .003f, mt, L.Metal, 128, 6, .010f); LegPlate(sk, sg, sg < 0 ? Motion.ShinL : Motion.ShinR, .455f, .115f, .017f, .006f, mt, L.Metal, 178, 9, .012f); LegPlate(sk, sg, sg < 0 ? Motion.ShinL : Motion.ShinR, .125f, .100f, .024f, .004f, brass, L.Etch, 178, 1, .010f); Poleyn(sk, sg, mt, md); Sabaton(sk, sg, mt, md);
                }
            }
            // ---- 流浪騎士：破舊長衣、單邊鐵臂、交叉皮帶 ----
            if (wan)
            {
                lay = .020f; Drape(1.04f, .62f, .018f, .085f, L.Quilt, k.top, 14, 346, .016f, 1, Skin.Skirt, hideD); Tatters(sk, k.top, .66f, .34f, .090f, 14, 180, 2, .050f); Tatters(sk, Mix(k.top, 0, .15f), .66f, .37f, .088f, 180, 346, 5, .050f); Tatters(sk, k.cape >= 0 ? k.cape : k.top, 1.00f, .46f, .040f, -30, 26, 9, .100f); Tatters(sk, Mix(k.top, 0, .2f), 1.00f, .52f, .044f, 60, 104, 13, .100f);
                // 腹甲
                { var ra = sk.Trunk(1.10f); var rb = sk.Trunk(1.25f); float mz = -.03f; float Pw(float x) { return Math.Sign(x) * (float)Math.Pow(Math.Abs(x), .8); } sk.Free(b => { b.Tint(md); Par(b, (u, v) => { float x = u * 2 - 1, th = x * Mx(92, 62, v), y = Mx(1.075f, 1.265f, v) + .040f * v * (1 - Math.Abs(x)); float r0 = Mx(ra.x, rb.x, v) + .026f, r1 = Mx(ra.y, rb.y, v) - mz + .024f + .012f * (float)Math.Exp(-Sq(x * 7)); return new Vector3(Pw(Ds(th)) * r0, y, mz + Pw(Dc(th)) * r1); }, 24, 8, L.Metal, .006f); b.Tint(brass); Par(b, (u, v) => { float x = u * 2 - 1, th = x * 62, y = 1.262f + .040f * (1 - Math.Abs(x)) + .020f * (v - .5f); return new Vector3(Pw(Ds(th)) * (rb.x + .030f), y, mz + Pw(Dc(th)) * (rb.y - mz + .029f + .012f * (float)Math.Exp(-Sq(x * 7)))); }, 24, 1, L.Etch, .005f, 4); }, p => One(Motion.Belly)); }
                sk.NeckBegin(); Pauldron(sk, 2, mt, md, 5, 1.10f); sk.NeckEnd(); ArmPlate(sk, 2, Motion.ArmR, Sh + .180f, El - .035f, .020f, .004f, md, L.Metal, 165, 3); Couter(sk, 2, mt, md, 1.1f); ArmPlate(sk, 2, Motion.ForeR, El + .050f, Wr - .030f, .020f, .002f, mt, L.Metal, 175, 5, -1, 90, .005f); for (int j = 2; j >= 0; j--) ArmPlate(sk, 2, Motion.ForeR, Wr - .080f + j * .024f, Wr - .040f + j * .024f, .026f + j * .003f, .009f, j % 2 == 0 ? md : mt, L.Metal, 175, 2);
                // 左臂：皮護臂與纏布
                ArmPlate(sk, 1, Motion.ForeL, El + .070f, Wr - .020f, .024f, .006f, hide, L.Leather, 172, 5, hideD); for (int j = 0; j < 5; j++) { float a = Sh + .080f + j * .030f; ArmPlate(sk, 1, Motion.ArmL, a, a + .036f, .022f + j % 2 * .004f, .003f, Mix(0x6a6254, 0, .06f * (j % 3)), L.Cloth, 180, 2, -1, 90 + j * 40); } foreach (float t in new[] { .2f, .5f, .8f }) { float a = Mx(El + .070f, Wr - .020f, t); ArmPlate(sk, 1, Motion.ForeL, a - .009f, a + .009f, .031f, 0, hideD, L.Leather, 180, 1); }
                for (int s = -1; s <= 1; s += 2) { int sb = s < 0 ? Motion.ShinL : Motion.ShinR; if (s > 0) { Poleyn(sk, s, mt, md); LegPlate(sk, s, sb, .440f, .130f, .026f, .004f, md, L.Metal, 112, 8, .012f); } else for (int j = 0; j < 7; j++) { float y = .400f - j * .038f; LegPlate(sk, s, sb, y, y - .046f, .022f + j % 2 * .004f, .003f, Mix(0x5c564a, 0, .07f * (j % 3)), L.Cloth, 180, 2, 0, -1, 90 + j * 50); } }
                // 交叉皮帶
                for (int j = 0; j < 2; j++) { float sg = j == 0 ? 1 : -1, w = j == 0 ? .023f : .016f; sk.Shell(i => sk.Arm(i) ? -1 : mp[i].y < 1.04f || mp[i].y > 1.49f ? -1 : w - Math.Abs(mp[i].x * .76f * sg + (mp[i].y - 1.27f) * .62f), i => lay + .016f + j * .006f, L.Leather, j == 0 ? hide : hideD, -1, -1, hideD, .005f); int jj = j; float bx = -sg * .058f, by = 1.27f + .058f * .76f / .62f; sk.Free(b => Buckle(b, new Vector3(bx, by, sk.SurfZ(bx, by) + lay + .024f + jj * .006f), .036f, .050f, sg * 39, brass), p => One(Motion.Torso)); }
            }
            // ---- 罩袍、腰帶、背帶 ----
            if (k.tabard >= 0) { sk.Shell(i => sk.Arm(i) ? .148f - sk.Ax(i) : Math.Min(Math.Min(Neck(i, 1.49f), mp[i].y - .99f), .148f - sk.Ax(i)), i => lay + .013f + Fold(i, .008f), L.Cloth, k.tabard, -1, -1, k.trim, .010f); lay += .013f; }
            float bw = plate ? .046f : wan ? .034f : lay + .014f;
            void Belt(float y, float h, float add, int tint, float tilt, bool buckle) { var r = sk.Ring(y, .03f); sk.Free(b => { b.Tint(tint); Par(b, (u, v) => { float th = u * 360; return new Vector3(Ds(th) * (r.x / 2 + add), y + (.5f - v) * h + tilt * Ds(th) - Math.Abs(tilt) * .35f * Dc(th), r.z + Dc(th) * (r.y / 2 + add)); }, 32, 2, L.Leather, .007f, 1, Mix(tint, 0, .4f), null, true); if (buckle) { float bx = tilt == 0 ? 0 : .050f; Buckle(b, new Vector3(bx, y - Math.Abs(tilt) * .3f, r.z + r.y / 2 + add + .006f), h * 1.05f, h * 1.25f, 0, brass); b.Tint(Mix(tint, 0, .1f)); b.Loft(P(bx - .030f, y, r.z + r.y / 2 + add + .004f, bx - .050f, y - .060f, r.z + r.y / 2 + add + .014f, bx - .054f, y - .170f, r.z + r.y / 2 + add + .026f), F(.024f, .024f, .020f), F(.006f, .006f, .005f), L.Leather, 6); b.Tint(brass); b.Box(bx - .054f, y - .172f, r.z + r.y / 2 + add + .026f, .022f, .014f, .008f, L.Metal); } b.Tint(brass); for (int i = 0; i < 14; i++) { float th = i * 24 + 24; if (th > 340) continue; Rivet(b, new Vector3(Ds(th) * (r.x / 2 + add + .002f), y + tilt * Ds(th) - Math.Abs(tilt) * .35f * Dc(th), r.z + Dc(th) * (r.y / 2 + add + .002f)), .0048f); } }, p => One(Motion.Hips)); }
            if (!k.dress) { Belt(1.025f, .046f, bw, hide, 0, true); if (wan || lea || k.weapon != Weapon.None && !plate) Belt(.985f, .032f, bw + .012f, hideD, .030f, wan); } else sk.Shell(i => sk.Arm(i) ? -1 : Math.Min(1.052f - mp[i].y, mp[i].y - .998f), i => .020f, L.Leather, hide, Motion.Hips, -1, hideD, .007f);
            if (wan || k.bag || lea) { var r = sk.Ring(.98f); sk.Free(b => { for (int i = 0; i < (wan ? 3 : 1); i++) { float th = new[] { 118f, 150f, 222f }[i], x = Ds(th) * (r.x / 2 + bw + .030f), z = r.z + Dc(th) * (r.y / 2 + bw + .030f), hh = i == 1 ? .046f : .060f; b.Push(Mat.T(x, .965f - i * .006f, z) * Mat.RY(th)); b.Tint(Mix(hide, 0, .08f * i)); b.Loft(P(0, hh * .55f, -.004f, 0, hh * .2f, 0, 0, -hh * .5f, .004f, 0, -hh * .8f, 0), F(.076f, .090f, .092f, .060f), F(.040f, .054f, .056f, .034f), L.Leather, 10); b.Tint(hideD); b.Loft(P(0, hh * .62f, -.006f, 0, hh * .55f, .022f, 0, .0f, .034f), F(.084f, .088f, .070f), F(.010f, .012f, .010f), L.Leather, 8); Buckle(b, new Vector3(0, .0f, .040f), .018f, .020f, 0, brass); b.Pop(); } }, p => One(Motion.Hips)); }
            sk.NeckBegin();
            if (k.fur >= 0) Mantle(sk, k.fur, plate ? .034f : lay, .92f, false, 5, -1, false, L.Fur);
            else if (k.cape >= 0) Mantle(sk, k.cape, plate ? .030f : lay * .8f, wan ? 1.04f : plate ? .84f : .94f, wan || lea, wan ? 3 : 7, wan || lea ? -1 : k.trim, !wan, L.Cloth);
            sk.NeckEnd();
            if (k.strap || k.weapon == Weapon.Bow) sk.Shell(i => sk.Arm(i) ? -1 : mp[i].y < 1.04f || mp[i].y > 1.50f ? -1 : .021f - Math.Abs(mp[i].x * .76f + (mp[i].y - 1.27f) * .62f), i => lay + .010f, L.Leather, hide, -1, -1, hideD, .006f);

            // ---- 整套真實盔甲：直接換成模型本身的外形 ----
            Wardrobe.Assemble(sk,k);
            Vambraces(sk,k,hide,brass); if(k.full!=null || (k.parts & 0xfffff0)!=0) lay=.045f;
            // ---- 骨架與固定零件 ----
            Vector3 Lo(int b) { int p = Motion.Parent[b]; if (p < 0) return J[b]; var c = Motion.Bind[p]; return new Quaternion(-c.x, -c.y, -c.z, c.w) * (J[b] - J[p]); } int Bone(int b, int parent, Action<MB> f = null) { var o = Lo(b); return d.Add(Motion.Bones[b], parent, o.x, o.y, o.z, f); }
            int hips = Bone(Motion.Hips, -1, b =>
            {
                                if(k.lantern){b.White();b.Put("wld_lamp_hand",.214f+bo,-.33f,.054f,0,.32f);}
            });
            int bel = Bone(Motion.Belly, hips);
            int torso = Bone(Motion.Torso, bel, b =>
            {
                float cz = sk.Front(1.33f) + lay + .004f;
                if (k.tabard >= 0) { b.Tint(k.trim); float ez = cz + .006f; if (k.emblem == 0) { b.Box(0, .09f, ez, .032f, .18f, .012f, L.Flat); b.Box(0, .115f, ez, .125f, .032f, .012f, L.Flat); } else if (k.emblem == 1) { b.Push(Mat.T(0, .09f, ez) * Mat.RZ(45)); b.Box(0, 0, 0, .10f, .10f, .012f, L.Flat); b.Pop(); b.Tint(k.tabard); b.Push(Mat.T(0, .09f, ez + .008f) * Mat.RZ(45)); b.Box(0, 0, 0, .05f, .05f, .01f, L.Flat); b.Pop(); } else { b.Loft(P(-.06f, .03f, ez, -.02f, .10f, ez, .05f, .09f, ez, .06f, .16f, ez), F(.03f, .045f, .045f, .02f), F(.014f, .014f, .014f, .014f), L.Flat, 5); b.Box(-.03f, .16f, ez, .08f, .018f, .012f, L.Flat); } }
                if (k.cape >= 0 && k.fur < 0 && !wan) { float yy = 1.452f, zz = sk.SurfZ(.056f, yy) + (plate ? .052f : lay + .030f); for (int s = -1; s <= 1; s += 2) { b.Tint(md); b.Blob(s * .062f, yy - 1.24f, zz, .021f, .021f, .010f, 2, 0, 1, L.Metal); b.Tint(k.trim); b.Blob(s * .062f, yy - 1.24f, zz + .007f, .011f, .011f, .008f, 1, 0, 1, L.Metal); } b.Tint(k.trim); for (int c = 0; c < 2; c++) for (int i = 0; i < 9; i++) { float t = (i + .5f) / 9, x = Mx(-.050f, .050f, t); b.Push(Mat.T(x, yy - 1.24f - (.016f + c * .016f) * (1 - Sq(t * 2 - 1)), zz + .006f) * Mat.RX(i % 2 * 90)); b.Box(0, 0, 0, .010f, .006f, .003f, L.Metal); b.Pop(); } }
            });
            d.Add("head", torso, 0, .325f, .006f, b =>
            {
                if (Wardrobe.Helmet(b,k)) return; b.fine = 3; b.Push(Mat.I); if (Mod.Has("hm0")) { bool closed = k.hat == 4 || k.hat == 6 || k.hat == 9 && plate || wan && k.hat != 0, helm = k.hat == 2 || k.hat == 3 || k.hat == 9; if (!closed) d.face = new FaceDef { deep = plate || k.cape>=0 || k.fur>=0, fem = fem, exact = k.exact, face = k.face, skin = k.skin, hair = k.hair, hs = k.hairStyle, beard = k.hat == 3 && !k.exact ? 0 : k.beard, hairOn = !helm, cap = k.hat == 1 || k.hat == 5 || k.hat == 7 || k.hat == 8 }; } else BuildHead(b, k, fem);
                b.fine = 1; if (k.full != null) { b.Pop(); return; } if (wan && k.hat != 0) { WandererHelm(b, k); b.Pop(); return; } if (k.hat == 4) { GreatHelm(b, k); b.Pop(); return; } if (k.hat == 6 || k.hat == 9 && plate) { Armet(b, k, k.hat == 9); b.Pop(); return; } if (k.hat == 2 || k.hat == 9) { NasalHelm(b, k, k.hat == 9); b.Pop(); return; } if (k.hat == 3) { Hood(b, k.cape >= 0 ? k.cape : k.top, lea); b.Pop(); return; } b.fine = 3;
                b.Push(Mat.T(0, -.004f, .006f) * Mat.S(.85f, .925f, .90f));
                int m = k.metal, md = Mix(m, 0x404858, .35f);
                switch (k.hat)
                {
                    case 1: b.Tint(0xd0aa5c); b.Cyl(0, .255f, -.01f, .27f, .25f, .02f, 14, L.Thatch, L.Thatch); b.Loft(P(0, .265f, -.012f, 0, .33f, -.012f, 0, .355f, -.012f), F(.235f, .205f, .12f), F(.245f, .215f, .13f), L.Thatch, 12); b.Tint(0x9a3a34); b.Loft(P(0, .272f, -.012f, 0, .298f, -.012f), F(.245f, .237f), F(.255f, .247f), L.Cloth, 12, null, -1, 1, false, false); break;
                    case 5: b.Tint(0xf0c040); b.Loft(P(0, .235f, -.012f, 0, .275f, -.012f), F(.222f, .228f), F(.24f, .246f), L.Metal, 14, null, -1, 1, false, false); for (int i = 0; i < 8; i++) { float a = i * .7854f; float x = (float)Math.Sin(a) * .114f, z = (float)Math.Cos(a) * .123f - .012f; b.Tint(0xf0c040); b.Loft2(V(x, .27f, z), V(x * 1.06f, .335f, z * 1.06f), .035f, .012f, .008f, .008f, L.Metal, 4); b.Tint(i % 2 == 0 ? 0xd02838 : 0x2868d0); b.Blob(x * 1.03f, .256f, z * 1.03f, .011f, .011f, .011f, 1, 0, 1, L.Metal); } break;
                    case 7: b.Tint(k.trim == 0xd8aa48 ? 0x3e6a48 : k.trim); b.Loft(P(0, .235f, -.015f, 0, .275f, -.02f, 0, .325f, -.04f), F(.245f, .225f, .09f), F(.30f, .26f, .12f), L.Cloth, 12); b.Tint(0xe04a3c); b.sway = 5; b.Loft(P(.10f, .27f, .02f, .13f, .37f, -.06f, .11f, .43f, -.18f), F(.02f, .05f, .008f), F(.012f, .016f, .006f), L.Fur, 5); b.sway = 0; break;
                    case 8: { b.Tint(k.fur >= 0 ? k.fur : 0x8a7458); var r = new Rng(6); b.Loft(P(0, .20f, -.012f, 0, .27f, -.014f, 0, .33f, -.014f), F(.235f, .225f, .12f), F(.255f, .245f, .13f), L.Fur, 12); for (int i = 0; i < 16; i++) { float a = i * .3927f; b.Blob((float)Math.Sin(a) * .118f, .213f, (float)Math.Cos(a) * .128f - .012f, .035f, .034f, .035f, 1, .2f, i, L.Fur); } break; }
                }
                b.Pop(); b.Pop(); b.fine = 1;
            });
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1, o = i == 0 ? 0 : 1; string q = i == 0 ? "L" : "R";
                int arm = Bone(i == 0 ? Motion.ArmL : Motion.ArmR, torso, b =>
                {
                });
                int fore = Bone(i == 0 ? Motion.ForeL : Motion.ForeR, arm);
                bool grip = i == 0 ? sk.gripL : sk.gripR; int hand = Bone(i == 0 ? Motion.HandL : Motion.HandR, fore, b => { if (!k.hero) HandMesh(b, k, fem, glove, grip ? 1 : 0, 1, 1 - i); });

                if (k.weapon != Weapon.None)
                {
                    // 依實際握緊的手指中心調整握點，女角手掌使用較短的比例。
                    Vector3 palm = i == 1 ? BodyMesh.GripR : BodyMesh.GripL;
                    if (i == 1 && k.weapon != Weapon.Bow) d.Add("heldR", hand, palm.x, palm.y, palm.z, b => { b.Push(k.weapon == Weapon.Sword || k.weapon == Weapon.Dagger ? Mat.RX(94) * Mat.RY(90) : Mat.RX(94)); Arms(b, k); b.Pop(); });
                    if (i == 0 && k.weapon == Weapon.Bow) { int bwn = d.Add("heldL", hand, palm.x, palm.y, palm.z, b => Arms(b, k)); d.Add("arrow", bwn, 0, -.05f, 0, b => { b.Tint(0xc8a878); b.Loft2(V(0, .52f, 0), V(0, -.22f, 0), .011f, .011f, .011f, .011f, L.Plank, 5); b.Tint(k.metal); b.Loft(P(0, -.21f, 0, 0, -.30f, 0), F(.03f, .003f), F(.012f, .003f), L.Metal, 4); b.Tint(0xf0f0f0); b.Double(V(0, .52f, -.03f), V(0, .42f, -.03f), V(0, .40f, .03f), V(0, .50f, .03f), L.Cloth); }); }
                }
                if (i == 0 && k.shield >= 0) d.Add("shieldH", fore, -.088f, -.15f, .0f, b => { b.Push(Mat.RY(-90) * Mat.RZ(180)); Shield(b, k); b.Pop(); });
                int leg = Bone(i == 0 ? Motion.LegL : Motion.LegR, hips);
                int shin = Bone(i == 0 ? Motion.ShinL : Motion.ShinR, leg);
                int ft = Bone(i == 0 ? Motion.FootL : Motion.FootR, shin); Bone(i == 0 ? Motion.ToeL : Motion.ToeR, ft);
            }
            // 收起的武器
            float bladeL = k.weapon == Weapon.Sword || k.weapon == Weapon.Dagger ? Reach(k) - .02f : .9f; bool noSheath = k.wm == "w_cleaver" || k.wm == "w_mace" || k.wm == "w_flail" || k.wm == "w_scimitar";
            if (k.weapon == Weapon.Dagger && Mod.Has("w_dagger_sheath"))
                d.Add("sheath", hips, -.205f * B, .03f, .02f, b =>
                {
                    b.Push(Mat.RX(-152) * Mat.RZ(-6) * Mat.T(.0001f, -.045f, .0013f));
                    b.White(); b.Put("w_dagger_sheath"); b.Pop();
                });
            else if ((k.weapon == Weapon.Sword || k.weapon == Weapon.Dagger) && !noSheath) d.Add("sheath", hips, -.205f * B, .03f, .02f, b => { 
                b.Push(Mat.RX(-152) * Mat.RZ(-6));
                bool curve = k.wm == "w_katana", saber = k.wm == "w_saber";
                float width = k.wm == "w_estoc" ? .048f : curve ? .050f : saber ? .068f : .065f;
                float depth = saber ? .031f : .024f;
                float tip = bladeL - .01f;
                float mouth = k.wm == "w_paladin" || k.wm == "w_estoc" ? .082f : saber ? .072f : .06f;
                float Offset(float t)
                {
                    if (curve) return .033f * Mathf.Pow(Mathf.Max(0, (t - .29f) / .71f), 2);
                    if (saber) return .003f - .015f * Mathf.Sin(t * 3.3f) + .009f * Mathf.Pow(t, 8);
                    return 0;
                }
                Vector3 At(float t) => V(Offset(t), Mathf.Lerp(mouth, tip, t), 0);
                b.Tint(0x2c211b);
                b.Loft(new[] { At(0), At(.32f), At(.62f), At(.82f), At(.94f), At(1) },
                    F(width, width, width, width * .96f, width * .88f, width * .62f),
                    F(depth, depth, depth, depth, depth * .90f, depth * .78f), L.Leather, 8);
                b.Tint(k.trim);
                b.Loft2(At(0), At(.058f), width + .004f, depth + .004f, width + .004f, depth + .004f, L.Metal, 8);
                b.Loft2(At(.94f), At(1), width * .93f, depth, width * .70f, depth * .87f, L.Metal, 8);
                b.Pop();
                });
            if (k.weapon == Weapon.Sword || k.weapon == Weapon.Dagger) d.Add("stow", hips, -.205f * B, .03f, .02f, b => { b.Push(Mat.RX(-152) * Mat.RZ(-6) * Mat.T(0, -.045f, 0)); Arms(b, k); b.Pop(); });
            else if (k.weapon != Weapon.None) d.Add("stow", torso, 0, .06f, -.205f - (plate ? .02f : 0), b => { if (k.weapon == Weapon.Bow) { b.Push(Mat.T(0, 0, -.03f) * Mat.RZ(-34) * Mat.RX(90) * Mat.RZ(90)); Arms(b, k); b.Pop(); } else { b.Push(Mat.RZ((k.weapon == Weapon.Halberd && k.wm != "w_claymore") || k.weapon == Weapon.Lance ? 16 : 148) * Mat.T(0, (k.weapon == Weapon.Halberd && k.wm != "w_claymore") || k.weapon == Weapon.Lance ? .1f : -.28f, 0) * Mat.RY(90)); Arms(b, k); b.Pop(); } });
            if (k.weapon == Weapon.Bow) d.Add("quiver", torso, .06f, .08f, -.205f, b => { b.Push(Mat.RZ(-26)); b.Tint(0x6a4028); b.Loft(P(0, -.26f, 0, 0, .0f, 0, 0, .24f, 0), F(.085f, .10f, .115f), F(.07f, .085f, .095f), L.Leather, 9); b.Tint(k.trim); b.Loft2(V(0, .20f, 0), V(0, .245f, 0), .124f, .104f, .124f, .104f, L.Metal, 9); for (int i = 0; i < 6; i++) { float x = -.032f + i % 3 * .032f, z = -.018f + i / 3 * .036f; b.Tint(0xc8a878); b.Loft2(V(x, .2f, z), V(x * 1.2f, .38f, z), .01f, .01f, .01f, .01f, L.Plank, 4); b.Tint(i % 2 == 0 ? 0xf0f0f0 : 0xc04a3c); b.Double(V(x * 1.2f - .02f, .30f, z), V(x * 1.2f - .02f, .38f, z), V(x * 1.2f + .02f, .40f, z), V(x * 1.2f + .02f, .32f, z), L.Cloth); } b.Pop(); });
            if (k.shield >= 0) d.Add("shieldB", torso, 0, .0f, -.235f - (plate ? .02f : 0), b => { b.Push(Mat.RY(180) * Mat.RZ(8)); Shield(b, k); b.Pop(); });
            if (k.cape >= 0) { d.Add("cape", torso, 0, .225f, 0); d.cloak = new CloakDef { color = k.cape, trim = k.trim, width = 1f + m.shape*.05f - (fem?.04f:0), back = -.138f - (k.full != null ? .020f : plate ? .030f : lay * .8f) - bo, torn = wan || lea, hero = k.hero, length = wan ? 1.20f : 1.15f }; }
            return d;
        }

        /// 五指分明的手：皮膚、皮手套或分節的鐵手甲
        public static HandRig HeroHand(Rig rig, Look look, int side, Material mat)
        {
            var k = Weathered(look);
            bool fem = k.dress || k.female, glove = HandArmor(k)>0 || k.weapon != Weapon.None; var b = new MB { ts = 1f }; var w = HandMesh(b, k, fem, glove, 0, 0, side); while (w.Count < b.v.Count) w.Add(new BoneWeight { weight0 = 1 }); var m = b.Build("主角的手"); m.boneWeights = w.ToArray(); return new HandRig(rig, k, side, mat, m, fem ? new Vector3(.86f, .92f, .86f) : new Vector3(1.03f, 1.02f, 1.03f));
        }
        static System.Collections.Generic.List<BoneWeight> HandMesh(MB b, Look k, bool fem, bool glove, int pose, int lod, int side)
        {
            var h = BodyMesh.Hands[pose, lod, side]; var s = new Skin(h, 0, b); var p = h.p; int o0 = b.v.Count, f0 = b.fine; b.fine = 1;
            if (!glove) { int kn = Mix(k.skin, 0xc86a54, .30f), nail = Mix(k.skin, 0xffe4dc, .55f); s.paint = (i, t) => { float q = h.sock[i], f = q < 0 ? 0 : q % 4, j = q < 0 ? Skin.S(.020f, .0f, Math.Abs(p[i].y + .090f)) : Skin.S(.22f, .0f, Math.Abs(f - (float)Math.Round(f))) + Skin.S(2.4f, 3f, f) * .7f; int c = Mix(k.skin, kn, Math.Min(1, j) * .75f * Skin.S(-.3f, .6f, h.blush[i])); return h.lips[i] > .5f ? nail : c; }; s.Shell(i => 1, i => 0, L.Flat, k.skin, -1, -1, -1, 0, false, .62f); s.paint = null; }
            else if (HandArmor(k)>=2) Gauntlet(s,h,k,lod);
            else
            {
                int c=0x6a4630, sm=Mix(c,0,.35f), wo=Mix(c,0xd8a878,.22f);
                s.paint = (i, t) => { float q = h.sock[i], f = q < 0 ? 0 : q % 4; int z = Mix(c, sm, q < 0 ? 0 : Skin.S(.10f, .03f, Math.Abs(f - (float)Math.Round(f))) * .5f); return Mix(z, wo, Skin.S(.45f, .95f, h.ao[i]) * .5f * Skin.S(.1f, .8f, h.blush[i])); }; s.Shell(i => 1, i => .0016f, L.Leather, c, -1, -1, -1, 0, false, .62f); s.paint = null;
            }
            b.fine = f0; float sx = 1.03f, sy = 1.02f; for (int i = o0; i < b.v.Count; i++) { var q = b.v[i]; b.v[i] = new Vector3(q.x * sx, q.y * sy, q.z * sx); }
            return s.w;
        }

        static float SS(float a, float b, float x) { return Skin.S(a, b, x); }
        /// 臉、眼睛、眉毛、鬍子、頭髮：全部順著頭部表面生長
        // 臉部對位表：新臉的高度 → 標準臉的高度（下巴、嘴、鼻、眼、眉、頭頂）
        static readonly float[] FaceM = { -.0570f, .0047f, .0475f, .0570f, .0622f, .0760f, .0950f, .1290f, .1501f, .2422f, .2850f }, FaceM0 = { -.0600f, .0220f, .0752f, .0797f, .0838f, .0985f, .1130f, .1405f, .1590f, .2620f, .3100f }, FaceF = { -.0570f, -.0019f, .0442f, .0499f, .0570f, .0679f, .0879f, .1187f, .1406f, .2308f, .2850f }, FaceF0 = { -.0600f, .0220f, .0752f, .0797f, .0838f, .0985f, .1130f, .1405f, .1600f, .2620f, .3200f };
        static void BuildHead(MB b, Look k, bool fem)
        {
            var hm = fem ? BodyMesh.HeadF : BodyMesh.HeadM; var h = new Skin(hm, 0, b); int skin = k.skin, lip = Mix(skin, fem ? 0xb03c48 : 0x9a4a42, fem ? .62f : .42f), bl = Mix(skin, 0xd86a58, .55f), sh = Mix(skin, 0x6a3a34, .5f), beardC = Mix(k.hair, 0x201814, .15f); var p = new Vector3[hm.p.Length]; var ka = fem ? FaceF : FaceM; var kb = fem ? FaceF0 : FaceM0; float fx = fem ? .884f : .905f; for (int i = 0; i < p.Length; i++) p[i] = new Vector3(hm.p[i].x * fx, Lerp(ka, kb, hm.p[i].y), hm.p[i].z); int mk = b.v.Count; void Fix() { for (int i = mk; i < b.v.Count; i++) { var v = b.v[i]; b.v[i] = new Vector3(v.x / fx, Lerp(kb, ka, v.y), v.z); } mk = b.v.Count; } float Sz(float x, float y) { return h.SurfZ(x / fx, Lerp(kb, ka, y)); }
            float Az(int i) { return (float)(Math.Atan2(Math.Abs(p[i].x), p[i].z) * 180 / Math.PI); } float Lerp(float[] x, float[] y, float v) { for (int i = 1; i < x.Length; i++) if (v <= x[i]) return y[i - 1] + (y[i] - y[i - 1]) * (v - x[i - 1]) / (x[i] - x[i - 1]); return y[y.Length - 1]; }
            bool helm = k.hat == 2 || k.hat == 4 || k.hat == 6 || k.hat == 9; float[] ba = { 0, 22, 34, 46, 62, 78, 92, 100 }, bt = { .0965f, .0945f, .093f, .096f, .108f, .126f, .150f, .150f }; float Mouth(int i) { float x = p[i].x / .0235f, y = (p[i].y - .0795f) / .0085f; return ((float)Math.Sqrt(x * x + y * y) - 1) * .008f; } float Beard(int i) { float a = Az(i); return a > 98 ? -1 : Math.Min(Math.Min(Lerp(ba, bt, a) - p[i].y, p[i].y - .022f), Mouth(i)); }
            h.paint = (i, t) => { if (t != skin) return t; int c = Mix(skin, bl, hm.blush[i] * (fem ? .5f : .34f)); c = Mix(c, sh, hm.sock[i] * .20f); if (!fem && k.beard < 2) c = Mix(c, Mix(skin, beardC, .5f), SS(-.004f, .012f, Beard(i)) * (k.beard == 0 ? .16f : .3f)); return Mix(c, lip, hm.lips[i]); };
            { Fix(); h.Shell(i => p[i].y + .055f, i => 0, L.Flat, skin, -1, -1, -1, 0, false, .50f); mk = b.v.Count; } h.paint = null; var e = hm.eye; int iris = k.hair == 0x2e2420 || k.hair == 0x201a1a || k.hair == 0x201a18 ? 0x5a3820 : k.hair == 0xb06a30 ? 0x4a7a52 : 0x3f6a8e;
            int f0 = b.fine; b.fine = 1; for (int s = -1; s <= 1; s += 2)
            {
                float ex = s * e.x; b.Tint(0xf2ece4); b.Blob(ex, e.y, e.z, .0121f, .0121f, .0121f, 2, 0, 1, L.Flat); b.Tint(Mix(iris, 0x000000, .45f)); b.Blob(ex - s * .0006f, e.y, e.z + .0064f, .0068f, .0068f, .0062f, 2, 0, 1, L.Flat); b.Tint(iris); b.Blob(ex - s * .0006f, e.y, e.z + .0070f, .0055f, .0055f, .0060f, 2, 0, 1, L.Flat); b.Tint(0x080608); b.Blob(ex - s * .0006f, e.y, e.z + .0092f, .0027f, .0027f, .0042f, 1, 0, 1, L.Flat); b.Tint(0xffffff); b.Blob(ex + .0022f, e.y + .0024f, e.z + .0118f, .0010f, .0010f, .0010f, 0, 0, 1, L.Flat);
                // 睫毛線與眉毛
                b.fine = 3; float lh = fem ? .0072f : .0060f; b.Tint(fem ? 0x1c1210 : 0x3a2620); float Zl(float x, float y) { float q = .0152f * .0152f - x * x - y * y; return e.z + (float)Math.Sqrt(Math.Max(0, q)) + .0006f; } b.Loft(P(ex - s * .0138f, e.y - .0006f, Zl(.0138f, .0006f), ex - s * .007f, e.y + lh * .86f, Zl(.007f, lh), ex, e.y + lh, Zl(0, lh), ex + s * .008f, e.y + lh * .80f, Zl(.008f, lh * .8f), ex + s * .0145f, e.y + (fem ? .0014f : 0), Zl(.0142f, .001f)), F(.0008f, .0018f, .0022f, .0022f, .0010f), F(.0010f, fem ? .0024f : .0016f, fem ? .0028f : .0018f, fem ? .0026f : .0016f, .0010f), L.Flat, 5);
                b.Tint(Mix(k.hair, 0x1a1210, .25f)); float by = fem ? .1600f : .1580f, bh = fem ? .0042f : .0064f; float Bz(float x, float y) { return Sz(x, y) + .0012f; } b.Loft(P(s * .0115f, by - .0010f, Bz(s * .0115f, by - .001f), s * .022f, by + .0024f, Bz(s * .022f, by + .0024f), s * .034f, by + .0040f, Bz(s * .034f, by + .004f), s * .0455f, by - .0002f, Bz(s * .0455f, by)), F(.004f, .0045f, .004f, .0015f), F(bh * .85f, bh, bh * .8f, .0014f), L.Fur, 6); b.fine = 1;
            }
            b.fine = f0;
            // 鬍子
            if (k.beard > 0 && !fem) { bool only = k.beard >= 3; if (k.beard == 4) { b.Tint(beardC); b.Loft(P(0, .062f, Sz(0, .062f) + .001f, 0, .040f, Sz(0, .040f) + .004f, 0, .010f, .092f, 0, -.030f, .086f), F(.034f, .044f, .032f, .005f), F(.012f, .020f, .022f, .005f), L.Fur, 9); } float th = k.beard == 1 ? .0055f : .012f; if (!only) { Fix(); h.Shell(Beard, i => { float q = SS(0, .016f, Beard(i)); return .0008f + th * q * (.82f + .18f * (float)Math.Sin(p[i].x * 620 + p[i].y * 90)) + (k.beard > 1 ? .012f * SS(.075f, .035f, p[i].y) * SS(.0f, .06f, p[i].z) : 0); }, L.Fur, beardC, -1, -1, -1, 0, false, .5f); mk = b.v.Count; } if (k.beard == 2) { b.Tint(beardC); b.Loft(P(0, .050f, .070f, 0, .020f, .080f, 0, -.018f, .078f, 0, -.050f, .070f), F(.075f, .080f, .055f, .010f), F(.040f, .046f, .032f, .008f), L.Fur, 10); } b.Tint(Mix(beardC, 0xffffff, .04f)); for (int s = -1; s <= 1; s += 2) b.Loft(P(s * .002f, .0935f, Sz(s * .002f, .0935f) + .002f, s * .014f, .0915f, Sz(s * .014f, .0915f) + .002f, s * .028f, .083f, Sz(s * .028f, .083f) + .001f), F(.005f, .007f, .003f), F(.008f, .009f, .004f), L.Fur, 6); }
            // 頭髮
            Fix(); if (helm || k.hairStyle == 2) return; int hs = fem && !k.exact && k.hairStyle == 0 ? 1 : k.hairStyle; bool lng = hs == 1 || hs == 5 || hs == 7, tied = hs == 3 || hs == 4 || hs == 6; float shortK = hs == 5 ? .62f : 1; float[] ha = { 0, 24, 42, 58, 72, 84, 96, 110, 124, 145, 180 }, hy = { .2130f, .2150f, .2120f, .1940f, .1660f, .1420f, .1660f, .1660f, .1300f, .0920f, .0720f }; float Ear(int i) { float y = (p[i].y - .137f) / .0265f, z = (p[i].z + .012f) / .0175f; return ((float)Math.Sqrt(y * y + z * z) - 1) * .017f + Math.Max(0, .066f - Math.Abs(p[i].x)) * 2; } float Hair(int i) { return Math.Min(p[i].y - Lerp(ha, hy, Az(i)), lng ? 1 : Ear(i)); }
            int hc = k.hair, hl = Mix(k.hair, 0xffffff, .12f); h.paint = (i, t) => { float g = (float)Math.Sin(Math.Atan2(p[i].x, p[i].z - .02f) * 26 + p[i].y * 60); return g > .35f ? hl : hc; }; float vol = lng ? .015f : .0125f; { Fix(); h.Shell(Hair, i => { float q = SS(-.001f, .022f, Hair(i)), a = (float)Math.Atan2(p[i].x, p[i].z + .015f); return .0010f + q * (vol + .006f * SS(.17f, .24f, p[i].y) + .0030f * (float)Math.Sin(a * 17 + p[i].y * 55) + .0018f * (float)Math.Sin(a * 41)); }, L.Fur, hc, -1, -1, -1, 0, false, .5f); mk = b.v.Count; } h.paint = null;
            var r = new Rng(k.hair + k.top); bool hat = k.hat != 0; if (!tied) for (int i = 0; i < (hat ? 7 : 11); i++) { float u = (i + .5f) / (hat ? 7 : 11) * 2 - 1, x = u * .054f, sw = .012f + .006f * r.Next(), y1 = .196f - .010f * r.Next() - (lng ? .004f : 0); b.Tint(i % 3 == 0 ? hl : hc); float zt = Sz(x * .86f, .240f) + .012f, zm = Sz(x, .220f) + .011f, ze = Sz(Math.Max(-.058f, Math.Min(.058f, x + sw)), y1) + .004f; b.Loft(P(x * .7f, .254f, zt - .022f, x * .92f, .236f, zt, x + sw * .5f, .217f, zm, x + sw, y1, ze), F(.013f, .016f, .013f, .003f), F(.007f, .009f, .007f, .002f), L.Fur, 6); }
            if (tied)
            {
                // 往後梳的髮絲
                for (int i = 0; i < 13; i++) { float u = i / 6f - 1, x = u * .060f; b.Tint(i % 3 == 0 ? hl : hc); float z0 = Sz(x * .9f, .212f); b.Loft(P(x, .210f, z0 + .004f, x * 1.02f, .246f - .010f * u * u, z0 - .040f, x * .98f, .262f - .022f * u * u, -.010f, x * .86f, .238f - .016f * u * u, -.070f, x * .50f, .185f, -.108f), F(.010f, .016f, .017f, .015f, .006f), F(.006f, .010f, .011f, .010f, .005f), L.Fur, 6); }
                if (hs == 3) { b.Tint(0x3a2a20); b.Loft(P(0, .186f, -.104f, 0, .190f, -.126f), F(.034f, .032f), F(.034f, .032f), L.Leather, 9); for (int i = 0; i < 6; i++) { float a = i * 1.047f, x = (float)Math.Sin(a) * .013f, z = (float)Math.Cos(a) * .010f; b.Tint(i % 2 == 0 ? hl : hc); b.Loft(P(x, .190f, -.122f + z, x * 1.8f, .180f, -.158f + z, x * 2.4f, .110f, -.180f + z, x * 2.2f, .015f, -.176f + z, x * 1.4f, -.080f - i % 3 * .016f, -.156f + z), F(.018f, .024f, .026f, .020f, .003f), F(.018f, .022f, .022f, .016f, .003f), L.Fur, 6); } }
                if (hs == 4) { for (int i = 0; i < 12; i++) { float t = i / 11f, y = .120f - t * .330f, z = -.112f - .030f * (float)Math.Sin(t * 2.4f), r0 = .023f * (1 - .45f * t); b.Tint(i % 2 == 0 ? hl : hc); b.Push(Mat.T((i % 2 == 0 ? 1 : -1) * r0 * .34f, y, z) * Mat.RZ(i % 2 == 0 ? 34 : -34)); b.Blob(0, 0, 0, r0 * .82f, r0 * 1.10f, r0 * .80f, 2, 0, 1, L.Fur); b.Pop(); } b.Tint(0x3a2a20); b.Loft(P(0, -.212f, -.133f, 0, -.228f, -.132f), F(.024f, .022f), F(.024f, .022f), L.Leather, 8); b.Tint(hc); b.Loft(P(0, -.226f, -.132f, 0, -.262f, -.130f), F(.020f, .004f), F(.018f, .004f), L.Fur, 7); }
            }
            if (hs == 7) for (int i = 0; i < 12; i++) { float a = (r.Next() * 2 - 1) * 2.2f, x = (float)Math.Sin(a) * .078f, z = (float)Math.Cos(a) * .080f - .004f, y0 = .222f - .02f * r.Next(), ln = .06f + .10f * r.Next(); if (z > .03f) ln *= .55f; b.Tint(i % 2 == 0 ? hl : hc); b.Loft(P(x * .86f, y0, z * .86f, x * 1.12f, y0 - ln * .4f, z * 1.10f + .004f, x * 1.18f + (r.Next() - .5f) * .02f, y0 - ln, z * 1.14f + .008f), F(.013f, .014f, .003f), F(.010f, .010f, .003f), L.Fur, 6); }
            if (shortK < 1) b.Push(Mat.T(0, .200f * (1 - shortK), 0) * Mat.S(1, shortK, 1));
            if (lng)
            {
                b.Tint(hc); b.Loft(P(0, .200f, -.058f, 0, .130f, -.082f, 0, .040f, -.090f, 0, -.050f, -.100f, 0, -.125f, -.098f), F(.150f, .158f, .160f, .148f, .070f), F(.090f, .070f, .056f, .044f, .018f), L.Fur, 14); for (int j = 0; j < 7; j++) { float x = (j - 3) * .021f; b.Tint(j % 2 == 0 ? hl : hc); b.Loft(P(x * .9f, .180f, -.100f, x, .090f, -.116f, x * 1.05f, -.010f, -.116f, x * .95f + (r.Next() - .5f) * .01f, -.100f - .035f * r.Next(), -.104f), F(.020f, .023f, .022f, .005f), F(.012f, .014f, .012f, .004f), L.Fur, 6); }
                for (int s = -1; s <= 1; s += 2) { b.Tint(hc); b.Loft(P(s * .066f, .205f, .012f, s * .077f, .150f, .010f, s * .079f, .080f, .004f, s * .074f, .005f, .008f, s * .066f, -.055f, .018f), F(.020f, .020f, .022f, .020f, .005f), F(.050f, .046f, .040f, .034f, .008f), L.Fur, 9); b.Tint(hl); b.Loft(P(s * .070f, .195f, .034f, s * .080f, .130f, .030f, s * .080f, .050f, .024f, s * .070f, -.030f, .036f), F(.008f, .011f, .011f, .003f), F(.014f, .016f, .014f, .004f), L.Fur, 6); }
            }
            if (shortK < 1) b.Pop();
            Fix();
        }

        // ================= 骷髏與巨魔 =================
        public static RigDef Skeleton(Look k, bool king)
        {
            var d = new RigDef(); int bone = king ? 0xe8dcb0 : 0xd8d0bc, dk = Mix(bone, 0x2a2018, .45f); void Bone(MB b, Vector3 a, Vector3 c, float r) { b.Tint(bone); var m = c - a; b.Loft(new[] { a, a + m * .14f, a + m * .5f, a + m * .86f, c }, F(r * 1.5f, r, r * .8f, r, r * 1.5f), F(r * 1.5f, r, r * .8f, r, r * 1.5f), L.Flat, 7); }
            int hips = d.Add("hips", -1, 0, .94f, 0, b => { b.Tint(bone); b.Loft(P(-.13f, .06f, 0, 0, -.02f, .0f, .13f, .06f, 0), F(.12f, .10f, .12f), F(.13f, .08f, .13f), L.Flat, 8); b.Tint(king ? 0x4a2458 : 0x4a4238); for (int i = 0; i < 7; i++) { float x = -.15f + i * .05f; b.Loft(P(x, .06f, .07f, x * 1.1f, -.12f, .09f, x * 1.15f, -.26f - (i % 3) * .05f, .08f), F(.055f, .06f, .02f), F(.012f, .012f, .008f), L.Cloth, 4); b.Loft(P(x, .06f, -.07f, x * 1.1f, -.12f, -.09f, x * 1.15f, -.24f - (i % 2) * .07f, -.08f), F(.055f, .06f, .02f), F(.012f, .012f, .008f), L.Cloth, 4); } b.Tint(0x3a2a20); b.Loft(P(0, .05f, 0, 0, .10f, 0), F(.31f, .30f), F(.18f, .175f), L.Leather, 12, null, -1, 1, false, false); });
            int bel = d.Add("belly", hips, 0, .10f, 0, b => { for (int i = 0; i < 4; i++) { b.Tint(i % 2 == 0 ? bone : dk); b.Loft2(V(0, -.05f + i * .06f, -.03f), V(0, -.01f + i * .06f, -.03f), .07f, .075f, .06f, .065f, L.Flat, 7); } });
            int torso = d.Add("torso", bel, 0, .18f, .01f, b => { b.Tint(dk); b.Loft2(V(0, -.02f, -.05f), V(0, .32f, -.03f), .05f, .06f, .045f, .05f, L.Flat, 6); b.Tint(bone); for (int i = 0; i < 6; i++) { float y = .02f + i * .045f, w = .17f + .03f * (float)Math.Sin((i + 1) * .5f); for (int s = -1; s <= 1; s += 2) b.Loft(P(0, y + .03f, -.07f, s * w * .85f, y + .02f, -.05f, s * w, y - .005f, .03f, s * w * .6f, y - .03f, .105f, s * .02f, y - .02f, .12f), F(.02f, .02f, .02f, .02f, .018f), F(.024f, .024f, .024f, .022f, .018f), L.Flat, 5); } b.Loft(P(0, .02f, .118f, 0, .27f, .10f), F(.035f, .05f), F(.018f, .02f), L.Flat, 5); for (int s = -1; s <= 1; s += 2) b.Loft(P(s * .02f, .28f, .09f, s * .12f, .30f, .05f, s * .21f, .27f, 0), F(.022f, .02f, .025f), F(.022f, .02f, .025f), L.Flat, 5); if (king) { b.Tint(0x8a6a2c); b.Loft(P(0, .10f, 0, 0, .20f, 0, 0, .29f, -.005f), F(.44f, .46f, .36f), F(.30f, .29f, .22f), L.Metal, 13, null, -1, 1, false, false); b.emis = 2; b.Tint(0x9a50ff); b.Blob(0, .18f, .15f, .035f, .045f, .02f, 1, 0, 1, L.Flat); b.emis = 0; } });
            d.Add("head", torso, 0, .345f, -.012f, b => { b.Tint(dk); b.Loft2(V(0, -.05f, 0), V(0, .05f, 0), .05f, .055f, .05f, .055f, L.Flat, 6); b.Tint(bone); b.Loft(P(0, .10f, .02f, 0, .14f, .012f, 0, .20f, -.006f, 0, .265f, -.014f, 0, .30f, -.016f), F(.12f, .155f, .18f, .165f, .09f), F(.15f, .18f, .215f, .205f, .12f), L.Flat, 13); b.Loft(P(0, .04f, .055f, 0, .06f, .04f, 0, .085f, .02f), F(.08f, .115f, .13f), F(.09f, .12f, .13f), L.Flat, 9); for (int s = -1; s <= 1; s += 2) { b.Tint(0x120c0c); b.Blob(s * .042f, .168f, .092f, .028f, .026f, .018f, 1, 0, 1, L.Flat); b.emis = 2; b.Tint(king ? 0xb060ff : 0x60e0ff); b.Blob(s * .042f, .168f, .103f, .010f, .010f, .008f, 1, 0, 1, L.Flat); b.emis = 0; } b.Tint(0x120c0c); b.Loft2(V(0, .135f, .112f), V(0, .112f, .114f), .008f, .012f, .028f, .012f, L.Flat, 4); b.Tint(0xf0e8d0); for (int i = 0; i < 6; i++) b.Box(-.035f + i * .014f, .088f, .102f - Math.Abs(i - 2.5f) * .003f, .010f, .026f, .012f, L.Flat); if (king) { b.Tint(0xc89a30); b.Loft(P(0, .245f, -.014f, 0, .285f, -.014f), F(.20f, .205f), F(.235f, .24f), L.Metal, 13, null, -1, 1, false, false); for (int i = 0; i < 9; i++) { float a = i * .698f; b.Loft2(V((float)Math.Sin(a) * .102f, .28f, (float)Math.Cos(a) * .118f - .014f), V((float)Math.Sin(a) * .125f, .40f, (float)Math.Cos(a) * .142f - .014f), .035f, .014f, .004f, .004f, L.Metal, 4); } } else if (k.hat == 2) { b.Tint(0x7a7268); b.Loft(P(0, .20f, -.01f, 0, .26f, -.012f, 0, .325f, -.012f), F(.225f, .215f, .06f), F(.255f, .245f, .07f), L.Metal, 12); } });
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; string q = i == 0 ? "L" : "R"; int arm = d.Add("arm" + q, torso, s * .215f, .25f, -.012f, b => { Bone(b, V(0, 0, 0), V(s * .015f, -.27f, 0), .042f); if (king) { b.Tint(0x8a6a2c); b.Loft(P(-s * .03f, .07f, 0, s * .02f, .03f, 0, s * .04f, -.05f, 0), F(.10f, .19f, .18f), F(.13f, .20f, .19f), L.Metal, 10, null, -1, 1, true, false); b.Loft2(V(s * .04f, .05f, 0), V(s * .13f, .18f, 0), .04f, .04f, .004f, .004f, L.Metal, 5); } });
                int fore = d.Add("fore" + q, arm, s * .015f, -.27f, 0, b => { Bone(b, V(-.014f, 0, 0), V(-.010f, -.23f, .006f), .024f); Bone(b, V(.014f, 0, 0), V(.010f, -.23f, .006f), .024f); b.Tint(bone); b.Blob(0, -.26f, .01f, .028f, .032f, .036f, 1, 0, 1, L.Flat); for (int f = 0; f < 4; f++) b.Loft(P(0, -.285f, -.02f + f * .02f, -s * .012f, -.32f, -.02f + f * .02f, -s * .03f, -.33f, -.018f + f * .02f), F(.014f, .012f, .008f), F(.014f, .012f, .008f), L.Flat, 4); });
                int hd = d.Add("hand" + q, fore, 0, -.235f, .006f); if (i == 1 && k.weapon != Weapon.Bow) d.Add("heldR", hd, 0, -.05f, .014f, b => { b.Push(Mat.RX(82) * Mat.S(king ? 1.35f : 1)); WeaponMesh(b, k.weapon, king ? 0x9a86b8 : 0x8a7a68, king ? 0xc89a30 : 0x5a4a38); b.Pop(); });
                if (i == 0 && k.weapon == Weapon.Bow) { int bw = d.Add("heldL", hd, 0, -.05f, .014f, b => Arms(b, k)); d.Add("arrow", bw, 0, -.05f, 0, b => { b.Tint(0xa89878); b.Loft2(V(0, .52f, 0), V(0, -.26f, 0), .011f, .011f, .011f, .011f, L.Plank, 5); }); }
                if (i == 0 && k.shield >= 0) d.Add("shieldH", fore, -.07f, -.13f, .02f, b => { b.Push(Mat.RY(-90) * Mat.RZ(180)); ShieldMesh(b, 0x5a4a3c, 0x6a5a48, 2, 0x7a7268); b.Pop(); });
                int leg = d.Add("leg" + q, hips, s * .09f, -.03f, 0, b => Bone(b, V(0, .02f, 0), V(0, -.43f, 0), .052f)); int shin = d.Add("shin" + q, leg, 0, -.43f, 0, b => { Bone(b, V(0, 0, .008f), V(0, -.42f, 0), .042f); b.Tint(bone); b.Blob(0, .0f, .035f, .03f, .035f, .02f, 1, 0, 1, L.Flat); }); d.Add("foot" + q, shin, 0, -.42f, 0, b => { b.Tint(bone); b.Loft(P(0, -.01f, -.04f, 0, -.035f, .03f, 0, -.06f, .14f), F(.055f, .065f, .075f), F(.06f, .05f, .025f), L.Flat, 7); });
            }
            if (king) { int c0 = d.Add("cape", torso, 0, .29f, -.10f, b => { b.Tint(0x3c1c4c); b.Double(V(-.27f, -.36f, -.03f), V(-.2f, 0, 0), V(.2f, 0, 0), V(.27f, -.36f, -.03f), L.Cloth); }); int c1 = d.Add("cape2", c0, 0, -.36f, -.03f, b => { b.Tint(0x3c1c4c); b.Double(V(-.33f, -.36f, 0), V(-.27f, 0, 0), V(.27f, 0, 0), V(.33f, -.36f, 0), L.Cloth); }); d.Add("cape3", c1, 0, -.36f, 0, b => { b.Tint(0x32163e); for (int i = 0; i < 6; i++) { float x0 = -.33f + i * .11f; b.Double(V(x0 + .02f, -.20f - (i % 3) * .07f, 0), V(x0, 0, 0), V(x0 + .11f, 0, 0), V(x0 + .08f, -.26f - (i % 2) * .06f, 0), L.Cloth); } }); }
            return d;
        }

        public static RigDef Troll(int skin)
        {
            var d = new RigDef(); int dk = Mix(skin, 0x1a1c14, .45f), lt = Mix(skin, 0xe8e0b0, .3f);
            int hips = d.Add("hips", -1, 0, .94f, 0, b => { b.Tint(skin); b.Loft(P(0, -.12f, 0, 0, 0, 0, 0, .12f, .02f), F(.42f, .52f, .56f), F(.32f, .40f, .44f), L.Fur, 12); b.Tint(0x5a4430); for (int i = 0; i < 12; i++) { float a = i * .5236f; b.Loft(P((float)Math.Sin(a) * .27f, .06f, (float)Math.Cos(a) * .21f, (float)Math.Sin(a) * .31f, -.14f, (float)Math.Cos(a) * .25f, (float)Math.Sin(a) * .30f, -.32f - i % 3 * .05f, (float)Math.Cos(a) * .24f), F(.14f, .15f, .04f), F(.03f, .035f, .015f), L.Leather, 5); } b.Tint(0x3a2a1c); b.Loft(P(0, .04f, 0, 0, .11f, .01f), F(.60f, .61f), F(.48f, .49f), L.Leather, 14, null, -1, 1, false, false); b.Tint(0xd8ccb0); b.Blob(0, .07f, .25f, .06f, .07f, .05f, 1, .1f, 2, L.Flat); });
            int bel = d.Add("belly", hips, 0, .10f, 0, b => { b.Tint(skin); b.Loft(P(0, -.06f, .01f, 0, .08f, .06f, 0, .22f, .03f), F(.54f, .64f, .62f), F(.42f, .54f, .48f), L.Fur, 12, null, lt, .6f); });
            int torso = d.Add("torso", bel, 0, .18f, .01f, b => { b.Tint(skin); b.Loft(P(0, -.04f, .02f, 0, .10f, .02f, 0, .24f, -.03f, 0, .36f, -.09f), F(.62f, .72f, .74f, .44f), F(.48f, .50f, .46f, .34f), L.Fur, 14); b.Tint(lt); for (int s = -1; s <= 1; s += 2) b.Blob(s * .15f, .16f, .21f, .15f, .11f, .06f, 1, 0, 1, L.Fur); b.Tint(dk); for (int i = 0; i < 7; i++) b.Loft2(V((i % 2 - .5f) * .1f, .40f - i * .07f, -.26f - (i < 3 ? 0 : .02f)), V((i % 2 - .5f) * .14f, .47f - i * .07f, -.38f), .08f, .08f, .01f, .01f, L.Rock, 5); });
            d.Add("head", torso, 0, .30f, .10f, b => { b.Tint(skin); b.Loft(P(0, .0f, .02f, 0, .05f, .06f, 0, .13f, .05f, 0, .21f, .01f, 0, .26f, -.02f), F(.20f, .28f, .27f, .22f, .12f), F(.20f, .27f, .26f, .22f, .13f), L.Fur, 13); b.Tint(dk); b.Loft(P(-.12f, .165f, .13f, 0, .175f, .18f, .12f, .165f, .13f), F(.04f, .06f, .04f), F(.05f, .06f, .05f), L.Fur, 7); b.Tint(Mix(skin, 0xc07060, .2f)); b.Loft(P(0, .15f, .17f, 0, .10f, .23f, 0, .065f, .24f), F(.05f, .07f, .09f), F(.05f, .06f, .06f), L.Fur, 7); for (int s = -1; s <= 1; s += 2) { Eye(b, s * .075f, .135f, .165f, .024f, 0xffb020, true); b.Tint(0xf0e6c8); b.Loft(P(s * .07f, .02f, .17f, s * .085f, .07f, .20f, s * .08f, .12f, .20f), F(.03f, .024f, .004f), F(.03f, .024f, .004f), L.Flat, 5); b.Tint(skin); b.Loft(P(s * .13f, .12f, .02f, s * .24f, .15f, -.03f, s * .32f, .20f, -.08f), F(.05f, .09f, .01f), F(.05f, .04f, .01f), L.Fur, 6); } b.Tint(0x3a2220); b.Box(0, .035f, .185f, .15f, .014f, .02f, L.Flat); });
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; string q = i == 0 ? "L" : "R"; int arm = d.Add("arm" + q, torso, s * .37f, .22f, -.02f, b => { b.Tint(skin); b.Loft(P(-s * .04f, .05f, 0, s * .03f, -.02f, 0, s * .04f, -.17f, 0, s * .03f, -.32f, 0), F(.20f, .25f, .20f, .16f), F(.24f, .26f, .21f, .17f), L.Fur, 10); }); int fore = d.Add("fore" + q, arm, s * .03f, -.32f, 0, b => { b.Tint(skin); b.Loft(P(0, .03f, 0, 0, -.10f, 0, 0, -.28f, .02f), F(.16f, .20f, .13f), F(.17f, .21f, .14f), L.Fur, 9); b.Tint(0x4a3626); b.Loft(P(0, -.15f, .01f, 0, -.25f, .015f), F(.20f, .165f), F(.21f, .175f), L.Leather, 9, null, -1, 1, false, false); b.Tint(skin); b.Loft(P(0, -.28f, .02f, 0, -.36f, .03f), F(.13f, .14f), F(.15f, .16f), L.Fur, 8); for (int f = 0; f < 4; f++) b.Loft(P(0, -.37f, -.03f + f * .04f, -s * .03f, -.42f, -.03f + f * .04f, -s * .07f, -.42f, -.02f + f * .04f), F(.05f, .045f, .03f), F(.042f, .04f, .03f), L.Fur, 5); }); if (i == 1) d.Add("heldR", fore, 0, -.38f, .03f, b => { b.Push(Mat.RX(82) * Mat.S(1.5f)); WeaponMesh(b, Weapon.Club, 0, 0); b.Pop(); });
                int leg = d.Add("leg" + q, hips, s * .16f, -.03f, 0, b => { b.Tint(skin); b.Loft(P(0, .06f, 0, 0, -.12f, 0, 0, -.43f, 0), F(.27f, .29f, .19f), F(.32f, .32f, .21f), L.Fur, 10); }); int shin = d.Add("shin" + q, leg, 0, -.43f, 0, b => { b.Tint(skin); b.Loft(P(0, .03f, 0, 0, -.12f, -.01f, 0, -.40f, 0), F(.19f, .22f, .17f), F(.21f, .24f, .19f), L.Fur, 9); }); d.Add("foot" + q, shin, 0, -.42f, 0, b => { b.Tint(dk); b.Loft(P(0, .02f, -.05f, 0, -.03f, .05f, 0, -.05f, .19f), F(.19f, .23f, .25f), F(.20f, .12f, .07f), L.Fur, 9); b.Tint(0xd8ccb0); for (int f = -1; f <= 1; f++) b.Loft2(V(f * .08f, -.05f, .22f), V(f * .085f, -.07f, .28f), .05f, .04f, .01f, .01f, L.Flat, 5); });
            }
            return d;
        }
    }
}
