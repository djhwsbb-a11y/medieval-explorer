using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    /// 招式種類：揮砍、震地、衝撞、法球、投石、召喚、閃身、地裂、天降、環爆
    public enum Mv { Hit, Slam, Charge, Bolt, Rock, Summon, Blink, Wave, Rain, Nova }
    public class Move
    {
        public string clip; public Mv kind; public float min, max, dmg = 1, speed = 1, R = 3, w = 1; public int n = 1, phase; public Color col = new Color(1, .45f, .12f);
        public Move(string c, Mv k, float mn, float mx, float d = 1, float s = 1) { clip = c; kind = k; min = mn; max = mx; dmg = d; speed = s; }
    }
    /// 怪物與首領的設定：模型、武器、數值、招式、戰利品
    public class Beast
    {
        public string id, name, title, model, arm, armL, voice = "troll", wh = "whBlunt", idle; public float H = 1.8f, hp = 80, dmg = 14, speed = 4.5f, sight = 24, reach = 2, armK = 1, pitch = 1, gore = 1, turn = 230; public int coins = 10, drop = -1, mat; public bool boss, undead, heavy, souls = true, caster, bow; public Move[] moves; public Color aura; public bool hasAura;
        static Move M(string c, Mv k, float mn, float mx, float d = 1, float s = 1, float R = 3, int n = 1, int ph = 0, float w = 1) { return new Move(c, k, mn, mx, d, s) { R = R, n = n, phase = ph, w = w }; } static Move C(Move m, float r, float g, float b) { m.col = new Color(r, g, b); return m; }
        const Mv H_ = Mv.Hit;
        public static readonly Dictionary<string, Beast> All = new Dictionary<string, Beast>();
        static void A(Beast b) { All[b.id] = b; }
        static Beast()
        {
            // ── 一般怪物 ──
            A(new Beast { id = "goblin", name = "哥布林", model = "m_goblin", arm = "w_dagger", armK = 1.5f, H = 1.32f, hp = 46, dmg = 11, speed = 6.2f, reach = 1.7f, coins = 7, voice = "goblin", pitch = 1.55f, wh = "whSmall", moves = new[] { M("M7", H_, 0, 2, 1, 1.1f), M("M8", H_, 0, 2, 1, 1.1f), M("M10", H_, 0, 2.6f, 1.1f, 1.1f), M("MJump", H_, 2.2f, 4.2f, 1.3f, 1.1f, 3, 1, 0, .5f) } });
            A(new Beast { id = "goblinMace", name = "哥布林打手", model = "m_goblin", arm = "w_mace", armK = .95f, H = 1.46f, hp = 64, dmg = 15, speed = 5.4f, reach = 1.8f, coins = 9, voice = "goblin", pitch = 1.35f, moves = new[] { M("M1", H_, 0, 2.2f), M("M5", H_, 0, 2.2f, 1.2f), M("M2", H_, 0, 2.2f) } });
            A(new Beast { id = "goblinArcher", name = "哥布林弓手", model = "m_goblin", armL = "w_longbow", bow = true, armK = .72f, H = 1.3f, hp = 38, dmg = 11, speed = 5.4f, sight = 34, coins = 8, voice = "goblin", pitch = 1.6f });
            A(new Beast { id = "shaman", name = "哥布林薩滿", model = "m_shaman", caster = true, H = 1.45f, hp = 70, dmg = 15, speed = 3.6f, sight = 30, reach = 14, coins = 18, voice = "goblin", pitch = 1.1f, wh = "whPole", moves = new[] { C(M("MCast", Mv.Bolt, 3, 18, 1, 1), .45f, 1.4f, .35f), C(M("MCast", Mv.Bolt, 5, 18, .7f, .9f, 3, 3, 0, .6f), .45f, 1.4f, .35f), M("M1", H_, 0, 2.2f, .8f) } });
            A(new Beast { id = "orc", name = "獸人戰士", model = "m_orc", arm = "w_vikingaxe", armK = 1.15f, H = 2.02f, hp = 150, dmg = 24, speed = 5.0f, reach = 2.3f, coins = 24, pitch = 1.25f, wh = "whAxe", moves = new[] { M("M5", H_, 0, 2.6f), M("M2", H_, 0, 2.6f), M("M3", H_, 0, 2.8f, 1.2f), M("MJump", H_, 2.6f, 5, 1.4f, 1, 3, 1, 0, .6f), M("MKick", H_, 0, 1.7f, .5f, 1.1f, 3, 1, 0, .4f) } });
            A(new Beast { id = "ghoul", name = "食屍鬼", model = "m_parasite", H = 1.82f, hp = 70, dmg = 15, speed = 6.4f, reach = 1.8f, coins = 9, voice = "zombie", pitch = .9f, idle = "MCrouch", wh = "whSmall", moves = new[] { M("Scratch", H_, 0, 2, 1, 1.35f), M("M8", H_, 0, 2.2f, 1, 1.1f), M("M7", H_, 0, 2.2f, 1, 1.1f), M("MJump", H_, 2.4f, 4.6f, 1.3f, 1.15f, 3, 1, 0, .8f) } });
            A(new Beast { id = "mutant", name = "畸變者", model = "m_mutant", H = 2.05f, hp = 130, dmg = 22, speed = 5.6f, reach = 2.3f, coins = 20, voice = "zombie", pitch = .7f, idle = "MCrouch", wh = "whAxe", moves = new[] { M("M1", H_, 0, 2.6f), M("M5", H_, 0, 2.6f, 1.15f), M("M9", H_, 0, 2.6f), M("MJump", H_, 2.6f, 5, 1.4f) } });
            A(new Beast { id = "werewolf", name = "狼人", model = "m_werewolf", H = 2.15f, hp = 170, dmg = 24, speed = 8.2f, sight = 32, reach = 2.2f, coins = 32, voice = "growl", pitch = .72f, idle = "MCrouch", wh = "whCurve", moves = new[] { M("M8", H_, 0, 2.6f, .9f, 1.15f), M("M7", H_, 0, 2.6f, .9f, 1.15f), M("M9", H_, 0, 2.6f, 1.1f, 1.1f), M("MJump", H_, 2.6f, 6, 1.5f, 1.2f, 3, 1, 0, 1.6f) } });
            A(new Beast { id = "troll", name = "森林巨魔", model = "m_warrok", arm = "w_mace", armK = 2.0f, H = 2.95f, hp = 330, dmg = 32, speed = 4.6f, reach = 3.2f, coins = 46, heavy = true, gore = 1.35f, turn = 150, wh = "whGiant", moves = new[] { M("G1", H_, 0, 3.6f), M("G2", H_, 0, 3.6f), M("M5", Mv.Slam, 0, 3.6f, 1.2f, .85f, 3.2f), M("GKick", H_, 0, 2.6f, .6f, 1, 3, 1, 0, .4f) } });
            A(new Beast { id = "treant", name = "樹人", model = "m_treant", H = 3.7f, hp = 380, dmg = 30, speed = 3.0f, sight = 18, reach = 3.6f, coins = 50, gore = 0, mat = 3, turn = 120, pitch = .62f, wh = "whGiant", moves = new[] { M("M2", H_, 0, 4, 1, .75f), M("M1", H_, 0, 4, 1, .75f), M("M5", Mv.Slam, 0, 4, 1.2f, .7f, 3.4f), C(M("MCast", Mv.Wave, 4, 13, .9f, .8f, 1.4f, 7), .35f, .9f, .25f) } });
            A(new Beast { id = "bones", name = "骷髏戰士", model = "m_bones", arm = "w_longsword", H = 1.84f, hp = 58, dmg = 14, speed = 4.4f, reach = 2, coins = 6, voice = "zombie", undead = true, mat = 1, gore = 0, wh = "whSword", moves = new[] { M("M1", H_, 0, 2.3f, 1, .95f), M("M2", H_, 0, 2.3f, 1, .95f), M("M6", H_, 0, 2.3f, 1, .95f) } });
            A(new Beast { id = "bonesAxe", name = "骷髏斧兵", model = "m_bones", arm = "w_vikingaxe", H = 1.88f, hp = 66, dmg = 17, speed = 4.2f, reach = 2, coins = 7, voice = "zombie", undead = true, mat = 1, gore = 0, wh = "whAxe", moves = new[] { M("M5", H_, 0, 2.3f), M("M1", H_, 0, 2.3f) } });
            A(new Beast { id = "bonesBow", name = "骷髏弓手", model = "m_bones", armL = "w_longbow", bow = true, H = 1.82f, hp = 44, dmg = 12, speed = 4, sight = 32, coins = 6, voice = "zombie", undead = true, mat = 1, gore = 0 });
            A(new Beast { id = "revenant", name = "亡靈騎士", model = "m_skeleton", arm = "w_claymore", H = 2.1f, hp = 210, dmg = 27, speed = 4.6f, reach = 2.9f, coins = 36, voice = "zombie", pitch = .75f, heavy = true, gore = .4f, wh = "whGreat", moves = new[] { M("G4", H_, 0, 3.2f), M("G5", H_, 0, 3.2f), M("G2", H_, 0, 3.4f), M("GSlide", H_, 2.8f, 5, 1.2f), M("GJump", Mv.Slam, 2.6f, 5, 1.4f, 1, 2.6f) } });
            // ── 首領：各有自己的招式、第二階段與戰利品 ──
            A(new Beast { id = "lich", name = "巫妖王 莫瑞斯", title = "沉月湖的守墓者", model = "m_lich", boss = true, caster = true, H = 2.95f, hp = 760, dmg = 30, speed = 3.2f, sight = 28, reach = 13, coins = 320, voice = "zombie", pitch = .55f, gore = 0, mat = 1, turn = 200, wh = "whPole", drop = 14, hasAura = true, aura = new Color(.35f, .9f, 1.3f), moves = new[] { C(M("MCast", Mv.Bolt, 3, 20, .8f, 1.05f, 3, 3), .4f, 1.0f, 1.5f), C(M("GRoar", Mv.Summon, 0, 20, 1, .9f, 3, 3, 0, .45f), .4f, 1.0f, 1.5f), C(M("MCast", Mv.Rain, 5, 22, .9f, .9f, 2.0f, 5, 0, .8f), .4f, 1.0f, 1.5f), C(M("M3", Mv.Nova, 0, 5, 1, 1, 5.5f, 1, 0, 1.6f), .4f, 1.0f, 1.5f), C(M("MCast", Mv.Blink, 0, 5, 1, 1.1f, 8, 1, 2, 1.2f), .4f, 1.0f, 1.5f) } });
            A(new Beast { id = "warchief", name = "獸人戰酋 格羅姆", title = "吞噬北境的戰鼓", model = "m_orc", boss = true, arm = "w_cleaver", armK = 1.35f, H = 2.65f, hp = 720, dmg = 32, speed = 5.4f, sight = 26, reach = 3.0f, coins = 260, pitch = .95f, wh = "whGreat", drop = 10, moves = new[] { M("M1", H_, 0, 3.4f), M("M2", H_, 0, 3.4f), M("M9", H_, 0, 3.4f, 1.15f), M("M5", Mv.Slam, 0, 3.6f, 1.25f, .95f, 3.2f), M("MJump", Mv.Slam, 3.5f, 8, 1.5f, 1, 3.4f), M("GRoar", Mv.Summon, 0, 20, 1, 1, 3, 2, 2, .4f), M("M7", H_, 0, 3.2f, .9f, 1.15f, 3, 1, 2) } });
            A(new Beast { id = "minotaur", name = "牛頭人 阿斯特里", title = "迷宮之主", model = "m_minotaur", boss = true, arm = "w_doubleaxe", armK = 1.45f, H = 3.0f, hp = 860, dmg = 36, speed = 5.0f, sight = 26, reach = 3.5f, coins = 300, heavy = true, turn = 170, pitch = .85f, wh = "whGiant", drop = 12, moves = new[] { M("G1", H_, 0, 4), M("G4", H_, 0, 4), M("G7", H_, 0, 4.2f, .9f), M("GSlide", Mv.Charge, 4.5f, 18, 1.4f, 1, 3, 1, 0, 1.8f), M("GJump", Mv.Slam, 3, 7, 1.5f, 1, 4), M("GRoar", Mv.Nova, 0, 5, .6f, 1.2f, 5, 1, 2, .6f) } });
            A(new Beast { id = "golem", name = "巨石魔像", title = "石陣沉睡的心臟", model = "m_golem", boss = true, H = 3.9f, hp = 1000, dmg = 38, speed = 3.2f, sight = 24, reach = 3.8f, coins = 300, gore = 0, mat = 4, turn = 110, pitch = .5f, wh = "whGiant", drop = 13, hasAura = true, aura = new Color(.2f, 1.1f, 1.3f), moves = new[] { M("M5", Mv.Slam, 0, 4.4f, 1.2f, .72f, 4), M("M2", H_, 0, 4.4f, 1, .75f), M("M1", H_, 0, 4.4f, 1, .75f), M("MCast", Mv.Rock, 7, 30, 1.1f, .85f, 2.8f, 1, 0, 1.4f), C(M("M5", Mv.Wave, 4, 16, 1, .8f, 1.6f, 9), .2f, 1.1f, 1.3f), C(M("MRoar", Mv.Nova, 0, 6, 1.1f, .9f, 7, 1, 2), .2f, 1.1f, 1.3f) } });
            A(new Beast { id = "cyclops", name = "獨眼巨人 波魯", title = "東岸的投石者", model = "m_cyclops", boss = true, arm = "w_hammer", armK = 1.7f, H = 4.2f, hp = 980, dmg = 38, speed = 4.2f, sight = 32, reach = 4.2f, coins = 290, heavy = true, gore = 1.5f, turn = 120, pitch = .7f, wh = "whGiant", drop = 15, moves = new[] { M("G1", Mv.Slam, 0, 4.8f, 1.1f, .85f, 3.6f), M("G2", H_, 0, 4.8f, 1, .85f), M("GKick", H_, 0, 3.4f, .7f, .9f), M("MCast", Mv.Rock, 7, 34, 1.1f, .9f, 3, 1, 0, 1.8f), M("GJump", Mv.Slam, 4, 8, 1.4f, .85f, 5), M("MCast", Mv.Rock, 6, 34, .8f, .9f, 2.4f, 3, 2) } });
            A(new Beast { id = "stag", name = "鹿角魔 埃爾克", title = "千年古樹流出的惡夢", model = "m_maw", boss = true, H = 3.0f, hp = 820, dmg = 32, speed = 6.4f, sight = 28, reach = 3.0f, coins = 280, voice = "growl", pitch = .5f, idle = "MCrouch", wh = "whCurve", drop = 7, moves = new[] { M("M8", H_, 0, 3.4f, .9f, 1), M("M9", H_, 0, 3.4f, 1, 1), M("M7", H_, 0, 3.4f, .9f, 1.05f), M("GSlide", Mv.Charge, 4, 16, 1.3f, 1.1f, 3, 1, 0, 1.6f), M("MJump", Mv.Slam, 3, 8, 1.3f, 1, 3), C(M("MRoar", Mv.Wave, 4, 16, .9f, 1, 1.5f, 9, 2), .7f, .2f, 1.0f) } });
            A(new Beast { id = "vampire", name = "血伯爵 凡恩", title = "只在紅葉深處設宴", model = "m_vampire", boss = true, arm = "w_estoc", armK = 1.1f, H = 2.15f, hp = 640, dmg = 28, speed = 5.8f, sight = 26, reach = 2.7f, coins = 300, voice = "hurt", pitch = .62f, wh = "whThin", drop = 9, hasAura = true, aura = new Color(1.2f, .12f, .10f), moves = new[] { M("M10", H_, 0, 3, .9f, 1.1f), M("M4", H_, 0, 3.4f, 1.1f, 1.05f), M("M6", H_, 0, 3, .9f, 1.1f), M("K2", H_, 0, 3, 1, 1.05f), C(M("M3", Mv.Blink, 4, 22, 1.2f, 1.05f, 2.2f, 1, 0, 1.6f), 1.3f, .12f, .10f), C(M("MCast", Mv.Bolt, 5, 20, .6f, 1.1f, 3, 5, 2), 1.3f, .12f, .10f) } });
            A(new Beast { id = "ronin", name = "流浪劍客 玄", title = "從東方走到世界盡頭的人", model = null, boss = true, arm = "w_katana", H = 1.86f, hp = 560, dmg = 30, speed = 6.0f, sight = 24, reach = 2.7f, coins = 260, voice = "hurt", pitch = .85f, wh = "whThin", drop = 6, moves = new[] { M("K1", H_, 0, 3.2f, 1, 1.1f), M("K2", H_, 0, 3.2f, 1, 1.1f), M("K3", H_, 0, 3.2f, 1.2f, 1.05f), M("M4", H_, 2.4f, 4.6f, 1.2f, 1.15f), M("MJump", H_, 3, 6, 1.4f, 1.15f), M("M7", H_, 0, 3, .8f, 1.25f, 3, 1, 2), C(M("K3", Mv.Blink, 3.5f, 14, 1.3f, 1.1f, 2, 1, 2, 1.2f), .8f, .9f, 1.1f) } });
            A(new Beast { id = "icetroll", name = "冰霜巨魔 赫拉", title = "龍脊峰下的白色死神", model = "m_icetroll", boss = true, H = 3.7f, hp = 900, dmg = 36, speed = 4.8f, sight = 28, reach = 3.8f, coins = 280, gore = 1.2f, turn = 150, pitch = .6f, wh = "whGiant", drop = 17, hasAura = true, aura = new Color(.6f, .9f, 1.3f), moves = new[] { M("M1", H_, 0, 4.2f, 1, .85f), M("M2", H_, 0, 4.2f, 1, .85f), M("M5", Mv.Slam, 0, 4.2f, 1.2f, .82f, 4), C(M("GRoar", Mv.Wave, 4, 18, 1, 1, 1.6f, 10), .6f, .95f, 1.4f), M("GSlide", Mv.Charge, 5, 16, 1.3f), C(M("MRoar", Mv.Rain, 0, 20, .9f, .9f, 2.2f, 7, 2), .6f, .95f, 1.4f) } });
            A(new Beast { id = "demon", name = "惡魔領主 巴爾薩", title = "封印在世界盡頭的火", model = "m_demonlord", boss = true, arm = "w_claymore", armK = 1.55f, H = 3.4f, hp = 1300, dmg = 40, speed = 5.2f, sight = 30, reach = 4.0f, coins = 900, heavy = true, voice = "dragon", pitch = .8f, wh = "whGiant", drop = 11, hasAura = true, aura = new Color(1.5f, .42f, .10f), moves = new[] { M("G4", H_, 0, 4.6f), M("G5", H_, 0, 4.6f), M("G2", H_, 0, 4.6f, 1.1f), M("GJump", Mv.Slam, 3, 9, 1.4f, 1, 4.4f), M("G1", Mv.Wave, 5, 18, 1, 1, 1.7f, 10), M("MCast", Mv.Bolt, 6, 26, .8f, 1.1f, 3, 3), M("GRoar", Mv.Nova, 0, 6, 1.1f, 1, 7, 1, 2), M("MCast", Mv.Rain, 0, 26, 1, 1, 2.4f, 8, 2) } });
        }
        /// 首領的巢穴編號（與 WorldMap.Lairs 對應）
        public Beast Champion(int i)
        {
            var b=(Beast)MemberwiseClone();
            b.boss=true;
            b.name=Provinces.Titles[5+i];
            b.title=new[]{"裂牙獵場之主","灰燼祭壇的守火人","冬誓王塚的最後衛士"}[i];
            b.H*=1.18f;b.hp=460+110*i;b.coins=100+20*i;b.dmg=20+2*i;
            b.sight=25;b.hasAura=true;
            b.aura=i==0?new Color(.8f,.52f,.18f):i==1?new Color(1,.24f,.04f):new Color(.25f,.65f,1);
            var skill=i==0?new Move("MJump",Mv.Charge,3,10,1.25f,1.1f):
                      i==1?new Move("MCast",Mv.Rain,3,18,1,.85f){n=4,R=2.5f}:
                      new Move("GJump",Mv.Nova,0,5,1.2f,.85f){R=5.5f};
            skill.phase=2;skill.col=b.aura;skill.w=3;
            b.moves=new Move[moves.Length+1];moves.CopyTo(b.moves,0);b.moves[moves.Length]=skill;
            return b;
        }
        public static readonly string[] Lair = { "warchief", "minotaur", "golem", "cyclops", "stag", "vampire", "ronin", "icetroll", "demon" };

        static readonly Dictionary<string, RigDef> defs = new Dictionary<string, RigDef>();
        public RigDef Def()
        {
            string key = model + arm + armL + armK; if (defs.TryGetValue(key, out var d)) return d; if (model == null) { var k = Gear.Outfit(9); k.shield = -1; Gear.SetArm(k, 6); return defs[key] = Models.Human(k); }
            return defs[key] = Models.Monster(Mod.Get(model), arm, armL, armK);
        }
        public float Scale { get { return model == null ? H / 1.80f : H / Mod.Get(model).hi.y; } }
        public Snd Whoosh { get { return G.sfx.Wh(wh); } }
        public void Voice(Vector3 p, float v, float pt, float range) { var s = G.sfx; var c = voice == "goblin" ? s.hurt : voice == "zombie" ? s.zombie : voice == "growl" ? s.growl : voice == "hurt" ? s.hurt : voice == "dragon" ? s.roar : s.troll; s.At(c, p, v, pt * pitch, range); }
    }

    public static partial class Models
    {
        /// 現成怪物模型 → 可動的骨架：關節用牠自己的比例
        public static RigDef Monster(Mod q, string arm, string armL, float armK)
        {
            var bm = new BodyMesh { joint = q.joint }; var sk = new Skin(bm, 0); sk.Append(q); var d = new RigDef { skin = sk }; var J = q.joint; Vector3 Lo(int b) { int p = Motion.Parent[b]; if (p < 0) return J[b]; var c = Motion.Bind[p]; return new Quaternion(-c.x, -c.y, -c.z, c.w) * (J[b] - J[p]); }
            for (int b = 0; b < Motion.N; b++) { var o = Lo(b); d.Add(Motion.Bones[b], Motion.Parent[b], o.x, o.y, o.z); }
            // A monster's hand can be much larger or offset from the humanoid wrist.
            // Use the central band of its weighted palm, filtering claws and armour outliers.
            Vector3 Grip(int joint,Vector3 basis){
                float length=Mathf.Clamp(q.hand,.05f,.31f);
                var origin=basis*(length/.095f);
                Vector3 center=Vector3.zero;float total=0;
                for(int i=0;i<q.p.Length;i++){
                    int slot=i*3;
                    if(q.b[slot]!=joint||q.w[slot]<112)continue;
                    var v=Quaternion.Inverse(Motion.Bind[joint])*(q.p[i]-J[joint]);
                    var d=(v-origin).magnitude/length;
                    if(d>1.4f)continue;
                    float w=1/(.25f+d*d);center+=v*w;total+=w;
                }
                return total>1?Vector3.Lerp(origin,center/total,.87f):origin;
            }
            var gr=arm!=null?Grip(Motion.HandR,BodyMesh.GripR):default;
            var gl=armL!=null?Grip(Motion.HandL,BodyMesh.GripL):default;
            if (arm != null) d.Add("heldR", Motion.HandR, gr.x, gr.y, gr.z, b => { bool blade = arm != "w_vikingaxe" && arm != "w_doubleaxe" && arm != "w_hammer" && arm != "w_mace" && arm != "w_halberd"; b.Push((blade ? Mat.RX(94) * Mat.RY(90) : Mat.RX(94)) * Mat.S(armK)); b.White(); b.Put(arm); b.Pop(); });
            if (armL != null) { int bw = d.Add("heldL", Motion.HandL, gl.x, gl.y, gl.z, b => { b.White(); b.Put(armL); }); d.Add("arrow", bw, 0, -.05f, 0, b => { b.Tint(0xa89878); b.Loft2(V(0, .52f, 0), V(0, -.26f, 0), .011f, .011f, .011f, .011f, L.Plank, 5); }); }
            return d;
        }
    }

    /// 首領與法術怪的特殊招式：法球、投石、地面爆發，以及掉在地上的戰利品
    public class Magic : MonoBehaviour
    {
        class Orb { public Transform t; public Vector3 v; public float dmg, life, home, R; public Color col; public bool rock; public Lamps.Lamp lamp; }
        class Zone { public Vector3 p; public float t, dur, R, dmg; public Color col; public bool ice; }
        class Drop { public Transform t; public Vector3 p; public int coins, potion, arm; public Lamps.Lamp lamp; public float age; public string label; }
        static readonly List<Orb> orbs = new List<Orb>(); static readonly List<Zone> zones = new List<Zone>(); static readonly List<Drop> drops = new List<Drop>(); static Magic inst; static Mesh orbM, rockM; static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); static readonly Stack<Lamps.Lamp> free = new Stack<Lamps.Lamp>();
        public static void Reset() { orbs.Clear(); zones.Clear(); drops.Clear(); free.Clear(); orbM = rockM = null; meshes.Clear(); inst = new GameObject("法術").AddComponent<Magic>(); }
        static Lamps.Lamp Light(Color c, float range) { var l = free.Count > 0 ? free.Pop() : G.lamps.Add(Vector3.zero, range, c, true); l.col = c; l.range = range; l.power = 1; return l; }
        static void Off(Lamps.Lamp l) { if (l == null) return; l.power = 0; l.follow = null; l.p = new Vector3(0, -500, 0); free.Push(l); }
        static GameObject Body(string n, Mesh m, Vector3 p) { var go = new GameObject(n) { layer = G.LayerActor }; go.transform.SetParent(inst.transform, false); go.transform.position = p; go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = G.mat; return go; }
        public static void Bolt(Vector3 a, Vector3 dir, float speed, float dmg, Color c, float home)
        {
            if (!orbM) { var b = new MB { ts = 1 }; b.White(); b.emis = 2; b.Blob(0, 0, 0, .13f, .13f, .13f, 2, 0, 1, L.Flat); orbM = b.Build("法球"); }
            var o = new Orb { v = dir * speed, dmg = dmg, col = c, home = home, lamp = Light(c, 8), t = Body("法球", orbM, a).transform }; orbs.Add(o); G.sfx.At(G.sfx.Wh("whThin"), a, .8f, .6f, 40);
        }
        public static void Rock(Vector3 a, Vector3 to, float dmg, float R)
        {
            if (!rockM) { var b = new MB { ts = 1 }; b.Tint(0x8a857c); b.Blob(0, 0, 0, .55f, .48f, .52f, 2, .22f, 7, L.Rock); rockM = b.Build("巨石"); }
            float d = new Vector2(to.x - a.x, to.z - a.z).magnitude, T = Mathf.Clamp(d / 17, .7f, 1.9f); var v = (to - a) / T + Vector3.up * (9 * T * .5f * 1.4f); orbs.Add(new Orb { v = v, dmg = dmg, R = R, rock = true, t = Body("巨石", rockM, a).transform });
        }
        public static void Burst(Vector3 p, float delay, float R, float dmg, Color c) { p.y = WorldMap.Height(p.x, p.z); zones.Add(new Zone { p = p, t = delay, dur = delay, R = R, dmg = dmg, col = c }); }
        /// 地面震波：立刻結算
        public static void Slam(Vector3 p, float R, float dmg, Color? c = null)
        {
            G.fx.Dust(p, (int)(10 + R * 6)); for (int i = 0; i < R * 5; i++) { float a = i * 6.283f / (R * 5); var q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * .7f; if (i % 2 == 0) G.fx.Chips(q + Vector3.up * .1f, new Color(.42f, .36f, .28f), 2); if (c.HasValue) G.fx.Sparkle(q + Vector3.up * .3f, c.Value, 2); }
            var pp = G.player.transform.position; var d = pp - p; float dy = Mathf.Abs(d.y); d.y = 0; float m = d.magnitude; if (m < 30) { G.cam.shake = Mathf.Max(G.cam.shake, .9f * (1 - m / 34)); G.sfx.At(G.sfx.dragonLand, p, 1, 1.15f, 70); } if (m < R && dy < 1.6f) G.player.combat.Hurt(dmg * Mathf.Lerp(1, .6f, m / R), p);
        }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || !G.player) return; var pl = G.player.transform.position; var chest = pl + Vector3.up * 1.1f;
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i]; o.life += dt; var p = o.t.position; if (o.rock) { o.v += Vector3.down * 12.6f * dt; o.t.Rotate(140 * dt, 90 * dt, 0); } else { if (o.life > .15f) o.v = Vector3.RotateTowards(o.v, (chest - p).normalized * o.v.magnitude, o.home * dt, 0); if (Random.value < dt * 40) G.fx.Sparkle(p, o.col, 1); }
                var q = p + o.v * dt; bool end = o.life > 7; bool wall = Physics.Raycast(p, o.v.normalized, out var h, o.v.magnitude * dt + .2f, 1); if (wall) q = h.point; if (q.y < WorldMap.Height(q.x, q.z) + (o.rock ? .3f : .05f)) wall = true;
                if (o.rock) { if (wall) { Slam(q, o.R, o.dmg); G.sfx.At(G.sfx.stone, q, 1, .6f, 60); end = true; } } else { var d = q - chest; if (d.sqrMagnitude < .42f) { if (G.player.combat.Hurt(o.dmg, pl - o.v)) end = true; } if (wall) end = true; if (end) { G.fx.Sparkle(q, o.col, 12); G.sfx.At(G.sfx.hitGore, q, .5f, 1.5f, 30); } }
                if (end) { Destroy(o.t.gameObject); Off(o.lamp); orbs.RemoveAt(i); } else { o.t.position = q; if (o.lamp != null) o.lamp.p = q; }
            }
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i]; z.t -= dt; if (z.t > 0) { if (z.t < 1.1f && Random.value < dt * 26) { float a = Random.value * 6.283f; G.fx.Sparkle(z.p + new Vector3(Mathf.Cos(a), .05f, Mathf.Sin(a)) * z.R, z.col, 1); } continue; }
                zones.RemoveAt(i); G.fx.Sparkle(z.p + Vector3.up * .5f, z.col, 10); for (int k = 0; k < 14; k++) G.fx.Ember(z.p + Random.insideUnitSphere * z.R * .6f + Vector3.up * .6f); G.fx.Dust(z.p, 6); G.sfx.At(G.sfx.dragonStep, z.p, .9f, 1.2f, 46); var d = pl - z.p; float dy = Mathf.Abs(d.y); d.y = 0; if (d.magnitude < z.R && dy < 2) G.player.combat.Hurt(z.dmg, z.p);
            }
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i]; d.age += dt; d.t.Rotate(0, (d.arm >= 0 ? 50 : 24) * dt, 0, Space.World); d.t.position = d.p + Vector3.up * (.12f + .05f * Mathf.Sin(d.age * 2.2f)) * (d.arm >= 0 ? 6 : 1); if (Random.value < dt * 5) G.fx.Sparkle(d.p + Vector3.up * .5f, d.lamp.col, 1);
                bool take = d.age > .7f && (pl - d.p).sqrMagnitude < 2.6f * 2.6f && !G.player.combat.dead; if (!take && d.age < 240) continue; if (take) Take(d); Destroy(d.t.gameObject); Off(d.lamp); drops.RemoveAt(i);
            }
        }
        static void Take(Drop d)
        {
            var s = G.hud.save; if (d.coins > 0) { s.coins += d.coins; G.player.combat.Popup(d.p + Vector3.up * 1.2f, "+" + d.coins + " 金幣", new Color(1, .82f, .3f), 24); G.sfx.Play(G.sfx.coin, .7f); } if (d.potion > 0) { s.potions = Mathf.Min(9, s.potions + d.potion); G.hud.Toast("撿到治療藥水 ×" + d.potion + "（按 Z 喝）"); G.sfx.Play(G.sfx.drip, .8f, 1.3f); }
            if (d.arm >= 0) { bool isNew = (s.arms >> d.arm & 1) == 0; s.arms |= 1L << d.arm; var a = Gear.Arms[d.arm]; G.hud.Big("獲得 " + a.name, isNew ? a.note + "　按 G 換上" : "你已經有一把了，換成 200 金幣"); if (!isNew) s.coins += 200; G.sfx.Play(G.sfx.discover, .9f); G.sfx.Play(G.sfx.bladeRing, .4f); G.hud.Save(); }
        }
        static Mesh Get(string n, float scale, bool lie) { string key = n + lie; if (meshes.TryGetValue(key, out var m) && m) return m; var b = new MB { ts = 1 }; b.White(); if (Mod.Has(n)) b.Put(n, 0, 0, 0, 0, scale); else { b.Tint(0x8a6a3c); b.Blob(0, .12f, 0, .14f, .13f, .14f, 2, .1f, 3, L.Leather); } return meshes[key] = b.Build(n); }
        public static void Spill(Vector3 p, int coins, int potion, int arm)
        {
            void Put(string mesh, float sc, Vector3 off, Color c, float range, int co, int po, int ar) { var q = p + off; q.y = Mathf.Max(WorldMap.Height(q.x, q.z), p.y - .4f); var go = Body("戰利品", Get(mesh, sc, ar >= 0), q); drops.Add(new Drop { t = go.transform, p = q, coins = co, potion = po, arm = ar, lamp = Light(c, range) }); drops[drops.Count - 1].lamp.p = q + Vector3.up * .6f; }
            if (coins > 0) Put("p_pouch", 1, Random.insideUnitSphere * .5f, new Color(1.0f, .78f, .30f), 4, coins, 0, -1); if (potion > 0) Put("p_potion", 1, Random.insideUnitSphere * .8f, new Color(1.0f, .22f, .20f), 4, 0, potion, -1); if (arm >= 0) Put(Gear.Arms[arm].model, 1, new Vector3(0, 0, 0), new Color(1.3f, .95f, .45f), 9, 0, 0, arm);
        }
    }
}
