using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    // A zero nibble inherits the selected outfit. Old saves therefore keep their appearance.
    public static class Wardrobe
    {
        public static int At(int code,int slot) => (code >> (slot * 4)) & 15;
        public static int Set(int code,int slot,int value) => (code & ~(15 << (slot*4))) | ((value & 15) << (slot*4));
        public static void Apply(Look k, SaveData s)
        {
            k.parts = s.parts;
            int hat=At(s.parts,0), cloak=At(s.parts,6);
            if (s.noHat || hat == 5) k.hat=0;
            else if(hat>0) k.hat=4;
            if(cloak>0) { k.fur=-1; k.cape=cloak==1?0x812638:cloak==2?0x2e4358:cloak==3?0x314737:cloak==4?0x28252a:-1; }
            if(s.noCape) k.cape=k.fur=-1;
            if(At(k.parts,1)>0) k.tabard=-1;
        }
        static int Area(Vector3 p)
        {
            float x=Mathf.Abs(p.x);
            if(p.y<.25f) return 5;
            if(p.y<.945f) return 4;
            if(p.y>1.17f && x>.174f) return x>.403f?3:2;
            return 1;
        }
        static int Source(Look k, Vector3 p)
        {
            int a=At(k.parts,Area(p));
            return a>0?a:k.full=="c_paladin"?1:k.full=="c_darkknight"?2:0;
        }
        // Include boundary triangles on each side to keep the backing cloth covered when flexing.
        static void Select(Skin sk, Look k,int first,int source)
        {
            var t=sk.mb.t; var v=sk.mb.v;
            int o=first;
            for(int i=first;i<t.Count;i+=3)
            {
                int a=t[i],b=t[i+1],c=t[i+2];
                if (a>=sk.skinV && Source(k,v[a])!=source && Source(k,v[b])!=source && Source(k,v[c])!=source) continue;
                t[o++]=a;t[o++]=b;t[o++]=c;
            }
            t.RemoveRange(o,t.Count-o);
        }
        public static void Assemble(Skin sk,Look k)
        {
            int body=k.parts & 0xfffff0;
            if(body!=0 || k.full!=null)
            {
                // Preserve the common lining and skeleton. Each plate is an outer layer.
                Select(sk,k,0,0);
                for(int set=1;set<=2;set++)
                {
                    string key=set==1?"c_paladin":"c_darkknight";
                    bool use=false;
                    for(int i=1;i<=5;i++) { int slot=At(body,i); use|=slot==set || (slot==0 && k.full==key); }
                    if(!use) continue;
                    int before=sk.mb.t.Count;
                    sk.Append(Mod.Get(key));
                    Select(sk,k,before,set);
                }
            }
            if(k.hat==0)return;
            int h=At(k.parts,0);
            string helm=h==1?"c_paladin_h":h==2?"c_darkknight_h":h==0&&k.full!=null?k.full+"_h":null;
            if(helm!=null && Mod.Has(helm)){sk.NeckBegin();sk.Append(Mod.Get(helm));sk.NeckEnd();}
        }
        public static bool Helmet(MB b,Look k)
        {
            if(k.hat==0)return false;
            int h=At(k.parts,0);
            if(h==3 || h==4)
            {
                b.White(); b.Put(h==3?"h_greathelm":"h_bascinet",0,-.072f,.012f,0,.91f);
                return true;
            }
            return k.full!=null || h==1 || h==2;
        }
    }
    public partial class Hud
    {
        static readonly string[] slots={"頭盔","胸甲","肩甲","手甲","腿甲","戰靴","披風"};
        static readonly string[] helms={"隨套裝","聖騎士","黑暗騎士","十字大盔","尖頂面盔","不戴"};
        static readonly string[] plates={"隨套裝","聖騎士","黑暗騎士"};
        static readonly string[] cloaks={"隨套裝","酒紅","靛藍","松綠","墨黑","不穿"};
        void DrawParts(float x,float y,float W)
        {
            Text(x+30,y+90,500,46,"底層套裝　"+Gear.Names[save.outfit],24,Gold);
            bool changed=false;
            for(int i=0;i<slots.Length;i++)
            {
                float row=y+158+i*83;
                string[] opts=i==0?helms:i==6?cloaks:plates;
                int v=Wardrobe.At(save.parts,i)%opts.Length;
                Text(x+34,row,100,55,slots[i],24,Paper,TextAnchor.MiddleLeft);
                int d=Button(x+148,row,62,55,"‹")?-1:0;
                if(Button(x+466,row,62,55,"›"))d=1;
                Text(x+212,row,252,55,(i==0 && save.noHat)?"不戴":i==6 && save.noCape?"不穿":opts[v],26,v>0?Gold:Paper);
                if(d==0)continue;
                if(i==0) save.noHat=false;if(i==6)save.noCape=false;
                save.parts=Wardrobe.Set(save.parts,i,(v+opts.Length+d)%opts.Length);
                changed=true;
            }
            Text(x+22,y+746,516,46,"按住右鍵旋轉角色，切換套裝會重設混搭",19,Paper);
            if(Button(x+28,y+807,504,52,"恢復套裝")){save.parts=0;save.noHat=save.noCape=false;changed=true;}
            if(Button(x+28,y+872,504,52,"完成")) SetState(State.Play);
            if(changed){G.player.Equip();Store();}
        }
    }
}
