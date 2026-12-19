using AdventurersGuild.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class HorizonLabWindow : EditorWindow
{
    const string Folder="Assets/Generated/HorizonLab";
    const string ScenePath=Folder+"/HorizonLab.unity";
    HorizonMode mode=HorizonMode.Flat;
    HorizonSpacing spacing=HorizonSpacing.Standard;
    bool posts;

    [MenuItem("Tools/Adventurers Guild/64 km Horizon Lab")]
    static void Open() => GetWindow<HorizonLabWindow>("64 km Horizon Lab");

    void OnGUI()
    {
        EditorGUILayout.LabelField("64 × 64 km   /   Terrain comparison",EditorStyles.boldLabel);
        mode=(HorizonMode)EditorGUILayout.EnumPopup("Starting mode",mode);
        spacing=(HorizonSpacing)EditorGUILayout.EnumPopup("Grid",spacing);
        posts=EditorGUILayout.Toggle("Calibration posts",posts);
        EditorGUILayout.HelpBox($"Samples every {2000f/(int)spacing:0.###} m. "+
            "Terrain is built in Play mode. The fine grid has 33.6 million triangles. Start with Standard.",MessageType.Info);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            if(GUILayout.Button("Open lab scene")) Prepare();
    }

    void Prepare()
    {
        Shader shader=Shader.Find("Adventurers Guild/Horizon Lab");
        if(shader==null || ShaderUtil.ShaderHasError(shader))
        { Debug.LogError("Missing or invalid HorizonLab shader. Check Console."); return; }
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if(!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets","Generated");
        if(!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Generated","HorizonLab");
        HorizonLab lab=null;
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null)
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<HorizonLab>(out var found)) { lab=found; break; }
            if(lab==null) { Debug.LogError("Existing scene has no HorizonLab. Left unchanged."); return; }
        }
        else
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Horizon Camera") { tag="MainCamera" };
            camera.AddComponent<Camera>();
            camera.AddComponent<AudioListener>();
            lab=camera.AddComponent<HorizonLab>();
        }
        lab.terrainShader=shader;
        lab.initialMode=mode;
        lab.spacing=spacing;
        lab.showPosts=posts;
        EditorSceneManager.MarkSceneDirty(lab.gameObject.scene);
        if(EditorSceneManager.SaveScene(lab.gameObject.scene,ScenePath))
        {
            Selection.activeGameObject=lab.gameObject;
            Debug.Log("Horizon Lab ready. Press Play. M changes mode, T toggles posts, F zooms.");
            Close();
        }
    }
}
