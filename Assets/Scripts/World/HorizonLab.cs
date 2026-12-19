using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using S = AdventurersGuild.World.HorizonSurface;

namespace AdventurersGuild.World
{
    [RequireComponent(typeof(Camera))]
    public sealed class HorizonLab : MonoBehaviour
    {
        public Shader terrainShader;
        public HorizonMode initialMode = HorizonMode.Flat;
        public HorizonSpacing spacing = HorizonSpacing.Standard;
        public bool showPosts = false;

        static readonly string[] Modes={"Flat reference","A   Horizon checks","B   Vertex shader","C   Baked heights","D   Sphere patch"};
        static readonly string[] Views={"Level plain","West ridge","River valley","Eastern plateau","High summit","Map overview"};
        static readonly Color Grass=new Color(.44f,.53f,.30f), Sand=new Color(.69f,.64f,.43f),
            Rock=new Color(.46f,.425f,.405f), Snow=new Color(.94f,.95f,.97f);
        // Centre distances from viewpoint 1, in km. Angles separate the silhouettes at zoom.
        static readonly int[] Ranges={5,10,20,29,30,30,40,60};
        static readonly int[] Heights={50,50,50,50,50,100,100,300};
        readonly Transform[] posts=new Transform[Ranges.Length];
        readonly Mesh[] meshes=new Mesh[S.Across*S.Across];
        readonly CancellationTokenSource cancel=new CancellationTokenSource();
        Camera cam;
        Material land,marker;
        S field;
        HorizonMode mode;
        int view, loaded;
        float x,z,agl,yaw,pitch,zoom=60;
        bool busy=true,menu,hud=true;
        string status="Sampling elevations", report="";
        int frames;
        double start,avg;
        int[] indices;
        Vector3[] vertices;
        Color32[] colors;

        bool suite;
        int runIndex;
        double nextRun;
        string suiteFile;
        readonly System.Text.StringBuilder allRuns=new System.Text.StringBuilder();

#if UNITY_EDITOR
        const string SuiteKey="AdventurersGuild.HorizonLab.AutoFine";
        [UnityEditor.MenuItem("Tools/Adventurers Guild/Run 9 Fine Benchmarks")]
        static void LaunchFine()
        {
            if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
            { Debug.LogWarning("Stop Play mode before starting the Fine suite."); return; }
            const string path="Assets/Generated/HorizonLab/HorizonLab.unity";
            if(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path)==null)
            { Debug.LogWarning("First open a lab scene from Tools > Adventurers Guild > 64 km Horizon Lab."); return; }
            if(!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
            foreach(var root in scene.GetRootGameObjects())
            {
                if(!root.TryGetComponent<HorizonLab>(out var lab) || lab.terrainShader==null) continue;
                UnityEditor.SessionState.SetBool(SuiteKey,true);
                UnityEditor.EditorApplication.isPlaying=true;
                return;
            }
            Debug.LogError("Reopen the lab from the 64 km Horizon Lab window to restore the camera and shader.");
        }

        [UnityEditor.InitializeOnLoadMethod]
        static void ClearPendingRunOnExit()
        {
            UnityEditor.EditorApplication.playModeStateChanged+=state=>{
                if(state==UnityEditor.PlayModeStateChange.EnteredEditMode)
                    UnityEditor.SessionState.EraseBool(SuiteKey);
            };
        }
#endif

        void PrepareSuite()
        {
            suite=true;
            spacing=HorizonSpacing.Fine;
            initialMode=HorizonMode.Flat;
            showPosts=true;
            runIndex=0;
            allRuns.Clear();
            string desktop=System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
            string name="HorizonFine-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".csv";
            suiteFile=System.IO.Path.Combine(System.IO.Directory.Exists(desktop)?desktop:Application.persistentDataPath,name);
        }

        void Settle()
        {
            showPosts=runIndex<6;
            Jump(runIndex<3 ? 0 : runIndex<6 ? 4 : 5);
            PlaceCamera();
            nextRun=Time.realtimeSinceStartupAsDouble+(runIndex==0 ? 20 : 5);
            summary="";
        }

