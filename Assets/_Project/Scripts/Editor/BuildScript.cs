using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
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
        private const string BootstrapScenePath = "Assets/KickOffBootstrap_Temp.unity";

        [MenuItem("KickOff/Build WebGL")]
        public static void BuildWebGL()
        {
            ApplySettings();

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length > 0)
            {
                Build(scenes);
                return;
            }

            // Until the project has a scene in Build Settings, build a throwaway one.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            try
            {
                CreateBootstrapScene();
                Build(new[] { BootstrapScenePath });
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(BootstrapScenePath);
            }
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

        private static void CreateBootstrapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x0f, 0x51, 0x32, 0xff); // pitch, STYLE.md
            camera.transform.position = new Vector3(0f, 0f, -10f);

            if (!EditorSceneManager.SaveScene(scene, BootstrapScenePath))
            {
                throw new BuildFailedException("Could not save the temporary scene " + BootstrapScenePath);
            }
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
