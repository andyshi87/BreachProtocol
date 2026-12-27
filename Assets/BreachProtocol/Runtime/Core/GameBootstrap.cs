using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreachProtocol
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            BreachGame.ResetStaticState();
            RuntimeRegistry.ResetAll();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureGameExists()
        {
            if (BreachGame.Instance == null)
            {
                GameObject root = new GameObject("破阵协议_持久运行");
                root.AddComponent<BreachGame>();
            }
            BreachGame.Instance.HandleActiveScene();
#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
            if (BuildSmokeRunner.IsRequested())
                BreachGame.Instance.gameObject.AddComponent<BuildSmokeRunner>();
            if (BuildLanSmokeRunner.IsRequested())
                BreachGame.Instance.gameObject.AddComponent<BuildLanSmokeRunner>();
            if (BuildPerfRunner.IsRequested())
                BreachGame.Instance.gameObject.AddComponent<BuildPerfRunner>();
            if (BuildUiCaptureRunner.IsRequested())
                BreachGame.Instance.gameObject.AddComponent<BuildUiCaptureRunner>();
#endif
        }
    }
}
