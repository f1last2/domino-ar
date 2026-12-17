using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DominoAR.EditorTools
{
    /// <summary>Règle le projet pour Android et fabrique l'APK à installer sur le téléphone.</summary>
    public static class DominoAndroidBuild
    {
        const string OutputPath = "Builds/DominoAR.apk";
        const string ReportPath = "Logs/DominoAR-build.txt";
        const string PendingKey = "DominoAR.BuildPending";

        /// <summary>Applique les réglages Android, puis lance la fabrication.</summary>
        [MenuItem("Domino AR/Exporter l'APK Android", priority = 40)]
        static void Export()
        {
            WriteReport("En cours");
            PlayerSettings.productName = "Domino AR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.dominoar.app");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.bundleVersionCode++; // chaque APK remplace le précédent
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; // Android 8
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.buildAppBundle = false;
            AssetDatabase.SaveAssets();

            // Changer de plateforme recompile les scripts : la suite reprend dans Resume().
            SessionState.SetBool(PendingKey, true);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    SessionState.SetBool(PendingKey, false);
                    WriteReport("Echec : impossible de passer sur Android");
                    return;
                }
            }
            EditorApplication.delayCall += Build;
        }

        [InitializeOnLoadMethod]
        static void Resume()
        {
            if (SessionState.GetBool(PendingKey, false)) EditorApplication.delayCall += Build;
        }

        static void Build()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Build;
                return;
            }
            if (!SessionState.GetBool(PendingKey, false)) return;
            SessionState.SetBool(PendingKey, false);

            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/DominoAR/Scenes/DominoAR.unity" },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
            });

            string text = $"{report.summary.result} en {report.summary.totalTime:mm\\:ss}, {report.summary.totalErrors} erreur(s)\n";
            foreach (var step in report.steps)
                foreach (var message in step.messages)
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        text += $"[{step.name}] {message.content}\n";
            WriteReport(text);
        }

        static void WriteReport(string text) => File.WriteAllText(ReportPath, text);
    }
}
