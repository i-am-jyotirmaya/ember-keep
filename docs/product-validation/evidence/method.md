# Checkpoint 1 evidence guide

The two `simulated-*.csv` files contain synthetic play only. The emulator measurements and JPEGs document one operator-driven QA run with pauses between commands. Do not ingest any of this folder as player analytics.

## Combat experiment

In a disposable Play Mode session, use the working version with `CampaignSweep.cs` and `Challenges.cs` present. Start SampleScene and wait for the opening to finish. The original audit ran `EmberGame.CheckCombat` on a disposable book, wallet, sky and campaign slot before disabling the component to exclude live input. The experiment below requires initialized rigs and a disabled `EmberGame`. Run only in a test project/profile. No run needs a real shop or ad connection.

Save the fenced C# in a temporary file outside Assets. Run `unity command script eval --caller plugin --skill unity-pipeline --file /absolute/path/to/probe.cs` from the project. This diagnostic uses internal methods through reflection in the editor only. It resets lens aspect on exit. End the disposable Play Mode session after testing. The output path below replaces the temporary path used during the audit. Use a fresh output filename when retaining a previous run.

- Fixed 1600×900 logical viewport. Each of eight policies faces all eight initial missions on twelve seeds. New `Siege` and `Pilot` each time. No wallet shared between fights. `Falling` is the win transition, `Defeat` is loss, an active fight at 90 seconds would be a timeout. No timeouts occurred. Combat seconds exclude Arrival. Dry time counts 10 ms steps with zero eggs.
- `Pilot.Decide` leads observed motion, seeks ammo, can pick up roasts, reads hazards and uses special challenge logic. Pointing errors are uniformly sampled integer offsets per axis in reference units. The pilot sees exact simulated positions. No screen input, story, progression or rendering performance is modeled.
- Beginner uses 320 ms decisions, ±80 error, direct body aim outside Bells and no guard. Its paired variant retains the pilot's guard. Average uses 200 ms and ±48, skilled 100 ms and ±15. Aggressive uses 120 ms and ±30 with guard suppressed. Defensive uses 140 ms and ±30 and withholds shots while the guard cools. Shield-only keeps just guard from the 100 ms pilot. Stand-shoot keeps aim and fires when ready, without moving, catching or guarding.
- Full map sweep is separate. Call `EmberGame.CampaignSweep("EK_AuditC1",1,42)` in disposable Play Mode and wait for the final Book IX row. The method writes under Temp. Pass 42 selects 100 ms decisions and ±15 error. Stage 0 means escort. Later missions benefit from crafted gear. That run used the Editor's current view, without a fixed-aspect override.

```csharp
using System;
using System.Reflection;
using UnityEngine;
using Emberkeep;
var ek=UnityEngine.Object.FindAnyObjectByType<EmberGame>();
const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
Type T(string x)=>typeof(EmberGame).Assembly.GetType("Emberkeep."+x,true);
object Get(object o,string k){var t=o as Type??o.GetType();var field=t.GetField(k,flags);return field!=null?field.GetValue(o):t.GetProperty(k,flags).GetValue(o);}
void Set(object o,string k,object v)=>o.GetType().GetField(k,flags).SetValue(o,v);
object New(string k, params object[] p)=>Activator.CreateInstance(T(k),flags,null,p,null);
object Do(object o,string k,params object[] p)=>(o as Type??o.GetType()).GetMethod(k,flags).Invoke(o,p);

if(!Application.isPlaying || ek==null || ek.enabled) return "Only run in a disposable Play Mode session with EmberGame disabled after initialization";
var scene=ek.scene;
try{
    scene.lens.aspect=16f/9;scene.Resize();
    var original=New("ProgressBook",false);
    var zero=New("SkyProgress",original,null);
    var dummy=Do(ek,"EncounterGame",0,Get(zero,"Wallet"),null);
    var hit=Get(dummy,"resolveEgg");
    var cast=Get(dummy,"PrepareCast");
    var schedule=(Array)Get(T("SkyRoute"),"All");
    int[] cadence={32,20,10,12,14,10,32,10};
    int[] error={80,48,15,30,30,0,80,15};
    var policy=new[]{"beginner","average","skilled","aggressive","defensive","shieldOnly","beginnerGuard","standShoot"};
    var csv=new System.Text.StringBuilder("policy,mission,seed,outcome,seconds,health,shots,accuracy,returns,pickups,dry,remaining\n");
    for(int i=0;i<8;i++)
    for(int stage=0;stage<8;stage++)
    for(int run=0;run<12;run++){
        int seed=9041+stage*71+run*19331;
        var noise=new System.Random(seed);
        var m=schedule.GetValue(stage);
        var g=New("Siege",hit,seed,null,stage,null,m);
        Set(g,"PrepareCast",cast);
        var pilot=New("Pilot");
        Do(scene,"Show",g);
        float dry=0;
        bool Live()=>Get(g,"Phase").ToString() is "Arrival" or "Fight";
        while(Live() && (float)Get(g,"Elapsed")<90){
            int n=cadence[i];
            var input=Do(pilot,"Decide",g,n*.01f);
            if(i==7){
                var aimPoint=Get(input,"aimPoint");
                input=New("Orders");Set(input,"aimPoint",aimPoint);Set(input,"firing", (bool)Get(g,"Ready"));
            }
            if(i==5){
                bool ward=(bool)Get(input,"guard");
                input=New("Orders");Set(input,"guard",ward);
            }
            if(i==0 || i==3) Set(input,"guard",false);
            if(i==4 && (float)Get(g,"Cooldown")>0)Set(input,"firing",false);
            if((bool)Get(input,"firing") && Get(input,"aimPoint") is Vector2 aim){
                if((i==0 || i==6) && !(bool)Get(g,"Bells")) aim=(Vector2)Get(g,"Belly");
                aim.x=Mathf.Clamp01(aim.x+noise.Next(-error[i],error[i]+1)/(float)Get(g,"Width"));
                aim.y=Mathf.Clamp(aim.y+noise.Next(-error[i],error[i]+1),0,689);
                Set(input,"aimPoint",aim);
            }
            Do(scene,"Aim",g,input);
            for(int t=0;t<n && Live();t++){
                if((int)Get(g,"Eggs")==0) dry+=.01f;
                Do(g,"Step",.01f,input);
                if(t==0) {Set(input,"firing",false); Set(input,"guard",false);Set(input,"pickup",false);}
            }
            Do(scene,"Show",g);
        }
        csv.AppendLine(FormattableString.Invariant($"{policy[i]},{stage+1},{seed},{Get(g,"Phase")},{Get(g,"Elapsed"):F2},{Get(g,"Health")},{Get(g,"ShotsFired")},{Get(g,"RoundAccuracy")},{Get(g,"Returns")},{Get(g,"Pickups")},{dry:F2},{Get(g,"Enemy")}"));
        if(run%2==1)await System.Threading.Tasks.Task.Yield();
    }
    System.IO.File.WriteAllText("Temp/Checkpoint1-replay.csv",csv.ToString());
    return $"Completed {scene.lens.aspect} / {scene.Width} {csv.Length}";
}finally{scene.lens.ResetAspect();scene.Resize();}
```

## Device record

The startup CSV has two different time origins. Each timestamp is from the guest clock just before requesting a screenshot. It is neither the first rendered frame nor a stopwatch for a human session. The first run with the OS fullscreen overlay is excluded. Frame buckets are the game SurfaceView's nonzero present-to-present histogram bins. They exclude other system layers. The JPEGs are reduced-size previews of captured emulator frames. No screenshots were generated as concept art.
