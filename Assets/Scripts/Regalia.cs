using UnityEngine;
namespace Medieval
{
    public static partial class Structures
    {
        // The seat plane and the offset of the seated pelvis match chair type 4.
        static void KingsSeat(SB b)
        {
            bool solid=b.solid; b.solid=false;
            DragonCrown(b);
            const int gold=0xe8bc78, bronze=0x686279, oak=0x33394c, silk=0x86182f;
            void Stud(float x,float y,float z,float r,int col){
                b.Tint(col); b.Blob(x,y,z,r,r,r*.68f,0,0,2,L.Metal);
            }
            void Fillet(float x,float y,float z,float r,float h){
                b.Tint(gold);b.Cyl(x,y,z,r,r*.84f,h,10,L.Metal,L.Metal);
            }
            void Rib(Vector3[] path,float width,int col){
                float[] radii=new float[path.Length];
                for(int j=0;j<path.Length;j++)radii[j]=width;
                b.Tint(col);b.Loft(path,radii,radii,L.Metal,7);
            }
            // Turned feet, bowed arm rests, side pinnacles and octagonal capitals.
            for(int s=-1;s<=1;s+=2){
                float x=s*.415f;
                for(int k=0;k<2;k++){
                    float z=k==0?.23f:-.31f;
                    float end=k==0?.63f:2.03f;
                    b.Tint(oak); b.Cyl(x,.04f,z,.071f,.055f,end-.04f,10,L.Plank,L.Plank);
                    Fillet(x,0,z,.09f,.057f); Fillet(x,.195f,z,.078f,.044f); Fillet(x,.30f,z,.078f,.032f);
                    Fillet(x,end-.082f,z,.078f,.068f);
                    if(k==1){
                        Fillet(x,1.62f,z,.088f,.061f);
                        Stud(x,end,z,.094f,gold);
                        b.Tint(bronze);b.Cyl(x,end+.04f,z,.071f,0,.249f,8,L.Metal);
                        Stud(x,end+.265f,z,.038f,gold);
                    }
                }
                b.Tint(oak);
                b.Loft(new[]{V(x,.64f,-.315f),V(x,.62f,-.12f),V(x,.592f,.14f),V(x,.622f,.278f)},
                    new[]{.156f,.123f,.136f,.15f},new[]{.132f,.079f,.092f,.128f},L.Plank,10);
                Rib(new[]{V(x,.68f,-.29f),V(x,.654f,-.09f),V(x,.625f,.11f),V(x,.661f,.274f)},.043f,gold);
                Stud(x,.618f,.29f,.086f,gold);Stud(x,.618f,.346f,.038f,0xb32a37);
                // Layered ogee arches, gilded edge and inset beading.
                for(int j=0;j<3;j++){
                    float w=.41f-j*.043f, h=2.25f-j*.082f;
                    Rib(new[]{V(s*w,.38f,-.263f),V(s*w,1.45f,-.263f),V(s*w,1.68f,-.263f),
                        V(s*w*.89f,1.82f-j*.017f,-.263f),V(s*w*.67f,1.93f-j*.035f,-.263f),
                        V(s*w*.30f,h-.17f,-.263f),V(0,h,-.263f)},j==0?.072f:.038f,j==1?bronze:gold);
                }
            }
            // Curved cushion, piping and apron.
            b.Tint(oak); b.BoxB(0,.15f,0,.82f,.14f,.546f,L.Plank);
            b.Tint(gold);b.BoxB(0,.174f,0,.859f,.023f,.585f,L.Metal);
            b.BoxB(0,.257f,0,.865f,.032f,.594f,L.Etch);
            b.Tint(silk);b.Loft(new[]{V(-.36f,.336f,0),V(-.28f,.336f,0),V(0,.336f,0),V(.28f,.336f,0),V(.36f,.336f,0)},
                new[]{.47f,.57f,.58f,.57f,.47f},new[]{.079f,.107f,.106f,.107f,.079f},L.Quilt,16,square:.31f);
            for(int j=-3;j<=3;j++)Stud(j*.103f,.227f,.28f,.017f,gold);
            b.Tint(oak); b.BoxB(0,.23f,-.338f,.817f,1.47f,.116f,L.Plank);
            b.Tri(V(-.40f,1.697f,-.32f),V(.40f,1.697f,-.32f),V(0,2.22f,-.32f),Vector3.forward,L.Plank);
            // Deep buttoned upholstery. Seams carry real depth, even in silhouette.
            Vector3 Tuft(int i,int j){
                float x=i*.04f,y=.353f+j*.047f;
                float bias=Mathf.Cos(i*Mathf.PI/4)*Mathf.Cos(j*Mathf.PI/4);
                return V(x,y,-.223f-bias*.021f-x*x*.15f);
            }
            b.Tint(silk);
            for(int j=0;j<28;j++)for(int i=-8;i<8;i++)
                b.Face(Tuft(i,j),Tuft(i+1,j),Tuft(i+1,j+1),Tuft(i,j+1),Vector3.forward,L.Quilt);
            for(int j=4;j<28;j+=4)for(int i=-4;i<8;i+=4)if((i+j)%8==0){
                var pt=Tuft(i,j);Stud(pt.x,pt.y,pt.z+.009f,.021f,gold);
            }
            for(int i=0;i<8;i++){
                b.Push(Mat.T(0,1.78f,-.227f)*Mat.RZ(i*45));
                b.Tint(gold);b.Blob(0,.108f,0,.039f,.083f,.038f,0,0,2,L.Etch);b.Pop();
            }
            Stud(0,1.78f,-.21f,.103f,gold);Stud(0,1.78f,-.153f,.067f,0xac172d);
            Stud(0,2.224f,-.263f,.09f,gold);
            for(int i=-1;i<=1;i++){
                b.Push(Mat.T(0,2.25f,-.264f)*Mat.RZ(i*38));
                b.Tint(gold);b.Blob(0,.101f,0,.055f,i==0?.158f:.111f,.043f,1,0,1,L.Etch);b.Pop();
            }
            b.Block(0,0,0,.96f,.389f,.56f);b.Block(0,.38f,-.324f,.9f,1.48f,.11f);
            b.White();b.solid=solid;
        }
        static void RoyalCanvas(SB b,int image,float x,float y,float z,float yaw,float w,float h)
        {
            bool solid=b.solid;b.solid=false;
            int first = b.v.Count;
            b.Push(Mat.T(x,y,z)*Mat.RY(yaw));b.White();
            float a=w*.5f,d=h*.5f,r=image<0?.211f:.109f;
            b.Quad(V(a,-d,0),V(a,d,0),V(-a,d,0),V(-a,-d,0),L.Flat,true);
            for(int i=b.uv.Count-4;i<b.uv.Count;i++){
                var t=b.uv[i];
                if(image>=0){
                    t.x=((image%4)+.024f+t.x*.952f)/4;
                    t.y=(1-image/4+.018f+t.y*.964f)/2;
                }
                t.w=image<0?-7:-8; b.uv[i]=t;
            }
            // Rebated wood frame, gilded moulding, corner rosettes.
            b.Tint(0x673729);b.Box(0,0,-.122f,w+r*3.6f,h+r*3.6f,.21f,L.Plank);
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<3;i++){
                    float pad=r*(i==0?.13f:i==1?.78f:1.55f),th=r*(i==0?.31f:i==1?1.02f:.41f);
                    float depth=i==1?.13f:.192f;
                    b.Tint(i==1?0x995620:0xffd068);
                    b.Box(s*(a+pad),0,0,th,h+2*pad+th,depth,L.Etch);
                    b.Box(0,s*(d+pad),0,w+2*pad-th,th,depth,L.Etch);
                }
                for(int t=-1;t<=1;t+=2){
                    b.Push(Mat.T(s*(a+r*.8f),t*(d+r*.8f),.111f)*Mat.RZ(45));
                    b.Box(0,0,0,r*1.63f,r*1.63f,.054f,L.Metal);
                    b.Tint(0x159498);b.Blob(0,0,.054f,r*.61f,r*.61f,r*.45f,0,0,8,L.Metal);b.Pop();
                    b.Tint(0xffd068);
                }
            }
            for (int s = -1; s <= 1; s += 2)
                b.mounts.Wall("RoyalCanvas", b.m, V(s*a*.72f,d*.74f,-.227f), first, b.v.Count);
            b.White();b.Pop();b.solid=solid;
        }
        static void RoyalStandard(SB b,float x,float y,float z)
        {
            bool solid=b.solid;b.solid=false;
            b.Push(Mat.T(x,y,z));
            b.Tint(0xa81933);
            Asset(b,"Banner_1_Cloth",Mat.S(2.12f/.81f,7.84f/2.25f,1));
            b.Tint(0xffcf63);
            b.Loft2(V(-1.23f,0,.12f),V(1.23f,0,.12f),.095f,.095f,.095f,.095f,L.Metal);
            // Gilt branching elm, matching the king's heraldry.
            void Bough(Vector3 root,float angle,float length,float width,int depth){
                float a=angle*Mathf.Deg2Rad;
                var tip=root+V(Mathf.Sin(a)*length,Mathf.Cos(a)*length,0);
                b.Loft2(root,tip,width,width,width*.65f,width*.65f,L.Etch,6);
                if(depth==0){b.Blob(tip.x,tip.y,tip.z,.077f,.133f,.041f,0,0,1,L.Metal);return;}
                Bough(tip,angle*.58f+39,length*.72f,width*.68f,depth-1);
                Bough(tip,angle*.58f-39,length*.72f,width*.68f,depth-1);
            }
            Bough(V(0,-4.45f,.206f),0,.75f,.133f,3);
            for(int j=-1;j<=1;j+=2){
                b.Loft2(V(0,-4.41f,.206f),V(j*.46f,-4.67f,.206f),.146f,.141f,.028f,.028f,L.Etch);
                b.Blob(j*1.22f,0,.12f,.13f,.13f,.13f,0,0,1,L.Metal);
            }
            b.White();b.Pop();b.solid=solid;
        }
        static void RoyalGallery(SB b)
        {
            Canopy(b);
            bool save=b.solid;b.solid=false;
            // Recessed slate wall, behind the gallery. The frames stay proud of it.
            b.Tint(0x4c5367);b.Box(0,10.53f,-12.688f,20.08f,14.83f,.074f,L.DarkBrick);
            for(int s=-1;s<=1;s+=2){
                b.Tint(0x3b4357);
                for(int k=0;k<3;k++){
                    float x=s*(7.01f+k*1.44f);
                    b.Cyl(x,3.07f,-12.56f,.074f,.074f,14.71f,8,L.Etch);
                }
                b.Tint(0xb99965);
                b.Box(s*7.96f,7.84f,-12.52f,3.84f,.06f,.09f,L.Etch);
                b.Box(s*7.96f,13.1f,-12.52f,3.84f,.06f,.09f,L.Etch);
                // Geometric trefoils crown each framed aisle.
                for(int k=0;k<3;k++){
                    float cx=s*8.37f+(k-1)*.62f,cy=14.69f-(k==1?0:.54f);
                    for(int j=0;j<12;j++){
                        var a=j*.523599f;var d=(j+1)*.523599f;
                        b.Loft2(V(cx+.417f*Mathf.Cos(a),cy+.417f*Mathf.Sin(a),-12.516f),
                                V(cx+.417f*Mathf.Cos(d),cy+.417f*Mathf.Sin(d),-12.516f),.048f,.048f,.048f,.048f,L.Etch,5);
                    }
                }
            }
            b.White();b.solid=save;
            RoyalCanvas(b,-1,0,11.59f,-12.41f,0,5.1f,7.65f);
            for(int s=-1;s<=1;s+=2){
                int k=s<0?0:4;
                RoyalCanvas(b,k,s*8.42f,10.48f,-12.38f,0,2.62f,3.50f);
                for(int j=0;j<3;j++)
                    RoyalCanvas(b,k+j+1,s*18.38f,12.51f,-9.32f+j*5.21f,-s*90,2.94f,3.92f);
                WallTorch(b,s*2.47f,5.28f,-12.57f,1.76f,13);
                WallTorch(b,s*18.54f,10.88f,-1.49f,1.45f,11,-s*90);
            }
        }
        // Metal casting taken from the game's own Dragon mesh, reduced offline.
        static BodyMesh crest,mandible;
        internal static void LoadCrest(byte[] blob)
        {
            int offset=0;
            crest=DragonMesh.Read(blob,ref offset);
            mandible=DragonMesh.Read(blob,ref offset);
        }
        static void Wyrm(SB b)
        {
            b.Push(Mat.T(0,2.53f,-.427f)*Mat.RX(18)*Mat.S(.46f,.46f,.317f));
            void Cast(BodyMesh part)
            {
                int offset=b.v.Count;
                for(int i=0;i<part.p.Length;i++){
                    int col=part.blush[i]>2.5f?0xffce86:part.blush[i]>.5f?0xe7ac59:0x566178;
                    b.Tint(col);
                    b.v.Add(b.m.P(part.p[i]));b.n.Add(b.m.D(part.n[i]).normalized);
                    b.uv.Add(new Vector4(part.uv[i].x*2,part.uv[i].y*2,L.Etch,0));
                    b.c.Add(new Color32(b.tint.r,b.tint.g,b.tint.b,0));
                }
                foreach(var idx in part.t)b.t.Add(offset+idx);
            }
            Cast(crest);Cast(mandible);
            b.emis=2;b.Tint(0xff551a);
            for(int s=-1;s<=1;s+=2)b.Blob(s*.411f,.262f,.619f,.077f,.064f,.091f,1,0,1,L.Flat);
            b.emis=0;b.Pop();b.White();
        }
        // Each blade is a tapered six-sided relief with a polished ridge.
        static void Blade(SB b,float x,float y,float z,float yaw,float length,float width,float rake)
        {
            b.Push(Mat.T(x,y,z)*Mat.RZ(yaw));
            float[] ys={0,.19f,.69f,.8f,.89f,1},ws={.43f,.98f,.81f,.98f,.43f,.012f};
            Vector3 At(int k,int j){
                float u=ys[k],a=j*Mathf.PI/3;
                return V(Mathf.Sin(a)*ws[k]*width*.59f,u*length,Mathf.Cos(a)*ws[k]*.097f-rake*u*u);
            }
            for(int k=0;k<5;k++){
                for(int j=0;j<6;j++){
                    b.Tint(j==0?0x6d7485:j==5?0x384256:0x202637);
                    b.Face(At(k,j),At(k+1,j),At(k+1,j+1),At(k,j+1),
                        V(Mathf.Sin((j+.5f)*Mathf.PI/3),0,Mathf.Cos((j+.5f)*Mathf.PI/3)),L.Etch);
                }
                b.Tint(k==4?0xe4c384:0xb89764);
                b.Loft2(At(k,0),At(k+1,0),.021f,.021f,k==4?.006f:.019f,.019f,L.Metal,5);
            }
            b.Pop();
        }
        static void DragonCrown(SB b)
        {
            Blade(b,0,.25f,-.56f,0,3.44f,.61f,.21f);
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<5;i++){
                    Blade(b,s*(.06f+i*.053f),.38f+i*.045f,-.549f+i*.033f,
                        -s*(6+i*8),2.94f-.288f*i,.406f-.011f*i,.19f);
                }
                for(int j=0;j<3;j++){
                    float h=.49f+j*.38f;
                    Blade(b,s*.421f,h,-.214f,-s*(33-7*j),.999f,.236f,.222f);
                }
                // Heavy, splayed buttresses and a layered armoured skirt.
                b.Tint(0x313549);
                b.Taper(V(s*.51f,.012f,-.018f),V(s*.46f,.64f,-.015f),.36f,.94f,.236f,.705f,L.Etch);
                for(int j=0;j<3;j++){
                    float bottom=.025f+j*.192f;
                    b.Tint(0xb68b52);
                    b.Taper(V(s*.51f,bottom,-.018f),V(s*.49f,bottom+.034f,-.018f),
                        .38f-j*.027f,.99f-j*.068f,.35f-j*.027f,.96f-j*.068f,L.Metal);
                }
                b.Tint(0x434758);
                b.Loft2(V(s*.48f,.645f,-.39f),V(s*.48f,.645f,.364f),.29f,.154f,.25f,.13f,L.Etch,10);
                b.Tint(0xe5b65e);b.Blob(s*.48f,.637f,.388f,.122f,.116f,.053f,1,0,4,L.Metal);
                b.Tint(0x9c152a);b.Blob(s*.48f,.637f,.429f,.076f,.077f,.048f,1,0,4,L.Metal);
                b.Tint(0x444861);
                for(int i=0;i<3;i++)
                    b.Loft(new[]{V(s*.31f,1.57f+i*.16f,-.328f),V(s*.68f,1.85f+i*.19f,-.304f),
                        V(s*(.87f+.076f*i),2.17f+i*.25f,-.35f),V(s*(.86f+.057f*i),2.45f+i*.32f,-.39f)},
                        new[]{.21f,.151f,.082f,.004f},new[]{.23f,.14f,.084f,.005f},L.Metal,8);
            }
            b.Tint(0x292637);b.Taper(V(0,.01f,0),V(0,.23f,0),.96f,.63f,.79f,.54f,L.Etch);
            Wyrm(b);
        }
        static void Dais(SB b,float floor)
        {
            const int count=6;
            const float rise=.175f;
            b.Tint(0x82182e);b.solid=false;
            b.BoxB(0,floor,3.925f,4.48f,.021f,17.86f,L.Cloth);
            for(int j=0;j<count;j++){
                float y=floor+rise*j,z=-5-j*.55f,w=11.3f-j*1.03f;
                b.solid=true;b.Tint(0x686679);
                b.BoxB(0,y,(z-12.25f)*.5f,w,rise,12.25f+z,L.DarkBrick);
                b.solid=false;b.Tint(0xcfaf72);
                b.Box(0,y+rise-.029f,z+.009f,w,.028f,.041f,L.Etch);
                float len=j==count-1?4.28f:.55f;
                b.Tint(0x86152b);b.BoxB(0,y+rise,z-len*.5f,4.48f,.022f,len,L.Cloth);
                b.BoxB(0,y+.016f,z+.024f,4.48f,rise+.005f,.018f,L.Cloth);
                for(int s=-1;s<=1;s+=2){
                    b.Tint(0xffc769);
                    b.BoxB(s*2.1f,y+rise+.023f,z-len*.5f,.048f,.008f,len,L.Etch);
                }
            }
            b.White();b.solid=true;
            Chair(b,0,floor+count*rise+.022f,-10.31f,0,4);
        }
        static void Canopy(SB b)
        {
            bool solid=b.solid;b.solid=false;
            for(int s=-1;s<=1;s+=2){
                // Fluted columns frame the stairs. Pointed archivolts meet above the painting.
                for(int j=0;j<3;j++){
                    float x=s*(5.79f+j*.195f),z=-11.72f+j*.09f;
                    b.Tint(j==1?0xaf946a:0x484963);
                    b.Loft(new[]{V(x,3.06f,z),V(x,10.63f,z),V(x*.969f,12.58f,z),V(x*.836f,14.48f,z),
                        V(x*.622f,15.63f,z),V(x*.34f,16.55f,z),V(0,17.50f+j*.163f,z)},
                        new[]{.24f,.24f,.24f,.24f,.24f,.24f,.24f},new[]{.28f,.28f,.28f,.28f,.28f,.28f,.28f},L.Etch,8);
                }
                float x0=s*5.98f;
                b.Tint(0x393849);b.Cyl(x0,3.06f,-11.57f,.446f,.37f,8.84f,12,L.DarkBrick,L.Etch);
                for(int i=0;i<4;i++){
                    b.Tint(0xddaa63);
                    b.Cyl(x0,new[]{3.09f,3.65f,11.18f,11.54f}[i],-11.57f,.536f,.492f,.133f,12,L.Etch,L.Etch);
                }
                // Three wax tapers on a wrought altar stand, with one light per stand.
                for(int k=0;k<2;k++){
                    float x=s*(2.65f+k*1.93f),z=-8.59f+k*2.84f,y=3.06f+(k==0?1.05f:.35f);
                    b.Tint(0x403a4d);b.Cyl(x,y,z,.236f,.09f,.18f,10,L.Metal,L.Etch);
                    b.Cyl(x,y+.18f,z,.083f,.049f,.84f,8,L.Etch);
                    for(int i=-1;i<=1;i++){
                        float h=1.337f-.215f*Mathf.Abs(i),xx=x+i*.23f;
                        b.Tint(0xffc976);b.Loft2(V(x,y+.64f,z),V(xx,y+h-.193f,z),.062f,.062f,.038f,.038f,L.Etch);
                        b.Cyl(xx,y+h-.231f,z,.112f,.144f,.052f,8,L.Etch,L.Etch);
                        b.Tint(0xffdab1);b.Cyl(xx,y+h-.18f,z,.047f,.044f,.18f,8,L.Flat,L.Flat);
                        b.emis=2;b.Tint(0xffcc66);b.Blob(xx,y+h+.062f,z,.034f,.081f,.034f,1,0,9,L.Flat);b.emis=0;
                    }
                    b.Lamp(x,y+1.38f,z,6,1.07f,.51f,.18f,true);
                }
            }
            b.White();b.solid=solid;
        }

    }
}
