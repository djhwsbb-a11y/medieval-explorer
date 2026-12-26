using UnityEngine;

namespace Medieval
{
    // Units are metres and seconds. Ramp force and yaw separately. Keep braking
    // monotone, so releasing the key never adds speed or reverses direction.
    public struct Momentum
    {
        float acceleration, yaw;
        public float Speed(float v,float goal,float power,float brake,float dt)
        {
            if(dt<=0) return v;
            float d=goal-v;
            if(Mathf.Abs(d)<.001f){acceleration=0;return goal;}
            if(d*acceleration<0) acceleration=0;
            float limit=d<0?brake:power;
            float force=Mathf.Clamp(d*6,-limit,limit);
            acceleration=Mathf.MoveTowards(acceleration,force,limit*7*dt);
            return Mathf.MoveTowards(v,goal,Mathf.Abs(acceleration)*dt);
        }
        public float Turn(ref float angle,float diff,float limit,float dt,float damping)
        {
            yaw=Mathf.Lerp(yaw,Mathf.Clamp(diff*4,-limit,limit),1-Mathf.Exp(-damping*dt));
            float step=yaw*dt;
            if(diff*step>0 && Mathf.Abs(step)>=Mathf.Abs(diff)){step=diff;yaw=0;}
            angle+=step;
            return yaw;
        }
    }
}
