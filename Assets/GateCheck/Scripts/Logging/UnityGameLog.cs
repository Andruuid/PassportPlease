using System.Collections.Generic;
using UnityEngine;

namespace GateCheck.Logging
{
    public static class UnityGameLog
    {
        private static GameFileLogger activeLogger;
        private static bool subscribedToUnityLogs;
        private static bool lifecycleObjectCreated;

        public static string CurrentLogPath => activeLogger?.CurrentLogPath;

        public static void Initialize()
        {
            if (activeLogger != null)
            {
                return;
            }

            activeLogger = new GameFileLogger(Application.persistentDataPath);
            EnsureLifecycleObject();

            if (!subscribedToUnityLogs)
            {
                Application.logMessageReceived += HandleUnityLog;
                subscribedToUnityLogs = true;
            }

            Log("app_start", new Dictionary<string, object>
            {
                { "unityVersion", Application.unityVersion },
                { "platform", Application.platform.ToString() },
                { "appVersion", Application.version },
                { "applicationIdentifier", Application.identifier },
                { "buildGuid", Application.buildGUID },
                { "debugBuild", Debug.isDebugBuild },
                { "deviceModel", SystemInfo.deviceModel },
                { "operatingSystem", SystemInfo.operatingSystem },
                { "graphicsDevice", SystemInfo.graphicsDeviceName },
                { "screen", Screen.width + "x" + Screen.height },
                { "safeArea", FormatRect(Screen.safeArea) }
            });
        }

        public static void Log(string eventName)
        {
            activeLogger?.LogEvent(eventName);
        }

        public static void Log(string eventName, IReadOnlyDictionary<string, object> fields)
        {
            activeLogger?.LogEvent(eventName, fields);
        }

        public static void Shutdown()
        {
            if (subscribedToUnityLogs)
            {
                Application.logMessageReceived -= HandleUnityLog;
                subscribedToUnityLogs = false;
            }

            activeLogger?.Dispose();
            activeLogger = null;
            lifecycleObjectCreated = false;
        }

        private static void EnsureLifecycleObject()
        {
            if (lifecycleObjectCreated)
            {
                return;
            }

            var lifecycleObject = new GameObject("[GateCheck Log Lifecycle]");
            Object.DontDestroyOnLoad(lifecycleObject);
            lifecycleObject.AddComponent<UnityGameLogLifecycle>();
            lifecycleObjectCreated = true;
        }

        private static void HandleUnityLog(string condition, string stackTrace, LogType type)
        {
            activeLogger?.LogEvent("unity_log", new Dictionary<string, object>
            {
                { "type", type.ToString() },
                { "message", condition },
                { "stackTrace", stackTrace }
            });
        }

        private static string FormatRect(Rect rect)
        {
            return string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "{0:0.##},{1:0.##},{2:0.##},{3:0.##}",
                rect.x,
                rect.y,
                rect.width,
                rect.height);
        }
    }
}
