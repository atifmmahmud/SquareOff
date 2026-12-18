using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KickOff.Editor
{
    /// <summary>
    /// WebGL release build. Run through scripts/build-webgl.ps1, or with
    /// -executeMethod KickOff.Editor.BuildScript.BuildWebGL. Throws on failure, which makes
    /// batchmode Unity exit with a non-zero code.
    /// </summary>
    public static class BuildScript
    {
        private const string OutputPath = "Builds/WebGL/kickoff";

        [MenuItem("KickOff/Build WebGL")]
        public static void BuildWebGL()
        {
            ApplySettings();

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new BuildFailedException(
                    "No scene is enabled in Build Settings. Run KickOff > Generate Match Scene.");
            }

            Build(scenes);
        }

        private static void ApplySettings()
        {
            PlayerSettings.companyName = "Albissus";
            PlayerSettings.productName = "KickOff";
            // GitHub Pages sends no Content-Encoding header, so the loader has to decompress.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:Albissus-KickOff";
            AssetDatabase.SaveAssets();
        }

        private static void Build(string[] scenes)
        {
            // Start clean so no file from an earlier build is published.
            if (Directory.Exists(OutputPath))
            {
                Directory.Delete(OutputPath, true);
            }

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            });

            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"WebGL build {summary.result} with {summary.totalErrors} error(s).");
            }

            Debug.Log($"WebGL build succeeded: {OutputPath} " +
                      $"({summary.totalSize / (1024f * 1024f):F1} MB, {summary.totalTime:mm\\:ss}).");
        }
    }
}
