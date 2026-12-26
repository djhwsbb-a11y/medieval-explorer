using UnityEngine;

namespace Medieval
{
    /// 角色與坐騎共用的移動：碰撞體承重，高度圖提供地形坡度與水深。
    public class Body
    {
        public CharacterController cc; public Transform t; public Vector3 vel; public bool grounded, water, onTerrain; public float floatDepth = 1.15f, treeRadius = 0.35f, maxSlope = 0.66f; public bool trees = true;
        public Body(GameObject go, float radius, float height, float step)
        {
            t = go.transform; cc = go.AddComponent<CharacterController>();
            cc.radius = radius; cc.height = height; cc.center = new Vector3(0, height / 2 + 0.02f, 0); cc.stepOffset = step; cc.slopeLimit = 55; cc.skinWidth = 0.04f; cc.minMoveDistance = 0;
        }
        public void Teleport(Vector3 p) { bool e = cc.enabled; cc.enabled = false; t.position = p; cc.enabled = e; vel = Vector3.zero; }

        public void Step(float dt, bool stick, bool gravity = true)
        {
            var p = t.position; bool was = grounded;
            var h = new Vector3(vel.x, 0, vel.z);
            float g0 = WorldMap.Height(p.x, p.z);
            if (p.y - g0 < 0.6f && grounded)
            {
                var n = WorldMap.Normal(p.x, p.z);
                if (n.y < maxSlope)
                {
                    var down = new Vector3(n.x, 0, n.z).normalized; float d = Vector3.Dot(h, down);
                    if (d < 0) h -= down * d;
                    h += down * 3.5f;
                }
            }
            if (gravity && !water) vel.y -= 24 * dt;
            if (trees && p.y - g0 < 5)
            {
                var np = p + h * dt; var q = G.veg.Push(np, treeRadius); h += (new Vector3(q.x - np.x, 0, q.z - np.z)) / Mathf.Max(dt, 0.001f);
            }
            var mv = new Vector3(h.x, vel.y, h.z) * dt;
            var f = cc.Move(mv);
            p = t.position; float g = WorldMap.Height(p.x, p.z);
            bool gr = (f & CollisionFlags.Below) != 0;
            if ((f & CollisionFlags.Above) != 0 && vel.y > 0) vel.y = 0;
            if (p.y <= g + 0.02f) { cc.Move(new Vector3(0, g - p.y, 0)); gr = true; }
            else if (stick && was && !gr && vel.y <= 0 && p.y - g < 0.7f) { cc.Move(new Vector3(0, g - p.y, 0)); gr = true; }
            // 游泳
            water = g < -floatDepth && t.position.y < -floatDepth + 0.08f && !((f & CollisionFlags.Below) != 0 && t.position.y > -floatDepth);
            if (water) { gr = false; vel.y = Mathf.Lerp(vel.y, (-floatDepth - t.position.y) * 5, 1 - Mathf.Exp(-8 * dt)); }
            grounded = gr;
            // 低矮的室內地板、橋頭和階梯也在貼地範圍內，避免腳步動畫下探到地板下的地形。
            p = t.position;
            onTerrain = p.y - g < 0.6f && !Physics.Raycast(p + Vector3.up * .1f,
                Vector3.down, .2f, 1, QueryTriggerInteraction.Ignore);
            if (grounded && vel.y < 0) vel.y = -2;
        }
    }

    public abstract class Mount : MonoBehaviour
    {
        public string title; public Body body; public Rig rig; public Transform seat; public bool ridden; public float heading;
        public abstract Vector3 DismountPos { get; }
        public abstract void Ride(float dt, Vector2 mv);
        public abstract void Idle(float dt);
        public virtual bool CanDismount { get { return true; } }
        public Vector3 callTarget; public bool called;
        protected void Register(float radius)
        {
            G.mounts.Add(this);
            G.interacts.Add(new Interact { pos = () => transform.position, radius = radius, priority = 2.5f, label = () => ridden || G.player.mount ? null : "騎上" + title, act = () => G.player.MountUp(this) });
        }
        Reins reins;
        void LateUpdate()
        {
            if (!G.Ready) return; bool on = ridden && G.player.mount == this;
            if (reins == null) { if (!on) return; reins = new Reins(this is Dragon); }
            reins.Show(on); rig.Active("slack", !on); if (on) reins.Update(rig, G.player.rig);
        }
        void Update()
        {
            if (!G.Ready || Time.deltaTime <= 0) return;
            if (ridden) return; // 由玩家驅動
            Idle(Mathf.Min(Time.deltaTime, 0.05f));
        }
    }
}
