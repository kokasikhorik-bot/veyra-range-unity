using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

public static class VeyraBuild
{
    [MenuItem("Veyra/Create range scene")]
    public static void Scene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Veyra Range", typeof(VeyraRange));
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Range.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Range.unity", true) };
        PlayerSettings.companyName = "Veyra Range";
        PlayerSettings.productName = "Veyra Range";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.veyrarange.sandbox");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.appleEnableAutomaticSigning = false;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.colorSpace = ColorSpace.Linear;
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Veyra/Build Linux preview")]
    public static void Linux() { Build(BuildTarget.StandaloneLinux64, "Builds/Linux/VeyraRange.x86_64"); }
    [MenuItem("Veyra/Export iOS Xcode project")]
    public static void IOS() { Build(BuildTarget.iOS, "Builds/iOS"); }
    static void Build(BuildTarget target, string path)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
            throw new InvalidOperationException("Unity build support module unavailable: " + target);
        Scene();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/Range.unity" }, locationPathName = path,
            target = target, options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Build failed: " + report.summary.result);
        Debug.Log("VEYRA_BUILD_SUCCESS " + report.summary.outputPath);
    }
}
