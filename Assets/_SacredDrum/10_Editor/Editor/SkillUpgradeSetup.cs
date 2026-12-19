using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SacredDrum.Gameplay;

namespace SacredDrum.EditorTools
{
    // Scene authoring runs through the Editor; never rewrite YAML or regenerate existing GUIDs.
    public static class SkillUpgradeSetup
    {
        private static void Field(UnityEngine.Object target, string name, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name) ?? throw new InvalidOperationException(target.name + "." + name);
            switch (value)
            {
                case UnityEngine.Object[] refs:
                    p.arraySize = refs.Length;
                    for (int i = 0; i < refs.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = refs[i];
                    break;
                case UnityEngine.Object reference: p.objectReferenceValue = reference; break;
                case Vector2 v: p.vector2Value = v; break;
                case float f: p.floatValue = f; break;
                case string s: p.stringValue = s; break;
                default: throw new InvalidOperationException(name);
            }
            so.ApplyModifiedProperties();
        }
        private static T Add<T>(GameObject go) where T : Component
        { var existing=go.GetComponent<T>(); return existing ? existing : Undo.AddComponent<T>(go); }
        private static GameObject Child(string name, Transform parent)
        {
            var existing = parent ? parent.Find(name) : null;
            if (existing) return existing.gameObject;
            var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, "Skill upgrade");
            if (parent) go.transform.SetParent(parent);
            return go;
        }
        private static GameObject Root()
        {
            var go = GameObject.Find("SkillUpgrade") ?? Child("SkillUpgrade", null);
            var feedback = Add<CombatFeedback>(go);
            string[] fields = { "swing", "impact", "defeat", "warning" };
            string[] clips = { "SFX_Staff_Swing", "SFX_SacredDrum_Hit", "SFX_Purify_Success", "SFX_Lantern_Flicker" };
            for (int i = 0; i < fields.Length; i++) Field(feedback, fields[i], AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_SacredDrum/06_Audio/SFX/" + clips[i] + ".mp3"));
            return go;
        }
        private static EncounterGroup Group(Transform root, string id, string title, EnemyHealth[] enemies, Vector2 retry)
        {
            var group = Add<EncounterGroup>(Child(id, root));
            Field(group, "encounterTitle", title); Field(group, "members", enemies.Cast<UnityEngine.Object>().ToArray());
            Field(group, "retryPosition", retry); Field(group, "activationRange", 2.8f);
            return group;
        }
        private static Vector2 SharedSafe(MapCycle cycle, Vector2 desired)
        {
            var map = cycle.layouts[0].collision;
            var cell = map.WorldToCell(desired);
            var candidates = Enumerable.Range(-5, 11).SelectMany(y => Enumerable.Range(-5, 11).Select(x => map.GetCellCenterWorld(cell + new Vector3Int(x,y,0))));
            var fires = UnityEngine.Object.FindObjectsByType<DragonFire>();
            var enemies = UnityEngine.Object.FindObjectsByType<EnemyHealth>();
            return candidates.Where(p => cycle.layouts.All(l => l.collision.cellBounds.Contains(l.collision.WorldToCell(p)) &&
                    !MapNavigation.IsSolid(l.collision,l.collision.WorldToCell(p))))
                .Where(p => fires.All(f => Vector2.Distance(p,f.transform.position)>2.2f))
                .Where(p => enemies.All(e => Vector2.Distance(p,e.transform.position)>2.4f) || SafeZone.Contains(p))
                .OrderBy(p => ((Vector2)p-desired).sqrMagnitude).First();
        }
        public static string InstallLevel1()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only");
            if (!EditorSceneManager.GetActiveScene().name.StartsWith("Level1_")) throw new InvalidOperationException("Wrong scene");
            var root = Root().transform;
            var cycle = UnityEngine.Object.FindAnyObjectByType<MapCycle>();
            var routes = cycle.enemyRoutes;
            var tutorial = routes.Single(r=>r.enemy.name.Contains("bdc4667a"));
            Undo.RecordObject(cycle,"Encounter routes");
            Undo.RecordObject(tutorial.enemy.transform,"Tutorial position");
            tutorial.enemy.transform.position = new Vector2(7.5f,-32.5f);
            tutorial.routeA = new[] { new Vector2(7.5f,-32.5f), new Vector2(8.5f,-32.5f) };
            tutorial.routeB = new[] { new Vector2(7.5f,-32.5f), new Vector2(7.5f,-31.5f) };
            Field(tutorial.enemy,"sightRange",1.8f);
            var fire = routes.Single(r=>r.enemy.name.Contains("a7751e31"));
            Field(fire.enemy,"sightRange",2.1f);
            fire.routeB = new[]{new Vector2(10.5f,-30.5f),new Vector2(10.5f,-28.5f)};
            // Keep the existing A/B fire patrol routes and the 90 / 5 second map clock.
            var g1 = Group(root,"01_ReadTheAttack","Đọc nhịp Bóng Rơm",new[]{tutorial.enemy.GetComponent<EnemyHealth>()}, SharedSafe(cycle,new Vector2(5.5f,-32.5f)));
            Group(root,"02_FireGate","Chọn vị trí bên cửa lửa",new[]{fire.enemy.GetComponent<EnemyHealth>()}, SharedSafe(cycle,new Vector2(10.5f,-32.5f)));
            var guards = new[]{routes.Single(r=>r.enemy.name.Contains("426c66d8")),routes.Single(r=>r.enemy.name.Contains("50ae28fa"))};
            Vector2[][] a={new[]{new Vector2(33.5f,-11.5f),new Vector2(35.5f,-11.5f)},new[]{new Vector2(37.5f,-13.5f),new Vector2(37.5f,-11.5f)}};
            Vector2[][] b={new[]{new Vector2(32.5f,-13.5f),new Vector2(34.5f,-13.5f)},new[]{new Vector2(37.5f,-14.5f),new Vector2(38.5f,-11.5f)}};
            for (int i=0;i<2;i++)
            {
                Undo.RecordObject(guards[i].enemy.transform,"Key guards"); guards[i].enemy.transform.position=a[i][0];
                guards[i].routeA=a[i]; guards[i].routeB=b[i];
            }
            var keyGroup=Group(root,"03_KeyGuards","Hai Bóng Rơm giữ chìa khóa",guards.Select(r=>r.enemy.GetComponent<EnemyHealth>()).ToArray(),SharedSafe(cycle,new Vector2(31.5f,-14.5f)));
            Field(UnityEngine.Object.FindAnyObjectByType<LevelKey>(),"guards",keyGroup);
            var extra=routes.Single(r=>r.enemy.name.Contains("10698ebe"));
            Group(root,"04_CrossingPatrol","Lối qua cánh đồng",new[]{extra.enemy.GetComponent<EnemyHealth>()},SharedSafe(cycle,new Vector2(16.5f,-23.5f)));
            EditorUtility.SetDirty(cycle);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "Level1 saved: four encounter groups, two key guards, original A/B clock.";
        }
        public static string InstallLevel2()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "Level2_GiengLang") throw new InvalidOperationException("Wrong scene/mode");
            var root=Root().transform;
            var adventure=UnityEngine.Object.FindAnyObjectByType<GiengLangAdventure>();
            var quiz=UnityEngine.Object.FindAnyObjectByType<PedestalQuizUI>();
            var all=UnityEngine.Object.FindObjectsByType<WaterSpiritGuard>();
            var west=all.Single(x=>x.name=="WaterSpirit_West");
            var east=all.Single(x=>x.name=="WaterSpirit_East");
            Undo.RecordObject(west.transform,"Dry encounter"); west.transform.position=new Vector2(18.5f,-16.5f);
            Undo.RecordObject(east.transform,"River encounter"); east.transform.position=new Vector2(22.5f,-18.5f);
            Field(west,"patrolRadius",1f); Field(east,"patrolRadius",.7f);
            var pair=new WaterSpiritGuard[2];
            var positions=new[]{new Vector2(29.5f,-24.5f),new Vector2(34.5f,-24.5f)};
            for(int i=0;i<2;i++)
            {
                string id=i==0?"WaterSpirit_CrossfireLeft":"WaterSpirit_CrossfireRight";
                pair[i]=UnityEngine.Object.FindObjectsByType<WaterSpiritGuard>().FirstOrDefault(x=>x.name==id);
                if(!pair[i]) { pair[i]=UnityEngine.Object.Instantiate(west,west.transform.parent); pair[i].name=id; Undo.RegisterCreatedObjectUndo(pair[i].gameObject,"Crossfire encounter"); }
                Undo.RecordObject(pair[i].transform,"Crossfire position"); pair[i].transform.position=positions[i];
                Field(pair[i],"patrolRadius",.8f); Field(pair[i],"initialAttackDelay",i==0?0f:.9f);
            }
            Physics2D.SyncTransforms();
            foreach(var spirit in new[]{west,east,pair[0],pair[1]})
                if(Physics2D.OverlapCircleAll(spirit.transform.position,.3f).Any(c=>!c.isTrigger && !c.GetComponentInParent<EnemyHealth>()))
                    throw new InvalidOperationException("Spirit overlaps wall: "+spirit.name);
            Group(root,"01_DryGround","Ma Nước trên nền khô",new[]{west.GetComponent<EnemyHealth>()},new Vector2(16.5f,-17.5f));
            Group(root,"02_ShallowWater","Nước nông và đường đạn",new[]{east.GetComponent<EnemyHealth>()},new Vector2(18.5f,-19.5f));
            Group(root,"03_Crossfire","Hai hướng bắn lệch nhịp",pair.Select(x=>x.GetComponent<EnemyHealth>()).ToArray(),new Vector2(26.5f,-24.5f));
            var clueGo=Child("WellInscription",root); clueGo.transform.position=new Vector2(26.5f,-24.5f);
            var clues=Add<WellClues>(clueGo); Field(clues,"quiz",quiz);
            var checkpoint=new SerializedObject(adventure).FindProperty("checkpointLight").objectReferenceValue as SpriteRenderer;
            var lamps=new SpriteRenderer[3];
            for(int i=0;i<3;i++)
            {
                var lamp=Child("ClueLamp_"+i,clueGo.transform);
                lamp.transform.localPosition=new Vector3((i-1)*.75f,1.1f,0);
                lamps[i]=Add<SpriteRenderer>(lamp); lamps[i].sprite=checkpoint.sprite; lamps[i].sortingOrder=120;
                lamp.transform.localScale=Vector3.one*(.65f/checkpoint.sprite.bounds.size.y);
            }
            Field(clues,"lamps",lamps.Cast<UnityEngine.Object>().ToArray());
            var marker=Add<TMPro.TextMeshPro>(Child("InscriptionLabel",clueGo.transform));
            marker.transform.localPosition=Vector3.zero; marker.text="BIA CỔ\nE · Đọc bia / Xem đèn";
            marker.font=quiz.questionText.font; marker.fontSize=2.1f; marker.alignment=TMPro.TextAlignmentOptions.Center; marker.color=new Color(1,.9f,.6f);
            marker.rectTransform.sizeDelta=new Vector2(4f,1f); marker.GetComponent<MeshRenderer>().sortingOrder=125;
            foreach(var pedestal in UnityEngine.Object.FindObjectsByType<StonePedestal>())
            {
                Undo.RecordObject(pedestal,"Environmental riddle");
                pedestal.wrongScorePenalty=0;
                switch(pedestal.pedestalIndex)
                {
                    case 1:
                        pedestal.questionText="Hình khắc trên bệ: NƯỚC → [ ? ] → TRỐNG. Biểu tượng nào bị mờ? Đối chiếu bia cạnh giếng.";
                        pedestal.optionA="A. Trống"; pedestal.optionB="B. Sen"; pedestal.optionC="C. Nước"; pedestal.correctOptionIndex=1; break;
                    case 2:
                        pedestal.questionText="Ba đèn cạnh bia sáng theo thứ tự nào? Quan sát hết một lượt rồi chọn.";
                        pedestal.optionA="A. Trái → Giữa → Phải"; pedestal.optionB="B. Phải → Trái → Giữa"; pedestal.optionC="C. Giữa → Phải → Trái"; pedestal.correctOptionIndex=2; break;
                    case 3:
                        pedestal.questionText="Áp thứ tự sáng của đèn vào vị trí các biểu tượng trên bia (trái, giữa, phải). Chuỗi biểu tượng nhận được là gì?";
                        pedestal.optionA="A. Sen → Trống → Nước"; pedestal.optionB="B. Nước → Sen → Trống"; pedestal.optionC="C. Trống → Nước → Sen"; pedestal.correctOptionIndex=0; break;
                }
                EditorUtility.SetDirty(pedestal);
            }
            var boss=UnityEngine.Object.FindAnyObjectByType<DinhLangEncounter>();
            var weakPoint=(Transform)new SerializedObject(boss).FindProperty("weakPoint").objectReferenceValue;
            var core=Add<BossWeakPoint>(weakPoint.gameObject); Field(core,"encounter",boss);
            // RequireComponent creates a collider, so configure that one instead of stacking hitboxes.
            var shape=weakPoint.GetComponent<Collider2D>();
            if(shape is BoxCollider2D box) box.size=Vector2.one*.65f;
            else if(shape is CircleCollider2D circle) circle.radius=.35f;
            shape.isTrigger=true;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "Level2 saved: dry / shallow water / staggered crossfire, replayable clues, three riddles, staff core collider.";
        }
    }
}
