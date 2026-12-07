using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GameMuseum.Person1.EditorTools
{
    /// <summary>
    /// CLI entry point so Play Mode can be launched without the editor UI:
    ///   Unity -projectPath <repo> -executeMethod GameMuseum.Person1.EditorTools.CliPlayMode.EnterPlayMode
    /// </summary>
    public static class CliPlayMode
    {
        private const string MuseumScenePath = "Assets/Person1_Museum/Scenes/GameMuseum.unity";

        public static void EnterPlayMode()
        {
            if (!EditorApplication.isPlaying && System.IO.File.Exists(MuseumScenePath))
                EditorSceneManager.OpenScene(MuseumScenePath, OpenSceneMode.Single);

            EditorApplication.EnterPlaymode();
            Debug.Log("[CliPlayMode] Entered Play Mode.");
        }

        public static void ExitPlayMode()
        {
            EditorApplication.ExitPlaymode();
        }
    }
}
