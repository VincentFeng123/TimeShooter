using System.Collections.Generic;
using UnityEngine;

namespace TimeShooter
{
    public class StageManager : MonoBehaviour
    {
        private class StageDefinition
        {
            public string Name;
            public string Story;
            public float TimeLimit;
            public Vector3 RoomSize;
            public List<EnemySpawn> Enemies = new List<EnemySpawn>();
            public List<Vector3> LandMines = new List<Vector3>();
            public List<HazardSpawn> Hazards = new List<HazardSpawn>();
            public List<ItemSpawn> Items = new List<ItemSpawn>();
            public AdjustmentOption[] Adjustments;
        }

        private struct EnemySpawn
        {
            public EnemyType Type;
            public Vector3 Position;
        }

        private struct HazardSpawn
        {
            public Vector3 Position;
            public Vector3 Scale;
            public float RotationSpeed;
        }

        private struct ItemSpawn
        {
            public ItemId ItemId;
            public Vector3 Position;
            public bool IsWeapon;
            public WeaponId WeaponId;
        }

        public struct AdjustmentOption
        {
            public AdjustmentId Id;
            public string Name;
            public string Description;
        }

        private GameManager manager;
        private List<StageDefinition> stages = new List<StageDefinition>();
        private int currentStageIndex;
        private StageDefinition currentStage;
        private float remainingTime;
        private bool stageActive;
        private bool selectingAdjustment;
        private bool exitUnlocked;
        private bool usingMapPrefab;
        private bool usingDefaultMapPrefab;
        private bool mapHasEnemyPlacements;
        private bool mapHasLandMines;
        private GameObject stageRoot;
        private GameObject exitZone;
        private Transform mapPlayerSpawn;
        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly List<GameObject> stageObjects = new List<GameObject>();
        private AdjustmentId overrideMode = AdjustmentId.None;

        private const string MapPrefabPath = "Maps/DefaultMap";

        public bool IsSelectingAdjustment => selectingAdjustment;
        public AdjustmentOption[] CurrentAdjustments => currentStage?.Adjustments;
        public string CurrentStageName => currentStage?.Name;
        public string CurrentStory => currentStage?.Story;
        public float RemainingTime => remainingTime;
        public bool ExitUnlocked => exitUnlocked;

        public void Initialize(GameManager gameManager)
        {
            manager = gameManager;
            BuildStages();
            SetupLighting();
            StartStage(0);

            if (manager.PlayerStats != null)
            {
                manager.PlayerStats.OnDamaged += OnPlayerDamaged;
            }
        }

        private void Update()
        {
            if (!stageActive || SimulationClock.Instance == null || currentStage == null)
            {
                return;
            }

            float dt = SimulationClock.Instance.SimDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            remainingTime -= dt;
            if (remainingTime <= 0f)
            {
                FailStage("Time limit exceeded");
                return;
            }

            if (!exitUnlocked && enemies.Count == 0)
            {
                UnlockExit();
            }
        }

        public void NotifyEnemyKilled(EnemyController enemy)
        {
            enemies.Remove(enemy);
        }

        public void NotifyExitReached()
        {
            if (!exitUnlocked || !stageActive)
            {
                return;
            }

            CompleteStage();
        }

        public void TriggerOverride()
        {
            if (SimulationClock.Instance == null)
            {
                return;
            }

            switch (overrideMode)
            {
                case AdjustmentId.OverrideFreezeEnemies:
                    SimulationClock.Instance.TriggerEnemyFreeze(2.5f);
                    break;
                case AdjustmentId.OverrideFreezeHazards:
                    SimulationClock.Instance.TriggerHazardFreeze(2.5f);
                    break;
                default:
                    SimulationClock.Instance.TriggerEnemyFreeze(1.5f);
                    break;
            }
        }

        public void ChooseAdjustment(AdjustmentId id)
        {
            ApplyAdjustment(id);
            selectingAdjustment = false;
            SimulationClock.Instance.FreezeAll(false);
            StartStage(currentStageIndex + 1);
        }

