using System.Collections.Generic;
using AdventurersGuild.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Optional, editor-only draw-distance fixture for the generated Two Ridges map.
/// Uses ordinary renderers (no Terrain tree cutoff, LODs or runtime spawning).
internal sealed class RiverVillage
{
    const string Menu = "Tools/Adventurers Guild/Add River Village";
    const string Folder = TwoRidgesGenerator.Root + "/Village";
    const string VillageName = "River Village";
    const double North = TwoRidgesLandscape.SizeMeters / 2;
    readonly TwoRidgesLandscape land = new TwoRidgesLandscape();
    double westBank;
    Transform root;
    Material plaster, timber, stone, clay, slate, dark, pine, leaf;
    Mesh gable;

    [MenuItem(Menu)]
    static void Add()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != TwoRidgesGenerator.ScenePath)
        {
            Debug.LogWarning("Open the generated TwoRidges scene outside Play mode first.");
            return;
        }
        ObservationPointHopper hopper = null;
        foreach (var obj in scene.GetRootGameObjects())
        {
            if (obj.name == VillageName)
            {
                Selection.activeGameObject = obj;
                Debug.Log("River Village already exists. Selected it in the Hierarchy.");
                return;
            }
            if (obj.TryGetComponent<ObservationPointHopper>(out var player)) hopper = player;
        }
        if (hopper == null || hopper.points == null || hopper.points.Length != 4)
        {
            Debug.LogWarning("Expected the original Two Ridges player and four tower viewpoints.");
            return;
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) { Debug.LogError("URP Lit shader missing."); return; }
        new RiverVillage().Build(hopper, shader);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    void Build(ObservationPointHopper hopper, Shader shader)
    {
        westBank = land.RiverX(North) - 120;
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder(TwoRidgesGenerator.Root, "Village");
        plaster = Paint(shader, "Limewash", 0.88f, 0.75f, 0.54f);
        timber = Paint(shader, "Cedar", 0.48f, 0.28f, 0.15f);
        stone = Paint(shader, "Stone", 0.55f, 0.52f, 0.46f);
        clay = Paint(shader, "Tile", 0.67f, 0.24f, 0.12f);
        slate = Paint(shader, "Slate", 0.19f, 0.24f, 0.29f);
        dark = Paint(shader, "Recess", 0.12f, 0.09f, 0.07f);
        pine = Paint(shader, "Evergreen", 0.10f, 0.28f, 0.17f);
        leaf = Paint(shader, "Leaf", 0.32f, 0.48f, 0.15f);
        gable = RoofMesh();
        AssetDatabase.SaveAssets();

        root = new GameObject(VillageName).transform;
        root.position = Ground(0, 0);
        // Leave the west approach open to the hall. Doors face the common.
        House("Guild hall", 0, 0, 90, 16, 21, 8, plaster, clay);
        House("Barn", 18, 52, 20, 12, 19, 6, timber, slate);
        House("Inn", -27, 37, 4, 14, 11, 7, plaster, slate);
        House("Workshop", -16, -45, 172, 13, 10, 4, stone, clay);
        Cottage(-44, 15, -76, true);
        Cottage(-48, 49, -34, false);
        Cottage(-18, 64, 8, true);
        Cottage(24, 25, 80, false);
        Cottage(31, -5, 99, true);
        Cottage(23, -30, 120, false);
        Cottage(8, -58, 179, true);
        Cottage(-41, -45, -120, false);

        Grove(-55, 30, 13);
        Grove(-33, 66, 10);
        Grove(3, 34, 12);
        Grove(39, 44, 15);
        Grove(41, 12, 10);
        Grove(40, -42, 14);
        Grove(-9, -67, 13);
        Grove(-53, -63, 11);
        Grove(-25, 12, 9);
        Grove(6, -26, 10);

        var points = new List<ObservationPoint>(hopper.points);
        // Bearings from +X towards +Z, checked against the seed-1 height field.
        View(points, 90, 204);
        View(points, 500, 200);
        View(points, 2000, 188);
        View(points, 5000, 226);
        View(points, 6000, 22);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Add River Village");
        Undo.RecordObject(hopper, "Add village viewpoints");
        hopper.points = points.ToArray();
        Selection.activeGameObject = root.gameObject;
        Debug.Log("River Village added. Save the scene, then press 5-9 in Play mode for 90 m, 500 m, 2 km, 5 km and 6 km.");
    }

    Vector3 Ground(float x, float z) => new Vector3((float)(westBank - North) + x,
        (float)land.Height(westBank + x, North + z), z);

    void View(List<ObservationPoint> list, int distance, int degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        var t = Child(root, $"Key {list.Count + 1} - Village {distance} m");
        t.position = Ground(distance * Mathf.Cos(a), distance * Mathf.Sin(a))
            + Vector3.up * ((float)TwoRidgesLandscape.EyeHeight + 0.25f);
        t.rotation = Quaternion.LookRotation(root.position + Vector3.up * 6 - t.position);
        var point = t.gameObject.AddComponent<ObservationPoint>();
        point.target = root;
        point.plannedDistance = distance;
        list.Add(point);
    }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    void Part(Transform parent, Material mat, float x, float y, float z,
        float width, float height, float depth, PrimitiveType shape = PrimitiveType.Cube)
    {
        var obj = GameObject.CreatePrimitive(shape);
        obj.name = mat.name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(x, y, z);
        obj.transform.localScale = new Vector3(width, height, depth);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (shape == PrimitiveType.Sphere || mat == dark)
            Object.DestroyImmediate(obj.GetComponent<Collider>());
    }

    void Cottage(float x, float z, float yaw, bool red) =>
        House("Cottage", x, z, yaw, red ? 8 : 9, 10, 4, plaster, red ? clay : slate);

    void House(string name, float x, float z, float yaw, float w, float d, float h,
        Material walls, Material roof)
    {
        var t = Child(root, name);
        t.position = Ground(x, z);
        t.localRotation = Quaternion.Euler(0, yaw, 0);
        // Extend the plinth below grade so downhill corners stay supported.
        Part(t, stone, 0, -0.6f, 0, w + 0.3f, 2.4f, d + 0.3f);
        Part(t, walls, 0, h/2, 0, w, h, d);
        float rise = w * 0.38f;
        var ridge = Child(t, "Gable");
        ridge.localPosition = Vector3.up * h;
        ridge.localScale = new Vector3(w + 1, rise, d + 1);
        ridge.gameObject.AddComponent<MeshFilter>().sharedMesh = gable;
        ridge.gameObject.AddComponent<MeshRenderer>().sharedMaterial = roof;
        Part(t, stone, w*0.24f, h + rise*0.5f, d*0.24f, 1, rise, 1);
        Part(t, dark, 0, 1.2f, -d/2, w*0.22f, 2.6f, 0.4f);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(t, dark, side*w*0.32f, 2, -d/2, 1.2f, 1.4f, 0.12f);
            for (int bay = -1; bay <= 1; bay++)
                Part(t, dark, side*w/2, h*0.55f, bay*d*0.3f, 0.12f, 1.5f, 1.3f);
        }
    }

    void Grove(float x, float z, float height)
    {
        Tree(x, z, height, pine);
        Tree(x + 6, z + 3, height*0.74f, leaf);
        Tree(x - 4, z + 6, height*0.87f, pine);
    }

    void Tree(float x, float z, float h, Material foliage)
    {
        var t = Child(root, "Tree");
        t.position = Ground(x, z);
        Part(t, timber, 0, h*0.22f, 0, 0.55f, h*0.6f, 0.55f);
        float width = h * (foliage == pine ? 0.38f : 0.65f);
        Part(t, foliage, 0, h*0.64f, 0, width, h*0.72f, width, PrimitiveType.Sphere);
    }

    static Material Paint(Shader shader, string name, float r, float g, float b)
    {
        string path = $"{Folder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(shader) { name = name };
        mat.SetColor("_BaseColor", new Color(r, g, b));
        mat.SetFloat("_Smoothness", 0.08f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Mesh RoofMesh()
    {
        const string path = Folder + "/Gable.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;
        var a = new Vector3(-0.5f, 0, -0.5f);
        var b = new Vector3(0.5f, 0, -0.5f);
        var c = new Vector3(0, 1, -0.5f);
        var d = a + Vector3.forward;
        var e = b + Vector3.forward;
        var f = c + Vector3.forward;
        // Duplicate vertices between faces for hard edges and flat shading.
        mesh = new Mesh { name = "Gable" };
        mesh.vertices = new[] { a,c,b, d,e,f, a,d,f,c, b,c,f,e, a,b,e,d };
        mesh.triangles = new[] { 0,1,2, 3,4,5, 6,7,8, 6,8,9, 10,11,12, 10,12,13,
                                 14,15,16, 14,16,17 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
