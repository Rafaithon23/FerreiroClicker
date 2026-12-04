using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuilder
{
    [MenuItem("Tools/Ferreiro Clicker/Build Windows final")]
    public static void Public()
    {
        Build(false);
    }

    public static void QACapture()
    {
        QAUpgradeTests.Run();
        ReviewRegressionTests.Run();
        ForgeSetup.SmokeTests();
        ForgeGameplayTests.Run();
        Build(true);
    }

    public static void Both()
    {
        QACapture();
        Public();
    }

    static void Build(bool qa)
    {
        ForgeSetup.Configure();
        foreach (var entry in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(entry.path);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (behaviour == null)
                        throw new Exception("Missing script in " + entry.path + " under " + root.name);
        }

        if (Resources.Load<ShopArtCatalog>("ShopArtCatalog") == null)
            throw new Exception("Shop catalog reference is missing");
        Debug.Log("RELEASE_SCENE_REFERENCES_PASSED");
        string folder = qa ? "Builds/QARelease" : "Builds/Public";
        Directory.CreateDirectory(folder);
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = folder + "/FerreiroClicker.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
            extraScriptingDefines = qa ? new[]
            {
                "QA_CAPTURE"
            }

            : Array.Empty<string>()
        };
        var result = BuildPipeline.BuildPlayer(options);
        if (result.summary.result != BuildResult.Succeeded)
            throw new Exception("Release build failed");
        File.WriteAllText(folder + "/BUILD_INFO.txt", "Ferreiro Clicker\nWindows x64\nDevelopment Build: false\nQA capture hooks: " + qa + "\nUnity: " + Application.unityVersion + "\n");
        Debug.Log(qa ? "QA_RELEASE_BUILD_PASSED" : "PUBLIC_RELEASE_BUILD_PASSED");
    }
}
