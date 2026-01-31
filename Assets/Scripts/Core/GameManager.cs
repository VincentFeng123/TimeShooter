using UnityEngine;

namespace TimeShooter
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public SimulationClock Clock { get; private set; }
        public StageManager StageManager { get; private set; }
        public GameUI UI { get; private set; }

        public PlayerController PlayerController { get; private set; }
        public PlayerStats PlayerStats { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public PlayerCombat Combat { get; private set; }
        public PlayerInteraction Interaction { get; private set; }

        public bool InventoryOpen { get; private set; }
        public bool BackpackOpen { get; private set; }

        private bool initialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (initialized)
            {
                return;
            }

            Initialize();
        }

        private void Initialize()
        {
            initialized = true;

            Clock = gameObject.AddComponent<SimulationClock>();
            StageManager = gameObject.AddComponent<StageManager>();
            UI = gameObject.AddComponent<GameUI>();

            CreatePlayer();

            StageManager.Initialize(this);
            UI.Initialize(this);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (InputBridge.GetKeyDown(KeyCode.Tab))
            {
                ToggleInventory();
            }

            if (InputBridge.GetKeyDown(KeyCode.Alpha5))
            {
                ToggleBackpack();
            }

            if (StageManager != null && StageManager.IsSelectingAdjustment)
            {
                ApplyInputLock(true);
                return;
            }

            ApplyInputLock(InventoryOpen || BackpackOpen);
        }

        private void LateUpdate()
        {
            if (PlayerController == null)
            {
                return;
            }

            Clock.UpdateClock(PlayerController.LastMoveDistance, PlayerController.SpeedRatio);
        }

        private void CreatePlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = Vector3.zero;

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            PlayerStats = player.AddComponent<PlayerStats>();
            Inventory = player.AddComponent<PlayerInventory>();
            PlayerController = player.AddComponent<PlayerController>();
            Combat = player.AddComponent<PlayerCombat>();
            Interaction = player.AddComponent<PlayerInteraction>();
            player.AddComponent<PlayerStealth>();

            PlayerController.Initialize(PlayerStats);
            Combat.Initialize(PlayerStats, Inventory);
            Interaction.Initialize(Inventory);

            var cameraPivot = new GameObject("CameraPivot");
            cameraPivot.transform.SetParent(player.transform, false);
            cameraPivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var look = cameraPivot.AddComponent<PlayerLook>();
            look.Initialize(PlayerController);

            var existingCamera = Camera.main;
            if (existingCamera == null)
            {
                var cameraGo = new GameObject("Main Camera");
                existingCamera = cameraGo.AddComponent<Camera>();
                cameraGo.tag = "MainCamera";
            }

            existingCamera.tag = "MainCamera";
            existingCamera.transform.SetParent(cameraPivot.transform, false);
            existingCamera.transform.localPosition = Vector3.zero;
            existingCamera.transform.localRotation = Quaternion.identity;
            existingCamera.fieldOfView = 60f;
            ClearOtherMainCameraTags(existingCamera);

            look.SetCamera(existingCamera.transform);

            Combat.SetCamera(existingCamera);
            UI.SetCamera(existingCamera);

            var bodyRoot = CreatePlayerVisuals(player.transform, cameraPivot.transform, out PlayerViewModel viewModel);
            PlayerController.SetViewTargets(cameraPivot.transform, bodyRoot);
            Combat.SetViewModel(viewModel);
        }

        private void ClearOtherMainCameraTags(Camera activeCamera)
        {
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var cam in cameras)
            {
                if (cam == null || cam == activeCamera)
                {
                    continue;
                }

                if (cam.CompareTag("MainCamera"))
                {
                    cam.tag = "Untagged";
                }
            }
        }

        private Transform CreatePlayerVisuals(Transform playerRoot, Transform cameraPivot, out PlayerViewModel viewModel)
        {
            var bodyRoot = CreatePlayerBody(playerRoot);

            var weaponRoot = new GameObject("WeaponModels");
            weaponRoot.transform.SetParent(cameraPivot, false);
            weaponRoot.transform.localPosition = new Vector3(0.18f, -0.24f, 0.35f);
            weaponRoot.transform.localRotation = Quaternion.Euler(0f, -6f, 0f);

            viewModel = weaponRoot.AddComponent<PlayerViewModel>();
            viewModel.HandModel = CreateWeaponModel(weaponRoot.transform, "HandModel", "Models/HandModel", BuildHandModel);
            viewModel.RifleModel = CreateWeaponModel(weaponRoot.transform, "RifleModel", "Models/RifleModel", BuildRifleModel);
            viewModel.SmgModel = CreateWeaponModel(weaponRoot.transform, "SmgModel", "Models/SmgModel", BuildSmgModel);
            viewModel.ShotgunModel = CreateWeaponModel(weaponRoot.transform, "ShotgunModel", "Models/ShotgunModel", BuildShotgunModel);
            viewModel.PistolModel = CreateWeaponModel(weaponRoot.transform, "GPistolModel", "Models/GPistolModel", BuildPistolModel);
            viewModel.MarksmanModel = CreateWeaponModel(weaponRoot.transform, "MarksmanModel", "Models/MarksmanModel", BuildMarksmanModel);
            viewModel.EmpLauncherModel = CreateWeaponModel(weaponRoot.transform, "EmpLauncherModel", "Models/EmpLauncherModel", BuildEmpLauncherModel);
            viewModel.GrenadeModel = CreateWeaponModel(weaponRoot.transform, "GrenadeModel", "Models/GrenadeModel", BuildGrenadeModel);
            viewModel.KnifeModel = CreateWeaponModel(weaponRoot.transform, "KnifeModel", "Models/KnifeModel", BuildKnifeModel);
            viewModel.ItemModel = CreateWeaponModel(weaponRoot.transform, "BandageModel", "Models/BandageModel", BuildBandageModel);
            viewModel.SmallMedkitModel = CreateWeaponModel(weaponRoot.transform, "SmallMedkitModel", "Models/SmallMedkitModel", BuildSmallMedkitModel);
            viewModel.LargeMedkitModel = CreateWeaponModel(weaponRoot.transform, "LargeMedkitModel", "Models/LargeMedkitModel", BuildLargeMedkitModel);
            viewModel.AdrenalineModel = CreateWeaponModel(weaponRoot.transform, "AdrenalineModel", "Models/AdrenalineModel", BuildAdrenalineModel);
            viewModel.NanoInjectorModel = CreateWeaponModel(weaponRoot.transform, "NanoInjectorModel", "Models/NanoInjectorModel", BuildNanoInjectorModel);
            viewModel.LightArmorModel = CreateWeaponModel(weaponRoot.transform, "LightArmorModel", "Models/LightArmorModel", BuildLightArmorModel);
            viewModel.MediumArmorModel = CreateWeaponModel(weaponRoot.transform, "MediumArmorModel", "Models/MediumArmorModel", BuildMediumArmorModel);
            viewModel.HeavyArmorModel = CreateWeaponModel(weaponRoot.transform, "HeavyArmorModel", "Models/HeavyArmorModel", BuildHeavyArmorModel);
            ConfigureWeaponRecoil(viewModel.RifleModel, WeaponId.BaseRifle);
            ConfigureWeaponRecoil(viewModel.SmgModel, WeaponId.Smg);
            ConfigureWeaponRecoil(viewModel.ShotgunModel, WeaponId.Shotgun);
            ConfigureWeaponRecoil(viewModel.PistolModel, WeaponId.PrecisionPistol);
            ConfigureWeaponRecoil(viewModel.MarksmanModel, WeaponId.MarksmanRifle);
            ConfigureWeaponRecoil(viewModel.EmpLauncherModel, WeaponId.EmpLauncher);
            StripHandGeometry(viewModel.RifleModel);
            StripHandGeometry(viewModel.SmgModel);
            StripHandGeometry(viewModel.ShotgunModel);
            StripHandGeometry(viewModel.PistolModel);
            StripHandGeometry(viewModel.MarksmanModel);
            StripHandGeometry(viewModel.EmpLauncherModel);
            StripHandGeometry(viewModel.GrenadeModel);
            StripHandGeometry(viewModel.KnifeModel);
            StripHandGeometry(viewModel.ItemModel);
            StripHandGeometry(viewModel.SmallMedkitModel);
            StripHandGeometry(viewModel.LargeMedkitModel);
            StripHandGeometry(viewModel.AdrenalineModel);
            StripHandGeometry(viewModel.NanoInjectorModel);
            StripHandGeometry(viewModel.LightArmorModel);
            StripHandGeometry(viewModel.MediumArmorModel);
            StripHandGeometry(viewModel.HeavyArmorModel);

            viewModel.SetActive(PlayerViewModel.ViewType.Rifle);

            return bodyRoot;
        }

        private void ConfigureWeaponRecoil(GameObject model, WeaponId id)
        {
            if (model == null)
            {
                return;
            }

            var recoil = model.GetComponent<WeaponRecoil>();
            if (recoil == null)
            {
                recoil = model.AddComponent<WeaponRecoil>();
            }

            switch (id)
            {
                case WeaponId.Smg:
                    recoil.positionKick = new Vector3(0f, 0.008f, -0.04f);
                    recoil.positionRandom = new Vector3(0.002f, 0.002f, 0.0025f);
                    recoil.rotationKick = new Vector3(-1.8f, 0.4f, 0.2f);
                    recoil.rotationRandom = new Vector3(0.4f, 0.35f, 0.25f);
                    recoil.kickSmoothTime = 0.04f;
                    recoil.returnSmoothTime = 0.08f;
                    recoil.rotationKickSpeed = 26f;
                    recoil.rotationReturnSpeed = 20f;
                    break;
                case WeaponId.Shotgun:
                    recoil.positionKick = new Vector3(0f, 0.02f, -0.12f);
                    recoil.positionRandom = new Vector3(0.004f, 0.004f, 0.006f);
                    recoil.rotationKick = new Vector3(-5.5f, 0.8f, 0.6f);
                    recoil.rotationRandom = new Vector3(0.9f, 0.5f, 0.6f);
                    recoil.kickSmoothTime = 0.06f;
                    recoil.returnSmoothTime = 0.15f;
                    recoil.rotationKickSpeed = 18f;
                    recoil.rotationReturnSpeed = 10f;
                    break;
                case WeaponId.PrecisionPistol:
                    recoil.positionKick = new Vector3(0f, 0.011f, -0.05f);
                    recoil.positionRandom = new Vector3(0.0025f, 0.002f, 0.003f);
                    recoil.rotationKick = new Vector3(-3.0f, 0.5f, 0.35f);
                    recoil.rotationRandom = new Vector3(0.6f, 0.4f, 0.35f);
                    recoil.kickSmoothTime = 0.045f;
                    recoil.returnSmoothTime = 0.09f;
                    recoil.rotationKickSpeed = 24f;
                    recoil.rotationReturnSpeed = 18f;
                    break;
                case WeaponId.MarksmanRifle:
                    recoil.positionKick = new Vector3(0f, 0.015f, -0.085f);
                    recoil.positionRandom = new Vector3(0.003f, 0.003f, 0.0045f);
                    recoil.rotationKick = new Vector3(-4.2f, 0.6f, 0.4f);
                    recoil.rotationRandom = new Vector3(0.75f, 0.45f, 0.4f);
                    recoil.kickSmoothTime = 0.055f;
                    recoil.returnSmoothTime = 0.13f;
                    recoil.rotationKickSpeed = 20f;
                    recoil.rotationReturnSpeed = 12f;
                    break;
                case WeaponId.EmpLauncher:
                    recoil.positionKick = new Vector3(0f, 0.018f, -0.1f);
                    recoil.positionRandom = new Vector3(0.0035f, 0.0035f, 0.005f);
                    recoil.rotationKick = new Vector3(-4.8f, 0.7f, 0.5f);
                    recoil.rotationRandom = new Vector3(0.8f, 0.5f, 0.45f);
                    recoil.kickSmoothTime = 0.06f;
                    recoil.returnSmoothTime = 0.14f;
                    recoil.rotationKickSpeed = 18f;
                    recoil.rotationReturnSpeed = 11f;
                    break;
                default:
                    recoil.positionKick = new Vector3(0f, 0.012f, -0.065f);
                    recoil.positionRandom = new Vector3(0.0025f, 0.0025f, 0.0035f);
                    recoil.rotationKick = new Vector3(-2.6f, 0.55f, 0.3f);
                    recoil.rotationRandom = new Vector3(0.5f, 0.4f, 0.3f);
                    recoil.kickSmoothTime = 0.05f;
                    recoil.returnSmoothTime = 0.1f;
                    recoil.rotationKickSpeed = 22f;
                    recoil.rotationReturnSpeed = 16f;
                    break;
            }
        }

        private Transform CreatePlayerBody(Transform playerRoot)
        {
            var prefab = Resources.Load<GameObject>("Models/PlayerModel");
            GameObject bodyRoot;
            if (prefab != null)
            {
                bodyRoot = Instantiate(prefab, playerRoot);
                bodyRoot.name = "PlayerBody";
                bodyRoot.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                DisableColliders(bodyRoot);
                return bodyRoot.transform;
            }

            bodyRoot = new GameObject("PlayerBody");
            bodyRoot.transform.SetParent(playerRoot, false);
            bodyRoot.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Torso";
            torso.transform.SetParent(bodyRoot.transform, false);
            torso.transform.localScale = new Vector3(0.5f, 0.35f, 0.35f);
            torso.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            Object.Destroy(torso.GetComponent<Collider>());
            SetColor(torso, new Color(0.18f, 0.2f, 0.24f, 1f));

            var legs = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            legs.name = "Legs";
            legs.transform.SetParent(bodyRoot.transform, false);
            legs.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f);
            legs.transform.localPosition = new Vector3(0f, -0.65f, 0f);
            Object.Destroy(legs.GetComponent<Collider>());
            SetColor(legs, new Color(0.12f, 0.12f, 0.14f, 1f));

            return bodyRoot.transform;
        }

        private GameObject CreateWeaponModel(Transform parent, string name, string resourcePath, System.Action<GameObject> fallbackBuilder)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            GameObject model;
            if (prefab != null)
            {
                model = Instantiate(prefab, parent);
                model.name = name;
            }
            else
            {
                model = new GameObject(name);
                model.transform.SetParent(parent, false);
                fallbackBuilder?.Invoke(model);
            }

            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            DisableColliders(model);
            model.SetActive(false);
            return model;
        }

        private void BuildRifleModel(GameObject root)
        {
            var gunBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gunBody.name = "GunBody";
            gunBody.transform.SetParent(root.transform, false);
            gunBody.transform.localScale = new Vector3(0.2f, 0.12f, 0.45f);
            gunBody.transform.localPosition = Vector3.zero;
            Object.Destroy(gunBody.GetComponent<Collider>());
            SetColor(gunBody, new Color(0.1f, 0.1f, 0.12f, 1f));

            var gunBarrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gunBarrel.name = "GunBarrel";
            gunBarrel.transform.SetParent(root.transform, false);
            gunBarrel.transform.localScale = new Vector3(0.08f, 0.08f, 0.35f);
            gunBarrel.transform.localPosition = new Vector3(0f, 0.04f, 0.35f);
            Object.Destroy(gunBarrel.GetComponent<Collider>());
            SetColor(gunBarrel, new Color(0.2f, 0.22f, 0.26f, 1f));
        }

        private void BuildPistolModel(GameObject root)
        {
            var pistolBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pistolBody.name = "PistolBody";
            pistolBody.transform.SetParent(root.transform, false);
            pistolBody.transform.localScale = new Vector3(0.16f, 0.1f, 0.28f);
            pistolBody.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            Object.Destroy(pistolBody.GetComponent<Collider>());
            SetColor(pistolBody, new Color(0.12f, 0.12f, 0.14f, 1f));

            var pistolBarrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pistolBarrel.name = "PistolBarrel";
            pistolBarrel.transform.SetParent(root.transform, false);
            pistolBarrel.transform.localScale = new Vector3(0.06f, 0.06f, 0.2f);
            pistolBarrel.transform.localPosition = new Vector3(0f, 0.04f, 0.22f);
            Object.Destroy(pistolBarrel.GetComponent<Collider>());
            SetColor(pistolBarrel, new Color(0.22f, 0.24f, 0.28f, 1f));
        }

        private void BuildSmgModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "SmgBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.18f, 0.11f, 0.32f);
            body.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.12f, 0.12f, 0.16f, 1f));

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "SmgBarrel";
            barrel.transform.SetParent(root.transform, false);
            barrel.transform.localScale = new Vector3(0.05f, 0.05f, 0.16f);
            barrel.transform.localPosition = new Vector3(0f, 0.03f, 0.2f);
            Object.Destroy(barrel.GetComponent<Collider>());
            SetColor(barrel, new Color(0.2f, 0.22f, 0.25f, 1f));

            var mag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mag.name = "SmgMag";
            mag.transform.SetParent(root.transform, false);
            mag.transform.localScale = new Vector3(0.06f, 0.1f, 0.08f);
            mag.transform.localPosition = new Vector3(0f, -0.08f, 0.02f);
            Object.Destroy(mag.GetComponent<Collider>());
            SetColor(mag, new Color(0.15f, 0.15f, 0.18f, 1f));
        }

        private void BuildShotgunModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "ShotgunBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.22f, 0.12f, 0.42f);
            body.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.16f, 0.14f, 0.12f, 1f));

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "ShotgunBarrel";
            barrel.transform.SetParent(root.transform, false);
            barrel.transform.localScale = new Vector3(0.09f, 0.09f, 0.45f);
            barrel.transform.localPosition = new Vector3(0f, 0.04f, 0.34f);
            Object.Destroy(barrel.GetComponent<Collider>());
            SetColor(barrel, new Color(0.2f, 0.22f, 0.26f, 1f));

            var pump = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pump.name = "ShotgunPump";
            pump.transform.SetParent(root.transform, false);
            pump.transform.localScale = new Vector3(0.12f, 0.08f, 0.12f);
            pump.transform.localPosition = new Vector3(0f, -0.02f, 0.18f);
            Object.Destroy(pump.GetComponent<Collider>());
            SetColor(pump, new Color(0.25f, 0.2f, 0.16f, 1f));
        }

        private void BuildMarksmanModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "MarksmanBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.2f, 0.12f, 0.5f);
            body.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.1f, 0.1f, 0.12f, 1f));

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "MarksmanBarrel";
            barrel.transform.SetParent(root.transform, false);
            barrel.transform.localScale = new Vector3(0.07f, 0.07f, 0.6f);
            barrel.transform.localPosition = new Vector3(0f, 0.04f, 0.48f);
            Object.Destroy(barrel.GetComponent<Collider>());
            SetColor(barrel, new Color(0.2f, 0.22f, 0.26f, 1f));

            var scope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            scope.name = "MarksmanScope";
            scope.transform.SetParent(root.transform, false);
            scope.transform.localScale = new Vector3(0.08f, 0.06f, 0.18f);
            scope.transform.localPosition = new Vector3(0f, 0.1f, 0.14f);
            Object.Destroy(scope.GetComponent<Collider>());
            SetColor(scope, new Color(0.2f, 0.35f, 0.45f, 1f));
        }

        private void BuildEmpLauncherModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "EmpBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.2f, 0.14f, 0.4f);
            body.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.14f, 0.16f, 0.18f, 1f));

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "EmpBarrel";
            barrel.transform.SetParent(root.transform, false);
            barrel.transform.localScale = new Vector3(0.1f, 0.1f, 0.25f);
            barrel.transform.localPosition = new Vector3(0f, 0.03f, 0.28f);
            Object.Destroy(barrel.GetComponent<Collider>());
            SetColor(barrel, new Color(0.2f, 0.22f, 0.26f, 1f));

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "EmpCore";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.12f;
            core.transform.localPosition = new Vector3(0f, 0.02f, 0.36f);
            Object.Destroy(core.GetComponent<Collider>());
            SetColor(core, new Color(0.2f, 0.9f, 0.9f, 1f));
        }

        private void BuildGrenadeModel(GameObject root)
        {
            var grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            grenade.name = "Grenade";
            grenade.transform.SetParent(root.transform, false);
            grenade.transform.localScale = Vector3.one * 0.18f;
            grenade.transform.localPosition = new Vector3(0.02f, -0.05f, 0.33f);
            Object.Destroy(grenade.GetComponent<Collider>());
            SetColor(grenade, new Color(0.18f, 0.35f, 0.2f, 1f));
        }

        private void BuildKnifeModel(GameObject root)
        {
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handle.name = "Handle";
            handle.transform.SetParent(root.transform, false);
            handle.transform.localScale = new Vector3(0.05f, 0.05f, 0.18f);
            handle.transform.localPosition = new Vector3(0f, -0.02f, 0.33f);
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            Object.Destroy(handle.GetComponent<Collider>());
            SetColor(handle, new Color(0.1f, 0.1f, 0.12f, 1f));

            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            blade.transform.SetParent(root.transform, false);
            blade.transform.localScale = new Vector3(0.03f, 0.02f, 0.22f);
            blade.transform.localPosition = new Vector3(0f, 0.02f, 0.5f);
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            Object.Destroy(blade.GetComponent<Collider>());
            SetColor(blade, new Color(0.7f, 0.72f, 0.75f, 1f));
        }

        private void BuildBandageModel(GameObject root)
        {
            var wrap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wrap.name = "BandageWrap";
            wrap.transform.SetParent(root.transform, false);
            wrap.transform.localScale = new Vector3(0.18f, 0.05f, 0.12f);
            wrap.transform.localPosition = new Vector3(0.02f, -0.06f, 0.3f);
            Object.Destroy(wrap.GetComponent<Collider>());
            SetColor(wrap, new Color(0.95f, 0.95f, 0.95f, 1f));

            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "BandageStrip";
            strip.transform.SetParent(wrap.transform, false);
            strip.transform.localScale = new Vector3(0.5f, 1.05f, 0.2f);
            strip.transform.localPosition = Vector3.zero;
            Object.Destroy(strip.GetComponent<Collider>());
            SetColor(strip, new Color(0.85f, 0.1f, 0.1f, 1f));
        }

        private void BuildSmallMedkitModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "SmallMedkitBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.22f, 0.12f, 0.16f);
            body.transform.localPosition = new Vector3(0.02f, -0.04f, 0.32f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.2f, 0.55f, 0.3f, 1f));

            var crossA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossA.name = "SmallMedkitCrossA";
            crossA.transform.SetParent(body.transform, false);
            crossA.transform.localScale = new Vector3(0.16f, 0.03f, 0.04f);
            crossA.transform.localPosition = new Vector3(0f, 0.075f, 0f);
            Object.Destroy(crossA.GetComponent<Collider>());
            SetColor(crossA, new Color(0.95f, 0.95f, 0.95f, 1f));

            var crossB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossB.name = "SmallMedkitCrossB";
            crossB.transform.SetParent(body.transform, false);
            crossB.transform.localScale = new Vector3(0.04f, 0.03f, 0.12f);
            crossB.transform.localPosition = new Vector3(0f, 0.075f, 0f);
            Object.Destroy(crossB.GetComponent<Collider>());
            SetColor(crossB, new Color(0.95f, 0.95f, 0.95f, 1f));
        }

        private void BuildLargeMedkitModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "LargeMedkitBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.26f, 0.14f, 0.2f);
            body.transform.localPosition = new Vector3(0.02f, -0.04f, 0.33f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.9f, 0.9f, 0.9f, 1f));

            var crossA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossA.name = "LargeMedkitCrossA";
            crossA.transform.SetParent(body.transform, false);
            crossA.transform.localScale = new Vector3(0.18f, 0.035f, 0.05f);
            crossA.transform.localPosition = new Vector3(0f, 0.085f, 0f);
            Object.Destroy(crossA.GetComponent<Collider>());
            SetColor(crossA, new Color(0.85f, 0.1f, 0.1f, 1f));

            var crossB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossB.name = "LargeMedkitCrossB";
            crossB.transform.SetParent(body.transform, false);
            crossB.transform.localScale = new Vector3(0.05f, 0.035f, 0.14f);
            crossB.transform.localPosition = new Vector3(0f, 0.085f, 0f);
            Object.Destroy(crossB.GetComponent<Collider>());
            SetColor(crossB, new Color(0.85f, 0.1f, 0.1f, 1f));
        }

        private void BuildAdrenalineModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "AdrenalineBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.08f, 0.18f, 0.08f);
            body.transform.localPosition = new Vector3(0.02f, -0.04f, 0.3f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.15f, 0.15f, 0.18f, 1f));

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "AdrenalineCap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localScale = new Vector3(0.06f, 0.04f, 0.06f);
            cap.transform.localPosition = new Vector3(0.02f, 0.08f, 0.3f);
            Object.Destroy(cap.GetComponent<Collider>());
            SetColor(cap, new Color(0.1f, 0.1f, 0.12f, 1f));

            var fluid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fluid.name = "AdrenalineFluid";
            fluid.transform.SetParent(root.transform, false);
            fluid.transform.localScale = new Vector3(0.05f, 0.11f, 0.05f);
            fluid.transform.localPosition = new Vector3(0.02f, -0.06f, 0.3f);
            Object.Destroy(fluid.GetComponent<Collider>());
            SetColor(fluid, new Color(0.95f, 0.55f, 0.1f, 1f));
        }

        private void BuildNanoInjectorModel(GameObject root)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "NanoBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.09f, 0.16f, 0.09f);
            body.transform.localPosition = new Vector3(0.02f, -0.04f, 0.3f);
            Object.Destroy(body.GetComponent<Collider>());
            SetColor(body, new Color(0.7f, 0.85f, 0.95f, 1f));

            var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tip.name = "NanoTip";
            tip.transform.SetParent(root.transform, false);
            tip.transform.localScale = new Vector3(0.04f, 0.05f, 0.04f);
            tip.transform.localPosition = new Vector3(0.02f, 0.08f, 0.3f);
            Object.Destroy(tip.GetComponent<Collider>());
            SetColor(tip, new Color(0.12f, 0.12f, 0.14f, 1f));

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "NanoCore";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.08f;
            core.transform.localPosition = new Vector3(0.02f, -0.06f, 0.3f);
            Object.Destroy(core.GetComponent<Collider>());
            SetColor(core, new Color(0.2f, 0.9f, 1f, 1f));
        }

        private void BuildLightArmorModel(GameObject root)
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "LightArmorPlate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localScale = new Vector3(0.24f, 0.14f, 0.06f);
            plate.transform.localPosition = new Vector3(0.02f, -0.03f, 0.32f);
            Object.Destroy(plate.GetComponent<Collider>());
            SetColor(plate, new Color(0.35f, 0.55f, 0.7f, 1f));

            var strap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strap.name = "LightArmorStrap";
            strap.transform.SetParent(root.transform, false);
            strap.transform.localScale = new Vector3(0.26f, 0.03f, 0.08f);
            strap.transform.localPosition = new Vector3(0.02f, -0.1f, 0.3f);
            Object.Destroy(strap.GetComponent<Collider>());
            SetColor(strap, new Color(0.15f, 0.18f, 0.22f, 1f));
        }

        private void BuildMediumArmorModel(GameObject root)
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "MediumArmorPlate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localScale = new Vector3(0.26f, 0.16f, 0.08f);
            plate.transform.localPosition = new Vector3(0.02f, -0.03f, 0.33f);
            Object.Destroy(plate.GetComponent<Collider>());
            SetColor(plate, new Color(0.3f, 0.4f, 0.6f, 1f));

            var strap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strap.name = "MediumArmorStrap";
            strap.transform.SetParent(root.transform, false);
            strap.transform.localScale = new Vector3(0.28f, 0.035f, 0.1f);
            strap.transform.localPosition = new Vector3(0.02f, -0.11f, 0.31f);
            Object.Destroy(strap.GetComponent<Collider>());
            SetColor(strap, new Color(0.14f, 0.16f, 0.2f, 1f));
        }

        private void BuildHeavyArmorModel(GameObject root)
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "HeavyArmorPlate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localScale = new Vector3(0.28f, 0.18f, 0.1f);
            plate.transform.localPosition = new Vector3(0.02f, -0.02f, 0.34f);
            Object.Destroy(plate.GetComponent<Collider>());
            SetColor(plate, new Color(0.2f, 0.28f, 0.45f, 1f));

            var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            core.name = "HeavyArmorCore";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = new Vector3(0.18f, 0.12f, 0.05f);
            core.transform.localPosition = new Vector3(0.02f, -0.02f, 0.38f);
            Object.Destroy(core.GetComponent<Collider>());
            SetColor(core, new Color(0.12f, 0.14f, 0.18f, 1f));
        }

        private void DisableColliders(GameObject root)
        {
            foreach (var collider in root.GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
            }
        }

        private void BuildHandModel(GameObject root)
        {
            var hand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hand.name = "Hand";
            hand.transform.SetParent(root.transform, false);
            hand.transform.localScale = new Vector3(0.11f, 0.08f, 0.12f);
            hand.transform.localPosition = new Vector3(-0.03f, -0.06f, 0.18f);
            Object.Destroy(hand.GetComponent<Collider>());
            SetColor(hand, new Color(0.23f, 0.19f, 0.16f, 1f));
        }

        private void StripHandGeometry(GameObject model)
        {
            if (model == null)
            {
                return;
            }

            var transforms = model.GetComponentsInChildren<Transform>(true);
            foreach (var child in transforms)
            {
                if (child == null)
                {
                    continue;
                }

                if (IsHandName(child.name))
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private bool IsHandName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string value = name.Trim().ToLowerInvariant();
            switch (value)
            {
                case "hand":
                case "lefthand":
                case "righthand":
                case "hand_l":
                case "hand_r":
                case "l_hand":
                case "r_hand":
                case "handmesh":
                case "handmesh_l":
                case "handmesh_r":
                    return true;
            }

            if (value.StartsWith("hand_") || value.StartsWith("hand-") || value.StartsWith("hand."))
            {
                return true;
            }

            if (value.EndsWith("_hand") || value.EndsWith("-hand") || value.EndsWith(".hand"))
            {
                return true;
            }

            return false;
        }

        private void SetColor(GameObject target, Color color)
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = color;
            }
        }

        public void ToggleInventory()
        {
            InventoryOpen = !InventoryOpen;
            if (InventoryOpen)
            {
                BackpackOpen = false;
            }
            ApplyInputLock(InventoryOpen || BackpackOpen);
        }

        public void ToggleBackpack()
        {
            BackpackOpen = !BackpackOpen;
            if (BackpackOpen)
            {
                InventoryOpen = false;
            }
            ApplyInputLock(InventoryOpen || BackpackOpen);
        }

        private void ApplyInputLock(bool locked)
        {
            if (PlayerController != null)
            {
                PlayerController.InputLocked = locked;
            }

            if (Combat != null)
            {
                Combat.InputLocked = locked;
            }

            if (Interaction != null)
            {
                Interaction.InputLocked = locked;
            }

            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (Clock != null)
            {
                bool shouldFreeze = StageManager != null && StageManager.IsSelectingAdjustment;
                Clock.FreezeAll(shouldFreeze);
            }
        }
    }
}
