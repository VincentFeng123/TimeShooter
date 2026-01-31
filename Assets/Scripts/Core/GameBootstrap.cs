using UnityEngine;

namespace TimeShooter
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (Object.FindAnyObjectByType<GameManager>() == null)
            {
                var root = new GameObject("GameManager");
                root.AddComponent<GameManager>();
            }
        }
    }
}
