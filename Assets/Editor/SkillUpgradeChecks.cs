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
        private static void Set(object target,string name,object value) => target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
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
                for(int i=0;i<4;i++)
                {
                    await Wait(.85f); Place(player,new Vector2(-10,-20)); player.TakeDamage(1000);
                    await Wait(.8f);
                    Check("retry "+(i+1)+" returns full HP",player.CurrentHealth==100 && Level1Manager.Instance.State==LevelState.Playing);
                }
                Check("unlimited retries beyond old three-life limit",Level1Manager.Instance.RetryCount==before+4);
                Check("completed group survives four deaths",tutorial.State==EncounterState.Completed && tutorial.Members[0].IsDead);
                movement.ClearMotion();
                var manager=Level1Manager.Instance;
                Check("completed key survives retries",manager.HasKey);
                Check("key opens existing gate",manager.OpenGate() && manager.GateOpen);
                var fragment=UnityEngine.Object.FindAnyObjectByType<DrumFragment>();
                Place(player,fragment.transform.position); await Wait(.15f);
                Check("fragment trigger wins and pauses with memory",manager.FragmentCollected && manager.State==LevelState.Won && Time.timeScale==0);
                Check("victory keeps path to well in build settings",Application.CanStreamedLevelBeLoaded("Assets/Scenes/Level2_GiengLang.unity"));
            }
            catch(Exception e) { results.Add("FAIL exception "+e); }
            finally { Finish("level1"); }
        }
        [MenuItem("SacredDrum/Skill Upgrade/Check Well and Boss (Play Mode)")]
        public static async void Level2()
        {
            if(!EditorApplication.isPlaying||Running) return;
            Running=true; results.Clear();
            EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
            try
            {
                var quiz=UnityEngine.Object.FindAnyObjectByType<PedestalQuizUI>();
                var clues=UnityEngine.Object.FindAnyObjectByType<WellClues>();
                var player=UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                var stats=player.GetComponent<PlayerHealthAndScore>();
                var adventure=UnityEngine.Object.FindAnyObjectByType<GiengLangAdventure>();
                var pedestals=UnityEngine.Object.FindObjectsByType<StonePedestal>().OrderBy(x=>x.pedestalIndex).ToArray();
                var groups=UnityEngine.Object.FindObjectsByType<EncounterGroup>();
                foreach(var ai in UnityEngine.Object.FindObjectsByType<WaterSpiritGuard>()) { ai.enabled=false; ai.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero; }
                Check("saved three skill encounters including crossfire pair",groups.Length==3 && groups.Single(g=>g.name.StartsWith("03_")).Members.Length==2);
                Check("HP unchanged",stats.maxHP==100);
                quiz.OpenQuiz(pedestals[2]);
                var pausedAt=Time.time; int hp=stats.currentHP;
                stats.TakeDamage(18); await Wait(.25f);
                Check("quiz freezes time, control, damage",quiz.IsOpen && Time.timeScale==0 && Time.time==pausedAt && !player.CanControl && stats.currentHP==hp);
                quiz.buttonB.onClick.Invoke();
                Check("wrong answer ends attempt without HP loss",!quiz.IsOpen && pedestals[2].NeedsReview && stats.currentHP==hp);
                await Wait(.04f); quiz.OpenQuiz(pedestals[2]);
                Check("retry opens clue review instead of instant guessing",quiz.IsOpen && quiz.titleText.text.Contains("An Mộc"));
                quiz.buttonA.onClick.Invoke(); quiz.buttonB.onClick.Invoke();
                var seen=new List<int>(); float end=Time.realtimeSinceStartup+12f;
                while(clues.IsReplaying && Time.realtimeSinceStartup<end)
                {
                    int pos=clues.LitPosition;
                    if(pos>=0 && (seen.Count==0 || seen[seen.Count-1]!=pos)) seen.Add(pos);
                    await Wait(.02f);
                }
                results.Add("INFO observed lamp positions: "+string.Join(",",seen));
                Check("clue lamps replay while world paused in middle/right/left order",seen.SequenceEqual(new[]{1,2,0}) && Time.timeScale==0);
                quiz.CloseQuiz(); await Wait(.04f);
                Check("review releases retry lock and time",!pedestals[2].NeedsReview && Time.timeScale==1 && player.CanControl);
                // Solve in a non-linear order, through the actual A/B/C buttons.
                foreach(int index in new[]{2,0,1})
                {
                    quiz.OpenQuiz(pedestals[index]);
                    new[]{quiz.buttonA,quiz.buttonB,quiz.buttonC}[pedestals[index].correctOptionIndex].onClick.Invoke();
                    await Wait(.05f);
                }
                Check("three pedestals solve in arbitrary order",pedestals.All(x=>x.IsSolved));
                var puzzle=UnityEngine.Object.FindAnyObjectByType<GiengLangPuzzleUnlock>();
                float drainDeadline=Time.realtimeSinceStartup+15;
                while(!puzzle.IsUnlocked && Time.realtimeSinceStartup<drainDeadline) await Wait(.05f);
                await Wait(.1f);
                Check("all answers drain river and unlock fragment",puzzle.IsUnlocked && Prop<Transform>(adventure,"Fragment").gameObject.activeSelf);
                Call(adventure,"CollectFragment");
                Check("fragment opens paused village memory",Prop<bool>(adventure,"HasFragment") && quiz.IsOpen && Time.timeScale==0 && quiz.titleText.text.Contains("ký ức"));
                quiz.CloseQuiz(); await Wait(.05f);
                var active=groups.Single(g=>g.name.StartsWith("03_"));
                active.Members[0].TakeDamage(99,Vector2.right); await Wait(.1f);
                stats.TakeDamage(999); await Wait(.8f);
                Check("well death retries group and preserves puzzle/fragment",stats.currentHP==100 && active.Members.All(x=>!x.IsDead) && pedestals.All(x=>x.IsSolved) && Prop<bool>(adventure,"HasFragment"));
                var boss=UnityEngine.Object.FindAnyObjectByType<DinhLangEncounter>();
                DrumFragments.Record(DrumFragmentId.CanhDong);
                Call(boss,"EnterCourtyard");
                foreach(var guard in (EnemyHealth[])Get(boss,"guards")) if(guard) guard.TakeDamage(99,Vector2.right);
                await Wait(.1f); Call(boss,"StartEncounter");
                stats.RestoreHealth(1000); Place(player,new Vector2(90,-13));
                string[][] expected={new[]{"Slam","Wave","Slam"},new[]{"Wave","Slam","Wave"},new[]{"Slam","Wave","Slam"}};
                for(int round=0;round<3;round++)
                {
                    Call(boss,"Advance");
                    for(int slot=0;slot<3;slot++)
                    {
                        Check("boss round "+(round+1)+" attack "+(slot+1)+" pattern",Get(boss,"attack").ToString()==expected[round][slot]);
                        Call(boss,"ReleaseAttack");
                        if(expected[round][slot]=="Wave")
                        {
                            Call(boss,"UpdateWave",100f);
                            if(round==2 && slot==1)
                            {
                                Call(boss,"Advance");
                                Check("second final-round wave has separate full telegraph",Get(boss,"phase").ToString()=="Windup" && (bool)Get(boss,"secondWave") && (float)Get(boss,"remaining")==1.05f && (int)Get(boss,"attacks")==2);
                                Call(boss,"ReleaseAttack"); Call(boss,"UpdateWave",100f);
                            }
                        }
                        Call(boss,"Advance");
                    }
                    Check("core opens only after three slots for 4.8 seconds",Prop<bool>(boss,"IsWeakPointExposed") && (float)Get(boss,"remaining")==4.8f);
                    var core=UnityEngine.Object.FindAnyObjectByType<BossWeakPoint>();
                    var combat=player.GetComponent<PlayerCombat>();
                    Place(player,(Vector2)core.transform.position+Vector2.up*.9f);
                    combat.ResetAttack();
                    int before=Prop<int>(boss,"BossHealthRemaining");
                    Check("normal staff accepts hit",combat.TryAttack());
                    Check("normal staff cooldown blocks second input",!combat.TryAttack());
                    await Wait(.5f);
                    Check("core loses exactly one hit from normal staff overlap",Prop<int>(boss,"BossHealthRemaining")==before-1);
                    // Staff hit starts the next round; return to Intro so the next loop advances once.
                    if(round<2) { var phase=Get(boss,"phase"); Set(boss,"phase",Enum.Parse(phase.GetType(),"Intro")); Set(boss,"attacks",0); }
                }
                await Wait(3f);
                Check("three normal staff hits defeat boss",Prop<bool>(boss,"IsDefeated"));
                // Verify retry ownership separately after returning the encounter to its checkpoint.
                Call(boss,"ResetAtCheckpoint"); Call(boss,"StartEncounter");
                stats.RestoreHealth(); stats.TakeDamage(999); await Wait(.1f);
                Check("boss death preserves courtyard clear and well progress",Prop<bool>(boss,"GuardsCanAttack") && !Prop<bool>(boss,"HasCourtyardGuards") && stats.currentHP==100 && pedestals.All(x=>x.IsSolved) && Prop<bool>(adventure,"HasFragment"));
            }
            catch(Exception e) { results.Add("FAIL exception "+e); }
            finally { Finish("level2"); }
        }
    }
}
