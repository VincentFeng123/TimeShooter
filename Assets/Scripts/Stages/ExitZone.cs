using UnityEngine;

namespace TimeShooter
{
    public class ExitZone : MonoBehaviour
    {
        private StageManager manager;

        public void Initialize(StageManager stageManager)
        {
            manager = stageManager;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerStats>() != null)
            {
                manager?.NotifyExitReached();
            }
        }
    }
}
