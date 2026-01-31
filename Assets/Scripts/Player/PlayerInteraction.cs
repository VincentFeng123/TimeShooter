using UnityEngine;

namespace TimeShooter
{
    public class PlayerInteraction : MonoBehaviour
    {
        private const float InteractRadius = 3.0f;
        private PlayerInventory inventory;
        private IInteractable current;

        public bool InputLocked { get; set; }
        public IInteractable Current => current;

        public void Initialize(PlayerInventory playerInventory)
        {
            inventory = playerInventory;
        }

        private void Update()
        {
            bool allowWhileLocked = GameManager.Instance != null &&
                                    (GameManager.Instance.BackpackOpen || GameManager.Instance.InventoryOpen);
            if (InputLocked && !allowWhileLocked)
            {
                current = null;
                return;
            }

            FindInteractable();

            if (current != null && InputBridge.GetKeyDown(KeyCode.F))
            {
                current.Interact(inventory);
            }
        }

        private void FindInteractable()
        {
            current = null;
            float closest = InteractRadius;
            var hits = Physics.OverlapSphere(transform.position, InteractRadius, ~0, QueryTriggerInteraction.Collide);
            foreach (var hit in hits)
            {
                var interactable = hit.GetComponentInParent<IInteractable>();
                if (interactable == null)
                {
                    continue;
                }

                float dist = Vector3.Distance(transform.position, hit.transform.position);
                if (dist < closest)
                {
                    closest = dist;
                    current = interactable;
                }
            }
        }
    }
}
