using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Crookedile.UI.Input
{
    /// <summary>Installs prompt displays on scene-authored UI buttons that do not come from prefabs.</summary>
    internal static class InputPromptDisplayInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SubscribeToScenes()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                if (button.GetComponent<InputPromptDisplay>() == null)
                    button.gameObject.AddComponent<InputPromptDisplay>();
        }
    }
}
