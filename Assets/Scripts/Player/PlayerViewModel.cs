using UnityEngine;

namespace TimeShooter
{
    public class PlayerViewModel : MonoBehaviour
    {
        public enum ViewType
        {
            None,
            Rifle,
            Smg,
            Shotgun,
            Pistol,
            Marksman,
            EmpLauncher,
            Grenade,
            Knife,
            Item
        }

        public GameObject RifleModel;
        public GameObject SmgModel;
        public GameObject ShotgunModel;
        public GameObject PistolModel;
        public GameObject MarksmanModel;
        public GameObject EmpLauncherModel;
        public GameObject GrenadeModel;
        public Transform GrenadeThrowPoint; // Assign to the exact position where grenade is held in hand
        public GameObject KnifeModel;
        public GameObject ItemModel;
        public GameObject SmallMedkitModel;
        public GameObject LargeMedkitModel;
        public GameObject AdrenalineModel;
        public GameObject NanoInjectorModel;
        public GameObject LightArmorModel;
        public GameObject MediumArmorModel;
        public GameObject HeavyArmorModel;
        public GameObject HandModel;

        private ViewType activeView = ViewType.None;
        private ItemId activeItemId = ItemId.Bandage;

        public void SetActive(ViewType view)
        {
            bool showHand = HandModel != null;
            if (activeView == view)
            {
                SetModelActive(HandModel, showHand);
                UpdateItemModels();
                return;
            }

            activeView = view;
            SetModelActive(RifleModel, view == ViewType.Rifle);
            SetModelActive(SmgModel, view == ViewType.Smg);
            SetModelActive(ShotgunModel, view == ViewType.Shotgun);
            SetModelActive(PistolModel, view == ViewType.Pistol);
            SetModelActive(MarksmanModel, view == ViewType.Marksman);
            SetModelActive(EmpLauncherModel, view == ViewType.EmpLauncher);
            SetModelActive(GrenadeModel, view == ViewType.Grenade);
            SetModelActive(KnifeModel, view == ViewType.Knife);
            UpdateItemModels();
            SetModelActive(HandModel, showHand);
        }

        public void SetItem(ItemId itemId)
        {
            if (activeItemId == itemId)
            {
                return;
            }

            activeItemId = itemId;
            UpdateItemModels();
        }

        public void FireWeaponRecoil(WeaponId id)
        {
            var model = GetWeaponModel(id);
            if (model == null)
            {
                return;
            }

            var recoil = model.GetComponent<WeaponRecoil>();
            recoil?.FireRecoil();
        }

        private GameObject GetWeaponModel(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Smg:
                    return SmgModel;
                case WeaponId.Shotgun:
                    return ShotgunModel;
                case WeaponId.PrecisionPistol:
                    return PistolModel;
                case WeaponId.MarksmanRifle:
                    return MarksmanModel;
                case WeaponId.EmpLauncher:
                    return EmpLauncherModel;
                case WeaponId.Knife:
                    return KnifeModel;
                default:
                    return RifleModel;
            }
        }

        private void UpdateItemModels()
        {
            bool showItem = activeView == ViewType.Item;
            SetModelActive(ItemModel, showItem && activeItemId == ItemId.Bandage);
            SetModelActive(SmallMedkitModel, showItem && activeItemId == ItemId.SmallMedkit);
            SetModelActive(LargeMedkitModel, showItem && activeItemId == ItemId.LargeMedkit);
            SetModelActive(AdrenalineModel, showItem && activeItemId == ItemId.AdrenalineShot);
            SetModelActive(NanoInjectorModel, showItem && activeItemId == ItemId.NanoInjector);
            SetModelActive(LightArmorModel, showItem && activeItemId == ItemId.LightArmor);
            SetModelActive(MediumArmorModel, showItem && activeItemId == ItemId.MediumArmor);
            SetModelActive(HeavyArmorModel, showItem && activeItemId == ItemId.HeavyArmor);
        }

        private void SetModelActive(GameObject model, bool active)
        {
            if (model == null)
            {
                return;
            }

            model.SetActive(active);
        }
    }
}
