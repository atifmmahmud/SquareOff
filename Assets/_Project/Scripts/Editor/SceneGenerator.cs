using KickOff.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KickOff.Editor
{
    /// <summary>
    /// Writes the match scene and makes it the only scene in Build Settings. Run from the menu,
    /// or with -executeMethod KickOff.Editor.SceneGenerator.GenerateMatchScene.
    /// </summary>
    public static class SceneGenerator
    {
        public const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("KickOff/Generate Match Scene")]
        public static void GenerateMatchScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Match", typeof(MatchBootstrapper));

            if (!EditorSceneManager.SaveScene(scene, MatchScenePath))
                throw new System.InvalidOperationException("Could not save " + MatchScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MatchScenePath, true) };
            AssetDatabase.SaveAssets();
        }
    }
}
