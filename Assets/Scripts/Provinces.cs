using System.Collections.Generic;
using UnityEngine;

namespace Medieval
{
    public static class Provinces
    {
        public static readonly string[] Titles={"驛站急件","交付港務官","靈泉祈福","重燃烽火","夜航引燈","裂牙狼王","焚林祭司","冬誓騎士"};
        public static readonly string[] Notes={"取件後送至銀鷗港","持郵袋，白天交件","清晨供奉藥水 ×1","入夜點燃符石","入夜校準燈火","狼群與突襲","守衛與火雨","弓手與寒霜環爆"};
        public static readonly PoiType[] Sites={PoiType.Post,PoiType.Port,PoiType.Spring,PoiType.Vigil,PoiType.Lighthouse,PoiType.Fang,PoiType.Cinder,PoiType.Hollow};
        static readonly int[] Pay={0,165,105,120,95};
        static readonly string[] Uses={"享用熱食　恢復體力  6 金幣","購買補給　藥水  18 金幣","收購行囊藥水　換 10 金幣","翻閱遊記　追蹤未完成的委託"};
        static readonly Dictionary<Vector2Int,List<(Vector3 p,int kind)>> grid=new Dictionary<Vector2Int,List<(Vector3,int)>>();
        static Vector2Int Cell(Vector3 v)=>new Vector2Int(Mathf.FloorToInt(v.x/7),Mathf.FloorToInt(v.z/7));
        static readonly Vector3 Far=new Vector3(0,-9000,0);
        static int choice;
        public static int Count{get;private set;}
        static Lamps.Lamp beacon;
        public static Vector3? postPoint;
        public static bool Done(SaveData s,int i)=>i<5?(s.routes&(1<<i))!=0:(s.bosses&(1L<<(i+5)))!=0;
        public static void Reset()
        {
            postPoint=null;beacon=null;grid.Clear();Count=0;
            G.interacts.Add(new Interact{pos=Nearest,label=()=>Uses[choice],act=()=>Use(choice),priority=-.4f,radius=1.88f});
            for(int i=0;i<5;i++){
                int slot=i;
                G.interacts.Add(new Interact{pos=()=>slot==0&&postPoint.HasValue?postPoint.Value:WorldMap.Get(Sites[slot]).Pos,radius=slot==1?38:slot==4?24:8,
                    priority=-1,label=()=>Available(slot)?Titles[slot]+"　"+Notes[slot]:null,act=()=>Complete(slot)});
            }
        }
        public static void Register(Transform tr,List<(Vector3 pos,int kind)> points)
        {
            foreach(var pt in points){
                var p=tr.TransformPoint(pt.pos);var cell=Cell(p);
                if(!grid.TryGetValue(cell,out var list))grid[cell]=list=new List<(Vector3,int)>();
                list.Add((p,pt.kind));Count++;
            }
        }
        static bool Safe()=>G.player&&!G.player.mount&&!G.player.combat.dead&&!Enemies.Fight;
        static Vector3 Nearest()
        {
            if(!Safe())return Far;
            var p=G.player.transform.position+Vector3.up*.6f;var cell=Cell(p);
            float best=3.6f;Vector3 at=Far;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                if(!grid.TryGetValue(cell+new Vector2Int(x,z),out var list))continue;
                foreach(var item in list){
                    float d=(p-item.p).sqrMagnitude;
                    if(d>=best||Mathf.Abs(p.y-item.p.y)>1)continue;
                    if(Physics.Linecast(p+Vector3.up*.66f,item.p+Vector3.up*.36f,1,QueryTriggerInteraction.Ignore))continue;
                    best=d;at=item.p;choice=item.kind;
                }
            }
            return at;
        }
        static void Use(int k)
        {
            if(!Safe())return;
            var h=G.hud;var s=h.save;
            if(k==3){
                for(int i=0;i<Sites.Length;i++)if(!Done(s,i)){
                    s.destination=i+1;s.track=0;h.Save();h.Toast(WorldMap.Get(Sites[i]).name+"　"+Notes[i]);return;
                }
                h.Toast("遊記中的委託都已完成");return;
            }
            if(k==0&&G.player.combat.hp>=Combat.MaxHp){h.Toast("體力已滿");return;}
            if(k==2&&s.potions<1){h.Toast("行囊裡沒有藥水");return;}
            int cost=k==0?6:k==1?18:-10;
            if(s.coins<cost){h.Toast("金幣不足");return;}
            s.coins-=cost;
            if(k==0)G.player.combat.hp=Combat.MaxHp;else s.potions+=k==1?1:-1;
            h.Toast(k==0?"熱食暖身，體力已恢復":"藥水 "+s.potions+"　金幣 "+s.coins);
            G.sfx.Play(G.sfx.coin,.55f);h.Save();
        }
        public static bool Available(int i)
        {
            if(!Safe()||Done(G.hud.save,i))return false;
            float hour=G.sky.hour;
            if(i==1)return Done(G.hud.save,0)&&hour>=6&&hour<19;
            if(i==2)return hour>=5&&hour<10;
            if(i>=3)return hour>=19||hour<5;
            return true;
        }
        public static void Beacon()
        {
            if(beacon==null)beacon=G.lamps.Add(WorldMap.Get(PoiType.Vigil).Pos+Vector3.up*4,16,new Color(1.8f,.81f,.21f),true);
            beacon.power=Done(G.hud.save,3)?1:0;
        }
        public static void Complete(int i)
        {
            if(!Available(i))return;
            var h=G.hud;var s=h.save;
            if(i==2){if(s.potions<1){h.Toast("請帶一瓶治療藥水前來");return;}s.potions--;}
            s.routes|=1<<i;s.coins+=Pay[i];
            if(i==0){s.destination=2;s.track=0;}else if(s.destination==i+1)s.destination=0;
            if(i==3)Beacon();
            G.fx.Sparkle(G.player.transform.position+Vector3.up,new Color(1,.71f,.21f),25);
            G.sfx.Play(G.sfx.discover,.75f);
            h.Big(Titles[i],i==0?"取得郵袋　06:00 至 19:00 送抵銀鷗港":"委託完成　+"+Pay[i]+" 金幣");
            h.Save();
        }
        public static void Bounty(Enemies.Foe f)
        {
            int id=f.BossIndex;if(id<0)return;
            var h=G.hud;var s=h.save;long bit=1L<<id;
            bool first=(s.bosses&bit)==0;s.bosses|=bit;
            int pay=first?150:35;s.coins+=pay;if(first)s.potions+=2;
            if(s.track==id+1)s.track=0;
            if(id>=10&&s.destination==id-4)s.destination=0;
            h.Big((first?"首勝　":"再戰　")+f.name,"金幣 +"+pay+(first?"　藥水 +2":"")+"　另有地面戰利品");
            h.Save();
        }
    }

    public partial class Hud
    {
        bool routePage;
        static readonly string[] Window={"隨時","06–19","05–10","19–05","19–05","討伐","討伐","討伐"};
        void Routes(float a,float y,float w)
        {
            for(int i=0;i<8;i++){
                float top=y+67+i*74;
                bool pin=save.destination==i+1,done=Provinces.Done(save,i);
                var site=WorldMap.Get(Provinces.Sites[i]);
                if(Button(a+9,top,w-18,39,(pin?"◆ ":"")+site.name+(done?"　完成":"　"+Window[i]),19)){
                    save.track=0;save.destination=pin?0:i+1;Store();
                }
                Text(a+4,top+39,w-8,30,i<5?Provinces.Notes[i]:Provinces.Titles[i]+" · "+Provinces.Notes[i],16,done?Gold:Paper);
            }
            Text(a,y+652,w,58,"點地名追蹤　抵達後按 E\n首勝 150 金幣與藥水 ×2",17,Gold);
        }
        bool RouteDirection(float W)
        {
            int i=save.destination-1;if(i<0||i>=Provinces.Sites.Length)return false;
            var q=WorldMap.Get(Provinces.Sites[i]);var d=(i==0&&Provinces.postPoint.HasValue?Provinces.postPoint.Value:q.Pos)-G.player.transform.position;d.y=0;
            float yaw=Mathf.DeltaAngle(G.cam.yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);
            string dir=Mathf.Abs(yaw)<14?"前方":Mathf.Abs(yaw)>150?"後方":yaw<0?"左方":"右方";
            string hint=i==1&&!Provinces.Done(save,0)?"先在赤楓驛站取件":Window[i]+"　"+Provinces.Notes[i];
            Text(W-570,274,544,35,q.name+"　"+dir+" "+Mathf.RoundToInt(d.magnitude)+" 公尺",21,Gold,TextAnchor.MiddleRight);
            Text(W-570,308,544,29,hint,17,Paper,TextAnchor.MiddleRight);return true;
        }
    }
}
