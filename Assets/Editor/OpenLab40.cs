using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lab40.EditorTools
{
    [InitializeOnLoad]
    internal static class OpenLab40
    {
        public const string ScenePath = "Assets/Scenes/Lab40.unity";
        static OpenLab40()
        {
            if (!UnityEngine.Application.isBatchMode)
                EditorApplication.delayCall += FirstOpen;
        }

        // On first import Unity Hub may start with an untitled default scene.
        // Do not replace a saved scene, unsaved work or a scene in Play mode.
        private static void FirstOpen()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += FirstOpen;
                return;
            }
            if (SessionState.GetBool("Lab40.Opened", false)) return;
            SessionState.SetBool("Lab40.Opened", true);
            Scene active = SceneManager.GetActiveScene();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !active.isDirty && string.IsNullOrEmpty(active.path))
                OpenBench();
        }

        private static void OpenBench()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView != null)
                sceneView.LookAt(new Vector3(0, 0.98f, 0.04f), Quaternion.Euler(23.91f, 0, 0), 0.85f);
        }

        [MenuItem("Лаборатория 40/Открыть установку")]
        private static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                OpenBench();
        }
    }
}