        void SaveSuiteRun()
        {
            string[] lines=csv.ToString().Split(new[]{'\r','\n'},System.StringSplitOptions.RemoveEmptyEntries);
            if(runIndex==0) allRuns.AppendLine("run,repeat,"+lines[0]);
            for(int i=1;i<lines.Length;i++)
                allRuns.AppendLine((runIndex+1)+","+(runIndex%3+1)+","+lines[i]);
            try { System.IO.File.WriteAllText(suiteFile,allRuns.ToString()); }
            catch(System.Exception)
            {
                suiteFile=System.IO.Path.Combine(Application.persistentDataPath,System.IO.Path.GetFileName(suiteFile));
                try { System.IO.File.WriteAllText(suiteFile,allRuns.ToString()); }
                catch(System.Exception e)
                {
                    suite=false; report="Save failed. Results in Console.";
                    Debug.LogError(e.Message+"\n"+allRuns);
                    return;
                }
            }
            if(++runIndex<9) { Settle(); return; }
            suite=false;
            report="9/9 complete. CSV path in Console.";
            Debug.Log("Horizon Fine complete. 45 measurements saved to "+suiteFile);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.RevealInFinder(suiteFile);
#endif
        }

        IEnumerator Start()
        {
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool(SuiteKey,false))
            {
                UnityEditor.SessionState.EraseBool(SuiteKey);
                PrepareSuite();
            }
#endif
            cam=GetComponent<Camera>();
            if (terrainShader==null || !terrainShader.isSupported)
            { status="Horizon Lab shader unavailable. Check URP."; yield break; }
            cam.farClipPlane=105000;
            cam.nearClipPlane=1;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.72f,.81f,.88f);
            cam.useOcclusionCulling=false;
            land=new Material(terrainShader);
            marker=new Material(terrainShader);
            marker.SetFloat("_Marker",1);
            var surface=new S((int)spacing);
            field=surface;
            var token=cancel.Token;
            var task=Task.Run(()=>surface.Generate(token),token);
            while (!task.IsCompleted)
            {
                status="Sampling elevations   "+100*field.Completed/(field.Last+1)+"%";
                yield return null;
            }
            if (task.IsFaulted) { Debug.LogException(task.Exception); status="Generation failed. See Console."; yield break; }
            if (task.IsCanceled) yield break;
            PrepareGrid();
            for(int i=0;i<posts.Length;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.name=Ranges[i]+" km / "+Heights[i]+" m";
                go.GetComponent<MeshRenderer>().sharedMaterial=marker;
                posts[i]=go.transform;
                go.SetActive(false);
            }
            Jump(showPosts ? 0 : 1);
            yield return Build(initialMode);
            if(suite) Settle();
        }

        void PrepareGrid()
        {
            int n=field.Cells;
            vertices=new Vector3[(n+1)*(n+1)];
            colors=new Color32[vertices.Length];
            indices=new int[6*n*n];
            int k=0;
            for(int j=0;j<n;j++)
            for(int i=0;i<n;i++)
            {
                int a=j*(n+1)+i,b=a+n+1;
                indices[k++]=a; indices[k++]=b; indices[k++]=a+1;
                indices[k++]=a+1; indices[k++]=b; indices[k++]=b+1;
            }
        }

        static HorizonMode Geometry(HorizonMode m) =>
            m==HorizonMode.BakedHeight || m==HorizonMode.SpherePatch ? m : HorizonMode.Flat;

        IEnumerator Build(HorizonMode next)
        {
            busy=true; menu=false;
            bool rebuild=loaded==0 || Geometry(mode)!=Geometry(next);
            mode=next;
            cam.cullingMask=0;
            foreach(var m in new[]{land,marker})
                if(mode==HorizonMode.VertexBend) m.EnableKeyword("LAB_BEND"); else m.DisableKeyword("LAB_BEND");
            if(rebuild)
            {
                var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<meshes.Length;i++)
                {
                    Tile(i);
                    if(timer.ElapsedMilliseconds>=12)
                    {
                        status=Modes[(int)mode]+"    "+(i+1)+" / "+meshes.Length+" tiles";
                        yield return null;
                        timer.Restart();
                    }
                }
                loaded=meshes.Length;
            }
            cam.cullingMask=1; // Generated geometry is on Default only.
            PlaceCamera();
            ResetAverage();
            busy=false;
        }

        static Vector3 Point(HorizonMode m,double east,double height,double north)
        {
            S.Project(m,east,height,north,out float a,out float b,out float c);
            return new Vector3(a,b,c);
        }

        Color32 Shade(int i,int j,float h)
        {
            float dx=(field.Sample(Mathf.Min(field.Last,i+1),j)-field.Sample(Mathf.Max(0,i-1),j))/(2*field.Step);
            float dz=(field.Sample(i,Mathf.Min(field.Last,j+1))-field.Sample(i,Mathf.Max(0,j-1)))/(2*field.Step);
            float slope=Mathf.Sqrt(dx*dx+dz*dz);
            Color c=Color.Lerp(Sand,Grass,Mathf.InverseLerp(15,240,h));
            c=Color.Lerp(c,Rock,Mathf.Max(Mathf.InverseLerp(.22f,.67f,slope),Mathf.InverseLerp(600,1450,h)));
            c=Color.Lerp(c,Snow,Mathf.InverseLerp(1710,2350,h-440*slope));
            float sun=(.60f+.66f*dx+.45f*dz)/Mathf.Sqrt(1+slope*slope);
            c*=.53f+.61f*Mathf.Clamp01(sun);
            c.a=1;
            return c;
        }

        void Tile(int id)
        {
            int n=field.Cells, ix=id%S.Across, iz=id/S.Across;
            int ox=ix*S.Tile-S.Half,oz=iz*S.Tile-S.Half;
            bool fresh=meshes[id]==null;
            int k=0;
            for(int j=0;j<=n;j++)
            for(int i=0;i<=n;i++)
            {
                int u=ix*n+i,v=iz*n+j;
                float h=field.Sample(u,v);
                vertices[k]=Point(mode,ox+i*field.Step,h,oz+j*field.Step);
                if(fresh) colors[k]=Shade(u,v,h);
                k++;
            }
            if(fresh)
            {
                var go=new GameObject($"Lab tile {ix},{iz}");
                var mesh=new Mesh {name=go.name};
                meshes[id]=mesh;
                mesh.vertices=vertices;
                mesh.colors32=colors;
                mesh.triangles=indices;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=land;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            else meshes[id].vertices=vertices;
            meshes[id].RecalculateBounds();
            // Conservative shared bounds for flat and shader-bent views. The
            // largest possible depression across the diagonal is about 643 m.
            if(Geometry(mode)==HorizonMode.Flat)
            {
                var bounds=meshes[id].bounds;
                bounds.Encapsulate(bounds.min-Vector3.up*650);
                meshes[id].bounds=bounds;
            }
        }

        Quaternion LocalFrame(float east,float north)
        {
            if(mode!=HorizonMode.SpherePatch) return Quaternion.identity;
            Vector3 up=new Vector3(east,0,north);
            float angle=up.magnitude/(float)S.Radius;
            up=up.normalized*Mathf.Sin(angle)+Vector3.up*Mathf.Cos(angle);
            return Quaternion.FromToRotation(Vector3.up,up);
        }

        void PlaceCamera()
        {
            double height=field.Ground(x,z)+agl;
            transform.position=Point(mode,x,height,z);
            transform.rotation=LocalFrame(x,z)*Quaternion.Euler(pitch,yaw,0);
            cam.fieldOfView=zoom;
            for(int i=0;i<posts.Length;i++)
            {
                float angle=(i-3.5f)*.5f*Mathf.Deg2Rad;
                float px=-30000+Ranges[i]*1000*Mathf.Cos(angle);
                float pz=-24500-Ranges[i]*1000*Mathf.Sin(angle);
                double top=field.Ground(px,pz)+Heights[i];
                bool visible=showPosts;
                if(mode==HorizonMode.HorizonChecks)
                    visible &= Mathf.Sqrt((px-x)*(px-x)+(pz-z)*(pz-z)) <= S.Horizon(height)+S.Horizon(top);
                Transform post=posts[i];
                if(post.gameObject.activeSelf!=visible) post.gameObject.SetActive(visible);
                if(!visible) continue;
                post.position=Point(mode,px,top-Heights[i]*.5,pz);
                post.localScale=new Vector3(12,Heights[i],12);
                post.rotation=LocalFrame(px,pz);
            }
        }

        void Jump(int index)
        {
            view=index; zoom=60;
            switch(index)
            {
                case 0: x=-30000; z=-24500; agl=1.7f; yaw=90; pitch=0; break;
                case 1: x=-12906.25f; z=12250; agl=45; yaw=112; pitch=12; break;
                case 2: x=-2900; z=-9000; agl=160; yaw=10; pitch=6; break;
                case 3: x=21000; z=10000; agl=200; yaw=236; pitch=12; break;
                case 4: x=-19343.75f; z=26937.5f; agl=55; yaw=138; pitch=13; break;
                default: x=0; z=0; agl=60000; yaw=0; pitch=90; break;
            }
            ResetAverage();
        }

        void ResetAverage() { frames=0; avg=0; start=Time.realtimeSinceStartupAsDouble; }

        void Update()
        {
            if(busy) return;
            double now=Time.realtimeSinceStartupAsDouble;
            frames++;
            if(now-start>=1) { avg=1000*(now-start)/frames; frames=0; start=now; }
            if(suite && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                running=false; suite=false; report="Cancelled after "+runIndex+" runs.";
                Debug.Log(report+(runIndex>0 ? " Partial CSV: "+suiteFile : ""));
                return;
            }
            if(running) { Measure(now); return; }
            if(suite) { if(now>=nextRun) BeginRun(); return; }
            var kb=Keyboard.current;
            if(kb!=null)
            {
                if(kb.hKey.wasPressedThisFrame) { hud=!hud; menu=false; }
                if(kb.tKey.wasPressedThisFrame) showPosts=!showPosts;
                if(kb.bKey.wasPressedThisFrame) { BeginRun(); return; }
                if(kb.mKey.wasPressedThisFrame) { StartCoroutine(Build((HorizonMode)(((int)mode+1)%5))); return; }
                for(int i=0;i<Views.Length;i++) if(kb[Key.Digit1+i].wasPressedThisFrame) Jump(i);
                float step=Time.unscaledDeltaTime*(kb.leftShiftKey.isPressed ? 2500 : kb.leftCtrlKey.isPressed ? 8 : 220);
                float forward=(kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0);
                float right=(kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0);
                float a=yaw*Mathf.Deg2Rad;
                x=Mathf.Clamp(x+step*(forward*Mathf.Sin(a)+right*Mathf.Cos(a)),-31999,31999);
                z=Mathf.Clamp(z+step*(forward*Mathf.Cos(a)-right*Mathf.Sin(a)),-31999,31999);
                agl=Mathf.Clamp(agl+step*((kb.eKey.isPressed?1:0)-(kb.qKey.isPressed?1:0)),1.7f,60000);
                if(kb.fKey.wasPressedThisFrame) zoom=zoom<60 ? 60 : 5;
            }
            var mouse=Mouse.current;
            if(mouse!=null && mouse.rightButton.isPressed)
            {
                Vector2 delta=mouse.delta.ReadValue()*(zoom/60*.12f);
                yaw+=delta.x; pitch=Mathf.Clamp(pitch-delta.y,-90,90);
            }
            PlaceCamera();
        }

        void OnDestroy()
        {
            cancel.Cancel();
            foreach(var mesh in meshes) if(mesh!=null) Destroy(mesh);
            if(land!=null) Destroy(land);
            if(marker!=null) Destroy(marker);
        }

        // Benchmark uses elapsed wall-clock frame time. Includes editor, CPU, GPU
        // waits and VSync. No changes to project quality settings or frame caps.
        bool running;
        int pass;
        double warmUntil, sampleStart;
        readonly System.Collections.Generic.List<double> samples=new System.Collections.Generic.List<double>(4096);
        readonly System.Text.StringBuilder csv=new System.Text.StringBuilder();
        double lastFrame;
        string summary="";

        void BeginRun()
        {
            running=true; hud=true; menu=false;
            csv.Clear();
            csv.AppendLine("mode,view,x,z,agl,yaw,pitch,fov,posts,spacing_m,width,height,vsync,frames,mean_ms,p95_ms,avg_fps,unity_reserved_bytes");
            pass=0; summary=""; report="";
            StartCoroutine(NextPass());
        }

        IEnumerator NextPass()
        {
            warmUntil=double.PositiveInfinity;
            yield return Build((HorizonMode)pass);
            samples.Clear();
            warmUntil=Time.realtimeSinceStartupAsDouble+2;
            sampleStart=0;
        }

        void Measure(double now)
        {
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)
            { running=false; report="Test cancelled"; return; }
            if(now<warmUntil) return;
            if(sampleStart==0) { sampleStart=lastFrame=now; return; }
            samples.Add((now-lastFrame)*1000);
            lastFrame=now;
            if(now-sampleStart<5) return;
            double mean=(now-sampleStart)*1000/samples.Count;
            samples.Sort();
            double p95=samples[(int)System.Math.Ceiling(samples.Count*.95)-1];
            long bytes=UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
            csv.AppendLine(System.FormattableString.Invariant(
                $"{Modes[pass]},{Views[view]},{x},{z},{agl},{yaw},{pitch},{zoom},{showPosts},{field.Step},{Screen.width},{Screen.height},{QualitySettings.vSyncCount},{samples.Count},{mean:F3},{p95:F3},{1000/mean:F2},{bytes}"));
            summary+=$"{Modes[pass]}  {mean:F2} ms   p95 {p95:F2} ms\n";
            if(++pass<Modes.Length) { StartCoroutine(NextPass()); return; }
            running=false;
            if(suite) { SaveSuiteRun(); return; }
            string file=System.IO.Path.Combine(Application.persistentDataPath,
                "Horizon-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv");
            try
            {
                System.IO.File.WriteAllText(file,csv.ToString());
                report="CSV saved. See Console for path.";
                Debug.Log("Horizon Lab results: "+file+"\n"+csv);
            }
            catch(System.Exception e)
            {
                report="CSV write failed. Results in Console.";
                Debug.LogWarning(e.Message+"\n"+csv);
            }
        }

        void OnGUI()
        {
            if(busy) { GUI.Box(new Rect(12,12,360,36),status); return; }
            if(suite)
            {
                string phase=running ? "Mode "+(pass+1)+" / 5   "+Modes[pass] :
                    "Settling   "+System.Math.Max(0,System.Math.Ceiling(nextRun-Time.realtimeSinceStartupAsDouble))+" s";
                GUI.Box(new Rect(12,12,348,82),"FINE    /    RUN "+(runIndex+1)+" OF 9    /    "+Views[view]+"\n"+
                    phase+"\n"+Screen.width+" × "+Screen.height+"     Esc cancels");
                return;
            }
            if(!hud) return;
            GUI.Box(new Rect(12,12,344,PanelHeight()),"HORIZON LAB     /     64 × 64 km");
            GUILayout.BeginArea(new Rect(23,39,322,440));
            if(running)
            {
                GUILayout.Label($"Pass {pass+1}/5   {Modes[pass]}   •   Esc cancels");
                GUILayout.Label(sampleStart==0 ? "Warming up" : $"Measuring   {lastFrame-sampleStart:F1} / 5 seconds");
            }
            else
            {
                if(GUILayout.Button(Modes[(int)mode]+"     ▼    [M]")) menu=!menu;
                if(menu)
                {
                    for(int i=0;i<Modes.Length;i++)
                        if(GUILayout.Button(Modes[i])) { menu=false; StartCoroutine(Build((HorizonMode)i)); }
                }
                else
                {
                    int choice=GUILayout.SelectionGrid(view,Views,2);
                    if(choice!=view) { Jump(choice); PlaceCamera(); }
                    showPosts=GUILayout.Toggle(showPosts,"Calibration posts [T]");
                    if(GUILayout.Button("Compare all five   •   35 s + setup [B]")) BeginRun();
                }
            }
            GUILayout.Label($"{field.Step:0.##} m grid    |    {agl:0.0} m above ground    |    {zoom:0}°");
            GUILayout.Label(avg>0 ? $"{avg:F2} ms/frame    {1000/avg:F1} FPS    •    1 s mean" : "Sampling frames...");
            if(!running && !menu)
            {
                GUILayout.Label("1–6 views   •   RMB look   •   F zoom   •   H hide\nWASD fly   •   Q/E down/up   •   Shift fast   Ctrl slow");
                if(view==0 && showPosts)
                    GUILayout.Label("Left to right, km     5   10   20   29   30   30   40   60\nPost height, m     50   50   50   50   50  100  100  300");
            }
            if(!menu && summary!="") GUILayout.Label(summary+report);
            GUILayout.EndArea();
        }

        float PanelHeight() => running ? 260 : menu ? 280 : 300+(view==0 && showPosts ? 42:0)+(summary!="" ? 116:0);
    }
}
