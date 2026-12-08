using LanternsOfSaltwind.Gameplay;
using LanternsOfSaltwind.UI;
using UnityEngine;

namespace LanternsOfSaltwind
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        private GameSession session;

        private void Awake()
        {
            int systemMemoryMb = SystemInfo.systemMemorySize;
            Application.targetFrameRate = systemMemoryMb > 0 && systemMemoryMb <= 2048 ? 30 : 60;
            Application.runInBackground = false;
            QualitySettings.vSyncCount = 0;
            session = new GameSession();
            GameObject interfaceRoot = new GameObject("Saltwind UI", typeof(RectTransform), typeof(GameUI));
            interfaceRoot.transform.SetParent(transform, false);
            interfaceRoot.GetComponent<GameUI>().Initialize(session);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && session != null) SaveService.Save(session.Data);
            else if (!paused && session != null) session.RefreshAfterResume();
        }

        private void OnApplicationQuit()
        {
            if (session != null) SaveService.Save(session.Data);
        }
    }
}