        private void CompleteStage()
        {
            stageActive = false;

            if (currentStageIndex >= stages.Count - 1)
            {
                manager.UI?.ShowMessage("Facility reauthorized. Training resumes.");
                return;
            }

            if (currentStage.Adjustments == null || currentStage.Adjustments.Length == 0)
            {
                StartStage(currentStageIndex + 1);
                return;
            }

            selectingAdjustment = true;
            SimulationClock.Instance.FreezeAll(true);
            manager.UI?.ShowMessage("Stage cleared. Choose a system adjustment.");
        }

        private void FailStage(string reason)
        {
            if (!stageActive)
            {
                return;
            }

            stageActive = false;
            manager.UI?.ShowMessage("Inspection failed: " + reason);
            Invoke(nameof(ReloadStage), 1.0f);
        }

        private void ReloadStage()
        {
            StartStage(currentStageIndex);
        }

        private void StartStage(int index)
        {
            if (index < 0 || index >= stages.Count)
            {
                return;
            }

            CancelInvoke();

            currentStageIndex = index;
            currentStage = stages[index];
            remainingTime = currentStage.TimeLimit;
            selectingAdjustment = false;
            exitUnlocked = false;

            CleanupStage();
            usingMapPrefab = TryBuildMapPrefab();
            if (!usingMapPrefab)
            {
                BuildRoom(currentStage.RoomSize);
            }
            SpawnStageContent(currentStage);

            manager.Inventory?.ResetForStage();
            manager.PlayerStats?.RestoreHealth(false);
            manager.PlayerStats?.ResetStatus();
            manager.PlayerController?.ResetDashCharges(2);

            if (manager.PlayerController != null)
            {
                if (usingMapPrefab && mapPlayerSpawn != null)
                {
                    manager.PlayerController.transform.position = mapPlayerSpawn.position;
                }
                else
                {
                    manager.PlayerController.transform.position = new Vector3(-currentStage.RoomSize.x * 0.4f, 1f, 0f);
                }
            }

            stageActive = true;
        }

