using UnityEngine;

namespace TimeShooter
{
    public class ItemPickup : MonoBehaviour, IInteractable
    {
        public ItemId itemId = ItemId.Bandage;
        public WeaponId weaponId = WeaponId.BaseRifle;
        public bool isWeapon;
        public int itemCount = 1;

        public string Prompt
        {
            get
            {
                if (isWeapon)
                    return "Pick up " + GameConfig.GetWeaponConfig(weaponId).Name;

                string name = GameConfig.GetItemConfig(itemId).Name;
                return itemCount > 1 ? "Pick up " + name + " x" + itemCount : "Pick up " + name;
            }
        }

        public bool Interact(PlayerInventory inventory)
        {
            if (isWeapon)
            {
                string weaponItemId = ItemDatabase.GetIdFromWeapon(weaponId);
                if (string.IsNullOrEmpty(weaponItemId))
                    return false;

                var weapon = new WeaponInstance(GameConfig.GetWeaponConfig(weaponId));

                if (inventory.PickupItem(weaponItemId, 1, weapon))
                {
                    Destroy(gameObject);
                    return true;
                }

                GameManager.Instance?.UI?.ShowMessage("Backpack full.");
                return false;
            }

            string itemStringId = ItemDatabase.GetIdFromLegacy(itemId);
            if (string.IsNullOrEmpty(itemStringId))
                return false;

            if (inventory.PickupItem(itemStringId, Mathf.Max(1, itemCount)))
            {
                Destroy(gameObject);
                return true;
            }

            GameManager.Instance?.UI?.ShowMessage("Backpack full.");
            return false;
        }

        public static ItemPickup SpawnWeaponPickup(WeaponId id, Vector3 position, bool toBackpack = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "WeaponPickup_" + id;
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.3f, 0.3f, 0.6f);
            go.GetComponent<BoxCollider>().isTrigger = true;

            var pickup = go.AddComponent<ItemPickup>();
            pickup.isWeapon = true;
            pickup.weaponId = id;
            return pickup;
        }

        public static ItemPickup SpawnItemPickup(ItemId id, Vector3 position, int count = 1)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ItemPickup_" + id;
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            go.GetComponent<BoxCollider>().isTrigger = true;

            var pickup = go.AddComponent<ItemPickup>();
            pickup.isWeapon = false;
            pickup.itemId = id;
            pickup.itemCount = Mathf.Max(1, count);
            return pickup;
        }
    }
}
