using System.Collections.Generic;
using GateCheck.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GateCheck.UI
{
    public sealed class BootController : MonoBehaviour
    {
        [SerializeField] private string nextSceneName = "Briefing";
        [SerializeField] private bool loadNextSceneOnStart = true;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            UnityGameLog.Initialize();
            UnityGameLog.Log("boot_awake", new Dictionary<string, object>
            {
                { "nextScene", nextSceneName },
                { "loadNextSceneOnStart", loadNextSceneOnStart }
            });
        }

        private void Start()
        {
            if (loadNextSceneOnStart && !string.IsNullOrWhiteSpace(nextSceneName))
            {
                UnityGameLog.Log("scene_load_requested", new Dictionary<string, object>
                {
                    { "from", "Boot" },
                    { "to", nextSceneName }
                });
                SceneManager.LoadScene(nextSceneName);
            }
        }

        private void OnApplicationQuit()
        {
            UnityGameLog.Shutdown();
        }
    }
}