        private void BuildStages()
        {
            stages.Clear();

            var stage1 = new StageDefinition
            {
                Name = "Stage One: Initial Reset",
                Story = "Secure the entry wing and confirm safety.",
                TimeLimit = 45f,
                RoomSize = new Vector3(18f, 6f, 18f),
                Adjustments = null
            };
            stage1.Enemies.Add(new EnemySpawn { Type = EnemyType.DroneOperator, Position = new Vector3(0f, 1f, 0f) });
            stage1.Enemies.Add(new EnemySpawn { Type = EnemyType.Drone, Position = new Vector3(4f, 1f, 4f) });
            stage1.Enemies.Add(new EnemySpawn { Type = EnemyType.Drone, Position = new Vector3(-4f, 1f, -3f) });
            stage1.Enemies.Add(new EnemySpawn { Type = EnemyType.Turret, Position = new Vector3(5f, 1f, -5f) });
            stage1.Items.Add(new ItemSpawn { ItemId = ItemId.Bandage, Position = new Vector3(-2f, 0.5f, 2f) });
            stages.Add(stage1);

            var stage2 = new StageDefinition
            {
                Name = "Stage Two: Containment Failure",
                Story = "Aggressive drills are active. Clear the live floor.",
                TimeLimit = 55f,
                RoomSize = new Vector3(22f, 6f, 22f),
                Adjustments = new[]
                {
                    new AdjustmentOption { Id = AdjustmentId.ReducedGlobalSpeed, Name = "Reduce Global Speed", Description = "Slow the simulation for better control." },
                    new AdjustmentOption { Id = AdjustmentId.FasterWeaponCooldown, Name = "Weapon Recalibration", Description = "Increase firing cadence." },
                    new AdjustmentOption { Id = AdjustmentId.EmergencyDash, Name = "Emergency Dash", Description = "Reduce dash cooldown for quicker escapes." }
                }
            };
            stage2.Enemies.Add(new EnemySpawn { Type = EnemyType.ShortRange, Position = new Vector3(3f, 1f, 5f) });
            stage2.Enemies.Add(new EnemySpawn { Type = EnemyType.ShortRange, Position = new Vector3(-3f, 1f, -5f) });
            stage2.Enemies.Add(new EnemySpawn { Type = EnemyType.Sniper, Position = new Vector3(7f, 1f, 0f) });
            stage2.Enemies.Add(new EnemySpawn { Type = EnemyType.DroneOperator, Position = new Vector3(-5f, 1f, 4f) });
            stage2.Enemies.Add(new EnemySpawn { Type = EnemyType.Drone, Position = new Vector3(4f, 1f, -2f) });
            stage2.Enemies.Add(new EnemySpawn { Type = EnemyType.Drone, Position = new Vector3(-4f, 1f, 2f) });
            stage2.Items.Add(new ItemSpawn { ItemId = ItemId.Grenade, Position = new Vector3(1f, 0.5f, -3f) });
            stage2.Items.Add(new ItemSpawn { IsWeapon = true, WeaponId = WeaponId.Smg, Position = new Vector3(-2f, 0.5f, 3f) });
            stages.Add(stage2);

            var stage3 = new StageDefinition
            {
                Name = "Stage Three: Evaluation Wing",
                Story = "Hazards are active. Clear with minimal movement.",
                TimeLimit = 60f,
                RoomSize = new Vector3(24f, 6f, 24f),
                Adjustments = new[]
                {
                    new AdjustmentOption { Id = AdjustmentId.OverrideFreezeEnemies, Name = "Override: Freeze Drones", Description = "Freeze enemies briefly while moving." },
                    new AdjustmentOption { Id = AdjustmentId.OverrideFreezeHazards, Name = "Override: Freeze Hazards", Description = "Freeze hazards briefly while moving." },
                    new AdjustmentOption { Id = AdjustmentId.ExtraOverrideCharges, Name = "Override Reserve", Description = "Gain extra override charges." }
                }
            };
            stage3.Enemies.Add(new EnemySpawn { Type = EnemyType.Melee, Position = new Vector3(2f, 1f, 6f) });
            stage3.Enemies.Add(new EnemySpawn { Type = EnemyType.ShortRange, Position = new Vector3(-4f, 1f, -4f) });
            stage3.Enemies.Add(new EnemySpawn { Type = EnemyType.Sniper, Position = new Vector3(8f, 1f, -2f) });
            stage3.LandMines.Add(new Vector3(1f, 0.2f, 1f));
            stage3.LandMines.Add(new Vector3(-2f, 0.2f, 5f));
            stage3.Hazards.Add(new HazardSpawn { Position = new Vector3(0f, 1f, 0f), Scale = new Vector3(0.5f, 1f, 10f), RotationSpeed = 45f });
            stage3.Items.Add(new ItemSpawn { ItemId = ItemId.AdrenalineShot, Position = new Vector3(3f, 0.5f, -5f) });
            stage3.Items.Add(new ItemSpawn { IsWeapon = true, WeaponId = WeaponId.Shotgun, Position = new Vector3(-3f, 0.5f, 3f) });
            stages.Add(stage3);

            var stage4 = new StageDefinition
            {
                Name = "Stage Four: Final Clearance",
                Story = "Certification run. Clear all threats under pressure.",
                TimeLimit = 65f,
                RoomSize = new Vector3(26f, 6f, 26f),
                Adjustments = null
            };
            stage4.Enemies.Add(new EnemySpawn { Type = EnemyType.MiniBoss, Position = new Vector3(2f, 1f, 0f) });
            stage4.Enemies.Add(new EnemySpawn { Type = EnemyType.Turret, Position = new Vector3(-6f, 1f, 6f) });
            stage4.Enemies.Add(new EnemySpawn { Type = EnemyType.Drone, Position = new Vector3(5f, 1f, -5f) });
            stage4.Enemies.Add(new EnemySpawn { Type = EnemyType.Drone, Position = new Vector3(-5f, 1f, -5f) });
            stage4.LandMines.Add(new Vector3(3f, 0.2f, 3f));
            stage4.Hazards.Add(new HazardSpawn { Position = new Vector3(0f, 1f, -2f), Scale = new Vector3(0.5f, 1f, 12f), RotationSpeed = 35f });
            stage4.Items.Add(new ItemSpawn { ItemId = ItemId.SmallMedkit, Position = new Vector3(4f, 0.5f, 4f) });
            stage4.Items.Add(new ItemSpawn { IsWeapon = true, WeaponId = WeaponId.EmpLauncher, Position = new Vector3(-4f, 0.5f, 4f) });
            stages.Add(stage4);
        }

