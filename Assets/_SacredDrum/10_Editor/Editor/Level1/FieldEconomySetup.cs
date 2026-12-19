using System;
using System.Linq;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SacredDrum.EditorTools
{
    public static class FieldEconomySetup
    {
        private const string Art = "Assets/_SacredDrum/02_Characters/Bosses/AshRat/Sprites/";
        private static readonly string[] AttackSheets = { "Tail", "Pounce", "Spit", "Claws", "Slam", "Pulse", "Call", "Burrow" };
        private static readonly Vector2[] ForagerHomes =
        {
            new(4.5f,-30.5f), new(13.5f,-32.5f), new(11.5f,-26.5f), new(15.5f,-24.5f),
            new(26.5f,-26.5f), new(34.5f,-24.5f), new(7.5f,-16.5f), new(19.5f,-16.5f),
            new(28.5f,-14.5f), new(27.5f,-7.5f), new(43.5f,-15.5f), new(16.5f,-6.5f),
        };
        // Cell-center loops shared by both layouts. The home cell closes each circuit.
        private static readonly Vector2Int[][] ForagerLoops =
        {
            new Vector2Int[] { new(4,28), new(9,28), new(9,33), new(4,33) },
            new Vector2Int[] { new(13,33), new(8,33), new(8,28), new(13,28) },
            new Vector2Int[] { new(8,26), new(8,21), new(13,21), new(13,26) },
            new Vector2Int[] { new(13,24), new(13,22), new(19,22), new(19,24) },
            new Vector2Int[] { new(21,26), new(21,21), new(27,21), new(27,26) },
            new Vector2Int[] { new(31,24), new(31,19), new(37,19), new(37,24) },
            new Vector2Int[] { new(7,17), new(2,17), new(2,12), new(7,12) },
            new Vector2Int[] { new(19,12), new(24,12), new(24,17), new(19,17) },
            new Vector2Int[] { new(28,17), new(24,17), new(24,13), new(28,13) },
            new Vector2Int[] { new(27,8), new(21,8), new(21,3), new(27,3) },
            new Vector2Int[] { new(40,15), new(40,10), new(46,10), new(46,15) },
            new Vector2Int[] { new(16,3), new(21,3), new(21,8), new(16,8) },
        };

        [MenuItem("SacredDrum/LDtk Level 1/Wire field economy and Ash Rat")]
        public static void Wire()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || !scene.name.StartsWith("Level1_", StringComparison.Ordinal) || scene.isDirty)
                throw new InvalidOperationException("Open saved Level 1 in Edit Mode.");
            if (Object.FindAnyObjectByType<AshRatKeykeeper>()) return;
            var key = Object.FindAnyObjectByType<LevelKey>();
            var cycle = Object.FindAnyObjectByType<MapCycle>();
            var player = Object.FindAnyObjectByType<PlayerHealth>();
            var hud = Object.FindAnyObjectByType<Level1Hud>();
            Vector2 bossHome = (Vector2)key.transform.position + Vector2.left * 2f;
            if (!ClearInBoth(cycle, bossHome) || ForagerHomes.Any(home => !ClearInBoth(cycle, home)))
                throw new InvalidOperationException("A field encounter intersects a wall in a map layout.");
            var offsets = ForagerHomes.Select(home => PatrolOffset(cycle, home)).ToArray();
            var attackFrames = AttackSheets.Select(ImportStrip).ToArray();
            var idleFrames = ImportStrip("Idle");
            var defeatFrames = ImportStrip("Defeat");
            var reactionFrames = ImportStrip("HitReaction");
            var foragerFrames = ImportStrip("FieldRat");
            var biteFrames = ImportStrip("FieldRatBite");
            var lootSprite = LoadLootSprite();
            Undo.AddComponent<FieldInventory>(player.gameObject);
            Undo.AddComponent<FieldInventoryView>(hud.gameObject);

            var folder = new GameObject("Field Economy");
            Undo.RegisterCreatedObjectUndo(folder, "Add field economy");
            folder.transform.SetParent(key.transform.parent, false);
            for (int i = 0; i < ForagerHomes.Length; i++)
            {
                var rat = MakeForager($"Chuột đồng {i + 1:00}", ForagerHomes[i], folder.transform, offsets[i], foragerFrames, lootSprite, false);
                SetForagerAnimation(rat, foragerFrames, PatrolLoop(i));
                SetForagerCombatPresentation(rat, biteFrames);
            }

            var spawner = MakeForager("Chuột Tro gọi", Vector2.zero, null, Vector2.right, foragerFrames, lootSprite, true);
            var minion = PrefabUtility.SaveAsPrefabAsset(spawner.gameObject, "Assets/_SacredDrum/02_Characters/Bosses/AshRat/Prefabs/AshRatMinion.prefab").GetComponent<FieldForager>();
            Object.DestroyImmediate(spawner.gameObject);

            var boss = MakeBody("Chuột Tro · Kẻ giữ chìa", bossHome, folder.transform, idleFrames[0], 1f, .57f);
            boss.AddComponent<DamageFlash>();
            ConfigureHealth(boss.AddComponent<EnemyHealth>(), AshRatKeykeeper.BossMaxHealth, AshRatKeykeeper.BossArmor, 2.08f);
            var bossData = new SerializedObject(boss.AddComponent<AshRatKeykeeper>());
            bossData.FindProperty("key").objectReferenceValue = key;
            bossData.FindProperty("summonedRat").objectReferenceValue = minion;
            SetBossClips(bossData, attackFrames, idleFrames, reactionFrames, defeatFrames);
            bossData.ApplyModifiedPropertiesWithoutUndo();

            var keyData = new SerializedObject(key);
            keyData.FindProperty("guards").objectReferenceValue = null;
            keyData.ApplyModifiedPropertiesWithoutUndo();
            var guardGroup = Object.FindObjectsByType<EncounterGroup>().First(g => g.name == "03_KeyGuards");
            var groupData = new SerializedObject(guardGroup);
            groupData.FindProperty("encounterTitle").stringValue = "Hai Bóng Rơm trên lối bắc";
            groupData.ApplyModifiedPropertiesWithoutUndo();
            MoveGuards(cycle, guardGroup);

            var keySprite = key.GetComponent<SpriteRenderer>();
            Undo.RecordObject(keySprite, "Draw carried key above rat");
            keySprite.sortingOrder = 147;
            keySprite.sharedMaterial = keySprite.sharedMaterial ? keySprite.sharedMaterial : boss.GetComponent<SpriteRenderer>().sharedMaterial;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("SacredDrum/LDtk Level 1/Refresh field rat sprites and patrols")]
        public static void RefreshForagers()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty ||
                scene.path != "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity")
                throw new InvalidOperationException("Open saved Map 1 in Edit Mode.");
            var rats = Object.FindObjectsByType<FieldForager>().OrderBy(rat => rat.name).ToArray();
            if (rats.Length != ForagerHomes.Length)
                throw new InvalidOperationException("Expected twelve field rats.");
            var frames = ImportStrip("FieldRat");
            for (int i = 0; i < rats.Length; i++)
            {
                if (rats[i].name != $"Chuột đồng {i + 1:00}")
                    throw new InvalidOperationException($"Unexpected field rat: {rats[i].name}");
                SetForagerAnimation(rats[i], frames, PatrolLoop(i));
            }
            const string minionPath = "Assets/_SacredDrum/02_Characters/Bosses/AshRat/Prefabs/AshRatMinion.prefab";
            var minion = PrefabUtility.LoadPrefabContents(minionPath);
            try
            {
                SetForagerAnimation(minion.GetComponent<FieldForager>(), frames, Array.Empty<Vector2>());
                PrefabUtility.SaveAsPrefabAsset(minion, minionPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(minion); }
            EditorSceneManager.SaveScene(scene);
        }

        private static Vector2[] PatrolLoop(int index) =>
            new[] { ForagerHomes[index] }.Concat(ForagerLoops[index].Select(cell =>
                new Vector2(cell.x + .5f, -cell.y - .5f))).ToArray();

        [MenuItem("SacredDrum/LDtk Level 1/Wire field rat bite and health bars")]
        public static void RefreshForagerCombatPresentation()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty ||
                scene.path != "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity")
                throw new InvalidOperationException("Open saved Map 1 in Edit Mode.");
            var rats = Object.FindObjectsByType<FieldForager>().Where(rat =>
                !new SerializedObject(rat).FindProperty("summoned").boolValue).ToArray();
            if (rats.Length != ForagerHomes.Length)
                throw new InvalidOperationException("Expected twelve field rats.");
            var biteFrames = ImportStrip("FieldRatBite");
            foreach (var rat in rats) SetForagerCombatPresentation(rat, biteFrames);
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetForagerCombatPresentation(FieldForager rat, Sprite[] biteFrames)
        {
            var animation = new SerializedObject(rat);
            SetSprites(animation.FindProperty("biteFrames"), biteFrames);
            animation.ApplyModifiedProperties();
            var bar = rat.GetComponent<HealthBarWorld>();
            if (!bar) bar = Undo.AddComponent<HealthBarWorld>(rat.gameObject);
            var layout = new SerializedObject(bar);
            layout.FindProperty("anchorHeight").floatValue = .66f;
            layout.FindProperty("barWidth").floatValue = 32f;
            layout.ApplyModifiedProperties();
        }

        private static void SetForagerAnimation(FieldForager rat, Sprite[] frames, Vector2[] route)
        {
            var data = new SerializedObject(rat);
            data.FindProperty("idleFrame").objectReferenceValue = frames[0];
            SetSprites(data.FindProperty("runFrames"), frames.Skip(1).Take(6).ToArray());
            SetSprites(data.FindProperty("fallFrames"), frames.Skip(7).ToArray());
            var patrol = data.FindProperty("patrolRoute");
            patrol.arraySize = route.Length;
            for (int i = 0; i < route.Length; i++) patrol.GetArrayElementAtIndex(i).vector2Value = route[i];
            data.ApplyModifiedProperties();
            var renderer = rat.GetComponent<SpriteRenderer>();
            Undo.RecordObject(renderer, "Preview the small rat sprite");
            renderer.sprite = frames[0];
        }

        [MenuItem("SacredDrum/LDtk Level 1/Refresh Ash Rat animation from transparent sheets")]
        public static void RefreshBossAnimation()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty ||
                scene.path != "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity")
                throw new InvalidOperationException("Open saved Map 1 in Edit Mode.");
            var boss = Object.FindAnyObjectByType<AshRatKeykeeper>();
            if (!boss) throw new InvalidOperationException("Map 1 needs a keykeeper to animate.");

            var attackFrames = AttackSheets.Select(ImportStrip).ToArray();
            var idleFrames = ImportStrip("Idle");
            var reactionFrames = ImportStrip("HitReaction");
            var defeatFrames = ImportStrip("Defeat");
            var data = new SerializedObject(boss);
            SetBossClips(data, attackFrames, idleFrames, reactionFrames, defeatFrames);
            data.ApplyModifiedProperties();

            var renderer = boss.GetComponent<SpriteRenderer>();
            Undo.RecordObject(renderer, "Preview the new Ash Rat idle");
            renderer.sprite = idleFrames[0];
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetBossClips(SerializedObject data, Sprite[][] attackFrames,
            Sprite[] idleFrames, Sprite[] reactionFrames, Sprite[] defeatFrames)
        {
            SetClip(data.FindProperty("idle"), idleFrames, .11f);
            SetClip(data.FindProperty("hitReaction"), reactionFrames, .08f);
            SetClip(data.FindProperty("defeat"), defeatFrames, .13f);
            var attacks = data.FindProperty("attacks");
            attacks.arraySize = AttackSheets.Length;
            for (int i = 0; i < AttackSheets.Length; i++)
                SetClip(attacks.GetArrayElementAtIndex(i), attackFrames[i], AttackSheets[i] == "Pounce" ? .09f : .1f);
        }

        private static void MoveGuards(MapCycle cycle, EncounterGroup group)
        {
            Vector2[] first = { new(27.5f, -15.5f), new(29.5f, -15.5f) };
            Vector2[] second = { new(28.5f, -12.5f), new(31.5f, -12.5f) };
            Undo.RecordObject(cycle, "Move scarecrows outside the rat encounter");
            for (int i = 0; i < group.Members.Length; i++)
            {
                var member = group.Members[i];
                var route = cycle.enemyRoutes.Single(r => r.enemy.gameObject == member.gameObject);
                var points = i == 0 ? first : second;
                route.routeA = points;
                route.routeB = points;
                Undo.RecordObject(member.transform, "Set guard starting place");
                member.transform.position = points[0];
                PrefabUtility.RecordPrefabInstancePropertyModifications(member.transform);
            }
        }

        private static Sprite LoadLootSprite()
        {
            const string path = Art + "Loot.png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ??
                throw new InvalidOperationException("Import the field loot icon as a sprite.");
        }

        private static FieldForager MakeForager(string name, Vector2 location, Transform parent, Vector2 offset,
            Sprite[] frames, Sprite loot, bool summoned)
        {
            var root = MakeBody(name, location, parent, frames[0], summoned ? .28f : .34f, .58f);
            root.AddComponent<DamageFlash>();
            ConfigureHealth(root.AddComponent<EnemyHealth>(), summoned ? FieldForager.SummonedHealth : FieldForager.FarmHealth, 0, .95f);
            var forager = root.AddComponent<FieldForager>();
            var data = new SerializedObject(forager);
            data.FindProperty("patrolOffset").vector2Value = offset;
            data.FindProperty("lootSprite").objectReferenceValue = loot;
            data.FindProperty("summoned").boolValue = summoned;
            data.ApplyModifiedPropertiesWithoutUndo();
            SetForagerAnimation(forager, frames, Array.Empty<Vector2>());
            return forager;
        }

        private static GameObject MakeBody(string name, Vector2 location, Transform parent, Sprite image, float scale, float radius)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = location;
            root.transform.localScale = Vector3.one * scale;
            var sprite = root.AddComponent<SpriteRenderer>();
            sprite.sprite = image;
            sprite.sortingOrder = scale >= 1f ? 120 : 105;
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            root.AddComponent<CircleCollider2D>().radius = radius;
            return root;
        }

        private static void ConfigureHealth(EnemyHealth health, int hp, int armor, float deathSeconds)
        {
            var data = new SerializedObject(health);
            data.FindProperty("maxHealth").intValue = hp;
            data.FindProperty("armor").intValue = armor;
            data.FindProperty("deathDuration").floatValue = deathSeconds;
            data.FindProperty("strawEffects").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool ClearInBoth(MapCycle cycle, Vector2 point) =>
            cycle.layouts.All(layout => !MapNavigation.IsSolid(layout.collision, layout.collision.WorldToCell(point)));

        private static Vector2 PatrolOffset(MapCycle cycle, Vector2 home)
        {
            return new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }
                .Select(direction => direction * 1.3f)
                .First(direction => ClearInBoth(cycle, home + direction * .5f) && ClearInBoth(cycle, home + direction));
        }

        private static Sprite[] ImportStrip(string name)
        {
            string path = Art + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException($"Missing Ash Rat sprite sheet: {path}");
            bool largeFrame = name is "Idle" or "HitReaction";
            bool fieldBite = name == "FieldRatBite";
            bool fieldRat = fieldBite || name == "FieldRat";
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = fieldRat ? 19f : largeFrame ? 118f : 105f;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var previous = provider.GetSpriteRects().ToDictionary(frame => frame.name);
            int columns = fieldRat && !fieldBite ? 10 : 4;
            int rows = fieldRat ? 1 : largeFrame ? 3 : 4;
            int width = fieldRat ? 64 : largeFrame ? 352 : 312;
            int height = fieldRat ? 48 : width;
            var rects = Enumerable.Range(0, columns * rows).Select(i =>
            {
                string frame = name + "_" + i.ToString("00");
                return new SpriteRect
                {
                    name = frame,
                    spriteID = previous.TryGetValue(frame, out var old) ? old.spriteID : GUID.Generate(),
                    rect = new Rect(i % columns * width, (rows - 1 - i / columns) * height, width, height),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(.49f, .12f),
                };
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                rects.Select(frame => new SpriteNameFileIdPair(frame.name, frame.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(frame => frame.name).ToArray();
        }

        private static void SetClip(SerializedProperty clip, Sprite[] frames, float frameSeconds)
        {
            SetSprites(clip.FindPropertyRelative("frames"), frames);
            clip.FindPropertyRelative("frameSeconds").floatValue = frameSeconds;
        }

        private static void SetSprites(SerializedProperty property, Sprite[] sprites)
        {
            property.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }
}
