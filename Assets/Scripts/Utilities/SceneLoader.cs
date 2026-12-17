using System;
using Crookedile.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crookedile.Utilities
{
    public class SceneLoader : Singleton<SceneLoader>
    {
        private bool _isLoading = false;
        public bool IsLoading => _isLoading;

        /// <summary>True from the moment a load starts covering the screen until the new scene is fully revealed.</summary>
        public bool IsCovered { get; private set; }

        public event Action<string> OnSceneLoadStarted;
        public event Action<string, float> OnSceneLoadProgress;
        public event Action<string> OnSceneLoadCompleted;

        /// <summary>
        /// Awaited before a load starts and after it ends, so a loading screen can cover the swap (set by
        /// <c>LoadingScreen</c>, which lives in the UI layer). Null = load without cover.
        /// </summary>
        public Func<UniTask> Cover;

        public Func<UniTask> Uncover;

        public void LoadScene(string sceneName, bool async = true)
        {
            if (_isLoading)
            {
                GameLogger.LogWarning("Core", "Scene load already in progress!");
                return;
            }

            if (async)
            {
                LoadSceneTask(SceneManager.LoadSceneAsync(sceneName), sceneName).Forget();
            }
            else
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        public void LoadScene(int sceneIndex, bool async = true)
        {
            if (_isLoading)
            {
                GameLogger.LogWarning("Core", "Scene load already in progress!");
                return;
            }

            if (async)
            {
                string sceneName = SceneManager.GetSceneByBuildIndex(sceneIndex).name;
                LoadSceneTask(SceneManager.LoadSceneAsync(sceneIndex), sceneName).Forget();
            }
            else
            {
                SceneManager.LoadScene(sceneIndex);
            }
        }

        public void ReloadCurrentScene()
        {
            Scene currentScene = SceneManager.GetActiveScene();
            LoadScene(currentScene.name);
        }

        /// <summary>
        /// Drives an in-flight scene load: reports progress, releases activation at 90%,
        /// and fires the completion event. Shared by the name- and index-based overloads.
        /// </summary>
        private async UniTaskVoid LoadSceneTask(AsyncOperation operation, string sceneName)
        {
            _isLoading = true;
            operation.allowSceneActivation = false; // hold the swap until the cover is up
            OnSceneLoadStarted?.Invoke(sceneName);
            IsCovered = true;
            if (Cover != null)
                await Cover();

            while (!operation.isDone)
            {
                float progress = Mathf.Clamp01(operation.progress / 0.9f);
                OnSceneLoadProgress?.Invoke(sceneName, progress);

                if (operation.progress >= 0.9f)
                {
                    operation.allowSceneActivation = true;
                }

                await UniTask.Yield();
            }

            _isLoading = false;
            OnSceneLoadCompleted?.Invoke(sceneName);
            if (Uncover != null)
                await Uncover();
            IsCovered = false;
            GameLogger.LogInfo("Core", $"Scene loaded: {sceneName}");
        }
    }
}