        private void SetupLighting()
        {
            if (Object.FindAnyObjectByType<Light>() != null)
            {
                return;
            }

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.0f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private void BuildRoom(Vector3 size)
        {
            stageRoot = new GameObject("StageRoot");
            stageObjects.Add(stageRoot);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(stageRoot.transform, false);
            floor.transform.localScale = new Vector3(size.x, 0.2f, size.z);
            floor.transform.position = Vector3.zero;

            CreateWall(stageRoot.transform, new Vector3(0f, size.y * 0.5f, size.z * 0.5f), new Vector3(size.x, size.y, 0.3f));
            CreateWall(stageRoot.transform, new Vector3(0f, size.y * 0.5f, -size.z * 0.5f), new Vector3(size.x, size.y, 0.3f));
            CreateWall(stageRoot.transform, new Vector3(size.x * 0.5f, size.y * 0.5f, 0f), new Vector3(0.3f, size.y, size.z));
            CreateWall(stageRoot.transform, new Vector3(-size.x * 0.5f, size.y * 0.5f, 0f), new Vector3(0.3f, size.y, size.z));

            exitZone = new GameObject("ExitZone");
            exitZone.transform.SetParent(stageRoot.transform, false);
            exitZone.transform.position = new Vector3(size.x * 0.4f, 1f, 0f);
            var exitCollider = exitZone.AddComponent<BoxCollider>();
            exitCollider.isTrigger = true;
            exitCollider.size = new Vector3(2f, 2f, 2f);
            var exit = exitZone.AddComponent<ExitZone>();
            exit.Initialize(this);
            exitZone.SetActive(false);
        }

        private bool TryBuildMapPrefab()
        {
            var prefab = Resources.Load<GameObject>(MapPrefabPath);
            if (prefab == null)
            {
                return false;
            }

            stageRoot = Instantiate(prefab);
            usingDefaultMapPrefab = string.Equals(prefab.name, "DefaultMap", System.StringComparison.Ordinal);
            stageRoot.name = "StageRoot";
            stageObjects.Add(stageRoot);

            var exit = stageRoot.GetComponentInChildren<ExitZone>(true);
            if (exit != null)
            {
                exitZone = exit.gameObject;
                exit.Initialize(this);
                exitZone.SetActive(false);
            }
            else
            {
                exitZone = null;
            }

            mapPlayerSpawn = FindChildByName(stageRoot.transform, "PlayerSpawn");
            return true;
        }

      private void InitializeMapPlacements()
        {
            mapHasEnemyPlacements = false;
            mapHasLandMines = false;

            if (stageRoot == null || manager == null || manager.PlayerController == null)
            {
                return;
            }

            var placements = stageRoot.GetComponentsInChildren<EnemyPlacement>(true);
            foreach (var placement in placements)
            {
                if (placement == null)
                {
                    continue;
                }

                if (placement.Type == EnemyType.LandMine)
                {
                    mapHasLandMines = true;
                    var mine = placement.GetComponent<LandMine>();
                    if (mine == null)
                    {
                        mine = placement.gameObject.AddComponent<LandMine>();
                    }
                    mine.Initialize(manager.PlayerController.transform);
                    continue;
                }

                var enemy = placement.GetComponent<EnemyController>();
                if (enemy == null)
                {
                    enemy = placement.gameObject.AddComponent<EnemyController>();
                }
                enemy.Initialize(placement.Type, manager.PlayerController.transform, this);
                enemies.Add(enemy);
                mapHasEnemyPlacements = true;
            }
        }

        private bool ShouldDisableEnemySpawnsForMap()
        {
            return usingMapPrefab && usingDefaultMapPrefab;
        }

        private static Transform FindChildByName(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name))
            {
                return null;
            }

            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var transform in transforms)
            {
                if (transform != null && transform.name == name)
                {
                    return transform;
                }
            }

