using UnityEngine;
namespace Medieval
{
    public static partial class Structures
    {
        // Leave the first bay open for an actual doorway instead of intersecting a solid drum.
        static void RoundRoom(SB b,float y,float r,int sides,int wall,int k)
        {
            const float h=3.55f;
            float depth=r*Mathf.Cos(Mathf.PI/sides), chord=2*r*Mathf.Sin(Mathf.PI/sides);
            for(int i=0;i<sides;i++){
                b.Push(Mat.RY(i*360f/sides)*Mat.T(0,y,depth));
                if(i==0)WallRun(b,chord,h,k,true,true,false);
                else{
                    b.BoxB(0,-.12f,-.13f,chord+.05f,h+.21f,.32f,wall);
                    if(i%3==1) HangingLight(b,0,1.82f,-.46f,.54f);
                }
                b.Pop();
            }
            b.White();
            b.Cyl(0,y+h,0,r+.12f,r+.12f,.21f,sides,wall,L.Plank,Mathf.PI/sides);
            float sign=k%2==0?1:-1;
            Meal(b,-sign*r*.54f,y,0,90,k);
            Chair(b,-sign*(r*.54f-1.04f),y,0,-sign*90,0);
            PlaceProp(b,"Bookcase_2",0,y,-depth+.88f,0);
            PlaceProp(b,"Barrel",sign*r*.59f,y,.45f);
            Pendant(b,0,y+h,-.89f,.88f);
        }
    }
}
