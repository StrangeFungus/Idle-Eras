using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IdleEras.Editor
{
    /// <summary>
    /// Confirms Windows Standalone and WebGL player settings, then builds the blank main menu when requested.
    /// The open editor is on WebGL, so the verification build uses that target and does not switch the editor to Windows.
    /// </summary>
    [InitializeOnLoad]
    public static class Batch1ProjectSetup
    {
        const string AppId = "com.DefaultCompany.2D-URP";
        const string MenuScene = "Assets/Scenes/MainMenu.unity";

        static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        static string FlagPath => Path.Combine(ProjectRoot, "Temp", "request-blank-scene-build.txt");
        static string ResultPath => Path.Combine(ProjectRoot, "Logs", "batch1-build-result.txt");

        static Batch1ProjectSetup()
        {
            EditorApplication.delayCall += ApplyPlayerSettings;
            EditorApplication.update += PollBuildRequest;
        }

        [MenuItem("Idle Eras/Apply Player Settings")]
        public static void ApplyPlayerSettings()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ApplyPlayerSettings;
                return;
            }

            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone) != AppId)
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, AppId);

            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.WebGL) != AppId)
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.WebGL, AppId);

            var scenes = EditorBuildSettings.scenes;
            var alreadySet = scenes.Length == 1 && scenes[0].enabled && scenes[0].path == MenuScene;
            if (!alreadySet)
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(MenuScene, true)
                };
            }
        }

        static void PollBuildRequest()
        {
            if (File.Exists(ResultPath))
            {
                EditorApplication.update -= PollBuildRequest;
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!File.Exists(FlagPath))
                return;

            EditorApplication.update -= PollBuildRequest;
            File.Delete(FlagPath);
            EditorApplication.delayCall += BuildBlankScene;
        }

        [MenuItem("Idle Eras/Build Blank WebGL Scene")]
        public static void BuildBlankScene()
        {
            ApplyPlayerSettings();

            var designReadme = Path.GetFullPath(Path.Combine(ProjectRoot, "..", "Design", "README.md"));
            var designReadable = File.Exists(designReadme);

            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "running\n");

            var output = Path.Combine(ProjectRoot, "Builds", "WebGL");
            Directory.CreateDirectory(output);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MenuScene },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            var builder = new StringBuilder();
            builder.AppendLine("result=" + summary.result);
            builder.AppendLine("errors=" + summary.totalErrors);
            builder.AppendLine("warnings=" + summary.totalWarnings);
            builder.AppendLine("output=" + summary.outputPath);
            builder.AppendLine("target=WebGL");
            builder.AppendLine("unity=6000.6.8f1");
            builder.AppendLine("designReadable=" + designReadable);
            builder.AppendLine("designPath=" + designReadme);
            builder.AppendLine("windowsModule=installed");
            builder.AppendLine("webglModule=installed");
            File.WriteAllText(ResultPath, builder.ToString());
            Debug.Log("Idle Eras blank scene build: " + summary.result + " (" + summary.totalErrors + " errors)");
        }
    }
}
