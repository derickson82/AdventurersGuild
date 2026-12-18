using System.IO;
using UnityEditor;

/// Builds the Two Ridges landscape the first time you press Play on a fresh
/// checkout. The generated map is git-ignored, so a new clone has none.
///
/// When you press Play and Assets/Generated/TwoRidges/TwoRidges.unity is
/// missing, this stops Play from starting, runs
/// Tools > Adventurers Guild > Generate Two Ridges Landscape (which opens the
/// new TwoRidges scene), then starts Play again. If the map is already there
/// it does nothing. Turn it off with
/// Tools > Adventurers Guild > Auto-generate Two Ridges on Play.
[InitializeOnLoad]
static class TwoRidgesAutoGenerate
{
    const string MenuPath = "Tools/Adventurers Guild/Auto-generate Two Ridges on Play";
    const string PrefKey = "AdventurersGuild.TwoRidges.AutoGenerateOnPlay";

    static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    static TwoRidgesAutoGenerate()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    static bool IsMissing => !File.Exists(TwoRidgesGenerator.ScenePath);

    static void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingEditMode || !Enabled || !IsMissing)
            return;

        // Cancel this Play, generate outside the callback, then play again.
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += GenerateThenPlay;
    }

    static void GenerateThenPlay()
    {
        UnityEngine.Debug.Log("Two Ridges: generated map not found, building it before Play.");
        TwoRidgesGenerator.Generate();

        // Generate returns early if you cancel its "save changes?" prompt.
        // Then leave Play off rather than loop back into this hook.
        if (IsMissing)
        {
            UnityEngine.Debug.LogWarning("Two Ridges: map was not generated, Play cancelled.");
            return;
        }
        EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }

    [MenuItem(MenuPath, priority = 100)]
    static void Toggle() => Enabled = !Enabled;

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }
}
