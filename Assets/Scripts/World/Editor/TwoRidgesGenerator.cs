using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AdventurersGuild.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Builds the "Two Ridges and a Tower" test scene: an 8 x 8 grid of 2 km
/// terrain tiles (16 x 16 km), a river surface, a tower site on a tile seam
/// and observation points at about 0.5, 2, 5 and 10 km.
///
/// Everything goes into Assets/Generated/TwoRidges/, which is git-ignored and
/// rebuilt from the seed each time. Run it from
/// Tools > Adventurers Guild > Generate Two Ridges Landscape.
public static class TwoRidgesGenerator
{
    internal const string Root = "Assets/Generated/TwoRidges";
    internal const string ScenePath = Root + "/TwoRidges.unity";

    // First guesses, see the PR description.
    const int Seed = 1;
    const int TilesPerSide = 8;
    const float TileSize = (float)(TwoRidgesLandscape.SizeMeters / TilesPerSide); // 2000 m
    const int HeightmapResolution = 513; // about 3.9 m between samples
    const int AlphamapResolution = 256;  // about 7.8 m per splat texel
    const float MaxHeight = 1500f;
    const float CameraFarClip = 20000f;

    static readonly double[] ObservationDistances = { 500, 2000, 5000, 10000 };

    [MenuItem("Tools/Adventurers Guild/Generate Two Ridges Landscape")]
    public static void Generate()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var land = new TwoRidgesLandscape(Seed);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            PrepareFolders();

            TerrainLayer[] layers = CreateTerrainLayers();
            Material terrainMaterial = CreateMaterial("Terrain", "Universal Render Pipeline/Terrain/Lit", Color.white, 0f);

            var tiles = new Terrain[TilesPerSide, TilesPerSide];
            var tilesRoot = new GameObject("Terrain Tiles").transform;
            int done = 0;
            for (int j = 0; j < TilesPerSide; j++)
            for (int i = 0; i < TilesPerSide; i++)
            {
                EditorUtility.DisplayProgressBar("Two Ridges",
                    $"Terrain tile {i},{j}", (float)done++ / (TilesPerSide * TilesPerSide));
                tiles[i, j] = CreateTile(land, i, j, layers, terrainMaterial, tilesRoot);
            }
            ConnectNeighbors(tiles);

            EditorUtility.DisplayProgressBar("Two Ridges", "River, tower site, observation points", 1f);
            CreateRiver(land);
            Transform towerSite = CreateTowerSite(land);
            List<ObservationPoint> points = CreateObservationPoints(land, towerSite);
            SetUpPlayerAndLight(points, towerSite);

