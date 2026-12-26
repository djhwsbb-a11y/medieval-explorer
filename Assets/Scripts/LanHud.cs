using UnityEngine;
using System.Collections.Generic;
namespace Medieval
{
    public partial class Hud
    {
        readonly LanLink link = new LanLink();
        List<LanAdapter> adapters;
        int adapter;
        bool networkMenu, credits;
        string hostIP = "";
        Rig guest;
        HumanAnim guestMotion;
        LanFrame costume;
        float nextCostume;
        static readonly string[] clips={"","M1","M2","M3","M4","M5","M6","M7","M8","M9","M10","G1","G2","G3","G4","G5","G6","G7","K1","K2","K3","MCast","MJump","GSlide","GJump","MKick","GKick"};
        static byte Byte01(float f) => (byte)Mathf.RoundToInt(Mathf.Clamp01(f)*255);
        static byte TimeByte(float f) => f<0 ? (byte)0 : (byte)(1+Mathf.RoundToInt(Mathf.Clamp01(f)*254));
        static float Fraction(byte v) => v==0?-1:(v-1)/254f;
        LanFrame Local()
        {
            var p=G.player;var c=p.combat;
            Vector3 q=p.transform.position,v=p.body.vel;
            return new LanFrame{
                X=q.x,Y=q.y,Z=q.z,Vx=v.x,Vy=v.y,Vz=v.z,Yaw=Mathf.Repeat(p.heading,360),
                Outfit=(byte)save.outfit, Weapon=(byte)p.look.arm,Face=(byte)save.face,
                Hair=(byte)save.hairS, HairColor=(byte)save.hairC, Beard=(byte)save.beardS,Skin=(byte)save.skinC,
                ShieldMode=(byte)save.shieldMode, ShieldModel=(byte)(save.shieldM+1),
                Build=Byte01(save.build),Tall=Byte01(save.tall),
                Flags=(byte)((p.drawn?1:0)|(save.female?2:0)|(save.noHat?4:0)|(save.noCape?8:0)),
                Mode=(byte)(p.mount?3:p.body.water?2:p.body.grounded?0:1),
                Mount=(byte)(p.mount is Dragon?2:p.mount?1:0),
                Clip=(byte)Mathf.Max(0,System.Array.IndexOf(clips,p.anim.atkClip)),
                Attack=TimeByte(c.atkT),Roll=TimeByte(c.rollT),Death=Byte01(p.anim.dead),
                Block=Byte01(c.block), Aim=Byte01(c.pull),Flinch=Byte01(p.anim.flinch)
            };
        }
        void ReleaseGuest()
        {
            guestMotion?.Dispose(); guestMotion=null;
            if(guest!=null && guest.root) Destroy(guest.root.gameObject);
            guest=null;
        }
        void OnDestroy(){ link.Dispose(); ReleaseGuest(); }
        void NetworkTick(float dt)
        {
            var before=link.State;
            if(before!=LanLink.Stage.Offline)link.Tick(Time.realtimeSinceStartupAsDouble,Local());
            if(before!=link.State){
                if(link.State==LanLink.Stage.Request)Toast("收到同行邀請，按 Esc 查看");
                if(link.State==LanLink.Stage.Linked)Toast("已連上同行者");
                if(link.State==LanLink.Stage.Offline)Toast(link.Notice);
            }
            if(!link.HasRemote){if(guest!=null)ReleaseGuest();return;}
            var f=link.Remote;
            var q=new Vector3(f.X,f.Y,f.Z);
            bool changed=costume.Outfit!=f.Outfit || costume.Weapon!=f.Weapon || (costume.Flags&14)!=(f.Flags&14) ||
                costume.Face!=f.Face || costume.Hair!=f.Hair || costume.Skin!=f.Skin || costume.HairColor!=f.HairColor ||
                costume.Beard!=f.Beard || costume.Build!=f.Build || costume.Tall!=f.Tall ||
                costume.ShieldMode!=f.ShieldMode || costume.ShieldModel!=f.ShieldModel;
            if(guest==null || (changed && Time.unscaledTime>=nextCostume))
            {
                ReleaseGuest(); nextCostume=Time.unscaledTime+1.5f;costume=f;
                var s=new SaveData{outfit=f.Outfit,weapon=f.Weapon,female=(f.Flags&2)!=0,noHat=(f.Flags&4)!=0,noCape=(f.Flags&8)!=0,
                    face=f.Face,hairS=f.Hair,hairC=f.HairColor,skinC=f.Skin,beardS=f.Beard,shieldMode=f.ShieldMode,
                    shieldM=f.ShieldModel-1,build=f.Build/255f,tall=f.Tall/255f};
                var k=Gear.Build(s);guest=Models.Human(k).Spawn("同行者",G.mat);
                G.SetLayer(guest.root,G.LayerActor); guest.root.position=q;
                guestMotion=new HumanAnim(guest){souls=true,weapon=k.weapon,leftOff=Gear.Arms[k.arm].left};
            }
            var t=guest.root;Vector3 gap=q-G.player.transform.position;
            bool visible=gap.sqrMagnitude<225*225 && gap.sqrMagnitude>.45f;
            if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
            if(!visible)return;
            float blend=1-Mathf.Exp(-16*dt);
            t.position=(t.position-q).sqrMagnitude>25?q:Vector3.Lerp(t.position,q,blend);
            t.rotation=Quaternion.Slerp(t.rotation,Quaternion.Euler(0,f.Yaw,0),blend);
            var a=guestMotion;bool drawn=(f.Flags&1)!=0;
            a.armed=drawn;a.twoHand=a.weapon==Weapon.Halberd;a.atk=Fraction(f.Attack);a.roll=Fraction(f.Roll);
            a.block=f.Block/255f;a.aim=f.Aim/255f;a.dead=f.Death/255f;a.flinch=f.Flinch/255f;
            a.atkClip=f.Clip>0 && f.Clip<clips.Length?clips[f.Clip]:null;
            guest.Active("heldR",drawn);guest.Active("heldL",drawn && a.weapon==Weapon.Bow);
            guest.Active("arrow",drawn&&a.aim>0);guest.Active("stow",!drawn);guest.Active("shieldH",drawn);guest.Active("shieldB",!drawn);
            a.Tick(Mathf.Min(dt,.05f),new Vector3(f.Vx,f.Vy,f.Vz),f.Yaw,(HumanAnim.Mode)f.Mode,false);
        }
        void Networks()
        {
            adapter=0;
            try {adapters=LanAdapter.Available();} catch(System.Exception) {adapters=new List<LanAdapter>();}
        }
        void NetworkPanel(float W)
        {
            float x=W/2-375,y=174; Panel(x,y,750,732);
            Text(x,y+20,750,70,"同行連線",38,Gold);
            Text(x+45,y+103,660,70,"同一個家用網路，兩人一起探索。可看到對方的位置與動作。\n敵人、物品、進度和存檔各自獨立。",21,Paper);
            double now=Time.realtimeSinceStartupAsDouble;
            if(link.State==LanLink.Stage.Offline)
            {
                if(adapters==null)Networks();
                if(adapters.Count==0)Text(x+30,y+202,690,62,"找不到可用的家用網路，請先連上 Wi-Fi 或有線網路。",20,Gold);
                else
                {
                    if(Button(x+70,y+200,610,54,"本機　"+adapters[adapter].Address+"　　按一下切換網卡"))adapter=(adapter+1)%adapters.Count;
                    if(Button(x+70,y+273,610,58,"建立房間"))link.Open(adapters[adapter],null,now);
                    Text(x+70,y+348,610,45,"加入時請輸入房主的 IPv4 位址",21,Paper);
                    var style=new GUIStyle(GUI.skin.textField){fontSize=28,alignment=TextAnchor.MiddleCenter};
                    GUI.color=Color.white;hostIP=GUI.TextField(new Rect(x+70,y+402,375,57),hostIP,15,style);
                    if(Button(x+460,y+402,220,57,"加入房間"))link.Open(adapters[adapter],hostIP,now);
                }
                if(Button(x+70,y+481,610,52,"重新整理網卡"))Networks();
            }
            else
            {
                bool ask=link.State==LanLink.Stage.Request;
                string msg=ask?"對方想加入　"+link.PeerIP:link.State==LanLink.Stage.Hosting?"等待同伴，請告訴對方這個位址":link.State==LanLink.Stage.Linked?"同行中　"+link.PeerIP:"等待連線確認";
                Text(x+28,y+207,694,60,msg,27,Paper);
                Text(x+28,y+278,694,62,"本機　"+link.LocalIP,30,Gold);
                if(ask){
                    if(Button(x+70,y+359,298,57,"接受"))link.Confirm(now);
                    if(Button(x+382,y+359,298,57,"拒絕"))link.Reject();
                }
                if(Button(x+70,y+469,610,58,"結束連線")){link.Leave();ReleaseGuest();}
            }
            Text(x+45,y+542,660,66,link.Notice,20,Gold);
            if(Button(x+70,y+628,610,60,"返回選單"))networkMenu=false;
        }
    }
}
