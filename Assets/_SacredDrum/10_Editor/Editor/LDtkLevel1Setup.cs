using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine.UIElements;
using SacredDrum.Gameplay;

namespace SacredDrum.EditorTools
{
    public static class LDtkLevel1Setup
    {
        private const string SourcePath = "Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign/LDtkPrototype/Prototype_LDtk_Import.ldtk";
        private static JObject level;
        private const string ScenePath = "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity";
        private const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";
        private const string MinhPrefabPath = "Assets/_SacredDrum/02_Characters/Player/Minh/Prefabs/Minh_Farmer.prefab";
        private const string PropsPath = "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Environment/Props/";

        [MenuItem("SacredDrum/LDtk Level 1/Build gameplay")]
        public static void BuildGameplay()
        {
            Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying)
                throw new System.InvalidOperationException($"Open {ScenePath} in Edit Mode first.");

            level = (JObject)JObject.Parse(File.ReadAllText(SourcePath))["levels"][0];
            GameObject retained = GameObject.Find("Player");
            if (retained != null) retained.transform.SetParent(null);
            RemoveOldGameplay();
            Transform gameplay = new GameObject("Level1Gameplay").transform;
            CreateManager(gameplay);
            GameObject player = CreatePlayer(gameplay);
            CreateHud(gameplay);
            CreateLamps(gameplay);
            AddScarecrowPatrols();
            LDtkLayoutSetup.Build(gameplay);
            CreateKey(gameplay);
            CreateGate(gameplay);
            CreateFragment(gameplay);
            SetCameraTarget(player.transform);
            var scenes = EditorBuildSettings.scenes.Where(item => item.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = player;
        }

        private static void RemoveOldGameplay()
        {
            GameObject old = GameObject.Find("Level1Gameplay");
            if (old != null) Object.DestroyImmediate(old);

        }

        private static void CreateManager(Transform parent)
        {
            GameObject manager = new GameObject("Level1Manager");
            manager.transform.SetParent(parent);
            manager.AddComponent<Level1Manager>();
            manager.AddComponent<DeathHintView>();
        }

        private static GameObject CreatePlayer(Transform parent)
        {
            GameObject player = GameObject.Find("Player") ?? FindMapPlayer();
            if (player == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MinhPrefabPath);
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                player.transform.position = new Vector3(5.5f, -32.5f, 0f);
            }

