using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// All colours below are sRGB. The wind shader uses blade height for bending.
internal sealed class SteppePlants
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> tris = new List<int>();
    readonly System.Random rng = new System.Random(843);
    static readonly Color32 Root = new Color32(64, 66, 29, 255);
    static readonly Color32 Straw = new Color32(203, 177, 108, 255);
    static readonly Color32 Silk = new Color32(247, 234, 203, 255);
    static readonly Color32 Leaf = new Color32(152, 163, 72, 255);
    static readonly Color32 Sage = new Color32(163, 177, 141, 255);

    float Rand(float low, float high) => Mathf.Lerp(low, high, (float)rng.NextDouble());

    // A folded, tapered ribbon. Shared positions keep the segments together in wind.
    void Blade(Vector3 a, Vector3 b, Vector3 tip, Vector3 w, Color32 low, Color32 mid, Color32 high)
    {
        int k = vertices.Count;
        vertices.Add(a-w); vertices.Add(a+w);
        vertices.Add(b-w*.68f); vertices.Add(b+w*.68f); vertices.Add(tip);
        colors.Add(low); colors.Add(low); colors.Add(mid); colors.Add(mid); colors.Add(high);
        tris.AddRange(new[] { k,k+1,k+2, k+2,k+1,k+3, k+2,k+3,k+4 });
    }

    void Grow(int kind)
    {
        int count = kind == 2 ? 15 : kind == 3 ? 5 : 13;
        for (int i=0; i<count; ++i)
        {
            float a = i*2.4f + Rand(-.19f,.19f);
            var dir = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var side = new Vector3(-dir.z,0,dir.x);
            var up = Vector3.up;
            var basePoint = dir*Rand(.015f,.145f) - up*.065f;
            if (kind == 2) // silvery dwarf wormwood
            {
                float h = Rand(.26f,.57f);
                var shoot = basePoint + dir*Rand(.13f,.35f) + up*h;
                Blade(basePoint, (basePoint+shoot)*.5f, shoot, side*.033f, Root, Sage, Sage);
                for (int j=-1;j<=1;j+=2)
                {
                    var end = shoot + side*(j*.11f) + up*.085f;
                    Blade(Vector3.Lerp(basePoint,shoot,.57f),shoot,end,dir*.045f,Root,Sage,Sage);
                }
            }
            else if (kind == 3) // a loose spray of violet or golden flowers
            {
                var top = basePoint + up*Rand(.43f,.73f) + dir*.09f;
                Blade(basePoint,(basePoint+top)*.5f,top,side*.009f,Root,Leaf,Leaf);
                var petal = i<3 ? new Color32(165,115,211,255) : new Color32(255,197,49,255);
                for (int j=0;j<5;j++)
                {
                    float angle = j*1.256637f;
                    Vector3 outDir = dir*Mathf.Cos(angle)+side*Mathf.Sin(angle);
                    Blade(top, top+outDir*.026f+up*.012f, top+outDir*.042f+up*.032f,
                        Vector3.Cross(up,outDir)*.019f, Straw,petal,petal);
                }
            }
            else
            {
                float h = Rand(.22f,.51f) * (kind==0 ? 1.13f : .78f);
                float reach = Rand(.12f,.36f);
                Blade(basePoint,basePoint+dir*(reach*.39f)+up*(h*.8f),
                    basePoint+dir*reach+up*h,side*Rand(.016f,.038f),Root,
                    kind==0 ? new Color32(145,144,66,255) : new Color32(99,121,45,255),
                    kind==0 ? Straw : Leaf);
                if (kind!=0 || i%2!=0) continue;
                var ear = basePoint+up*Rand(.63f,.95f)+dir*Rand(.045f,.21f);
                Blade(basePoint,Vector3.Lerp(basePoint,ear,.52f)-dir*.04f,ear,
                    side*.009f,Root,Straw,Silk);
                var bend = ear+up*.095f+dir*.135f;
                Blade(ear,bend,ear+dir*.31f-up*.075f,side*.024f,Straw,Silk,Silk);
                Blade(ear,bend+side*.03f,ear+dir*.28f+side*.065f,up*.012f,Straw,Silk,Silk);
            }
        }
    }

    internal static DetailPrototype[] Create(string folder, Shader shader)
    {
        var material = new Material(shader) { enableInstancing = true };
        AssetDatabase.CreateAsset(material,folder+"/Steppe.mat");
        string[] names = { "Feather Grass", "Fescue", "Wormwood", "Wildflowers" };
        var result = new DetailPrototype[names.Length];
        for (int i=0; i<names.Length; i++)
        {
            var plant = new SteppePlants();
            plant.Grow(i);
            var mesh = new Mesh { name = names[i] };
            mesh.SetVertices(plant.vertices);
            mesh.SetColors(plant.colors);
            mesh.SetTriangles(plant.tris,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(.5f,.1f,.2f));
            mesh.bounds = bounds;
            string path = folder+"/"+names[i];
            AssetDatabase.CreateAsset(mesh,path+".asset");
            var obj = new GameObject(names[i]);
            try
            {
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj,path+".prefab");
                if (prefab == null) throw new System.InvalidOperationException("Could not save "+path);
                result[i] = new DetailPrototype {
                    prototype = prefab, usePrototypeMesh = true, useInstancing = true,
                    renderMode = DetailRenderMode.VertexLit, minWidth=.82f, maxWidth=1.34f,
                    minHeight=.74f, maxHeight=1.22f, noiseSpread=.19f, noiseSeed=300+i,
                    positionJitter=1f, alignToGround=.45f, useDensityScaling=true
                };
            }
            finally { Object.DestroyImmediate(obj); }
        }
        return result;
    }
}
