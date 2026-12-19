using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SacredDrum.EditorTools
{
    public static class LDtkLayoutSetup
    {
        private const string Source = "Assets/_SacredDrum/03_Levels/Level01_CanhDong/LevelDesign/LDtkPrototype/Prototype_LDtk_Import.ldtk";
        private const string Props = "Assets/_SacredDrum/03_Levels/Level01_CanhDong/Environment/Props/";
        public static void Build(Transform parent)
        {
            SyncImportedLayers();
            JObject level = (JObject)JObject.Parse(File.ReadAllText(Source))["levels"][0];
            var maps = Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
            Tilemap Map(string name) => maps.First(m => m.transform.parent.name == name);
            var host = new GameObject("LevelCycle");
            host.transform.SetParent(parent);
            host.AddComponent<MapNavigation>();
            host.AddComponent<MapShiftView>();
            var cycle = host.AddComponent<MapCycle>();
            cycle.period = Number(level, "shiftPeriod");
            cycle.warningSeconds = Number(level, "shiftWarning");
            cycle.layouts = new MapCycle.Layout[2];
            for (int i = 0; i < 2; i++)
            {
                var details = new GameObject(i == 0 ? "LayoutA_Details" : "LayoutB_Details");
                details.transform.SetParent(parent);
                var wall = Map(i == 0 ? "ThornWalls" : "ShiftWalls");
                var path = Map(i == 0 ? "Dirt_Path" : "ShiftPaths");
                var collision = Map(i == 0 ? "Collision" : "ShiftCollision");
                cycle.layouts[i] = new MapCycle.Layout
                {
                    layers = new[] { wall.transform.parent.gameObject, path.transform.parent.gameObject, collision.transform.parent.gameObject },
                    details = details,
                    walls = wall,
                    collision = collision
                };
                // Match the original layer's draw order/material.
                wall.GetComponent<TilemapRenderer>().sharedMaterials = Map("ThornWalls").GetComponent<TilemapRenderer>().sharedMaterials;
                path.GetComponent<TilemapRenderer>().sharedMaterials = Map("Dirt_Path").GetComponent<TilemapRenderer>().sharedMaterials;
                wall.GetComponent<TilemapRenderer>().sortingOrder = Map("ThornWalls").GetComponent<TilemapRenderer>().sortingOrder;
                path.GetComponent<TilemapRenderer>().sortingOrder = Map("Dirt_Path").GetComponent<TilemapRenderer>().sortingOrder;
                CreateTrees(Map(i == 0 ? "DeadTrees" : "ShiftTrees"), details.transform);
            }
            var entityLayer = level["layerInstances"].First(l => (string)l["__identifier"] == "Entities");
            var entities = entityLayer["entityInstances"];
            foreach (var entity in entities.Where(e => (string)e["__identifier"] == "LayoutItem"))
            {
                int index = (int)Value(entity, "layout");
                Transform details = cycle.layouts[index].details.transform;
                string kind = (string)Value(entity, "kind");
                Vector2 position = new Vector2((float)entity["px"][0] / 16, -(float)entity["px"][1] / 16);
                string image = kind == "Fire" ? "DragonNozzle.png" : kind == "Bush" ? "HidingBush.png" : "Traps/" + (kind == "Saw" ? "SawTrap.png" : "SpikeTrap.png");
                string name = kind == "Fire" ? "DragonFireGate" : kind == "Bush" ? "HidingGrass" : kind == "Saw" ? "SawTrap" : "SpikeTrap";
                var item = Make(name, position, details, image);
                if (kind == "Fire")
                {
                    var fire = item.AddComponent<DragonFire>();
                    fire.length = (float)Value(entity, "length");
                    fire.direction = (string)Value(entity, "facing") == "Right" ? Vector2.right : Vector2.down;
                    fire.activeTime = Number(level, "fireActive");
                    fire.restTime = Number(level, "fireRest");
                    fire.warningTime = Number(level, "fireWarning");
                    item.AddComponent<DragonFireView>();
                }
                else
                {
                    var trigger = item.AddComponent<CircleCollider2D>();
                    trigger.isTrigger = true;
                    trigger.radius = kind == "Bush" ? .75f : (float)Value(entity, "triggerRadius");
                    if (kind == "Bush") item.AddComponent<HidingGrass>();
                    else
                    {
                        var hazard = item.AddComponent<HazardTrap>();
                        var data = new SerializedObject(hazard);
                        data.FindProperty("trapType").enumValueIndex = kind == "Saw" ? 2 : 0;
                        data.FindProperty("damage").intValue = kind == "Saw" ? 20 : 15;
                        data.FindProperty("activeColor").colorValue = Color.white;
                        data.FindProperty("inactiveColor").colorValue = new Color(.45f, .45f, .45f, .4f);
                        data.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                var placeholder = GameObject.Find("LayoutItem_" + (string)entity["iid"]);
                if (placeholder != null) placeholder.SetActive(false);
            }
            foreach (var entity in entities.Where(e => (string)e["__identifier"] == "Scarecrow"))
            {
                var enemy = GameObject.Find("Scarecrow_" + (string)entity["iid"]);
                enemy.transform.position = new Vector3((float)entity["px"][0] / 16, -(float)entity["px"][1] / 16, 0);
            }
            cycle.enemyRoutes = entities.Where(e => (string)e["__identifier"] == "Scarecrow").Select(e => new MapCycle.EnemyRoute
            {
                enemy = GameObject.Find("Scarecrow_" + (string)e["iid"]).GetComponent<ScarecrowPatrol>(),
                routeA = Points(Value(e, "patrolA")),
                routeB = Points(Value(e, "patrolB"))
            }).ToArray();
            for (int i = 0; i < 2; i++)
            {
                foreach (var layer in cycle.layouts[i].layers)
                {
                    layer.SetActive(true);
                    foreach (var renderer in layer.GetComponentsInChildren<Renderer>()) renderer.enabled = i == 0;
                    foreach (var collider in layer.GetComponentsInChildren<Collider2D>()) collider.enabled = i == 0;
                }
                cycle.layouts[i].details.SetActive(i == 0);
            }
            Map("Water").GetComponent<Collider2D>().enabled = false;
        }
        private static void SyncImportedLayers()
        {
            var importer = AssetImporter.GetAtPath(Source);
            var data = new SerializedObject(importer);
            var entries = data.FindProperty("_intGridValues");
            for (int value = 1; value <= 2; value++)
            {
                string key = "ShiftCollision_" + value;
                bool found = false;
                for (int i = 0; i < entries.arraySize; i++)
                    if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("_key").stringValue == key) found = true;
                if (found) continue;
                int source = value - 1;
                Object tile = entries.GetArrayElementAtIndex(source).FindPropertyRelative("_asset").objectReferenceValue;
                int index = entries.arraySize++;
                var entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("_key").stringValue = key;
                entry.FindPropertyRelative("_asset").objectReferenceValue = tile;
            }
            if (data.ApplyModifiedPropertiesWithoutUndo()) importer.SaveAndReimport();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            var sources = asset.GetComponentsInChildren<Tilemap>(true);
            var sceneMaps = Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
            Transform parent = sceneMaps.First(m => m.transform.parent.name == "Collision").transform.parent.parent;
            foreach (string name in new[] { "ThornWalls", "Dirt_Path", "Collision", "DeadTrees", "ShiftWalls", "ShiftPaths", "ShiftCollision", "ShiftTrees" })
            {
                var source = sources.First(m => m.transform.parent.name == name);
                var map = sceneMaps.FirstOrDefault(m => m.transform.parent.name == name);
                if (map == null)
                {
                    var layer = Object.Instantiate(source.transform.parent.gameObject, parent);
                    layer.name = name;
                }
                else
                {
                    map.transform.parent.gameObject.SetActive(true);
                    map.ClearAllTiles();
                    map.SetTilesBlock(source.cellBounds, source.GetTilesBlock(source.cellBounds));
                }
            }
        }

        private static JToken Value(JToken owner, string name) => owner["fieldInstances"].First(f => (string)f["__identifier"] == name)["__value"];
        private static float Number(JToken owner, string name) => (float)Value(owner, name);
        private static Vector2[] Points(JToken values) => values.Select(p => new Vector2((float)p["cx"] + .5f, -(float)p["cy"] - .5f)).ToArray();
        private static GameObject Make(string name, Vector2 position, Transform parent, string sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Props + sprite);
            renderer.sortingOrder = 80;
            return go;
        }
        private static void CreateTrees(Tilemap tiles, Transform parent)
        {
            tiles.GetComponent<TilemapRenderer>().enabled = false;
            tiles.GetComponent<Collider2D>().enabled = false;
            foreach (Vector3Int cell in tiles.cellBounds.allPositionsWithin)
                if (tiles.HasTile(cell) && !tiles.HasTile(cell + Vector3Int.down))
                    Make("CrookedTree", tiles.GetCellCenterWorld(cell) + Vector3.down * .4f, parent, "CrookedTree.png");
        }
    }
}
