using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using SacredDrum.Gameplay;

namespace SacredDrum.EditorTools
{
    // Integration probes mutate Play Mode only. Stop Play Mode to restore the saved campaign.
    public static class SkillUpgradeChecks
    {
        private static readonly List<string> results = new();
        public static bool Running { get; private set; }
        private static void Check(string name, bool pass) => results.Add((pass ? "PASS " : "FAIL ") + name);
        private static object Get(object target,string name) => target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
        private static T Prop<T>(object target,string name) => (T)target.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(target);
        private static object Call(object target,string name,params object[] args) => target.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,args);
        private static async Task Wait(float seconds)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(Time.realtimeSinceStartup<until) { if(!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode stopped"); await Task.Delay(10); }
        }
        private static void Place(Component c,Vector2 p)
        {
            c.transform.position=p;
            if(c.TryGetComponent<Rigidbody2D>(out var body)) { body.position=p; body.linearVelocity=Vector2.zero; }
            Physics2D.SyncTransforms();
        }
        private static void Finish(string stage)
        {
            Running=false;
            var report=string.Join("\n",results);
            System.IO.File.WriteAllText("/tmp/sacreddrum-upgrade-"+stage+".txt",report);
            Debug.Log("Skill upgrade "+stage+"\n"+report);
        }
        [MenuItem("SacredDrum/Skill Upgrade/Check Level 1 (Play Mode)")]
        public static async void Level1()
        {
            if(!EditorApplication.isPlaying||Running) return;
            Running=true; results.Clear();
            EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
            try
            {
                var player=UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
                var movement=player.GetComponent<PlayerController>();
                var cycle=UnityEngine.Object.FindAnyObjectByType<MapCycle>();
                var groups=UnityEngine.Object.FindObjectsByType<EncounterGroup>();
                var key=UnityEngine.Object.FindAnyObjectByType<LevelKey>();
                var tutorial=groups.Single(g=>g.name.StartsWith("01_"));
                var patrol=tutorial.Members[0].GetComponent<ScarecrowPatrol>();
                Check("saved scene has 4 groups and 2 north-path scarecrows",groups.Length==4 && groups.Single(g=>g.name.StartsWith("03_")).Members.Length==2);
                Check("100 HP and unchanged A/B period",player.MaxHealth==100 && cycle.period==90 && cycle.warningSeconds==5);
                Check("key is carried by the living keykeeper",!key.CanCollect);
                cycle.enabled=false;
                foreach(var ai in UnityEngine.Object.FindObjectsByType<ScarecrowPatrol>()) { ai.enabled=false; ai.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero; }
                Place(player,new Vector2(-10,-10.9f)); Place(patrol,new Vector2(-10,-10));
                patrol.enabled=true;
                float deadline=Time.realtimeSinceStartup+2;
                while(!patrol.IsCommitted && Time.realtimeSinceStartup<deadline) await Wait(.01f);
                Check("AI telegraphs before damage",patrol.IsCommitted && player.CurrentHealth==100);
                int hp=player.CurrentHealth;
                tutorial.Members[0].TakeDamage(15,Vector2.up);
                await Wait(.05f);
                Check("staff damage does not cancel committed attack",patrol.IsCommitted && tutorial.Members[0].CurrentHealth==60);
                await Wait(.36f);
                Check("committed attack still hits and exposes recovery",player.CurrentHealth==hp-14 && patrol.IsRecovering);
                patrol.enabled=false;
                tutorial.ResetAttempt();
                Check("failed encounter restores health and collider",tutorial.State==EncounterState.NotStarted && tutorial.Members[0].CurrentHealth==75 && tutorial.Members[0].GetComponent<Collider2D>().enabled);
                Place(player,new Vector2(-10,-20));
                tutorial.Members[0].TakeDamage(99,Vector2.right);
                await Wait(.1f);
                Check("clear persists and hit-stop releases",tutorial.State==EncounterState.Completed && Time.timeScale==1);
                var guardGroup=groups.Single(g=>g.name.StartsWith("03_"));
                guardGroup.Members[0].TakeDamage(99,Vector2.right); await Wait(.1f);
                Check("one guard death does not drop the key",!key.CanCollect);
                EncounterGroup.RetryFailed();
                Check("only unfinished group resets",!guardGroup.Members[0].IsDead && tutorial.Members[0].IsDead && tutorial.State==EncounterState.Completed);
                foreach(var member in guardGroup.Members) { member.TakeDamage(99,Vector2.right); await Wait(.1f); }
                Check("clearing the north-path scarecrows does not drop the key",!key.CanCollect);
                UnityEngine.Object.FindAnyObjectByType<AshRatKeykeeper>().GetComponent<EnemyHealth>().TakeDamage(1000,Vector2.zero);
                await Wait(.1f);
                Check("key drops when the keykeeper dies",key.CanCollect);
                Place(player,key.transform.position); await Wait(.15f);
                Check("real key trigger picks up after boss defeat",Level1Manager.Instance.HasKey && !key.gameObject.activeSelf);
                int before=Level1Manager.Instance.RetryCount;
                int livesBefore=SoulLives.Lives;
                for(int i=0;i<2;i++)
                {
                    await Wait(.85f); Place(player,new Vector2(-10,-20)); player.TakeDamage(1000);
                    await Wait(.8f);
                    Check("retry "+(i+1)+" returns full HP",player.CurrentHealth==100 && Level1Manager.Instance.State==LevelState.Playing);
                }
                Check("one life per retry",Level1Manager.Instance.RetryCount==before+2 && SoulLives.Lives==livesBefore-2);
                Check("completed group survives retries",tutorial.State==EncounterState.Completed && tutorial.Members[0].IsDead);
                movement.ClearMotion();
                var manager=Level1Manager.Instance;
                Check("completed key survives retries",manager.HasKey);
                Check("key opens existing gate",manager.OpenGate() && manager.GateOpen);
                var fragment=UnityEngine.Object.FindAnyObjectByType<DrumFragment>();
                Place(player,fragment.transform.position); await Wait(.15f);
                Check("fragment trigger wins and pauses with memory",manager.FragmentCollected && manager.State==LevelState.Won && Time.timeScale==0);
                Check("victory keeps path to well in build settings",Application.CanStreamedLevelBeLoaded("Assets/_SacredDrum/03_Levels/Level02_GiengLang/Scenes/Level2_GiengLang.unity"));
            }
            catch(Exception e) { results.Add("FAIL exception "+e); }
            finally { Finish("level1"); }
        }
        [MenuItem("SacredDrum/Skill Upgrade/Check Well and Boss (Play Mode)")]
        public static async void Level2()
        {
            if (!EditorApplication.isPlaying || Running) return;
            Running = true;
            results.Clear();
            try
            {
                var boss = UnityEngine.Object.FindAnyObjectByType<DrumGuardianBoss>(FindObjectsInactive.Include);
                var registry = VillageSealRegistry.Instance;
                var pedestals = UnityEngine.Object.FindObjectsByType<StonePedestal>();
                var health = boss.GetComponent<EnemyHealth>();
                Check("well starts shielded", boss.IsShielded && health.TakeStaffDamage(50, Vector2.up) == 0);
                Check("three seal pedestals", pedestals.Length == 3 &&
                    pedestals.Select(p => p.requiredSeal).Distinct().Count() == 3);
                foreach (var pedestal in pedestals)
                {
                    Check("seal required", pedestal.requiredSeal != WellSealId.None);
                    registry.GrantSeal(pedestal.requiredSeal);
                    Call(pedestal, "CompletePedestal", registry);
                    Check("seal placed", registry.IsPlaced(pedestal.requiredSeal) && pedestal.IsSolved);
                }
                float deadline = Time.realtimeSinceStartup + 15;
                while (boss.IsShielded && Time.realtimeSinceStartup < deadline) await Wait(.1f);
                Check("crab exposed after river drains", !boss.IsShielded && health.MaxHealth == 620);
                Check("crab armor", health.TakeStaffDamage(50, Vector2.up) == 43);
            }
            catch (Exception e) { results.Add("FAIL exception " + e); }
            finally { Finish("level2"); }
        }

        [MenuItem("SacredDrum/Skill Upgrade/Check Altar Guardian (Play Mode)")]
        public static async void Level3()
        {
            if (!EditorApplication.isPlaying || Running) return;
            Running = true;
            results.Clear();
            try
            {
                var boss = UnityEngine.Object.FindAnyObjectByType<DinhLangEncounter>();
                var core = UnityEngine.Object.FindAnyObjectByType<BossWeakPoint>();
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                Check("guardian present", core && core.GetComponentInParent<BronzeWarlord>());
                player.GetComponent<PlayerHealthAndScore>().RestoreHealth(30);
                Place(player, ((Transform)Get(boss, "encounterEntrance")).position);
                Call(boss, "StartEncounter");
                Check("guarded hit blocked", core.Strike(50) == 0 && Prop<int>(boss, "BossHealthRemaining") == 750);
                float deadline = Time.realtimeSinceStartup + 23;
                while (!core.Exposed && Time.realtimeSinceStartup < deadline) await Wait(.05f);
                Check("opens after attack cycle", core.Exposed && (float)Get(boss, "remaining") <= 4.8f);
                float dealt = core.Strike(50);
                Check("armor and HUD agree", dealt >= 42 && dealt <= 43.2f &&
                    Prop<int>(boss, "BossHealthRemaining") == Mathf.CeilToInt(750 - dealt));
            }
            catch (Exception e) { results.Add("FAIL exception " + e); }
            finally { Finish("level3"); }
        }
    }
}
