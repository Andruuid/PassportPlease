using UnityEngine;

namespace GateCheck.Logging
{
    public sealed class UnityGameLogLifecycle : MonoBehaviour
    {
        private void OnApplicationQuit()
        {
            UnityGameLog.Shutdown();
        }
    }
}

