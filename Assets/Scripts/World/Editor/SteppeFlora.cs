using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor-only, persisted alongside each generated terrain copy for later restoration.
internal sealed class SteppeFlora : ScriptableObject
{
    const string Menu = "Tools/Adventurers Guild/";
    const string Root = TwoRidgesGenerator.Root;
    const int Resolution = 1024;
    [SerializeField] TerrainData original;
    [SerializeField] float distance, density;
    [SerializeField] bool draw;

    static bool Ready()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetActiveScene().path == TwoRidgesGenerator.ScenePath) return true;
        Debug.LogWarning("Open the generated TwoRidges scene outside Play mode first.");
        return false;
    }

    static IEnumerable<Terrain> Tiles()
    {
        foreach (var obj in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in obj.GetComponentsInChildren<Terrain>())
                if (t.terrainData != null) yield return t;
    }

    static SteppeFlora Backup(TerrainData data)
    {
        string path=AssetDatabase.GetAssetPath(data);
        if (!path.StartsWith(Root+"/Steppe")) return null;
        return AssetDatabase.LoadAssetAtPath<SteppeFlora>(Path.ChangeExtension(path,null)+"-Original.asset");
    }

    [MenuItem(Menu+"Add Eurasian Steppe")]
    static void Add()
    {
        if (!Ready()) return;
        Transform village=null;
        foreach (var obj in SceneManager.GetActiveScene().GetRootGameObjects())
            if (obj.name=="River Village") village=obj.transform;
        if (village==null) { Debug.LogWarning("Run Add River Village first."); return; }
        var shader=Shader.Find("Adventurers Guild/Steppe Wind");
        if (shader==null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
        { Debug.LogError("Check that SteppeWind.shader is imported and URP is active."); return; }

        Vector3 centre=village.position;
        var field=new SteppeField(centre.x,centre.z);
        foreach (Transform child in village)
        {
            // The village tool's buildings have box foundations, trees do not.
            var box=child.GetComponentInChildren<BoxCollider>();
            if (box==null) continue;
            Vector3 size=box.transform.lossyScale;
            field.Clear(child.position.x,child.position.z,
                .5*Mathf.Sqrt(size.x*size.x+size.z*size.z)+1.3);
        }
        var targets=new List<Terrain>();
        foreach (var tile in Tiles())
        {
            var src=tile.terrainData;
            Vector3 p=centre-tile.transform.position;
            float dx=p.x-Mathf.Clamp(p.x,0,src.size.x);
            float dz=p.z-Mathf.Clamp(p.z,0,src.size.z);
            if (dx*dx+dz*dz>=SteppeField.Radius*SteppeField.Radius) continue;
            if (Backup(src)!=null) { Debug.LogWarning("Steppe already present. Use Remove Eurasian Steppe first."); return; }
            if (!AssetDatabase.GetAssetPath(src).StartsWith(Root+"/Tiles/") ||
                src.alphamapLayers!=3 || src.detailPrototypes.Length!=0 ||
                src.terrainLayers[0]==null || !AssetDatabase.GetAssetPath(src.terrainLayers[0]).EndsWith("/Grass.terrainlayer"))
            { Debug.LogWarning("Expected original Two Ridges terrain layers and no existing details. Nothing changed."); return; }
            targets.Add(tile);
        }
        if (targets.Count==0) { Debug.LogError("No terrain under the village."); return; }

        // Never replace a previously saved asset. Regenerating Two Ridges clears the generated folder.
        string folder=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(Root,"Steppe"));
        if (string.IsNullOrEmpty(folder)) throw new IOException("Cannot create steppe folder.");
        var copies=new List<TerrainData>();
        try
        {
            EditorUtility.DisplayProgressBar("Eurasian Steppe","Growing plant meshes",0);
            var plants=SteppePlants.Create(folder,shader);
            var straw=GroundLayer(folder);
            foreach (var tile in targets)
            {
                EditorUtility.DisplayProgressBar("Eurasian Steppe",tile.name,(float)copies.Count/targets.Count);
                string path=folder+"/Meadow"+copies.Count;
                var backup=CreateInstance<SteppeFlora>();
                backup.original=tile.terrainData;
                backup.distance=tile.detailObjectDistance;
                backup.density=tile.detailObjectDensity;
                backup.draw=tile.drawTreesAndFoliage;
                AssetDatabase.CreateAsset(backup,path+"-Original.asset");
                if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(tile.terrainData),path+".asset"))
                    throw new IOException("Could not copy "+tile.name);
                var data=AssetDatabase.LoadAssetAtPath<TerrainData>(path+".asset");
                Paint(data,field,tile.transform.position,plants,straw);
                EditorUtility.SetDirty(data);
                copies.Add(data);
            }
            AssetDatabase.SaveAssets();
            for (int i=0;i<targets.Count;i++) Swap(targets[i],copies[i],null);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("500 m steppe added. Save the scene. Press 5 in Play mode for a ground-level view.");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    [MenuItem(Menu+"Remove Eurasian Steppe")]
    static void Remove()
    {
        if (!Ready()) return;
        int count=0;
        foreach (var tile in Tiles())
        {
            var backup=Backup(tile.terrainData);
            if (backup==null || backup.original==null) continue;
            Swap(tile,backup.original,backup);
            count++;
        }
        if (count>0) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Restored "+count+" original terrain tiles. Generated assets retained for Undo.");
    }

    static void Swap(Terrain tile, TerrainData data, SteppeFlora backup)
    {
        const string action="Switch steppe vegetation";
        Undo.RecordObject(tile,action);
        var collider=tile.GetComponent<TerrainCollider>();
        if (collider!=null)
        {
            Undo.RecordObject(collider,action);
            collider.terrainData=data;
        }
        tile.terrainData=data;
        tile.detailObjectDistance=backup==null ? 105 : backup.distance;
        tile.detailObjectDensity=backup==null ? 1 : backup.density;
        tile.drawTreesAndFoliage=backup==null || backup.draw;
        tile.Flush();
    }

    static TerrainLayer GroundLayer(string folder)
    {
        // A fourth terrain layer carries the warm seed-head bands into the distant basemap.
        const int n=128;
        var tex=new Texture2D(n,n,TextureFormat.RGB24,true);
        var pixels=new Color[n*n];
        var rng=new System.Random(123);
        for (int i=0;i<pixels.Length;i++)
            pixels[i]=new Color(.68f,.62f,.39f)*(.81f+.38f*(float)rng.NextDouble());
        tex.SetPixels(pixels);
        tex.Apply();
        AssetDatabase.CreateAsset(tex,folder+"/Straw.asset");
        var layer=new TerrainLayer { diffuseTexture=tex, tileSize=new Vector2(5,5) };
        AssetDatabase.CreateAsset(layer,folder+"/Straw.terrainlayer");
        return layer;
    }

    static void Paint(TerrainData data, SteppeField field, Vector3 origin,
                      DetailPrototype[] plants, TerrainLayer straw)
    {
        int n=data.alphamapResolution;
        var old=data.GetAlphamaps(0,0,n,n);
        var layers=new List<TerrainLayer>(data.terrainLayers) { straw };
        data.terrainLayers=layers.ToArray();
        var colors=new float[n,n,4];
        for (int row=0;row<n;row++)
        for (int col=0;col<n;col++)
        {
            double x=origin.x+data.size.x*col/(n-1.0);
            double z=origin.z+data.size.z*row/(n-1.0);
            float tint=(float)(field.Cover(x,z,6)*(.10+.78*field.Silver(x,z)))*old[row,col,0];
            colors[row,col,0]=old[row,col,0]-tint;
            colors[row,col,1]=old[row,col,1];
            colors[row,col,2]=old[row,col,2];
            colors[row,col,3]=tint;
        }
        data.SetAlphamaps(0,0,colors);
        data.SetBaseMapDirty();

        data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        data.SetDetailResolution(Resolution,8);
        data.detailPrototypes=plants;
        var rng=new System.Random(117+(int)origin.z);
        var maps=new int[plants.Length][,];
        for (int k=0;k<plants.Length;k++) maps[k]=new int[Resolution,Resolution];
        double width=data.size.x/(double)Resolution;
        for (int row=0;row<Resolution;row++)
        for (int col=0;col<Resolution;col++)
            field.Populate(maps,col,row,origin.x+(col+.5)*width,origin.z+(row+.5)*width,width,rng);
        for (int k=0;k<maps.Length;k++) data.SetDetailLayer(0,0,k,maps[k]);
    }
}
