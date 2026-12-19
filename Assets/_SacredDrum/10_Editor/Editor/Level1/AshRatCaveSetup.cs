using System;
using System.Linq;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace SacredDrum.EditorTools
{
    public static class AshRatCaveSetup
    {
        private const string Art = "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Environment/AshRatCave/";
        private const string MinionPath = "Assets/_SacredDrum/02_Characters/Bosses/AshRat/Prefabs/AshRatMinion.prefab";
        private static readonly Vector2 Den = new(7.5f, -4.5f);

        [MenuItem("SacredDrum/LDtk Level 1/Wire the Ash Rat cave")]
        public static void Wire()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Scenes/Level1_CanhDongBiLangQuen.unity")
                throw new InvalidOperationException("Open Map 1 in Edit Mode.");
            var boss = Object.FindAnyObjectByType<AshRatKeykeeper>();
            var cycle = Object.FindAnyObjectByType<MapCycle>();
            if (!boss || !cycle) throw new InvalidOperationException("Wire the field economy first.");
            if (GameObject.Find("Hang Chuột Tro")) return;

            var floor = LoadSprite("CaveFloor");
            var rocks = Enumerable.Range(0, 3).Select(i => LoadSprite("CaveRock" + i)).ToArray();
            var cave = new GameObject("Hang Chuột Tro");
            Undo.RegisterCreatedObjectUndo(cave, "Add the keykeeper cave");
            cave.transform.SetParent(boss.transform.parent, false);
            TileDecoration("Cave floor", new Vector2(7f, -4.5f), floor, cave.transform, 36);
            for (int x = 0; x <= 13; x++)
            {
                Rock(x, .5f, rocks, cave.transform, x, "Back wall");
                Rock(x, 9.5f, rocks, cave.transform, x + 1, "South wall");
            }
            for (int y = 1; y <= 8; y++)
            {
                Rock(0, y + .5f, rocks, cave.transform, y, "West wall");
                if (y is 3 or 4 or 5) continue;
                Rock(13, y + .5f, rocks, cave.transform, y + 2, "Entrance wall");
            }
            AddEntranceWall(cycle);
            var entrance = new Vector2(14.3f, -4.5f);
            AddLight(cave.transform, entrance, new Color(.54f, .74f, .98f), 2.8f, .85f);
            AddLight(cave.transform, Den + Vector2.up * 1.4f, new Color(.93f, .58f, .36f), 4.6f, .72f);

            Undo.RecordObject(boss.transform, "Move Ash Rat into the cave");
            boss.transform.SetParent(cave.transform, false);
            boss.transform.position = Den;
            foreach (var forager in Object.FindObjectsByType<FieldForager>())
            {
                Undo.RecordObject(forager.transform, "Reduce farm rat size");
                forager.transform.localScale = Vector3.one * .34f;
            }

            var minion = PrefabUtility.LoadPrefabContents(MinionPath);
            try
            {
                minion.transform.localScale = Vector3.one * .28f;
                PrefabUtility.SaveAsPrefabAsset(minion, MinionPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(minion); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void AddEntranceWall(MapCycle cycle)
        {
            foreach (var layout in cycle.layouts)
            {
                var map = layout.collision;
                var wall = map.GetTile(map.WorldToCell(new Vector2(.5f, -.5f)));
                Undo.RecordObject(map, "Solid cave entrance walls");
                for (int y = 1; y <= 8; y++)
                    if (y is not (3 or 4 or 5)) map.SetTile(map.WorldToCell(new Vector2(13.5f, -y - .5f)), wall);
                PrefabUtility.RecordPrefabInstancePropertyModifications(map);
                var collider = map.GetComponent<TilemapCollider2D>();
                if (collider && collider.hasTilemapChanges) collider.ProcessTilemapChanges();
            }
        }

        private static void Rock(int x, float y, Sprite[] rocks, Transform parent, int index, string name)
        {
            var sprite = TileDecoration(name, new Vector2(x + .5f, -y + .09f), rocks[index % rocks.Length], parent, 78);
            sprite.flipX = index % 2 == 0;
        }

        private static SpriteRenderer TileDecoration(string name, Vector2 position, Sprite sprite, Transform parent, int order)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            var render = root.AddComponent<SpriteRenderer>();
            render.sprite = sprite;
            render.sortingOrder = order;
            return render;
        }

        private static void AddLight(Transform parent, Vector2 position, Color color, float radius, float intensity)
        {
            var root = new GameObject("Cave bounce light");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            var light = root.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * .15f;
        }

        private static Sprite LoadSprite(string name)
        {
            string path = Art + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = name == "CaveFloor" ? 32f : 55f;
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