            float seamError = MaxSeamError(tiles);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"Two Ridges: generated {TilesPerSide * TilesPerSide} tiles in {timer.Elapsed.TotalSeconds:F1} s. " +
                      $"Largest height difference across a tile seam: {seamError * 1000f:F1} mm. Scene: {ScenePath}");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    // ---- Folders and materials ---------------------------------------------

    static void PrepareFolders()
    {
        if (AssetDatabase.IsValidFolder(Root))
            AssetDatabase.DeleteAsset(Root);
        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");
        AssetDatabase.CreateFolder("Assets/Generated", "TwoRidges");
        AssetDatabase.CreateFolder(Root, "Tiles");
        AssetDatabase.CreateFolder(Root, "Layers");
    }

    static Material CreateMaterial(string name, string shaderName, Color color, float smoothness)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogWarning($"Two Ridges: shader '{shaderName}' not found, using the default.");
            shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }
        var mat = new Material(shader) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(mat, $"{Root}/{name}.mat");
        return mat;
    }

    /// Placeholder layers: flat colours with a little noise, made here so the
    /// test map needs no imported art.
    static TerrainLayer[] CreateTerrainLayers()
    {
        return new[]
        {
            CreateLayer("Grass",  new Color(0.30f, 0.42f, 0.20f), 11),
            CreateLayer("Rock",   new Color(0.46f, 0.43f, 0.39f), 12),
            CreateLayer("Gravel", new Color(0.58f, 0.53f, 0.44f), 13),
        };
    }

    static TerrainLayer CreateLayer(string name, Color baseColor, int seed)
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        var rng = new System.Random(seed);
        var pixels = new Color[size * size];
        for (int p = 0; p < pixels.Length; p++)
        {
            float shade = 0.85f + 0.3f * (float)rng.NextDouble();
            pixels[p] = baseColor * shade;
        }
        tex.SetPixels(pixels);
        string texPath = $"{Root}/Layers/{name}.png";
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath);

        var layer = new TerrainLayer
        {
            diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath),
            tileSize = new Vector2(4, 4),
        };
        AssetDatabase.CreateAsset(layer, $"{Root}/Layers/{name}.terrainlayer");
        return layer;
    }

    // ---- Terrain tiles -----------------------------------------------------

    static Terrain CreateTile(TwoRidgesLandscape land, int i, int j,
                              TerrainLayer[] layers, Material material, Transform parent)
    {
        double u0 = i * (double)TileSize, v0 = j * (double)TileSize;

        var data = new TerrainData
        {
            heightmapResolution = HeightmapResolution,
            alphamapResolution = AlphamapResolution,
            baseMapResolution = 512,
        };
        data.size = new Vector3(TileSize, MaxHeight, TileSize);
        data.terrainLayers = layers;

        // Heights: [row = z, column = x], normalised to 0..1 of MaxHeight.
        // Neighbouring tiles sample the same world positions along shared
        // edges, so seams match exactly.
        int hr = HeightmapResolution;
        double hs = TileSize / (double)(hr - 1);
        var heights = new float[hr, hr];
        Parallel.For(0, hr, z =>
        {
            for (int x = 0; x < hr; x++)
            {
                double h = land.Height(u0 + x * hs, v0 + z * hs);
                heights[z, x] = Mathf.Clamp01((float)(h / MaxHeight));
            }
        });
        data.SetHeights(0, 0, heights);

        // Splat map: rock on steep slopes, gravel along the river, grass elsewhere.
        int ar = AlphamapResolution;
        double asz = TileSize / (double)(ar - 1);
        var alpha = new float[ar, ar, layers.Length];
        Parallel.For(0, ar, z =>
        {
            for (int x = 0; x < ar; x++)
            {
                double u = u0 + x * asz, v = v0 + z * asz;
                const double e = 2;
                double dhdu = (land.Height(u + e, v) - land.Height(u - e, v)) / (2 * e);
                double dhdv = (land.Height(u, v + e) - land.Height(u, v - e)) / (2 * e);
                double slopeDeg = System.Math.Atan(System.Math.Sqrt(dhdu * dhdu + dhdv * dhdv)) * 180 / System.Math.PI;

                float rock = Mathf.InverseLerp(26f, 38f, (float)slopeDeg);
                float gravel = 1f - Mathf.InverseLerp(
                    (float)TwoRidgesLandscape.RiverHalfWidth + 10f,
                    (float)(TwoRidgesLandscape.RiverHalfWidth + TwoRidgesLandscape.RiverBankWidth),
                    (float)land.RiverDistance(u, v));
                gravel *= 1f - rock;
                float grass = 1f - rock - gravel;
                alpha[z, x, 0] = grass;
                alpha[z, x, 1] = rock;
                alpha[z, x, 2] = gravel;
            }
        });
        data.SetAlphamaps(0, 0, alpha);

        AssetDatabase.CreateAsset(data, $"{Root}/Tiles/Tile_{i}_{j}.asset");

        GameObject go = Terrain.CreateTerrainGameObject(data);
        go.name = $"Tile {i},{j}";
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(
            (float)(u0 - TwoRidgesLandscape.SizeMeters / 2), 0f,
            (float)(v0 - TwoRidgesLandscape.SizeMeters / 2));
        go.isStatic = true;

        var terrain = go.GetComponent<Terrain>();
        terrain.materialTemplate = material;
        terrain.heightmapPixelError = 5;
        terrain.basemapDistance = 1500;
        terrain.drawInstanced = true;
        terrain.groupingID = 0;
        terrain.allowAutoConnect = true;
        return terrain;
    }

    static void ConnectNeighbors(Terrain[,] tiles)
    {
        int n = tiles.GetLength(0);
        for (int j = 0; j < n; j++)
        for (int i = 0; i < n; i++)
        {
            tiles[i, j].SetNeighbors(
                i > 0 ? tiles[i - 1, j] : null,      // left (west)
                j < n - 1 ? tiles[i, j + 1] : null,  // top (north)
                i < n - 1 ? tiles[i + 1, j] : null,  // right (east)
                j > 0 ? tiles[i, j - 1] : null);     // bottom (south)
        }
    }

    /// Largest height difference, in metres, between matching samples on
    /// either side of every tile seam. Should be 0.
    static float MaxSeamError(Terrain[,] tiles)
    {
        int n = tiles.GetLength(0), r = HeightmapResolution;
        float worst = 0f;
        for (int j = 0; j < n; j++)
        for (int i = 0; i < n; i++)
        {
            TerrainData a = tiles[i, j].terrainData;
            for (int k = 0; k < r; k++)
            {
                if (i < n - 1)
                    worst = Mathf.Max(worst, Mathf.Abs(a.GetHeight(r - 1, k) - tiles[i + 1, j].terrainData.GetHeight(0, k)));
                if (j < n - 1)
                    worst = Mathf.Max(worst, Mathf.Abs(a.GetHeight(k, r - 1) - tiles[i, j + 1].terrainData.GetHeight(k, 0)));
            }
        }
        return worst;
    }

    // ---- River -------------------------------------------------------------

    /// One ribbon mesh down the whole river at water level. Its edges sit
    /// inside the banks, so the terrain hides them.
    static void CreateRiver(TwoRidgesLandscape land)
    {
        const double step = 10;
        double halfWidth = TwoRidgesLandscape.RiverHalfWidth + 0.4 * TwoRidgesLandscape.RiverBankWidth;
        int rows = (int)(TwoRidgesLandscape.SizeMeters / step) + 1;
        double offset = TwoRidgesLandscape.SizeMeters / 2;

        var verts = new Vector3[rows * 2];
        var uvs = new Vector2[rows * 2];
        var tris = new int[(rows - 1) * 6];
        for (int r = 0; r < rows; r++)
        {
            double v = r * step;
            double cx = land.RiverX(v), slope = land.RiverSlope(v);
            double len = System.Math.Sqrt(1 + slope * slope);
            double nx = 1 / len, nz = -slope / len; // perpendicular to the flow
            float y = (float)land.WaterLevel(v);
            verts[r * 2] = new Vector3((float)(cx - nx * halfWidth - offset), y, (float)(v - nz * halfWidth - offset));
            verts[r * 2 + 1] = new Vector3((float)(cx + nx * halfWidth - offset), y, (float)(v + nz * halfWidth - offset));
            uvs[r * 2] = new Vector2(0, (float)(v / 50));
            uvs[r * 2 + 1] = new Vector2(1, (float)(v / 50));
            if (r < rows - 1)
            {
                int t = r * 6, a = r * 2;
                tris[t] = a; tris[t + 1] = a + 2; tris[t + 2] = a + 1;
                tris[t + 3] = a + 1; tris[t + 4] = a + 2; tris[t + 5] = a + 3;
            }
        }

        var mesh = new Mesh { name = "River" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, $"{Root}/River.asset");

        var go = new GameObject("River");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial =
            CreateMaterial("Water", "Universal Render Pipeline/Lit", new Color(0.16f, 0.32f, 0.45f), 0.92f);
        go.isStatic = true;
    }

    // ---- Tower site and observation points -----------------------------------

    static Vector3 ToWorld(TwoRidgesLandscape land, double u, double v, double up = 0)
    {
        double o = TwoRidgesLandscape.SizeMeters / 2;
        return new Vector3((float)(u - o), (float)(land.Height(u, v) + up), (float)(v - o));
    }

    static Transform CreateTowerSite(TwoRidgesLandscape land)
    {
        var (u, v) = land.TowerSite();
        var site = new GameObject("Tower Site").transform;
        site.position = ToWorld(land, u, v);

        // A plain 50 m post so the observation points have something to look
        // at. A stand-in, not the test tower: building that is step 2.
        var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
        post.name = "Placeholder 50 m Post";
        post.transform.SetParent(site, false);
        post.transform.localScale = new Vector3(4f, (float)TwoRidgesLandscape.TowerHeight + 4f, 4f);
        post.transform.localPosition = new Vector3(0f, (float)TwoRidgesLandscape.TowerHeight / 2f - 2f, 0f);
        post.GetComponent<Renderer>().sharedMaterial =
            CreateMaterial("Post", "Universal Render Pipeline/Lit", new Color(0.75f, 0.12f, 0.08f), 0.2f);
        return site;
    }

    static List<ObservationPoint> CreateObservationPoints(TwoRidgesLandscape land, Transform towerSite)
    {
        var root = new GameObject("Observation Points").transform;
        var list = new List<ObservationPoint>();
        Vector3 towerTop = towerSite.position + Vector3.up * (float)TwoRidgesLandscape.TowerHeight;

        foreach (var spot in land.FindObservationSpots(ObservationDistances))
        {
            string label = spot.TargetDistance >= 1000 ? $"{spot.TargetDistance / 1000:0.#} km" : $"{spot.TargetDistance:0} m";
            if (!spot.Found)
            {
                Debug.LogWarning($"Two Ridges: no observation point at {label} has a clear view of the tower site.");
                continue;
            }

            var go = new GameObject($"Observe {label}");
            go.transform.SetParent(root, false);
            go.transform.position = ToWorld(land, spot.U, spot.V, TwoRidgesLandscape.EyeHeight);
            go.transform.rotation = Quaternion.LookRotation(towerTop - go.transform.position);

            var point = go.AddComponent<ObservationPoint>();
            point.target = towerSite;
            point.plannedDistance = (float)spot.TargetDistance;
            list.Add(point);
        }
        return list;
    }

    // ---- Player, camera, light ---------------------------------------------

    static void SetUpPlayerAndLight(List<ObservationPoint> points, Transform towerSite)
    {
        // Replace the default camera with a first-person player.
        var defaultCamera = Camera.main;
        if (defaultCamera != null) Object.DestroyImmediate(defaultCamera.gameObject);

        var player = new GameObject("Player");
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = CameraFarClip;
        cam.fieldOfView = 60f;
        camGo.AddComponent<AudioListener>();

        var fpc = player.AddComponent<FirstPersonController>();
        fpc.cameraPivot = camGo.transform;

        var hopper = player.AddComponent<ObservationPointHopper>();
        hopper.points = points.ToArray();
        hopper.towerSite = towerSite;

        // Start at the nearest observation point, facing the tower site.
        if (points.Count > 0)
        {
            Vector3 eye = points[0].transform.position;
            player.transform.position = eye - Vector3.up * 1.7f + Vector3.up * 0.1f;
            Vector3 flat = towerSite.position - eye;
            flat.y = 0f;
            player.transform.rotation = Quaternion.LookRotation(flat);
        }
        else
        {
            player.transform.position = towerSite.position + Vector3.up * 2f;
        }

        // Low afternoon sun from the south-west so the ridges read in relief.
        var light = Object.FindFirstObjectByType<Light>();
        if (light != null)
            light.transform.rotation = Quaternion.Euler(35f, 40f, 0f);
    }
}
