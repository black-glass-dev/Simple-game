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
        private const int MaxLoggedFailingSteps = 40;
        private const int MaxMessagesPerStep = 20;
        private const int MaxMessageCharacters = 1200;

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

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            catch (Exception exception)
            {
                Debug.LogError("[AndroidBuild] BuildPipeline.BuildPlayer threw an exception:\n" + exception);
                throw;
            }

            if (report == null)
            {
                Debug.LogError("[AndroidBuild] BuildPipeline.BuildPlayer returned a null BuildReport; no APK success can be reported.");
                throw new BuildFailedException("Android debug APK build returned no BuildReport.");
            }

            if (report.summary.result != BuildResult.Succeeded)
            {
                LogFailedBuildReport(report);
                throw new BuildFailedException(
                    "Android debug APK build failed with result " + report.summary.result + ". See [AndroidBuild] diagnostics above.");
            }

            if (!File.Exists(output))
            {
                Debug.LogError("[AndroidBuild] BuildReport succeeded, but the expected APK is missing: " + Path.GetFullPath(output));
                throw new BuildFailedException("Android build returned success but did not produce the expected APK: " + output);
            }

            FileInfo apk = new FileInfo(output);
            if (apk.Length <= 0)
            {
                Debug.LogError("[AndroidBuild] BuildReport succeeded, but the expected APK is empty: " + Path.GetFullPath(output));
                throw new BuildFailedException("Android build produced an empty APK: " + output);
            }

            Debug.Log("Saltwind Android debug APK built at " + output + " (" + apk.Length + " bytes; development build, no release keystore configured).");
            Console.WriteLine("Build succeeded!");
        }

        private static bool IsFailureMessage(LogType type)
        {
            return type == LogType.Error || type == LogType.Exception;
        }

        private static void LogFailedBuildReport(BuildReport report)
        {
            BuildSummary summary = report.summary;
            Debug.LogError(
                "[AndroidBuild] BuildReport failed: result=" + summary.result +
                ", totalErrors=" + summary.totalErrors +
                ", totalWarnings=" + summary.totalWarnings + ".");

            BuildStep[] steps = report.steps;
            if (steps == null || steps.Length == 0)
            {
                Debug.LogError("[AndroidBuild] BuildReport contains no build steps.");
                return;
            }

            int failingSteps = 0;
            int omittedSteps = 0;
            for (int i = 0; i < steps.Length; i++)
            {
                BuildStep step = steps[i];
                BuildStepMessage[] messages = step.messages;
                int errorCount = 0;
                if (messages != null)
                {
                    for (int j = 0; j < messages.Length; j++)
                        if (IsFailureMessage(messages[j].type))
                            errorCount++;
                }

                if (errorCount == 0)
                    continue;
                if (failingSteps >= MaxLoggedFailingSteps)
                {
                    omittedSteps++;
                    continue;
                }

                failingSteps++;
                Debug.LogError(
                    "[AndroidBuild] Failing build step " + failingSteps + ": " + step.name +
                    " (depth=" + step.depth + ", errors=" + errorCount + ").");

                int loggedMessages = 0;
                for (int j = 0; messages != null && j < messages.Length; j++)
                {
                    BuildStepMessage message = messages[j];
                    if (!IsFailureMessage(message.type))
                        continue;
                    if (loggedMessages >= MaxMessagesPerStep)
                    {
                        Debug.LogError("[AndroidBuild] Additional error messages for this step omitted.");
                        break;
                    }

                    string content = message.content ?? string.Empty;
                    if (content.Length > MaxMessageCharacters)
                        content = content.Substring(0, MaxMessageCharacters) + " …[message clipped]";
                    Debug.LogError("[AndroidBuild] Step error/exception: " + content);
                    loggedMessages++;
                }
            }

            if (failingSteps == 0)
            {
                Debug.LogError(
                    "[AndroidBuild] Unity reported a failed BuildReport but exposed no error-typed BuildStep messages.");
            }
            if (omittedSteps > 0)
                Debug.LogError("[AndroidBuild] Omitted " + omittedSteps + " additional failing build step(s) due to diagnostic limits.");
        }
    }
}
