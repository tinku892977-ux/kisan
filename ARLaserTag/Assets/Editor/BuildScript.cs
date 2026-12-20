using UnityEditor;
using System.Linq;
using System.Collections.Generic;

public class BuildScript
{
    public static void BuildAndroid()
    {
        // Set Android as build target
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        // Hardcoded scene list (no Editor available to populate EditorBuildSettings.scenes)
        string[] scenes = { "Assets/Scenes/ARGameScene.unity" };

        // Build options
        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = "KisanLightArena.apk";
        buildPlayerOptions.target = BuildTarget.Android;
        buildPlayerOptions.options = BuildOptions.None;

        // Perform build
        BuildPipeline.BuildPlayer(buildPlayerOptions);
    }
}
