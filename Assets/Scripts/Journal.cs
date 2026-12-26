using UnityEngine;
namespace Medieval
{
    public partial class Hud
    {
        static readonly string[] QuestNames={"探路人","失落的編年史","荒野獵人","十座巢穴"};
        static readonly string[] Goals={"探索地標","閱讀石碑","擊敗不同首領","討伐原野十王"};
        static readonly int[] Need={6,12,3,10},Pay={120,400,350,1200};
        static readonly Color Ruby=new Color(.93f,.34f,.22f);
        int CountFor(int i) => i==0?Bits(save.found):i==1?Bits(save.lore):i==2?Bits(save.bosses):Bits(save.bosses&1023);
        void Progress()
        {
            for(int i=0;i<Need.Length;i++)
            {
                if((save.claimed & (1<<i))!=0 || CountFor(i)<Need[i]) continue;
                save.claimed|=1<<i;
                save.coins+=Pay[i];
                Toast("完成「"+QuestNames[i]+"」　金幣 +"+Pay[i]);
                G.sfx.Play(G.sfx.coin,.75f);
                Save();
                break;
            }
        }
        int BossNo(Enemies.Foe f) => f.BossIndex;
        void DrawJournal(float W,float x,float y,float S,System.Func<float,float,Vector2> mapTo)
        {
            float a=x-287, w=255;
            Panel(a,y,w,720);
            if(Button(a+10,y+10,w-20,48,routePage?"◀　旅程手記":"地區委託　▶"))routePage=!routePage;
            if(routePage) Routes(a,y,w); else {
            for(int i=0;i<4;i++)
            {
                float h=y+80+i*127;
                int n=Mathf.Min(Need[i],CountFor(i)); bool done=(save.claimed&(1<<i))!=0;
                Text(a+12,h,w-24,34,QuestNames[i],23,done?Gold:Paper);
                Text(a+10,h+36,w-20,27,Goals[i]+"　"+n+"/"+Need[i],17,Paper);
                Rect(a+20,h+70,w-40,4,Ink);Rect(a+20,h+70,(w-40)*n/Need[i],4,Gold);
                Text(a,h+79,w,30,done?"已領取獎勵":"賞金 "+Pay[i],17,Gold);
            }
            Text(a+10,y+595,w-20,103,"紅色巢穴　藍色石碑\n金色表示已完成\n點選巢穴可追蹤",18,Paper);
            }
            var mouse=Event.current.mousePosition;
            for(int i=0;i<Wayside.Steles.Length;i++)
            {
                var st=Wayside.Steles[i]; if(st==Vector3.zero)continue;
                var q=mapTo(st.x,st.z); if(q.x<x+8||q.x>x+S-8||q.y<y+8||q.y>y+S-8)continue;
                Rect(q.x-4,q.y-7,8,14,Ink);Rect(q.x-2,q.y-5,4,10,(save.lore&(1L<<i))!=0?Gold:new Color(.42f,.88f,.99f));
                if((mouse-q).sqrMagnitude<85) Text(q.x-90,q.y-42,180,32,"編年史石碑 "+(i+1),18,Paper);
            }
            string hover=null; Vector2 point=Vector2.zero;
            foreach(var f in Enemies.all)
            {
                if(!f.boss) continue;
                int id=BossNo(f); if(id<0 || id>12) continue;
                Vector2 q=mapTo(f.home.x,f.home.z);
                if(id==0||id>=10)q+=new Vector2(23,-21);
                if(q.x<x+14||q.x>x+S-14||q.y<y+14||q.y>y+S-14)continue;
                bool done=(save.bosses&(1L<<id))!=0, pin=save.track==id+1;
                bool hot=(mouse-q).sqrMagnitude<16*16;
                float r=hot||pin?14:10;
                GUI.color=pin?Color.white:Ink;GUI.DrawTexture(new Rect(q.x-r-3,q.y-r-3,2*r+6,2*r+6),px);
                GUI.color=done?Gold:Ruby;GUI.DrawTexture(new Rect(q.x-r,q.y-r,2*r,2*r),px);GUI.color=Color.white;
                Text(q.x-16,q.y-15,32,30,done?"★":"!",18,Ink,TextAnchor.MiddleCenter,false);
                if(!hot)continue;
                hover=f.name+(done?"　已擊敗":"");point=q;
                if(Event.current.type==EventType.MouseDown && Event.current.button==0)
                {
                    save.destination=0;save.track=pin?0:id+1;Event.current.Use();Store();
                }
            }
            if(hover!=null){float l=Mathf.Clamp(point.x-157,x,x+S-314);Panel(l,point.y-64,314,41);Text(l,point.y-64,314,41,hover,19,Paper);}
        }
        void Track(float W)
        {
            if(RouteDirection(W)||save.track<=0)return;
            foreach(var f in Enemies.all)
            {
                if(!f.boss||BossNo(f)+1!=save.track)continue;
                var d=f.home-G.player.transform.position;d.y=0;
                float delta=Mathf.DeltaAngle(G.cam.yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);
                string dir=Mathf.Abs(delta)<12?"前方":Mathf.Abs(delta)>150?"後方":delta>0?"右方":"左方";
                Text(W-490,274,464,37,f.name+"　"+dir+" "+Mathf.RoundToInt(d.magnitude)+" 公尺",21,Gold,TextAnchor.MiddleRight);
                return;
            }
        }
    }
}
