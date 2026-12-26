using UnityEngine;

namespace Medieval
{
    /// 可更換的中世紀裝備
    public static class Gear
    {
        public static readonly string[] Names = { "旅人", "王國騎士", "聖殿騎士", "黑騎士", "森林遊俠", "北境戰士", "艾登堡國王", "城門衛兵", "吟遊詩人", "流浪騎士", "聖騎士", "黑暗騎士" };
        public static readonly string[] Notes = { "皮甲與長劍，輕便好走", "全身板甲、尖嘴面甲盔與盾", "霧面鋼甲、白罩袍與大盔", "漆黑板甲與戰斧", "兜帽斗篷與長弓", "毛皮、護目盔與戰斧", "王冠、毛領與寶劍", "霧面鋼甲、罩袍與長戟", "羽毛帽、短劍與提燈", "纏布長尾盔、單邊鐵臂與破舊長披風", "鍍金鑲邊的全身板甲、聖殿之劍與十字盾", "磨損的板甲、暗紅戰袍與雙手大劍" };
        /// 武器清單：名稱、類型、模型、傷害、速度、距離、動作風格（1 武士刀 2 刺劍 3 鈍器）、雙手時左手位置、取得方式
        public class Arm { public string name, model, note, from; public string wh = "whSword"; public Weapon type; public float dmg = 1, speed = 1, reach = 1, left = .42f; public int style; }
        public static readonly Arm[] Arms = {
            new Arm { name = "空手", type = Weapon.None, wh = "whSmall", note = "拳腳功夫" },
            new Arm { name = "騎士長劍", type = Weapon.Sword, model = "w_longsword", note = "平衡的雙刃直劍" },
            new Arm { name = "北境戰斧", type = Weapon.Axe, model = "w_vikingaxe", wh = "whAxe", note = "單手斧，又重又狠" },
            new Arm { name = "獵人長弓", type = Weapon.Bow, model = "w_longbow", note = "按住左鍵拉弓" },
            new Arm { name = "衛兵長戟", type = Weapon.Halberd, model = "w_halberd", wh = "whPole", note = "攻擊距離長" },
            new Arm { name = "聖殿之劍", type = Weapon.Sword, model = "w_paladin", dmg = 1.15f, note = "刻有十字的祝聖長劍" },
            new Arm { name = "東方武士刀", type = Weapon.Sword, model = "w_katana", wh = "whThin", dmg = .96f, speed = 1.16f, style = 1, note = "出刀極快的彎刃", from = "流浪劍客" },
            new Arm { name = "沙漠彎刀", type = Weapon.Sword, model = "w_scimitar", wh = "whCurve", dmg = 1.0f, speed = 1.08f, style = 1, note = "黃金獸首護手", from = "盜匪頭目" },
            new Arm { name = "騎兵軍刀", type = Weapon.Sword, model = "w_saber", wh = "whCurve", dmg = .92f, speed = 1.14f, style = 1, note = "輕巧俐落" },
            new Arm { name = "決鬥刺劍", type = Weapon.Sword, model = "w_estoc", wh = "whThin", dmg = 1.02f, speed = 1.10f, reach = 1.12f, style = 2, note = "以突刺為主的細長劍", from = "血伯爵" },
            new Arm { name = "獸骨斬刀", type = Weapon.Sword, model = "w_cleaver", wh = "whGreat", dmg = 1.35f, speed = .86f, style = 3, note = "獸人用骨刺綁成的巨刃", from = "獸人戰酋" },
            new Arm { name = "雙手大劍", type = Weapon.Halberd, model = "w_claymore", wh = "whGreat", dmg = 1.25f, speed = .96f, reach = .86f, left = -.165f, note = "橫掃一片的巨劍" },
            new Arm { name = "惡魔雙刃斧", type = Weapon.Halberd, model = "w_doubleaxe", wh = "whGreat", dmg = 1.55f, speed = .84f, reach = .84f, left = .30f, note = "刃面刻著血紋", from = "牛頭人" },
            new Arm { name = "碎骨戰鎚", type = Weapon.Halberd, model = "w_hammer", wh = "whBlunt", dmg = 1.6f, speed = .80f, reach = .80f, left = .28f, note = "能把板甲敲凹", from = "巨石魔像" },
            new Arm { name = "釘頭錘", type = Weapon.Sword, model = "w_mace", wh = "whBlunt", dmg = 1.12f, speed = .96f, reach = .90f, style = 3, note = "對骷髏特別有效" },
            new Arm { name = "流星鏈錘", type = Weapon.Sword, model = "w_flail", wh = "whFlail", dmg = 1.28f, speed = .88f, style = 3, note = "帶刺鐵球", from = "獨眼巨人" },
            new Arm { name = "長矛", type = Weapon.Halberd, model = "w_spear", wh = "whPole", dmg = 1.05f, speed = 1.06f, reach = 1.06f, note = "攻守兼備的長柄" },
            new Arm { name = "匕首", type = Weapon.Dagger, model = "w_dagger", wh = "whSmall", dmg = 2.0f, speed = 1.34f, style = 2, note = "近身快刺" } };
        public static readonly string[] ShieldNames = { "騎士盾", "鳶形盾", "圓木盾", "鐵圓盾", "聖殿十字盾" }, ShieldMods = { "s_heater", "s_kite", "s_viking", "s_buckler", "s_paladin" };
        public static Look SetArm(Look k, int i) { var a = Arms[Mathf.Clamp(i, 0, Arms.Length - 1)]; k.arm = i; k.weapon = a.type; k.wm = a.model; return k; }
        public static readonly string[] Hairs = { "短髮", "長髮", "光頭", "馬尾", "麻花辮", "及肩", "後梳", "凌亂長髮", "盤髮", "編髮盤起", "側分", "鬆散編髮", "中分長直髮", "自然長捲髮", "低束馬尾", "雙麻花辮", "齊瀏海短髮", "內彎短髮", "斜切短髮", "遊俠短髮", "髮帶束髮", "法式編髮", "微亂短髮", "俐落短髮", "貼鬢短髮", "層次短髮", "侍從短髮" }, Beards = { "無", "短鬍", "落腮鬍", "小鬍子", "山羊鬍", "維京長鬍" }, Faces = { "臉型一", "臉型二", "臉型三", "臉型四", "臉型五" }, HairNames = { "棕色", "深棕", "黑色", "赤褐", "金色", "灰色", "銀白", "紅棕" }, SkinNames = { "白皙", "自然", "小麥", "古銅", "棕色", "深色" };
        public static readonly int[] HairC = { 0x5a3e28, 0x3a281c, 0x262220, 0x6e3a20, 0xa8844c, 0x6c6864, 0xb8b4ac, 0x7c3c24 }, SkinC = { 0xf0ccaa, 0xe4b48e, 0xcc9a70, 0xa87850, 0x7e5638, 0x553828 };
        public static Look Outfit(int i)
        {
            switch (i)
            {
                case 1: return new Look { armor = 3, hat = 6, cape = 0xa82838, weapon = Weapon.Sword, shield = 0xa82838, shield2 = 0xf0e0b0, emblem = 1, hair = 0x6a4228, metal = 0xd0d6e0 };
                case 2: return new Look { armor = 2, hat = 4, tabard = 0xf0ece0, trim = 0xb02838, cape = 0xe8e4d8, weapon = Weapon.Sword, shield = 0xf0ece0, shield2 = 0xb02838, hair = 0x3a2a20 };
                case 3: return new Look { armor = 3, hat = 9, cape = 0x2a1420, metal = 0x4c4e5a, trim = 0xa83038, weapon = Weapon.Axe, shield = 0x26262e, shield2 = 0xa83038, emblem = 2, top = 0x24242c, pants = 0x24242c, hair = 0x201a1a };
                case 4: return new Look { armor = 1, hat = 3, cape = 0x3c5a3c, top = 0x4a5a3a, weapon = Weapon.Bow, bag = true, hair = 0x7a4a28, pants = 0x4a4030 };
                case 5: return new Look { armor = 2, hat = 9, fur = 0x8a7458, cape = 0x5a4a3c, weapon = Weapon.Axe, beard = 2, hair = 0xb06a30, metal = 0x929aa6, shield = 0x7a3a30, shield2 = 0xd8c8a0, emblem = 2, bulk = 1.08f };
                case 6: return new Look { armor = 1, hat = 5, fur = 0xf4f0e8, cape = 0x7a2048, top = 0x6a2a5a, beard = 1, hair = 0x7a6a58, weapon = Weapon.Sword, metal = 0xe8dca8 };
                case 7: return new Look { armor = 2, hat = 2, tabard = 0x9a3038, trim = 0xe8c860, emblem = 2, weapon = Weapon.Halberd, hair = 0x4a3020 };
                case 8: return new Look { hat = 7, top = 0x3a7a78, cape = 0xc08a30, trim = 0xf0d070, weapon = Weapon.Sword, lantern = true, bag = true, hair = 0x9a5a28, hairStyle = 1, strap = true };
                case 9: return new Look { armor = 2, style = 1, hat = 6, cape = 0x6a645c, top = 0x6e665a, pants = 0x3c3834, boots = 0x3a2c22, metal = 0xa0a3a8, trim = 0xa08050, weapon = Weapon.Sword, lantern = true, hair = 0x2e2824, beard = 1 };
                case 10: return SetArm(new Look { full = "c_paladin", armor = 3, hat = 4, shield = 0x8a8a90, sm = "s_paladin", metal = 0xb0b4ba, trim = 0xb08a40, hair = 0x3a2a20 }, 5);
                case 11: return SetArm(new Look { full = "c_darkknight", armor = 3, hat = 4, cape = 0x241c1e, trim = 0x5a1c20, metal = 0x6a6c72, hair = 0x201a1a }, 11);
                default: return new Look { armor = 1, cape = 0x9c2a38, weapon = Weapon.Sword, top = 0x3a62a4, hair = 0x6a4228, bag = true, lantern = true };
            }
        }
        /// 依存檔組合：整套 + 個別調整
        public static Look Build(SaveData s)
        {
            var k = Outfit(s.outfit); k.exact = true; k.female = s.female; k.face = s.face; k.build = s.build * 2 - 1; k.tall = s.tall * 2 - 1; k.hairStyle = Mathf.Clamp(s.hairS, 0, Hairs.Length - 1); k.hair = HairC[Mathf.Clamp(s.hairC, 0, HairC.Length - 1)]; k.beard = Mathf.Clamp(s.beardS, 0, Beards.Length - 1); k.skin = SkinC[Mathf.Clamp(s.skinC, 0, SkinC.Length - 1)]; if (s.noHat) k.hat = 0; if (s.noCape) { k.cape = -1; k.fur = -1; } if (s.weapon >= 0) SetArm(k, s.weapon); else if (k.wm == null) SetArm(k, k.weapon == Weapon.Sword ? s.outfit == 2 ? 5 : 1 : k.weapon == Weapon.Axe ? 2 : k.weapon == Weapon.Bow ? 3 : k.weapon == Weapon.Halberd ? 4 : 0); if (s.shieldM >= 0) k.sm = ShieldMods[Mathf.Clamp(s.shieldM, 0, 4)];
            if (s.shieldMode == 1) k.shield = -1; if (s.shieldMode == 2 && k.shield < 0) { k.shield = k.cape >= 0 ? k.cape : 0x3a62a4; k.shield2 = 0xf0e0b0; k.emblem = 1; } if (k.weapon == Weapon.Bow || k.weapon == Weapon.Halberd) k.shield = -1; if (k.weapon == Weapon.None) k.shield = -1; Wardrobe.Apply(k,s); return k;
        }
    }
}