            player.transform.SetParent(parent);
            player.transform.position = Position(Markers("PlayerSpawn").First());
            player.name = "Player";
            player.tag = "Player";
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body == null) body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            CircleCollider2D feet = player.GetComponent<CircleCollider2D>();
            if (feet == null) feet = player.AddComponent<CircleCollider2D>();
            feet.radius = .25f;
            feet.offset = new Vector2(0, .22f);
            body.bodyType = RigidbodyType2D.Dynamic;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            PlayerController controller = player.GetComponent<PlayerController>();
            if (controller == null) controller = player.AddComponent<PlayerController>();
            SerializedObject controllerData = new SerializedObject(controller);
            controllerData.FindProperty("inputActions").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            controllerData.ApplyModifiedPropertiesWithoutUndo();
            GameObject minhPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MinhPrefabPath);
            SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
            SpriteRenderer minhRenderer = minhPrefab != null ? minhPrefab.GetComponent<SpriteRenderer>() : null;
            if (renderer != null && minhRenderer != null) renderer.sprite = minhRenderer.sprite;
            Animator animator = player.GetComponent<Animator>();
            Animator minhAnimator = minhPrefab != null ? minhPrefab.GetComponent<Animator>() : null;
            if (animator == null) animator = player.AddComponent<Animator>();
            if (minhAnimator != null)
                animator.runtimeAnimatorController = minhAnimator.runtimeAnimatorController;
            if (player.GetComponent<MinhSpriteAnimation>() == null)
                player.AddComponent<MinhSpriteAnimation>();
            if (player.GetComponent<PlayerHealth>() == null) player.AddComponent<PlayerHealth>();
            if (player.GetComponent<DamageFlash>() == null) player.AddComponent<DamageFlash>();
            if (player.GetComponent<PlayerCombat>() == null) player.AddComponent<PlayerCombat>();
            if (player.GetComponent<HealthBarWorld>() == null) player.AddComponent<HealthBarWorld>();
            if (player.GetComponent<WaterWading>() == null) player.AddComponent<WaterWading>();
            if (player.GetComponent<PlayerStealth>() == null) player.AddComponent<PlayerStealth>();
            if (player.GetComponent<HandLantern>() == null) player.AddComponent<HandLantern>();
            if (player.GetComponent<ThrowingStone>() == null) player.AddComponent<ThrowingStone>();
            if (player.GetComponent<Light2D>() == null)
            {
                Light2D lanternLight = player.AddComponent<Light2D>();
                lanternLight.lightType = Light2D.LightType.Point;
                lanternLight.pointLightOuterRadius = 5f;
                lanternLight.intensity = 0f;
            }
            return player;
        }

        private static GameObject FindMapPlayer()
        {
            return Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .FirstOrDefault(item => item.name.StartsWith("PlayerSpawn_"))?.gameObject;
        }

        private static System.Collections.Generic.IEnumerable<JToken> Markers(string kind) =>
            level["layerInstances"].First(layer => (string)layer["__identifier"] == "Entities")["entityInstances"]
                .Where(entity => (string)entity["__identifier"] == kind);

        private static Vector2 Position(JToken marker) => new Vector2((float)marker["px"][0] / 16f, -(float)marker["px"][1] / 16f);

        private static void CreateHud(Transform parent)
        {
            const string panelPath = "Assets/_SacredDrum/05_UI/Level1/Level1Panel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1280, 720);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = .5f;
                AssetDatabase.CreateAsset(panel, panelPath);
            }
            GameObject hud = new GameObject("Level1HUD");
            hud.transform.SetParent(parent);
            var document = hud.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_SacredDrum/05_UI/Level1/Level1Hud.uxml");
            hud.AddComponent<Level1Hud>();
        }

        private static void CreateLamps(Transform parent)
        {
            int index = 0;
            foreach (var marker in Markers("CheckpointLamp"))
            {
                GameObject lamp = CreateObject("Lamp_" + ++index, Position(marker), parent, PropsPath + "OilLamp.png");
                AddTrigger(lamp, 1.4f);
                lamp.AddComponent<Lamp>();
            }
        }

        private static void CreateKey(Transform parent)
        {
            const string path = PropsPath + "BronzeKey.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var key = CreateObject("LevelKey", Position(Markers("LevelKey").First()), parent, path);
            AddTrigger(key, 1f);
            key.AddComponent<LevelKey>();
            var glow = key.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.pointLightOuterRadius = 1.7f;
            glow.intensity = .7f;
            glow.color = new Color(1f, .8f, .35f);
        }

        private static void AddScarecrowPatrols()
        {
            Transform[] scarecrows = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(item => item.name.StartsWith("Scarecrow"))
                .ToArray();
            foreach (Transform scarecrow in scarecrows)
            {
                GameObject enemy = scarecrow.gameObject;
                CircleCollider2D feet = enemy.GetComponent<CircleCollider2D>();
                if (feet == null) feet = enemy.AddComponent<CircleCollider2D>();
                feet.isTrigger = false;
                feet.radius = .3f;
                feet.offset = new Vector2(0, .22f);
                Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
                if (body == null) body = enemy.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = 0;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                body.constraints = RigidbodyConstraints2D.FreezeRotation;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                var health = enemy.GetComponent<EnemyHealth>();
                if (!health) health = enemy.AddComponent<EnemyHealth>();
                var healthData = new SerializedObject(health);
                healthData.FindProperty("maxHealth").intValue = ScarecrowPatrol.FieldMaxHealth;
                healthData.FindProperty("armor").intValue = 0;
                healthData.ApplyModifiedPropertiesWithoutUndo();
                if (enemy.GetComponent<ScarecrowPatrol>() == null) enemy.AddComponent<ScarecrowPatrol>();
                if (enemy.GetComponent<HealthBarWorld>() == null) enemy.AddComponent<HealthBarWorld>();
            }
        }

        private static void CreateGate(Transform parent)
        {
            GameObject gate = CreateObject("LockedGate", Position(Markers("LevelExitGate").First()), parent, PropsPath + "Gate.png");
            BoxCollider2D collider = gate.AddComponent<BoxCollider2D>();
            gate.AddComponent<LockedGate>();
            collider.size = new Vector2(2.4f, 1f);
        }

        private static void CreateFragment(Transform parent)
        {
            GameObject fragment = CreateObject("DrumFragment", Position(Markers("LevelReward").First()), parent, PropsPath + "BronzeFragment.png");
            AddTrigger(fragment, 1f);
            fragment.AddComponent<DrumFragment>();
            var safe = new GameObject("PurpleRoomSafety");
            safe.transform.SetParent(parent);
            safe.transform.position = new Vector3(44.5f, -4.5f, 0f);
            safe.AddComponent<SafeZone>().size = new Vector2(4.5f, 5f);
        }

        private static GameObject CreateObject(string name, Vector2 position, Transform parent, string spritePath)
        {
            GameObject objectToCreate = new GameObject(name);
            objectToCreate.transform.SetParent(parent);
            objectToCreate.transform.position = new Vector3(position.x, position.y, 0f);
            SpriteRenderer renderer = objectToCreate.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            renderer.sortingOrder = 80;
            return objectToCreate;
        }

        private static void AddTrigger(GameObject target, float size)
        {
            CircleCollider2D collider = target.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = size * .5f;
        }

        private static void SetCameraTarget(Transform player)
        {
            PlayerFollowCamera camera = Object.FindAnyObjectByType<PlayerFollowCamera>();
            if (camera == null) return;
            SerializedObject data = new SerializedObject(camera);
            data.FindProperty("target").objectReferenceValue = player;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
