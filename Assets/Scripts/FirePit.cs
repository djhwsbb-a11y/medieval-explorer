using Medieval;
using System.IO;
using UnityEngine;

// Mint / Poly Haven Stone Fire Pit (CC0 1.0, Sebastian Platen).
// 不再以火堆周圍 2.4 公尺的最低點決定整組物件的高度。
public static class FirePit
{
    public static Vector3 Sample { get; private set; }
    public static int Count { get; private set; }
    static int benches, stacks, feet, failures, hearths;
    static float worstGap, bestGrade;

    public static void Reset()
    {
        Count = benches = stacks = feet = failures = hearths = 0;
        Sample = Vector3.zero;
        worstGap = 0;
        bestGrade = float.PositiveInfinity;
        Flames.All.Clear();
        Sfx.Fires.Clear();
    }

    // 採樣地表的實際三角面。每個構件各自取樣，不改動原有地形。
    static float Ground(Vector3 p) => WorldMap.Height(p.x, p.z);

    static void CheckFoot(Vector3 p)
    {
        feet++;
        float gap = p.y - Ground(p);
        worstGap = Mathf.Max(worstGap, gap);
        if (gap > .005f || float.IsNaN(gap) || float.IsInfinity(gap)) failures++;
    }

    static Mesh mesh;
    static Material mat;
    static void Load()
    {
        if (mesh && mat) return;
        // 原始 GLB 的每個頂點為 32 bytes；匯出後按位置、法線及 UV 分區。
        using var br = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("firepit-mesh").bytes));
        int nv=br.ReadInt32(), ni=br.ReadInt32();
        var pos=new Vector3[nv]; var nor=new Vector3[nv]; var uv=new Vector2[nv]; var idx=new int[ni];
        Vector3 Read3() => new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
        for (int i=0; i<nv; i++) pos[i]=Read3();
        for (int i=0; i<nv; i++) nor[i]=Read3();
        for (int i=0; i<nv; i++) uv[i]=new Vector2(br.ReadSingle(),br.ReadSingle());
        for (int i=0; i<ni; i++) idx[i]=br.ReadInt32();
        mesh=new Mesh { name="StoneFirePit", vertices=pos, normals=nor, uv=uv, triangles=idx };
        mesh.RecalculateBounds();
        Texture2D Tex(string name, bool linear)
        {
            var t = new Texture2D(2,2,TextureFormat.RGBA32,true,linear);
            t.LoadImage(Resources.Load<TextAsset>(name).bytes);
            t.wrapMode=TextureWrapMode.Repeat; t.anisoLevel=4;
            return t;
        }
        mat = new Material(Shader.Find("Medieval/FirePit"));
        mat.SetTexture("_BaseMap", Tex("firepit-diff",false));
        mat.SetTexture("_BumpMap", Tex("firepit-nor",true));
        mat.SetTexture("_RoughMap", Tex("firepit-rough",true));
    }

    public static void Spawn(Vector3 point, float yaw = 0)
    {
        // 這裡是水平的灰床，石基從最低側深入土裡，頂面離中心地表保持穩定。
        float lo = Ground(point), hi = lo;
        for (int i=0; i<24; i++)
        {
            float a = i*Mathf.PI/12;
            float y = Ground(point + new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.91f);
            lo = Mathf.Min(lo,y);
            hi = Mathf.Max(hi,y);
        }
        point.y = Mathf.Max(Ground(point), hi-.075f);
        Load();
        var camp = Structures.FieldAsset("campfire");
        const float size = 1.1f;
        float bottom = lo-point.y-.055f;
        // 石坑掃描網格沒有底面，環形礫土基座接住其下緣；中央炭床承托九根原柴。
        camp.Tint(0x685348);
        camp.Cyl(0,bottom,0,.815f,.74f,.162f-bottom,24,L.Rock,L.Dirt);
        camp.Tint(0x392923);
        camp.Cyl(0,.14f,0,.51f,.465f,.045f,18,L.Dirt,L.Dirt);
        camp.White();
        var frame = Mat.T(point) * Mat.RY(yaw);
        for (int i=0; i<3; i++)
        {
            float a = (i*2.094f+.5f) * Mathf.Rad2Deg;
            var local = Mat.RY(-90-a) * Mat.T(0,0,-2.35f);
            var site = frame * local;
            float high = Ground(site.t);
            for (int k=-4; k<=4; k++)
                for (int s=-1; s<=1; s++)
                    high = Mathf.Max(high, Ground(site.P(new Vector3(k*.21f,0,s*.19f))));
            local.t.y = high-point.y;
            camp.Push(local);
            // 兩根橫向木枕托住原木，兩端各自延伸至土裡。
            for (int j=-1; j<=1; j+=2)
                Timber(camp, frame*local, j*.59f, 0, .21f, .56f, .135f);
            camp.Tint(0x6a4a32);
            camp.Push(Mat.T(0,.302f,0)*Mat.RZ(-90));
            camp.Cyl(0,-.85f,0,.21f,.19f,1.7f,8,L.Bark,L.Plank);
            camp.Pop();

            camp.Pop();
            benches++;
        }
        // 每座的坡度及木枕長度不同，不得重用另一處營地的網格。
        var go = WorldBuilder.Place("campfire_" + Count, () => camp, point, yaw);
        go.name = "campfire";
        var pit = new GameObject("StoneFirePit");
        pit.transform.SetParent(go.transform,false);
        pit.transform.localPosition = Vector3.up * (-mesh.bounds.min.y*size-.04f);
        pit.transform.rotation = Quaternion.Euler(0,(point.x*37.7f+point.z*17.3f)%360f,0);
        pit.transform.localScale = Vector3.one * size;
        pit.AddComponent<MeshFilter>().sharedMesh=mesh;
        pit.AddComponent<MeshRenderer>().sharedMaterial=mat;
        for (int i=0; i<24; i++)
        {
            float a = i*Mathf.PI/12;
            CheckFoot(go.transform.TransformPoint(new Vector3(Mathf.Cos(a)*.815f,bottom,Mathf.Sin(a)*.815f)));
        }
        var f = Flames.All[Flames.All.Count-1];
        if (f.y < hi+.105f || Mathf.Abs(f.x-point.x)+Mathf.Abs(f.z-point.z) > .01f) failures++;
        if (hi-lo < bestGrade) { bestGrade=hi-lo; Sample=point; }
        Count++;
    }

    static void Timber(SB b, Mat frame, float x, float z, float w, float d, float top)
    {
        float Low(float dx,float dz)
        {
            var p = frame.P(new Vector3(x+dx,0,z+dz));
            return (Ground(p)-p.y)/frame.y.y;
        }
        float bottom = Low(0,0);
        for (int a=-1;a<=1;a++)
            for (int c=-1;c<=1;c++)
                bottom = Mathf.Min(bottom,Low(a*w*.5f,c*d*.5f));
        bottom = Mathf.Min(bottom-.045f,top-.035f);
        b.Tint(0x795538);
        b.BoxB(x,bottom,z,w,top-bottom,d,L.Plank);
        for (int a=-1;a<=1;a+=2)
            for (int c=-1;c<=1;c+=2)
                CheckFoot(frame.P(new Vector3(x+a*w*.5f,bottom,z+c*d*.5f)));
    }

    // 同一套公園、廣場、歇腳處預製網格可以被多處重用。支腳則逐實例配地形。
    public static void Support(Transform root, SB source, string key)
    {
        if (key == "c_forge") hearths++;
        if (key != "logs" && source.outdoorBenches == null) return;
        var b = new SB { solid = false };
        var frame = Mat.T(root.position)*Mat.RY(root.eulerAngles.y)*Mat.S(root.lossyScale.y);
        if (key == "logs")
        {
            for(int j=-1;j<=1;j+=2) Timber(b,frame,0,j*1.39f,2.75f,.26f,.105f);
            stacks++;
        }
        if (source.outdoorBenches != null)
            foreach (var seat in source.outdoorBenches)
            {
                b.Push(seat);
                for (int j=-1;j<=1;j+=2) Timber(b,frame*seat,j*.773f,0,.205f,.535f,.034f);
                b.Pop();
                benches++;
            }
        var go = new GameObject("接地木枕");
        go.transform.SetParent(root,false);
        go.AddComponent<MeshFilter>().sharedMesh = b.Build("接地木枕");
        go.AddComponent<MeshRenderer>().sharedMaterial = G.mat;
    }

    public static void Audit()
    {
        int expected = WorldMap.Camps.Count;
        foreach (var s in WorldMap.Sites) if (s.kind==1) expected++;
        foreach (var f in Flames.All)
            if (float.IsNaN(f.x+f.y+f.z+f.w) || float.IsInfinity(f.x+f.y+f.z+f.w) || f.w<=0) failures++;
        string summary = $"[FireAudit] camps={Count}/{expected} forge={hearths} benches={benches} woodStacks={stacks} " +
            $"contactSamples={feet} largestGap={worstGap:F4}m flames={Flames.All.Count} invalid={failures} campSample={Sample:F3}";
        if (failures != 0 || Count != expected) Debug.LogWarning(summary);
        else Debug.Log(summary);
    }
}