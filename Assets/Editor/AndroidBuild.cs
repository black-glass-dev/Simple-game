using System;
using System.IO;
using LanternsOfSaltwind;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LanternsOfSaltwind.Editor
{
    public static class AndroidBuild
    {
        public static void BuildDebug()
        {
            ProjectSetup.ApplyPlayerSettings();
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Could not switch the active Unity build target to Android.");

            EditorBuildSettingsScene[] enabledScenes = Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled);
            if (enabledScenes.Length == 0)
                throw new BuildFailedException("No enabled scenes are listed in Editor Build Settings.");
            for (int i = 0; i < enabledScenes.Length; i++)
                if (!File.Exists(enabledScenes[i].path))
                    throw new BuildFailedException("Enabled build scene is missing: " + enabledScenes[i].path);

            const string output = "build/Android/LanternsOfSaltwind-debug.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(enabledScenes, scene => scene.path),
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android debug APK build failed with result " + report.summary.result + ".");
            Debug.Log("Saltwind Android debug APK built at " + output + " (development build, no release keystore configured).");
        }
    }
}
