using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingRoomMR
{
    public static class DesktopDemoMenu
    {
        [MenuItem("Living Room MR/Open Desktop Build Demo")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Living Room MR Desktop Demo");
            root.AddComponent<DesktopBuildDemo>();
            Selection.activeGameObject = root;
        }
    }
}