            return null;
        }

        private void CreateWall(Transform parent, Vector3 position, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(parent, false);
            wall.transform.localScale = scale;
            wall.transform.localPosition = position;
        }

        private void SpawnStageContent(StageDefinition stage)
        {
            enemies.Clear();
            InitializeMapPlacements();

            if (!mapHasEnemyPlacements)
            {
                foreach (var spawn in stage.Enemies)
                {
                    SpawnEnemy(spawn);
                }
            }

            AssignDroneOperators();

            if (!mapHasLandMines)
            {
                foreach (var minePos in stage.LandMines)
                {
                    SpawnLandMine(minePos);
                }
            }

            foreach (var hazard in stage.Hazards)
            {
                var hazardGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hazardGo.transform.SetParent(stageRoot.transform, false);
                hazardGo.transform.position = hazard.Position;
                hazardGo.transform.localScale = hazard.Scale;
                var collider = hazardGo.GetComponent<BoxCollider>();
                collider.isTrigger = true;

                var hazardScript = hazardGo.AddComponent<SweepingHazard>();
                hazardScript.rotationSpeed = hazard.RotationSpeed;
                hazardScript.effectType = StatusEffectType.Burn;
            }

            foreach (var item in stage.Items)
            {
                var pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pickup.transform.SetParent(stageRoot.transform, false);
                pickup.transform.position = item.Position;
                pickup.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
                var collider = pickup.GetComponent<BoxCollider>();
                collider.isTrigger = true;
                var itemPickup = pickup.AddComponent<ItemPickup>();
                itemPickup.isWeapon = item.IsWeapon;
                itemPickup.itemId = item.ItemId;
                itemPickup.weaponId = item.WeaponId;
            }

            if (stage.RoomSize.x >= 24f)
            {
                var lightVolume = new GameObject("LightExposure");
                lightVolume.transform.SetParent(stageRoot.transform, false);
                lightVolume.transform.position = new Vector3(0f, 1f, 0f);
                var box = lightVolume.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(4f, 2f, 4f);
                lightVolume.AddComponent<LightExposureVolume>();
            }
        }

        private void SpawnEnemy(EnemySpawn spawn)
        {
            PrimitiveType primitive = PrimitiveType.Capsule;
            Vector3 scale = Vector3.one;

            switch (spawn.Type)
            {
                case EnemyType.Drone:
                    primitive = PrimitiveType.Sphere;
                    scale = Vector3.one * 0.6f;
                    break;
                case EnemyType.Turret:
                    primitive = PrimitiveType.Cylinder;
                    scale = new Vector3(0.8f, 0.6f, 0.8f);
                    break;
                case EnemyType.DroneOperator:
                    primitive = PrimitiveType.Cube;
                    scale = new Vector3(0.7f, 1.2f, 0.7f);
                    break;
                case EnemyType.MiniBoss:
                    primitive = PrimitiveType.Capsule;
                    scale = new Vector3(1.2f, 1.6f, 1.2f);
                    break;
            }

            var prefab = LoadEnemyPrefab(spawn.Type);
            var enemyGo = prefab != null ? Instantiate(prefab) : GameObject.CreatePrimitive(primitive);
            enemyGo.transform.SetParent(stageRoot.transform, false);
            enemyGo.transform.position = spawn.Position;
            if (prefab == null)
            {
                enemyGo.transform.localScale = scale;
            }

            var enemy = enemyGo.GetComponent<EnemyController>();
            if (enemy == null)
            {
                enemy = enemyGo.AddComponent<EnemyController>();
            }
            enemy.Initialize(spawn.Type, manager.PlayerController.transform, this);
            enemies.Add(enemy);

            if (spawn.Type == EnemyType.DroneOperator)
            {
                // assignment handled after all spawns
            }
        }

        private void SpawnLandMine(Vector3 position)
        {
            var prefab = LoadEnemyPrefab(EnemyType.LandMine);
            var mine = prefab != null ? Instantiate(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            mine.transform.SetParent(stageRoot.transform, false);
            mine.transform.position = position;
            if (prefab == null)
            {
                mine.transform.localScale = new Vector3(0.3f, 0.1f, 0.3f);
            }

            var collider = mine.GetComponent<Collider>();
            if (collider == null)
            {
                collider = mine.AddComponent<BoxCollider>();
            }
            collider.isTrigger = false;

            var mineScript = mine.GetComponent<LandMine>();
            if (mineScript == null)
            {
                mineScript = mine.AddComponent<LandMine>();
            }
            mineScript.Initialize(manager.PlayerController.transform);
        }

        private GameObject LoadEnemyPrefab(EnemyType type)
        {
            string path = GetEnemyPrefabPath(type);
            return string.IsNullOrEmpty(path) ? null : Resources.Load<GameObject>(path);
        }

        private static string GetEnemyPrefabPath(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Melee:
                    return "Enemies/MeleeEnemy";
                case EnemyType.ShortRange:
                    return "Enemies/ShortRangeEnemy";
                case EnemyType.Sniper:
                    return "Enemies/SniperEnemy";
                case EnemyType.DroneOperator:
                    return "Enemies/DroneOperatorEnemy";
                case EnemyType.Drone:
                    return "Enemies/DroneEnemy";
                case EnemyType.Turret:
                    return "Enemies/TurretEnemy";
                case EnemyType.MiniBoss:
                    return "Enemies/MiniBossEnemy";
                case EnemyType.LandMine:
                    return "Enemies/LandMine";
                default:
                    return null;
            }
        }

        private void AssignDroneOperators()
        {
            var operatorConfig = GameConfig.GetEnemyConfig(EnemyType.DroneOperator);
            foreach (var drone in enemies)
            {
                if (drone.Type != EnemyType.Drone)
                {
                    continue;
                }

                EnemyController closestOperator = null;
                float closest = operatorConfig.ControlRadius;
                foreach (var op in enemies)
                {
                    if (op.Type != EnemyType.DroneOperator)
                    {
                        continue;
                    }

                    float distance = Vector3.Distance(drone.transform.position, op.transform.position);
                    if (distance <= closest)
                    {
                        closest = distance;
                        closestOperator = op;
                    }
                }

                if (closestOperator != null)
                {
                    drone.AssignOperator(closestOperator);
                }
            }
        }

        private void UnlockExit()
        {
            exitUnlocked = true;
            if (exitZone != null)
            {
                exitZone.SetActive(true);
            }
        }

        private void CleanupStage()
        {
            if (stageRoot != null)
            {
                Destroy(stageRoot);
            }

            enemies.Clear();
            stageObjects.Clear();
            exitZone = null;
            mapPlayerSpawn = null;
            mapHasEnemyPlacements = false;
            mapHasLandMines = false;
            usingMapPrefab = false;
            usingDefaultMapPrefab = false;
        }

        private void ApplyAdjustment(AdjustmentId id)
        {
            switch (id)
            {
                case AdjustmentId.ReducedGlobalSpeed:
                    SimulationClock.Instance.SetGlobalSpeedMultiplier(0.7f);
                    break;
                case AdjustmentId.FasterWeaponCooldown:
                    manager.Combat.SetFireRateMultiplier(1.2f);
                    break;
                case AdjustmentId.EmergencyDash:
                    manager.PlayerController.EnableDash(true, 0);
                    manager.PlayerController.SetDashCooldownMultiplier(0.6f);
                    break;
                case AdjustmentId.OverrideFreezeEnemies:
                    overrideMode = AdjustmentId.OverrideFreezeEnemies;
                    manager.Inventory.AddOverrideCharges(1);
                    break;
                case AdjustmentId.OverrideFreezeHazards:
                    overrideMode = AdjustmentId.OverrideFreezeHazards;
                    manager.Inventory.AddOverrideCharges(1);
                    break;
                case AdjustmentId.ExtraOverrideCharges:
                    manager.Inventory.AddOverrideCharges(2);
                    break;
            }
        }

        private void OnPlayerDamaged(float damage)
        {
            if (manager == null || manager.PlayerStats == null)
            {
                return;
            }

            if (manager.PlayerStats.CurrentHealth <= 0f)
            {
                FailStage("Health depleted");
            }
        }
    }
}
