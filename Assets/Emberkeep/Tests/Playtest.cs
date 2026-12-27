#if EMBERKEEP_CHECK || UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Emberkeep
{
    internal sealed class Pilot
    {
        Raider tracked;
        int lastBell=-1;
        Vector2 previousBell;
        Vector2 previous,velocity;

        public Orders Decide(Siege g,float dt)
        {
            // Lead observable motion, discounting the brief vertical dip
            // after a strike. Start a fresh estimate when the target falls.
            var dragon=g.Lead;
            if(g.Linked && g.Shielded(dragon) && !g.Shielded(g.Dragons[1])) dragon=g.Dragons[1];
            var target=Vector2.Lerp(dragon.Face,dragon.Belly,.43f);
            if(tracked!=dragon)
            {
                tracked=dragon;
                previous=target;
                velocity=Vector2.zero;
            }
            velocity=Vector2.Lerp(velocity,(target-previous)/dt,.34f);
            previous=target;
            float travel=g.FlightTime(target);
            var delta=velocity*(.81f*travel);
            delta.x=Mathf.Clamp(delta.x,-.14f,.14f);
            delta.y=Mathf.Clamp(delta.y,-75,75)*(dragon.Flinch>0?.25f:1);
            var input=new Orders{aimPoint=target+delta,firing=g.Ready};
            if(g.Hidden(dragon)) input.firing=false;
            bool locked=g.Shielded(dragon) && g.Loaded==Element.Plain;
            if(locked) input.firing=false;
            if(g.Bells && g.Rung<g.Mission.BellGoal)
            {
                var bell=g.BellAt(g.GoldBell);
                if(lastBell==g.GoldBell)
                {
                    var drift=(bell-previousBell)/dt;
                    input.aimPoint=bell+drift*(.8f*g.FlightTime(bell));
                }
                else input.firing=false;
                lastBell=g.GoldBell;
                previousBell=bell;
            }
            if(g.Escorting) input.firing &= dragon.Charge>0;
            if(!g.Escorting && (g.Eggs<=1 || locked && !g.EggsFull) && g.HensLeft>0)
            {
                float nearest=float.PositiveInfinity;
                foreach(var bird in g.Flock)
                {
                    float distance=Mathf.Abs(bird.x-g.Player);
                    if(!bird.Live || distance>=nearest || locked && g.Eggs>1 && bird.element==Element.Plain) continue;
                    nearest=distance;
                    input.destination=bird.x;
                    input.firing=false;
                    input.pickup=g.Nearby==bird;
                }
            }
            if(g.Nearby is Chicken pickup && !pickup.Live && g.Health<g.FullLife)
            {
                input.pickup=true;
                input.firing=false;
            }
            // Prioritize the soonest danger, even when a later volley was
            // launched by the same dragon. Move out of the whole impact area.
            float danger=float.PositiveInfinity;
            foreach(var p in g.Shots)
            {
                if(p.spell!=Spell.Fire || g.Guard>0) continue;
                bool wave=p.GroundHazard;
                float lane=wave?p.position.x+g.Scroll:p.target;
                float range=(p.Radius+9)*g.Size/g.Width;
                float remaining=wave?0:(1-p.progress)*p.duration;
                if(g.Escorting && Mathf.Abs(g.Player-lane)>range*.8f)
                {
                    input.destination=lane;
                    input.firing=false;
                }
                if(remaining>=danger || Mathf.Abs(g.Player-lane)>range) continue;
                danger=remaining;
                if(g.Cooldown<=remaining)
                {
                    input.destination=null;
                    input.guard=wave || p.progress>=.80f;
                }
                else
                {
                    float step=Mathf.Max(.18f,range+.043f);
                    float side=g.Player<lane?-1:1;
                    if(lane+side*step<.04f || lane+side*step>.96f) side=-side;
                    input.destination=lane+side*step;
                    input.firing=false;
                }
            }
            return input;
        }
    }

    internal sealed partial class SkyProgress
    {
        internal static void CheckStarProgress()
        {
            var book=new ProgressBook(false);
            var profile=new SkyProgress(book);
            void Win(int chapter,StarGoal bonus,StarGoal expected,int stars)
            {
                profile.CompleteChapter(chapter,StarGoal.Win|bonus);
                var saved=JsonUtility.ToJson(profile.data);
                profile=new SkyProgress(book);
                JsonUtility.FromJsonOverwrite(saved,profile.data);
                if(profile.Goals(chapter)!=expected || profile.Stars(chapter)!=stars)
                    throw new System.InvalidOperationException($"Chapter {chapter+1} lost or duplicated star progress");
            }
            foreach(var first in new[]{StarGoal.Accuracy,StarGoal.Hearts})
            {
                int chapter=profile.Cleared;
                var second=first==StarGoal.Accuracy?StarGoal.Hearts:StarGoal.Accuracy;
                Win(chapter,first,StarGoal.Win|first,2);
                Win(chapter,first,StarGoal.Win|first,2);
                Win(chapter,StarGoal.None,StarGoal.Win|first,2);
                Win(chapter,second,StarGoal.All,3);
                Win(chapter,StarGoal.None,StarGoal.All,3);
            }
        }
    }

    public sealed partial class EmberGame
    {
        // Run in Play Mode. Use the real camera, carriage, towers and combat
        // simulation without granting ammo, health or invulnerability.
        internal void CheckCombat()
        {
            void Check(bool pass,string message)
            {
                if(!pass) throw new System.InvalidOperationException(message);
            }
            void Frames(int count,float axis=0,bool hold=false)
            {
                var input=new Orders{axis=axis,firing=hold,aimPoint=new Vector2(.77f,280)};
                for(int i=0;i<count;i++) Advance(1/60f,input);
            }
            Check(DisplayOptions.Recommend(true,2900,8,0,45,2000000)==Detail.Low &&
                DisplayOptions.Recommend(true,5800,6,0,45,2200000)==Detail.Balanced &&
                DisplayOptions.Recommend(true,7800,8,0,50,2300000)==Detail.High &&
                DisplayOptions.Recommend(false,16000,8,8000,50,4000000)==Detail.High,
                "Unexpected first-run graphics tier");
            CampaignSave.Check();
            SkyProgress.CheckStarProgress();
            SkyProgress.CheckEngagement();
            SkyProgress.CheckMonetization();
            var calendar=ScriptableObject.CreateInstance<FestivalCalendar>();
            try
            {
                calendar.events=new FestivalCalendar.Window[]
                {
                    new() { theme=Occasion.Off,startMonth=12,startDay=26,endMonth=12,endDay=26 },
                    new() { theme=Occasion.Christmas,startMonth=12,startDay=20,endMonth=1,endDay=2 },
                    new() { theme=Occasion.Spring,startMonth=3,startDay=20,endMonth=4,endDay=12 },
                    new() { theme=Occasion.Halloween,startMonth=10,startDay=20,endMonth=10,endDay=31 }
                };
                Occasion On(int month,int day) => calendar.OnDate(new System.DateTime(2028,month,day));
                Check(On(12,19)==Occasion.Off && On(12,20)==Occasion.Christmas &&
                    On(1,2)==Occasion.Christmas && On(1,3)==Occasion.Off,"New Year event boundary");
                Check(On(12,26)==Occasion.Off && On(12,27)==Occasion.Christmas,"Single-day event override");
                Check(On(3,20)==Occasion.Spring && On(4,12)==Occasion.Spring &&
                    On(4,13)==Occasion.Off,"Spring event boundary");
                Check(On(10,19)==Occasion.Off && On(10,20)==Occasion.Halloween &&
                    On(10,31)==Occasion.Halloween && On(11,1)==Occasion.Off,"Halloween event boundary");
                calendar.mode=Occasion.Off;
                Check(On(12,25)==Occasion.Off,"Seasonal effects disabled");
                calendar.mode=Occasion.Christmas;
                Check(On(3,21)==Occasion.Christmas,"Forced event");
            }
            finally { Destroy(calendar); }
            int originalBalance=wallet.Balance,originalBest=best;
            var openingSave=save;
            save=new CampaignSave(false);
            int automaticTransitions=0;
            Train(()=>
            {
                automaticTransitions++;
                Change(Page.Story);
            },true);
            Frames(200);
            Act(Choice.FinishPractice);
            Advance(.016f,new Orders{guard=true,pickup=true,firing=true});
            Check(practice.Lesson==Practice.Step.Dialogue && game.Shots.Count==0 &&
                game.Pickups==0 && automaticTransitions==0 && !save.TutorialSeen,"Opening advanced before OK");
            Act(Choice.AcknowledgePractice);
            Frames(200);
            Check(practice.Lesson==Practice.Step.Reflect && game.Shots.Count==1 &&
                game.ThreatenedHen(game.Shots[0])==game.Nearby && game.Nearby!=null,"Opening missed the hen");
            Advance(.016f,new Orders{guard=true});
            Frames(40);
            Check(game.Returns==1 && game.Enemy<24 && game.HensLeft==4 &&
                practice.Lesson==Practice.Step.Catch,"Opening counter did not save the hen");
            Advance(.016f,new Orders{pickup=true});
            Frames(45);
            Advance(.016f,new Orders{aimPoint=game.Belly,firing=true});
            Frames(64);
            Check(practice.Lesson==Practice.Step.Ready && game.ShotsHit==1 &&
                game.Pickups==1 && game.Health==5 && automaticTransitions==0,"Opening skipped the hit reaction");
            Act(Choice.FinishPractice);
            Check(automaticTransitions==0,"Story could still be triggered manually after the hit");
            // The real continuation changes pages. Model the same boundary here
            // and verify the normal Advance loop cannot deliver it twice.
            Frames(80);
            Check(page==Page.Story && automaticTransitions==1 && save.TutorialDone,
                "Opening did not continue automatically");
            save=openingSave;
            Act(Choice.Home);
            Train();
            Frames(102);
            Check(game.Practice && game.Shots.Count==0 && practice.Lesson==Practice.Step.Move,
                "Training should wait for Pip");
            for(int i=0;i<90 && game.Nearby==null;i++)
                Advance(.016f,new Orders{destination=game.Flock[1].x});
            Frames(12);
            Check(practice.Lesson==Practice.Step.Catch && game.Pickups==0,"Training catch cue");
            Advance(.016f,new Orders{pickup=true});
            Frames(45);
            Check(practice.Lesson==Practice.Step.Aim && game.Eggs==8,"Training eggs");
            Advance(.016f,new Orders{aimPoint=Vector2.zero,firing=true});
            Frames(55);
            Check(game.ShotsHit==0 && game.Eggs==8,"Training missed egg refill");
            Advance(.016f,new Orders{aimPoint=game.Belly,firing=true});
            Frames(190);
            float frozen=game.Time;
            Frames(36);
            Check(practice.Lesson==Practice.Step.Reflect && game.Time==frozen &&
                game.ShotsHit==1 && game.Health==5,"Training reflect window");
            Advance(.016f,new Orders{guard=true});
            Frames(40);
            Check(practice.Lesson==Practice.Step.Ready && game.Returns==1,"Training shield");
            Act(Choice.Home);
            Check(wallet.Balance==originalBalance && best==originalBest,"Practice affected progress");
            // Check the real animated volumes with the game camera. All five
            // can take a central hit, but the same flank shot should only land
            // on Cinder and Bramble. Horns, ears and wings are decoration.
            for(int i=0;i<scene.drakes.Length;i++)
            {
                var drake=scene.drakes[i];
                scene.SetRound(i);
                HitPart AimAt(Vector3 world)
                {
                    var p=scene.lens.WorldToViewportPoint(world);
                    return drake.TargetAt(scene.lens.ViewportPointToRay(p));
                }
                // At identical flight time, only the neck, eyes, jaw and
                // forelimbs should react to the attack.
                scene.Fly(.62f,new Vector2(.33f,365),57,23,-9,0,0);
                var heading=drake.transform.rotation;
                var wing=drake.wings[0].bone.rotation;
                var closed=drake.jaw.bone.localRotation;
                Vector3 Look(float side)
                {
                    var ray=drake.transform.TransformDirection(new Vector3(side,-.42f,-1));
                    drake.Pose(.62f,23,-9,1,0,ray,1);
                    Check(AimAt(drake.Face)==HitPart.Head,"Detached face target on "+drake.name);
                    return drake.head.bone.localRotation*Vector3.back;
                }
                var left=Look(-.65f);
                var right=Look(.65f);
                Check(left.x<-.3f && right.x>.3f && left.y<-.15f && right.y<-.15f,
                    "Neck failed to track Pip on "+drake.name);
                Check(drake.transform.rotation==heading && drake.wings[0].bone.rotation==wing &&
                    Quaternion.Angle(closed,drake.jaw.bone.localRotation)>15,
                    "Attack changed the flight path or failed to open the jaw on "+drake.name);
                for(int sample=0;sample<3;sample++)
                {
                    scene.Fly(.3f*sample,new Vector2(.5f,340),52+6*sample,
                        23*(sample-1),10*(sample-1),sample*.5f,0);
                    Check(AimAt(drake.Face)==HitPart.Head,"Missing face target on "+drake.name);
                    Check(AimAt(drake.Belly)!=HitPart.Miss,"Missing body target on "+drake.name);
                    Check(AimAt(drake.transform.TransformPoint(2.6f,.6f,0))==HitPart.Miss,
                        "Wing took damage on "+drake.name);
                    if(sample==2)
                        Check(AimAt(drake.Chin)!=HitPart.Miss,"Open jaw missed on "+drake.name);
                    if(sample==1)
                    {
                        // Grazes now reach Vesper and Volta. The wider bodies
                        // still extend farther at the same height and pose.
                        bool Flank(float x) => AimAt(drake.transform.TransformPoint(x,-.72f,0))==HitPart.Torso;
                        Check(Flank(.86f)==(drake.species!=Species.Glacia),"Wrong inner flank on "+drake.name);
                        Check(Flank(1.06f)==(drake.species is Species.Cinder or Species.Bramble),
                            "Wrong outer flank on "+drake.name);
                    }
                }
            }

            // Equal starting health must not leave the previous dragon's
            // name on screen when a different encounter starts.
            for(int level=3;level<=4;level++)
            {
                var round=new Siege(scene.ResolveEgg,71,level:level);
                hud.Render(Page.Battle,round,scene.Width,best,audioBed.Enabled,touch,false,wallet.Balance);
                Check(hud.dragon.text==round.Lead.Name,"Stale label on "+round.Lead.Name);
            }
            int nextPage=0;
            for(int i=0;i<Encounter.All.Length;i++)
            {
                Check(EveningBell.Start(i)==nextPage && EveningBell.BeforeBattle(i)>nextPage,"Incomplete chapter "+i);
                while(nextPage<=EveningBell.BeforeBattle(i))
                    Check(EveningBell.Chapter(nextPage++)==i,"Wrong story chapter");
            }
            Check(nextPage==EveningBell.Ending && EveningBell.Last+1==nextPage+4,"Missing ending");
            var tiles=new bool[EveningBell.Sheets.Length*4];
            foreach(var page in EveningBell.Pages)
            {
                Check(!tiles[page.tile] && page.story.Length>0,"Incomplete story page "+page.title);
                tiles[page.tile]=true;
            }
            Check(System.Array.TrueForAll(tiles,x=>x),"Unused illustration");

            // Test flight timing against an isolated point target. An egg
            // may pass in front without touching it until arrival.
            HitPart FixedTarget(Siege duel,Raider dragon,Vector2 point) =>
                point==dragon.Face ? HitPart.Head : HitPart.Miss;
            void ToFight(Siege duel)
            {
                duel.SetRail(.05f,.95f);
                for(int i=0;i<200 && duel.Phase==Phase.Arrival;i++) duel.Step(.01f,default);
                Check(duel.Phase==Phase.Fight,"No fight after arrival");
            }

            CheckChallenges();
            var recharge=new Siege(FixedTarget,101){Practice=true};
            ToFight(recharge);
            int blocks=0;
            recharge.Signal=(cue,point)=>{if(cue==Cue.Guard) blocks++;};
            for(int i=0;i<590;i++) recharge.Step(.01f,new Orders{guard=true});
            Check(blocks==1 && recharge.Guard==0,"Repeated guard bypassed cooldown");
            for(int i=0;i<20;i++) recharge.Step(.01f,new Orders{guard=true});
            Check(blocks==2 && recharge.Guard>0,"Reflect did not recharge");
            foreach(var kind in new[]{Element.Fire,Element.Ice,Element.Earth})
            {
                var cast=new Shot{spell=Spell.Fire,start=new Vector2(.3f,250),element=kind,
                    position=new Vector2(.4f,560),target=.55f,progress=.55f};
                ink.BeginFrame();
                ink.Breath.Submit(recharge,cast,.5f,68);
                ink.Breath.Submit(recharge,cast,.5f,68,.14f);
                ink.EndFrame();
                Canvas.ForceUpdateCanvases();
                var breath=ink.GetComponentInChildren<BreathFX>();
                Check(breath && breath.Active && breath.material.shader.isSupported &&
                    breath.canvasRenderer.GetMesh().vertexCount>0,"Missing effect for "+kind);
            }

            // Fire with each kit, then switch before rendering the first
            // frame. Old smoke and wake vertices must retain the launch kit.
            var powder=new Fireworks(ink);
            var fragments=new[]{BreathFX.Brush.Feather,BreathFX.Brush.Moon,BreathFX.Brush.Blossom,
                BreathFX.Brush.Prism,BreathFX.Brush.Bolt,BreathFX.Brush.Ember,BreathFX.Brush.Star,BreathFX.Brush.Ruby};
            for(int id=0;id<ProgressBook.Skins.Length;id++)
            {
                var range=new Siege(FixedTarget,65){Practice=true,Outfit=id,Muzzle=new Vector2(.5f,650),
                    Pivot=new Vector2(.5f,770),Discharge=powder.Discharge,Impact=powder.Impact};
                ToFight(range);
                range.Signal=(cue,point)=>{if(cue==Cue.Launch) powder.Launch(range);};
                var order=new Orders{aimPoint=new Vector2(.72f,260),firing=true};
                range.AimAt(order);
                range.Step(.016f,order);
                range.Outfit=(id+1)%ProgressBook.Skins.Length;
                Check(range.Shots.Count==1 && range.Shots[0].outfit==id,"Egg lost skin "+id);
                var fired=range.Shots[0];
                Vector2[] RenderPowder(float dt)
                {
                    powder.Tick(dt,range);
                    ink.BeginFrame();
                    powder.Draw(range.Width,range.Time,range,false,Occasion.Off);
                    ink.EndFrame();
                    Canvas.ForceUpdateCanvases();
                    return ink.Breath.Active?ink.Breath.canvasRenderer.GetMesh().uv:System.Array.Empty<Vector2>();
                }
                bool Has(Vector2[] uv,BreathFX.Brush brush,int kit=0) =>
                    System.Array.Exists(uv,v=>v.x==2*(int)brush && v.y==2*kit);
                var launchUV=RenderPowder(.05f);
                Check(Has(launchUV,BreathFX.Brush.Ignition,id) && Has(launchUV,BreathFX.Brush.Vapor,id) &&
                    Has(launchUV,BreathFX.Brush.Ribbon),"Missing blast, smoke or trail for skin "+id);
                for(int i=0;i<80 && range.Shots.Count>0;i++) range.Step(.01f,default);
                Check(range.Shots.Count==0 && Has(RenderPowder(.05f),BreathFX.Brush.Ribbon),"Abrupt wake cut "+id);
                var afterUV=RenderPowder(.2f);
                Check(!Has(afterUV,BreathFX.Brush.Ribbon) && Has(afterUV,BreathFX.Brush.Vapor,id),
                    "Wake outlasted smoke or plume lost skin "+id);
                // Repeat that shot with the dragon now at its destination.
                // Clear muzzle particles to test only the impact batch.
                Check(range.ShotsHit==0,"Expected a clean miss");
                powder.Reset();
                range.Lead.Face=fired.destination;
                fired.duration=.01f;
                range.Shots.Add(fired);
                range.Step(.01f,default);
                Check(range.ShotsHit==1 && Has(RenderPowder(.22f),fragments[id]),
                    "Dragon burst lost the fired skin "+id);
                Check(RenderPowder(.7f).Length==0,"Dragon particles survived their fade "+id);
                powder.Reset();

                // Raise the shield, change clothes before contact, and check
                // that the returning shot keeps the crest that intercepted it.
                range=new Siege(FixedTarget,65){Practice=true,Outfit=id,ReturnFlight=powder.TrackReturn};
                ToFight(range);
                range.Step(.01f,new Orders{guard=true});
                range.Outfit=(id+1)%ProgressBook.Skins.Length;
                range.Shots.Add(new Shot{spell=Spell.Fire,element=Element.Ice,caster=range.Lead,
                    start=new Vector2(.72f,260),target=range.Player,progress=.8f,duration=.28f});
                for(int i=0;i<12;i++) range.Step(.01f,default);
                Check(range.Returns==1 && range.Shots.Count==1 && range.Shots[0].spell==Spell.Riposte &&
                    range.Shots[0].outfit==id && range.Shots[0].element==Element.Ice,"Wrong return "+id);
                var reflected=RenderPowder(0);
                Check(Has(reflected,fragments[id]) && Has(reflected,BreathFX.Brush.Ribbon),
                    "Missing shield impact or reflection trail "+id);
                for(int i=0;i<35;i++) range.Step(.01f,default);
                Check(range.Shots.Count==0 && Has(RenderPowder(.04f),BreathFX.Brush.Ribbon),
                    "Reflection trail cut off at dragon "+id);
                Check(RenderPowder(.2f).Length==0,"Reflection trail did not clear "+id);
                powder.Reset();
            }

            Shot Egg(Raider enemy,Element element=Element.Plain) => new Shot{
                spell=Spell.Egg,element=element,destination=enemy.Face,duration=.01f
            };

            var streak=new Siege(FixedTarget,12,level:1);
            ToFight(streak);
            foreach(bool hit in new[]{true,false,true,true})
            {
                var shell=Egg(streak.Lead);
                if(!hit) shell.destination=Vector2.one*999;
                streak.Shots.Add(shell);
                streak.Step(.01f,default);
                Check(streak.Eggs==(streak.ShotsHit==3?6:5),"Two consecutive hits should refund one egg");
            }
            var rally=new Siege(FixedTarget,12,level:3);
            ToFight(rally);
            rally.Step(.01f,new Orders{guard=true});
            rally.Flock[0].Place(rally.Player,0);
            rally.Step(.01f,new Orders{pickup=true});
            Check(rally.Pickups==1 && rally.Cooldown==0,"Catching a hen should reset the shield");
            var refill=new Siege(FixedTarget,12,level:5);
            ToFight(refill);
            refill.Shots.Add(new Shot{spell=Spell.Fire,caster=refill.Lead,target=refill.Player,duration=.01f});
            refill.Step(.01f,new Orders{guard=true});
            Check(refill.Returns==1 && refill.Eggs==8,"A reflection should load three eggs");

            // Sample the exact release pose for both flight rigs, then
            // discard the shots so the encounter can reach its signature attack.
            void CheckGaze(Siege game,Raider flyer)
            {
                scene.ProjectDragon(game,flyer);
                var neck=scene.drakes[(int)flyer.Kind].head.bone;
                var pivot=scene.lens.WorldToViewportPoint(neck.position);
                var snout=scene.lens.WorldToViewportPoint(neck.position-neck.forward);
                Vector2 gaze=snout-pivot;
                Vector2 pip=new Vector2(game.ScreenPlayer-pivot.x,.16f-pivot.y);
                Check(flyer.Focus==1 && Vector2.Dot(gaze.normalized,pip.normalized)>.65f,
                    "Breath fired without looking at Pip on "+flyer.Name);
            }
            var moves=new[]{Technique.Inferno,Technique.Hail,Technique.Thunderbolt,Technique.Fault,Technique.Arc};
            var magic=new[]{Element.Fire,Element.Ice,Element.Thunder,Element.Earth,Element.Shock};
            Check(Encounter.All.Length==8 && scene.drakes.Length==moves.Length,"Campaign roster");
            for(int level=0;level<Encounter.All.Length;level++)
            {
                var duel=new Siege(FixedTarget,71,level:level){PrepareCast=CheckGaze,Width=scene.Width,Size=scene.Size};
                ToFight(duel);
                scene.SetRound(level);
                int species=(int)duel.Lead.Kind;
                bool warned=false,basic=false,special=false,released=false,partner=false;
                int ordinary=0;
                for(int i=0;i<1100 && !special;i++)
                {
                    duel.Step(.01f,default);
                    var flyer=duel.Lead;
                    if(flyer.Charge>.4f)
                    {
                        var position=flyer.Boss;
                        float yaw=flyer.Yaw,bank=flyer.Bank,scale=flyer.Scale,charge=flyer.Charge;
                        flyer.Charge=0;
                        flyer.Pose(duel);
                        Check(flyer.Boss==position && flyer.Yaw==yaw && flyer.Bank==bank && flyer.Scale==scale,
                            "Attack steered "+flyer.Name);
                        flyer.Charge=charge;
                        flyer.Pose(duel);
                    }
                    warned|=duel.Lead.WindingUp;
                    released|=basic && flyer.Focus==0;
                    foreach(var cast in duel.Shots)
                    {
                        Check(cast.caster==duel.Dragons[cast.caster.Slot] && cast.target==duel.Player,"Misrouted breath");
                        if(cast.caster!=flyer) { partner=true; continue; }
                        if(cast.technique==Technique.Basic) { basic=true; ordinary++; }
                        else special=warned && cast.technique==moves[species] && cast.element==magic[species];
                    }
                    duel.Shots.Clear();
                }
                Check(basic && special && released && partner==Encounter.All[level].Pair,
                    "Missing attack, windup or recovery for "+duel.Lead.Name);
                if(level==0) Check(ordinary==2,"First duel rushed the signature attack");
            }

            foreach(var (index,expectedDelay) in new[]{(10,0f),(21,.65f)})
            {
                var duel=new Siege(FixedTarget,71,mission:SkyRoute.All[index]);
                ToFight(duel);
                bool twoLanes=false;
                string observed="no paired shots";
                for(int i=0;i<650 && !twoLanes;i++)
                {
                    duel.Step(.01f,default);
                    if(duel.Shots.Count>=2)
                    {
                        var first=duel.Shots[duel.Shots.Count-2];
                        var second=duel.Shots[duel.Shots.Count-1];
                        observed=$"{first.technique} at {first.target:F2} and {second.technique} at {second.target:F2}, delay {second.duration-first.duration:F2}s";
                        twoLanes=first.technique!=Technique.Basic && first.technique==second.technique &&
                            first.caster==second.caster && first.target==duel.Player &&
                            Mathf.Abs(second.target-first.target)>.1f && second.target is >.05f and <.95f &&
                            Mathf.Abs(second.duration-first.duration-expectedDelay)<.001f;
                    }
                    duel.Shots.Clear();
                }
                Check(twoLanes,$"Missing signature follow-up for {duel.Mission.trial}, saw {observed}");
            }
            var fault=new Siege(FixedTarget,20,level:3);
            ToFight(fault);
            fault.Shots.Add(new Shot{spell=Spell.Fire,caster=fault.Lead,element=Element.Earth,
                technique=Technique.Fault,target=.5f,duration=.01f});
            fault.Step(.01f,default);
            Check(fault.Shots.Count==2 && fault.Shots.TrueForAll(p=>p.technique==Technique.GroundWave &&
                p.caster==fault.Lead) && (fault.Shots[0].target-.5f)*(fault.Shots[1].target-.5f)<0,
                "Bramble's fault did not split");

            var arc=new Siege(FixedTarget,35,level:4);
            ToFight(arc);
            arc.Shots.Add(new Shot{spell=Spell.Fire,caster=arc.Lead,element=Element.Shock,
                technique=Technique.Arc,target=.68f,duration=.01f});
            arc.Step(.01f,default);
            Check(arc.Health==5 && arc.Shots.Count==1 && arc.Shots[0].technique==Technique.StaticField,
                "A missed arc must leave a trap on the targeted lane");
            for(int i=0;i<100 && arc.Shots.Count>0;i++) arc.Step(.01f,new Orders{destination=.68f});
            Check(arc.Health==4 && arc.PlayerStatus.Latest==Element.Shock && arc.Shots.Count==0,
                "The arc trap must shock Pip exactly once");

            var boltTest=new Shot {spell=Spell.Fire,technique=Technique.Thunderbolt,
                start=new Vector2(.27f,315),target=.78f,element=Element.Thunder};
            Check(scene.hen.GetComponent<MeshFilter>().sharedMesh.GetVertexAttributeDimension(
                UnityEngine.Rendering.VertexAttribute.TexCoord0)==4,"Missing feather and foot weights");
            Lightning mesh=null;
            for(int i=0;i<10;i++)
            {
                ink.BeginFrame();
                ink.Zap(new Vector2(92,191),new Vector2(280,842),3,1,i*.042f);
                ink.EndFrame();
                Canvas.ForceUpdateCanvases();
                var current=ink.GetComponentsInChildren<Lightning>();
                Check(current.Length==1 && (i==0 || current[0]==mesh),"Lightning renderer duplicated");
                mesh=current[0];
                Check(mesh.canvasRenderer.GetMesh().vertexCount>0,"Missing bolt strip");
            }
            ink.BeginFrame();
            ink.EndFrame();
            Canvas.ForceUpdateCanvases();
            Check(!mesh.canvasRenderer.GetMesh() || mesh.canvasRenderer.GetMesh().vertexCount==0,
                "Lightning left on the deck");
            Check(boltTest.At(0,default)==boltTest.start &&
                boltTest.At(.5f,default)==boltTest.ThunderSource(0) &&
                Vector2.Distance(boltTest.At(1,default,.15f),new Vector2(.63f,842))<.001f,
                "Thunder path detached from the mouth or warned lane");
            // Let a real cast run to ground. The fading channel must not
            // trigger a second hit, or appear if a shield reflected it.
            foreach(bool block in new[]{false,true})
            {
                var test=new Siege(FixedTarget,18,level:2);
                ToFight(test);
                int flashes=0;
                test.Discharge=_=>flashes++;
                boltTest.target=test.Player;
                boltTest.duration=.25f;
                boltTest.caster=test.Lead;
                test.Shots.Add(boltTest);
                for(int i=0;i<36;i++) test.Step(.01f,new Orders{guard=block && i==0});
                Check(flashes==(block?0:1) && test.Health==(block?5:4),"Incorrect thunder contact");
            }

            // Use the actual projected face in each paired arena. Defeat
            // opposite slots in different encounters to exercise both rigs.
            for(int level=5;level<Encounter.All.Length;level++)
            {
                var pair=new Siege(scene.ResolveEgg,44,level:level);
                scene.Show(pair);
                ToFight(pair);
                scene.Show(pair);
                Check(pair.Dragons.Length==2,"Expected two dragons");
                var target=pair.Dragons[level%2];
                var other=pair.Dragons[1-target.Slot];
                Check(scene.ResolveEgg(pair,other,target.Face)==HitPart.Miss,"Overlapping paired targets");
                Raider struck=null;
                pair.Impact=(_,enemy,_,_)=>struck=enemy;
                int roars=0;
                pair.HurtVoice=kind=>{
                    Check(kind==target.Kind,"Wrong voice for a paired target");
                    roars++;
                };
                pair.Shots.Add(Egg(target,Element.Ice));
                pair.Step(.01f,default);
                Check(roars==1,"Egg impact did not produce one roar");
                Check(struck==target && target.Health==target.MaxHealth-4 && target.Status.Movement<1 &&
                    other.Status.Movement==1 && other.Health==other.MaxHealth,"Egg crossed between dragons");

                pair.Shots.Add(new Shot{spell=Spell.Fire,element=Element.Shock,caster=target,target=pair.Player,duration=.01f});
                pair.Step(.01f,new Orders{guard=true});
                Check(pair.Shots.Count==1 && pair.Shots[0].spell==Spell.Riposte &&
                    pair.Shots[0].caster==target,"Reflection lost its owner");
                for(int i=0;i<55 && pair.Shots.Count>0;i++) pair.Step(.01f,default);
                Check(target.Status.AttackRate==0 && target.Health==target.MaxHealth-9 &&
                    other.Status.AttackRate==1 && other.Health==other.MaxHealth,"Reflection hit the wrong dragon");
                Check(roars==2,"Shield or reflection produced the wrong number of roars");
                pair.HurtVoice=null;

                // An older reflection in flight must not retarget after a kill.
                pair.Shots.Add(new Shot{spell=Spell.Riposte,caster=target,duration=.38f});
                for(int i=0;i<target.MaxHealth/4 && target.Alive;i++)
                {
                    scene.Show(pair);
                    pair.Shots.Add(Egg(target));
                    pair.Step(.01f,default);
                }
                for(int i=0;i<158;i++) pair.Step(.01f,default);
                scene.Show(pair);
                Check(pair.Kills==1 && pair.Phase==Phase.Fight && pair.Lead==other &&
                    !scene.drakes[(int)target.Kind].isActiveAndEnabled && scene.drakes[(int)other.Kind].isActiveAndEnabled &&
                    other.Health==other.MaxHealth && pair.Enemy==other.Health,"First fall ended the fight or damaged its partner");
                for(int i=0;i<other.MaxHealth/4+1 && other.Alive;i++)
                {
                    scene.Show(pair);
                    pair.Shots.Add(Egg(other));
                    pair.Step(.01f,default);
                }
                Check(pair.Kills==2 && pair.Enemy==0 && pair.Phase==Phase.Falling,"Surviving dragon could not fall");
                for(int i=0;i<158;i++) pair.Step(.01f,default);
                Check(pair.Phase==(level==Encounter.All.Length-1?Phase.Victory:Phase.Forge),"Wrong end of paired level");
            }

            // The isolated book and wallet exercise actual game counters.
            // Replay of the same tick, level or milestone can never pay twice.
            var shop=new ProgressBook(false);
            var budget=new Diamonds(12);
            Check(!shop.Buy(7,budget) && !shop.Buy(0,budget) && !shop.Buy(-1,budget) &&
                budget.Balance==12 && shop.Skin==0,"Invalid outfit sale");
            Check(shop.Buy(1,budget) && shop.Skin==1 && shop.HasSkin(1) && !shop.HasAward(1) &&
                shop.Bought(1) && budget.Balance==6,"Outfit purchase unlocked an award or charged wrong price");
            Check(!shop.Buy(1,budget) && budget.Balance==6 && shop.Equip(0) && shop.Equip(1),"Duplicate outfit charge");

            var rewards=new ProgressBook(false);
            var progressWallet=new Diamonds(0);
            Check(!rewards.Persistent && rewards.HighestLevel==0 && !rewards.Equip(1),"Unopened collection");
            for(int retry=0;retry<2;retry++)
            {
                var trial=new Siege(FixedTarget,29,progressWallet);
                ToFight(trial);
                trial.Shots.Add(Egg(trial.Lead));
                trial.Step(.01f,default);
                int balance=progressWallet.Balance;
                rewards.Observe(trial);
                rewards.Observe(trial);
                Check(rewards.HasAward(0) && progressWallet.Balance==balance+(retry==0?1:0),"First hit reward repeated");
                for(int i=0;i<3;i++)
                    trial.Shots.Add(new Shot{spell=Spell.Fire,caster=trial.Lead,target=.5f,duration=.01f});
                trial.Step(.01f,new Orders{guard=true});
                balance=progressWallet.Balance;
                rewards.Observe(trial);
                rewards.Observe(trial);
                Check(rewards.HasAward(1) && rewards.Equip(1) && rewards.Skin==1 &&
                    progressWallet.Balance==balance+(retry==0?1:0),"Shield reward repeated or skin unavailable");
                for(int i=0;i<15 && trial.Phase==Phase.Fight;i++)
                {
                    trial.Shots.Add(Egg(trial.Lead));
                    trial.Step(.01f,default);
                    rewards.Observe(trial);
                }
                Check(rewards.HighestLevel==1 && rewards.Cleared==1,"Level unlock repeated");
            }
            Check(rewards.NextAward()==0 && rewards.NextAward()==1 && rewards.NextAward()==-1,"Notification repeated");
            var rider=Resources.Load<Bastion>("Emberkeep/PipV2");
            Check(rider && rider.seated && rider.wheels.Length==4 && rider.fox.bone.parent.Find("Port lever"),
                "Incomplete Pip V2 rig");
            var corners=new System.Collections.Generic.HashSet<Vector2>();
            foreach(var wheel in rider.wheels)
            {
                var at=wheel.bone.localPosition;
                Check(wheel.bone.GetComponent<MeshFilter>().sharedMesh &&
                    corners.Add(new Vector2(Mathf.Sign(at.x),Mathf.Sign(at.z))),"Missing wheel or duplicate corner");
            }
            var outfit=Instantiate(rider);
            try
            {
                var fox=outfit.fox.bone.GetComponent<MeshFilter>();
                var mortar=outfit.barrel.bone.GetComponent<MeshFilter>();
                var coat=fox.sharedMesh;
                var coach=outfit.fox.bone.parent.Find("Carriage").GetComponent<MeshFilter>();
                var silk=outfit.scarf.bone.GetComponent<MeshFilter>();
                var pose=new System.Collections.Generic.List<Vector4>();
                coat.GetUVs(0,pose);
                var dye=new System.Collections.Generic.List<Vector4>();
                coat.GetUVs(1,dye);
                int tongue=pose.FindIndex(v=>v.x==10 && v.w!=0);
                int fur=dye.FindIndex(v=>v.z==1 && v.w>.5f);
                Check(dye.Count==coat.vertexCount && tongue>=0 && fur>=0 && pose.Exists(v=>v.x==14) &&
                    pose.Exists(v=>v.x==15),"Missing mouth shape, fur weights, boots or port glove");
                var paint=coat.colors32;
                var muzzle=outfit.muzzle.localPosition;
                outfit.SetSkin(0);
                var metal=mortar.sharedMesh;
                var gear=new System.Collections.Generic.HashSet<Mesh>();
                for(int id=0;id<ProgressBook.Skins.Length;id++)
                {
                    outfit.SetSkin(id);
                    var hat=outfit.fox.bone.Find("Headwear").GetComponent<MeshFilter>();
                    var suit=outfit.fox.bone.Find("Suit").GetComponent<MeshFilter>();
                    var rim=outfit.wheels[0].bone.GetComponent<MeshFilter>().sharedMesh;
                    foreach(var partMesh in new[]{hat.sharedMesh,suit.sharedMesh,silk.sharedMesh,coach.sharedMesh,mortar.sharedMesh,rim})
                        Check(partMesh && partMesh.vertexCount>0 && gear.Add(partMesh),"Missing or repeated V2 gear for skin "+id);
                    foreach(var wheel in outfit.wheels)
                        Check(wheel.bone.GetComponent<MeshFilter>().sharedMesh==rim,"Mismatched V2 wheel for skin "+id);
                    Check(outfit.muzzle.localPosition==muzzle && outfit.muzzle.parent==outfit.barrel.bone,
                        "Changing skin displaced the muzzle");
                    if(id!=0) Check(fox.sharedMesh.GetIndexCount(0)<coat.GetIndexCount(0),"Flight suit still under coat");
                }
                outfit.SetSkin(rewards.Skin);
                var tinted=fox.sharedMesh.colors32;
                Check(tinted[tongue].Equals(paint[tongue]) && !tinted[fur].Equals(paint[fur]),
                    "Skin should dye the fur and preserve the mouth");
                Check(fox.sharedMesh!=coat && mortar.sharedMesh!=metal,"Skin did not reach both fox and mortar");
                outfit.SetSkin(0);
                Check(fox.sharedMesh==coat && mortar.sharedMesh==metal,"Default skin did not restore the aviator kit");
            }
            finally { outfit.gameObject.SetActive(false); Destroy(outfit.gameObject); }

            var sim=new Siege(FixedTarget,25);
            sim.SetRail(.1f,.9f);
            int contacts=0,misses=0;
            sim.Impact=(_,_,projectile,part)=>
            {
                if(projectile.spell!=Spell.Egg) return;
                if(part==HitPart.Head) contacts++;
                else misses++;
            };
            for(int i=0;i<150;i++) sim.Step(.01f,default);
            sim.Muzzle=sim.Pivot=new Vector2(.5f,720);
            var point=new Vector2(.13f,114);
            var click=new Orders { firing=true,aimPoint=point };
            sim.AimAt(click);
            sim.Step(.01f,click);
            var egg=sim.Shots[0];
            sim.AimAt(new Orders{aimPoint=new Vector2(.82f,415)});
            sim.Lead.Face=sim.Lead.Belly=egg.At(.5f,default);
            for(int i=0;i<80;i++)
            {
                sim.Step(.01f,default);
                if(i==4) Check(sim.Recoil>.96f,"Cannon kick did not peak");
                if(i==24) Check(sim.Recoil<0,"Cannon did not rebound");
                if(i==36) Check(sim.Recoil==0,"Cannon failed to settle");
            }
            Check(sim.ShotsHit==0 && sim.Shots.Count==0 && egg.destination==point,"Intercepted in front");
            Check(misses==1 && contacts==0,"Miss left a mark on the dragon");
            sim.AimAt(click);
            sim.Step(.01f,click);
            bool splat=false;
            sim.Signal=(cue,_)=>splat|=cue==Cue.Splat;
            sim.Lead.Face=sim.Lead.Belly=point;
            for(int i=0;i<100 && sim.Shots.Count>0 && sim.Shots[0].progress<.92f;i++)
                sim.Step(.01f,default);
            Check(sim.ShotsHit==0,"Egg hit early");
            for(int i=0;i<10;i++) sim.Step(.01f,default);
            Check(sim.ShotsHit==1 && sim.Shots.Count==0,"Missed the occupied destination");

            Check(splat && sim.Flinch>0 && contacts==1,"Missing or repeated hit response");
            foreach(var effect in new[]{"Thunder star","Yolk splash","Shock arc","Ice shard"})
                Check(Resources.Load<Texture>("Emberkeep/"+effect)!=null,"Missing "+effect);
            int savedBalance=0;
            var purse=new Diamonds(2,value=>savedBalance=value);
            var run=new Siege(FixedTarget,42,purse);
            run.SetRail(-.05f,1.05f,.18f);
            for(int i=0;i<150;i++) run.Step(.01f,default);
            Check(!run.Revive() && purse.Balance==2,"Spent while alive");
            for(int i=0;i<4;i++)
            {
                run.Shots.Add(new Shot{spell=Spell.Egg,destination=run.Face,duration=.01f});
                run.Step(.01f,default);
                Check(purse.Balance==(i==3?3:2),"Wrong diamond reward");
            }
            int remaining=run.Enemy;
            void Lose(Siege duel)
            {
                for(int i=0;i<2400 && duel.Phase!=Phase.Defeat;i++) duel.Step(.01f,default);
                Check(duel.Phase==Phase.Defeat,"Expected defeat");
            }
            Lose(run);
            Check(run.CanRevive && savedBalance==3 && run.Revive(),"Cannot revive after earning");
            Check(savedBalance==0 && !run.Revive() && run.Phase==Phase.Fight && run.Health==3 &&
                run.Enemy==remaining && run.Immunity>0,"Invalid recovery state");
            Lose(run);
            Check(!run.Revive() && purse.Balance==0,"Spent without funds");
            for(int i=0;i<3;i++) purse.Earn();
            Check(!run.CanWatch && !run.Revive(true) && !run.CanRevive && !run.Revive() && purse.Balance==3,"Second revive discount");
            for(int i=0;i<6;i++) purse.Earn();
            Check(run.RevivePrice==6 && run.Revive() && purse.Balance==3 && run.RevivePrice==9,"Repeat diamond payment");
            var poor=new Siege(FixedTarget,8,new Diamonds(2));
            poor.SetRail(.1f,.9f);
            Lose(poor);
            Check(!poor.CanRevive && !poor.Revive() && poor.Wallet.Balance==2,"Overdraft");
            Check(poor.CanWatch && poor.Revive(true) && !poor.Revive(true) && poor.Revived &&
                poor.RevivePrice==3 && poor.Wallet.Balance==2,"Rewarded recovery");
            poor.Wallet.Earn();
            Lose(poor);
            Check(!poor.CanWatch && !poor.Revive(true) && poor.Revive() && poor.Wallet.Balance==0 &&
                poor.RevivePrice==6 && poor.ReviveCount==2,"First payment after rewarded revive");
            var falling=new Shot{spell=Spell.Fire,target=.21f};
            Check(Mathf.Abs(falling.At(1,default,.15f).x-.06f)<.001f,"Moving deck lost attack marker");

            for(int i=0;i<60;i++) sim.Step(.01f,default);
            Check(sim.Flinch==0,"Dragon did not recover");

            // At tablet, phone and ultrawide ratios birds can forage without crossing
            // neighbors. The approach, not a timer, interrupts feeding.
            foreach(float width in new[]{1200f,1600f,2000f})
            {
                var yard=new Siege(FixedTarget,8){Width=width,Size=Mathf.Clamp(width/1400,.58f,1.17f)};
                yard.SetRail(-.05f,1.05f);
                var hen=yard.Flock[1];
                float nest=hen.x;
                bool walked=false,pecked=false,flapped=false;
                for(int i=0;i<840;i++)
                {
                    yard.Shots.Clear();
                    yard.Step(.01f,default);
                    walked|=Mathf.Abs(hen.x-nest)*width>5 && hen.Walk>.5f;
                    pecked|=hen.Peck>.91f;
                    flapped|=yard.Flock[3].Flap>.52f;
                    for(int j=1;j<yard.Flock.Length;j++)
                        Check(yard.Flock[j-1].x<yard.Flock[j].x,"Hens crossed on the deck");
                }
                Check(walked && pecked && flapped,"Missing hen movement at "+width);
                int calls=0,catches=0;
                yard.HenVoice=caught=>{if(caught)catches++;else calls++;};
                bool hopped=false;
                for(int i=0;i<100;i++)
                {
                    yard.Shots.Clear();
                    yard.Step(.01f,new Orders{destination=hen.x});
                    hopped|=hen.Hop>.4f && hen.Alert>.2f;
                }
                Check(hopped && calls==1 && yard.Nearby==hen && hen.Live && catches==0,
                    $"Approach at {width}, hop {hopped}, hen calls {calls}, catches {catches}");
                float lane=hen.x;
                yard.Step(.01f,new Orders{pickup=true});
                Check(catches==1 && !hen.Present && yard.NetX==lane,"Net missed the moving hen");
            }

            // A partial pickup can fill the basket. A rejected catch must leave
            // the last live hen available once the player makes room.
            var basket=new Siege(FixedTarget,31);
            ToFight(basket);
            var collectHen=new Orders{pickup=true};
            foreach(var bird in basket.Flock) bird.Place(basket.Player,0);
            for(int i=0;i<3;i++) basket.Step(.01f,collectHen);
            Check(basket.EggsFull && basket.Collected==1 && basket.FullBasketTime>0,
                "Partial catch did not announce the full basket");
            var lastHen=basket.Nearby;
            for(int i=0;i<180;i++) basket.Step(.01f,default);
            Check(basket.FullBasketTime==0,"Full basket warning stayed on screen");
            basket.Step(.01f,collectHen);
            Check(basket.FullBasketTime>1 && lastHen!=null && basket.Nearby==lastHen &&
                lastHen.Live && basket.Pickups==3 && basket.Eggs==Siege.Capacity,"Full basket consumed a hen");
            basket.AimAt(click);
            basket.Step(.01f,click);
            Check(!basket.EggsFull && basket.FullBasketTime==0,"Stale basket warning after firing");
            for(int i=0;i<40;i++) basket.Step(.01f,default);
            basket.Step(.01f,collectHen);
            Check(!lastHen.Present && basket.Pickups==4 && basket.EggsFull,"Cannot refill after firing");

            // Empty the cannon, then simulate four collateral hits. No pickups
            // and no shield returns should be needed for a new live bird.
            var dry=new Siege(FixedTarget,9);
            dry.SetRail(.1f,.9f);
            for(int i=0;i<150;i++) dry.Step(.01f,default);
            for(int i=0;i<5;i++)
            {
                dry.AimAt(click);
                dry.Step(.01f,click);
                for(int k=0;k<70;k++) dry.Step(.01f,default);
            }
            foreach(var bird in dry.Flock)
                dry.Shots.Add(new Shot{spell=Spell.Fire,element=Element.Fire,target=bird.x,duration=.01f});
            dry.Step(.01f,default);
            Check(dry.HensLeft==0 && dry.Eggs==0,"Dry-deck fixture");
            hud.Render(Page.Battle,dry,scene.Width,best,audioBed.Enabled,true,false,wallet.Balance);
            var warning=hud.panels[(int)ScreenPanel.Battle].transform.Find("Cart ammunition/Ammo notice");
            Check(warning.gameObject.activeInHierarchy && warning.GetComponent<TMPro.TMP_Text>().text=="NO AMMO",
                "Empty basket lacks a warning");
            for(int i=0;i<590;i++) dry.Step(.01f,default);
            Check(dry.HensLeft==0,"Hen arrived too soon");
            for(int i=0;i<20;i++) dry.Step(.01f,default);
            Check(dry.HensLeft==1 && dry.Returns==0,"No recovery from four roasts");
            var fresh=System.Array.Find(dry.Flock,b=>b.Live);
            for(int i=0;i<90;i++) dry.Step(.01f,new Orders {destination=fresh.x});
            dry.Step(.01f,new Orders{pickup=true});
            Check(dry.Eggs==3 && dry.Loaded==Element.Shock,"Recovered eggs lost their element");
            hud.Render(Page.Battle,dry,scene.Width,best,audioBed.Enabled,true,false,wallet.Balance);
            Check(!warning.gameObject.activeSelf,"Empty warning stayed after refill");
            for(int i=0;i<25;i++) dry.Step(.01f,default);
            dry.Lead.Face=dry.Lead.Belly=point;
            dry.AimAt(click);
            int before=dry.Enemy;
            dry.Step(.01f,click);
            Check(dry.Eggs==2 && dry.Shots.Exists(p=>p.spell==Spell.Egg && p.element==Element.Shock),
                "Special egg not loaded first");
            for(int i=0;i<75;i++) dry.Step(.01f,default);
            Check(dry.Enemy==before-4 && dry.DragonStatus.AttackRate==0,"Shock egg hit");
            // Isolate the shared refill timer from additional incoming attacks.
            for(int i=0;i<390;i++) { dry.Shots.Clear(); dry.Step(.01f,default); }
            Check(dry.HensLeft==0 && dry.DragonStatus.AttackRate==1,"Refill burst or permanent shock");
            for(int i=0;i<120;i++) { dry.Shots.Clear(); dry.Step(.01f,default); }
            Check(dry.HensLeft==1,"Second refill missing");
            for(int i=0;i<1820;i++) { dry.Shots.Clear(); dry.Step(.01f,default); }
            Check(dry.HensLeft==4 && System.Array.TrueForAll(dry.Flock,b=>b.Live),"Flock failed to refill");

            var conditions=new Conditions();
            conditions.Apply(Element.Ice);
            Check(conditions.Movement>0 && conditions.Movement<1,"Chill");
            conditions.Apply(Element.Thunder);
            Check(conditions.Stunned && conditions.AttackRate==0 && conditions.Movement==0,"Stagger");
            conditions.Tick(.33f);
            Check(!conditions.Stunned && conditions.Movement<1,"Stacked chill lost");
            conditions.Apply(Element.Earth);
            Check(conditions.Movement==0 && conditions.AttackRate==1,"Root");
            conditions.Apply(Element.Fire);
            Check(!conditions.Tick(.5f) && conditions.Tick(.05f) && !conditions.Tick(2) &&
                conditions.Movement==1 && conditions.Latest==Element.Plain,"Burn timer or expired effect");

            // Exercise both sides of the same elemental hit, including
            // the shield transfer and damage after a fire timer expires.
            for(Element element=Element.Fire;element<=Element.Earth;element++)
            {
                var duel=new Siege(FixedTarget,30);
                duel.SetRail(.1f,.9f);
                int yelps=0;
                duel.HurtVoice=kind=>{if(!kind.HasValue) yelps++;};
                for(int i=0;i<150;i++) duel.Step(.01f,default);
                var bolt=new Shot{spell=Spell.Fire,element=element,target=.5f,duration=.01f};
                duel.Shots.Add(bolt);
                duel.Shots.Add(bolt);
                duel.Step(.01f,default);
                Check(duel.PlayerStatus.Latest==element,"No player effect for "+element);
                for(int i=0;i<60;i++) duel.Step(.01f,default);
                Check(duel.Health==4,"Damage for "+element);
                duel.Shots.Add(bolt);
                duel.Step(.01f,new Orders{guard=true});
                Check(duel.Returns==1 && duel.Shots[0].element==element,"Lost return element");
                Check(yelps==1,"Duplicate yelp on immunity, burn or shield");
                for(int i=0;i<48;i++) duel.Step(.01f,default);
                Check(duel.DragonStatus.Latest==element && duel.Enemy==duel.Lead.MaxHealth-5,"Missing return effect");
                for(int i=0;i<56;i++) duel.Step(.01f,default);
                Check(duel.Enemy==duel.Lead.MaxHealth-(element==Element.Fire?7:5),"Return burn damage");
            }
            Launch(0,false);
            Frames(95);
            Vector4 PoseChannel(Transform bone,string channel)
            {
                var data=new MaterialPropertyBlock();
                bone.GetComponent<Renderer>().GetPropertyBlock(data);
                return data.GetVector(channel);
            }
            var pip=scene.keep.fox.bone;
            var scarf=scene.keep.scarf.bone;
            Check(pip.GetComponent<MeshFilter>().sharedMesh.GetVertexAttributeDimension(
                UnityEngine.Rendering.VertexAttribute.TexCoord0)==4,"Missing Pip expression shapes");
            var watching=PoseChannel(pip,"_Look");
            for(int i=0;i<28;i++) Advance(1/60f,new Orders{aimPoint=new Vector2(.52f,670)});
            var focused=PoseChannel(pip,"_Look");
            Check(focused.y>watching.y+.09f && PoseChannel(pip,"_Act").x>.9f,"No change in Pip's aim pose");
            Check(PoseChannel(scarf,"_Breeze").w==1 && PoseChannel(pip,"_Breeze").w==0,"Cloth mask leaked");
            scene.Show(game);
            Check(focused==PoseChannel(pip,"_Look"),"Duplicate render advanced Pip's animation");
            Advance(1/60f,new Orders{guard=true});
            Frames(8);
            Check(scene.keep.shield.gameObject.activeInHierarchy && scene.keep.shield.localPosition.y>1,
                "Shield stayed down");
            Frames(30);
            Check(!scene.keep.shield.gameObject.activeSelf,"Shield failed to lower");
            Check(audioBed.samples[(int)Cue.Splat]!=null,"Missing splat audio");
            Launch(0,false);
            Frames(95);
            // A second finger must not aim or fire while the first is moving.
            bool oldTouch=touch;
            touch=true;
            LateUpdate();
            Canvas.ForceUpdateCanvases();
            var pad=hud.Pads(scene.Width);
            Vector2 ScreenPoint(float x,float y)=>scene.lens.ViewportToScreenPoint(new Vector3(x,1-y/900,0));
            var input=new Orders();
            var leftArrow=ScreenPoint(pad.left.x/scene.Width,pad.left.y);
            var deck=ScreenPoint(.54f,760);
            Pointer(ref input,0,leftArrow,true,true);
            Check(input.axis==-1,"Left arrow did not start movement");
            input=default;
            Pointer(ref input,0,deck,false,true);
            Check(!input.Moving,"Dragging off an arrow kept moving Pip");
            // Unity can reuse the touch slot when release and press arrive in one frame.
            Pointer(ref input,0,ScreenPoint(.37f,280),true,true);
            Check(!input.Moving && input.aimPoint.HasValue,"New aim inherited the arrow touch");
            input=default;
            Pointer(ref input,0,ScreenPoint(.65f,340),false,true);
            Check(!input.Moving && !input.firing && input.aimPoint.HasValue,"Aim drag moved Pip");
            input=default;
            Pointer(ref input,0,deck,false,false);
            Check(!input.Moving && input.firing,"The deck swallowed an aimed release");
            input=default;
            Pointer(ref input,0,deck,true,true);
            Pointer(ref input,0,ScreenPoint(.72f,760),false,true);
            Check(!input.Moving && !input.aimPoint.HasValue,"Touching the deck steered Pip");
            Pointer(ref input,0,deck,false,false);
            input=default;
            // Reproduce UI dispatch before Update on a slow frame. The result
            // button is above the deck and would otherwise count as an aimed tap.
            var activeDuel=game;
            game=new Siege(FixedTarget,42,new Diamonds(3));
            game.SetRail(-.05f,1.05f,.18f);
            Lose(game);
            page=Page.Result;
            RequestRevive(false);
            Check(page==Page.Battle && game.Wallet.Balance==0,"Gem revive did not resume");
            var reviveTap=ScreenPoint(.59f,580);
            Pointer(ref input,0,reviveTap,true,false);
            Check(!input.firing && input.aimPoint==null,"Revive tap also aimed or fired an egg");
            consumedPointerFrame=Time.frameCount-1;
            Pointer(ref input,0,reviveTap,true,false);
            Check(input.firing,"Fresh tap after revive was suppressed");
            game=activeDuel;
            input=default;
            var priorTarget=game.Target;
            Pointer(ref input,0,leftArrow,true,true);
            Pointer(ref input,1,ScreenPoint(.24f,340),true,true);
            Advance(1/60f,input);
            Check(game.Player<.5f && !game.CanAim && game.Target==priorTarget && game.ShotsFired==0,
                "Moving tap fired or changed aim");
            input=default;
            Pointer(ref input,1,ScreenPoint(.24f,340),false,false);
            Advance(1/60f,input);
            Pointer(ref input,0,Vector2.zero,false,false);
            Frames(1,0,true);
            Frames(18);
            Check(game.ShotsFired==0 && game.CanAim,"Braking fired or queued a shot");
            input=default;
            Pointer(ref input,1,ScreenPoint(.37f,280),true,true);
            Advance(1/60f,input);
            Check(Vector2.Distance(game.Target,new Vector2(.37f,280))<.001f && game.ShotsFired==0,
                "Press fired before release");
            input=default;
            Pointer(ref input,1,ScreenPoint(.65f,340),false,true);
            Pointer(ref input,2,ScreenPoint(.15f,300),true,true);
            Pointer(ref input,3,leftArrow,true,true);
            Check(!input.Moving && aimPointer==1,"A second thumb stole aim");
            Advance(1/60f,input);
            Check(Vector2.Distance(game.Target,new Vector2(.65f,340))<.001f && game.ShotsFired==0,
                "Drag lost its finger or fired early");
            input=default;
            Pointer(ref input,1,ScreenPoint(.65f,340),false,false,true);
            Check(!input.firing && !game.Aimed,"Cancelled touch fired");
            Pointer(ref input,0,ScreenPoint(.42f,280),true,true);
            Advance(1/60f,input);
            LateUpdate();
            Canvas.ForceUpdateCanvases();
            var cancel=ScreenPoint((pad.left.x+pad.right.x)*.5f/scene.Width,pad.left.y-123);
            Check(hud.CancelAt(cancel),"Cancel button missed the touch pad");
            input=default;
            Pointer(ref input,2,cancel,true,true);
            Pointer(ref input,0,ScreenPoint(.42f,280),false,false);
            Check(!input.firing && !game.Aimed && !HoldingAim,"Cancel leaked a shot on release");
            Pointer(ref input,-1,ScreenPoint(.52f,300),true,true);
            input.axis=-1;
            Pointer(ref input,-1,ScreenPoint(.52f,300),false,true);
            Check(!input.Moving && HoldingAim,"Keyboard movement cancelled a held shot");
            CancelAim(ref input);
            Pointer(ref input,-1,ScreenPoint(.52f,300),false,false);
            Check(!input.firing && !input.guard && !game.Aimed,"Mouse cancel fired or spent shield");
            Pointer(ref input,1,ScreenPoint(.37f,280),true,true);
            Pointer(ref input,1,ScreenPoint(.38f,285),false,true);
            Advance(1/60f,input);
            var preview=game.AimedEgg();
            input=default;
            Pointer(ref input,1,ScreenPoint(.38f,285),false,false);
            Advance(1/60f,input);
            Check(game.ShotsFired==1 && Vector2.Distance(game.Shots[0].destination,new Vector2(.38f,285))<.001f,
                "Release did not use the final position");
            var launched=game.Shots[0];
            Check(Vector2.Distance(preview.At(.5f,default),launched.At(.5f,default))<1 &&
                Mathf.Abs(preview.duration-launched.duration)<.005f,"Aim guide disagrees with launch");
            float x=game.Player;
            Frames(15,1,true);
            Check(game.Player==x && game.ShotsFired==1 && game.Eggs==4,"Recoil or reload failed");
            Frames(86,-1);
            float west=game.Player;
            Frames(6,-1);
            Check(game.Scroll<-.14f && game.ScreenPlayer>0 && west<.26f && game.Player==west,"West tower contact failed");
            Frames(151,1);
            float east=game.Player;
            Frames(8,1);
            Check(game.Scroll>.14f && game.ScreenPlayer<1 && east>.74f && game.Player==east,"East tower contact failed");
            Check(game.Eggs==4 && System.Array.TrueForAll(game.Flock,b=>b.Present),"Walking collected a bird");

            void WalkTo(Chicken bird)
            {
                for(int i=0;i<90 && game.Player!=bird.x;i++)
                    Advance(1/60f,new Orders {destination=bird.x});
                Check(game.Nearby==bird,"Pickup out of reach");
            }
            Launch(0,false);
            Frames(95);
            WalkTo(game.Flock[0]);
            Check(game.Eggs==5,"Auto pickup");
            input=default;
            var net=hud.PickupPad(scene.Width).center;
            Pointer(ref input,1,ScreenPoint(net.x/scene.Width,net.y),true,true);
            Advance(1/60f,input);
            Check(input.pickup && !input.firing && game.Eggs==8 && !game.Flock[0].Present,
                "Net should collect a hen once");
            Check(game.Loaded==Element.Fire && game.CatchKind==Element.Fire && game.Collected==3,
                "Elemental hen lost its eggs");
            var walker=scene.rail.parent.Find("Tower walk");
            var hoop=walker.Find("Harvest net/Net hoop");
            Frames(10);
            Check(hoop!=null && hoop.gameObject.activeInHierarchy &&
                hoop.GetComponent<MeshFilter>().sharedMesh!=null && walker.Find("Scooped hen").gameObject.activeSelf,
                "Missing net or bird during pickup");
            Check(PoseChannel(pip,"_Reach").w>.95f,"Pip never grasped the net");
            var low=game.Hoop;
            Frames(13);
            Check(game.Hoop.y<low.y && !walker.Find("Scooped hen").gameObject.activeSelf,
                "Hen did not lift and release eggs");
            Frames(18);
            Check(!hoop.gameObject.activeInHierarchy && game.NetTime==0,"Pickup did not clear");
            // Isolate the refill timer while Pip waits at the former perch.
            for(int i=0;i<339;i++)
            {
                game.Shots.Clear();
                Frames(1);
                if(i==298) Check(game.HensLeft==3 && !game.Flock[0].Present,"Rapid refill");
            }
            Check(game.HensLeft==4 && game.Flock[0].Live,"Timed refill");
            touch=oldTouch;

            Launch(0,false);
            Frames(95);
            int pulses=0;
            game.Damaged=()=>pulses++;
            // Let the first fireball hurt Pip in an empty lane. Bait the
            // second above a live hen, then move away before it lands.
            for(int i=0;i<300 && game.Health==game.FullLife;i++) Frames(1);
            Check(game.Health==4.5f && game.PlayerStatus.Latest==Element.Fire && pulses==1,"Initial burn or haptic missing");
            for(int i=0;i<60 && game.PlayerStatus.Latest==Element.Fire;i++) Frames(1);
            Check(game.Health==4 && game.HensLeft==4 && pulses==2,"Unexpected damage, haptic or unbaited roast");
            var bait=game.Flock[1];
            WalkTo(bait);
            for(int i=0;i<240 && game.Shots.Count==0;i++) Frames(1);
            Check(game.Shots.Count==1 && game.Shots[0].target==bait.x,"Fireball did not track Pip");
            for(int i=0;i<120 && game.Shots.Count>0;i++) Advance(1/60f,new Orders {destination=.66f});
            Check(bait.roasted>0 && game.Health==4 && game.HensLeft==3,"Collateral roast failed");
            WalkTo(bait);
            Check(game.Health==4 && bait.Present,"Automatic healing");
            Advance(1/60f,new Orders{pickup=true});
            Check(game.Health==4.5f && game.Eggs==5 && !bait.Present,"Half-heart roast failed");
            Check(game.Collected==0 && walker.Find("Scooped roast").gameObject.activeSelf,"Missing roast pickup");
            LateUpdate();
            Frames(15);
            Frames(1,0,true);
            var progress=game.Shots[game.Shots.Count-1].progress;
            Act(Choice.Pause);
            Act(Choice.Controls);
            Check(page==Page.Controls,"Controls unavailable while paused");
            Frames(30);
            Act(Choice.Close);
            Check(page==Page.Pause,"Controls resumed the battle early");
            Check(game.Shots[game.Shots.Count-1].progress==progress,"Paused flight advanced");
            Act(Choice.Resume);
            Frames(1);
            Check(game.ShotsFired==1,"Pause duplicated an egg");
            Act(Choice.Pause);
            Act(Choice.Settings);
            Check(page==Page.Settings,"Pause settings unavailable");
            Act(Choice.Close);
            Check(page==Page.Pause,"Settings resumed the battle");
            Act(Choice.Resume);
        }

        internal void CheckBattleReport()
        {
            if(book.Persistent || !Debug.isDebugBuild)
                throw new System.InvalidOperationException("Run battle report checks on an isolated debug profile.");
            void Expect(bool ok,string message)
            {
                if(!ok) throw new System.InvalidOperationException(message);
            }
            void ClearBattle()
            {
                Advance(.016f,default);
                Expect(game.SkipFight(),"Report fixture did not start");
                for(int i=0;i<110 && page==Page.Battle;i++) Advance(.016f,default);
                Expect(page==Page.Report && game.Claimed,"Missing report or unclaimed win");
                LateUpdate();
                Canvas.ForceUpdateCanvases();
            }
            Launch(0,true);
            var first=game;
            ClearBattle();
            var gold=progress.Gold;
            var earned=StarGoal.Win|StarGoal.Hearts;
            Expect(game.CurrentGoals==earned && game.SavedGoals==earned && save.InForge,
                "Win without accuracy did not preserve the forge and earned stars");
            Advance(.016f,default);
            Expect(progress.Gold==gold,"Report paid the win twice");
            FinishReport(true);
            Expect(page==Page.Battle && game!=first && game.Round==0 && save.InForge,
                "Replay replaced the campaign checkpoint");
            ClearBattle();
            FinishReport(false);
            Expect(page==Page.Upgrade && game==first && campaign && save.InForge,
                "Continue did not restore the pending upgrade");
            Act(Choice.Home);
        }

        // Start on the title after startup prompts have closed. Exercise the
        // real links so a miswired button cannot pass a route-only check.
        internal void CheckNavigation()
        {
            void Check(bool valid,string message)
            {
                if(!valid) throw new System.InvalidOperationException(message);
            }
            void CheckBalances()
            {
                hub.Render(page,scene.Width,progress,save.CanResume,audioBed.Enabled);
                var purse=GameObject.Find("Keep home/Dialog/Treasury");
                if(page==Page.Title)
                {
                    Check(!purse,"Title exposed resources before Play");
                    return;
                }
                Check(purse,"Missing balances on "+page);
                void Amount(string name,int expected)
                {
                    var t=purse.transform.Find(name+" balance").GetComponent<TMPro.TMP_Text>();
                    t.ForceMeshUpdate();
                    Check(t.text==expected.ToString("N0",System.Globalization.CultureInfo.InvariantCulture) &&
                        !t.isTextOverflowing,name+" clipped or stale on "+page);
                }
                Amount("Gold",progress.Gold);
                Amount("Ore",progress.Ore);
                Amount("Diamond",wallet.Balance);
            }
            void Press(string name,string panel="Keep home")
            {
                hub.Render(page,scene.Width,progress,save.CanResume,audioBed.Enabled);
                var node=GameObject.Find(panel+"/Dialog/"+name+" Button");
                var button=node?node.GetComponent<UnityEngine.UI.Button>():null;
                Check(button && button.IsInteractable(),"Missing control "+panel+"/"+name);
                button.onClick.Invoke();
            }
            var before=(save.CanResume,save.InForge,progress.Gold,progress.Ore,wallet.Balance,JsonUtility.ToJson(progress.Watch));
            Check(page==Page.Title,"Expected title");
            CheckBalances();
            var controls=hud.panels[(int)ScreenPanel.Title].GetComponentsInChildren<UnityEngine.UI.Button>();
            Check(controls.Length==1 && controls[0].name=="PLAY Button","Title must have one entry");
            Act(Choice.Atlas);
            Act(Choice.Campaign);
            Check(page==Page.Title,"Title shortcut skipped entry");
            controls[0].onClick.Invoke();
            Act(Choice.Enter);
            Act(Choice.Campaign);
            Check(page==Page.Home && game==null && !hub.Ready,"Entry launched a fight");
            hub.Settle();
            hub.Navigate(false,null,null,false);
            CheckBalances();
            const string plus="Treasury/Add resources";
            void Visit(string name,SkyAtlas.Tab target)
            {
                Press(name);
                Check(page==Page.Atlas && atlas.DestinationTab==target && game==null,name+" routed incorrectly");
                CheckBalances();
            }
            void ReadAndReturn(string button)
            {
                var selected=(atlas.DestinationTab,atlas.HasParent,atlas.Selected,atlas.SelectedStage);
                Press(button,"Sky atlas");
                Check(page==Page.Story && game==null,"Reading started a fight");
                Press("SKIP","The evening bell");
                Check(page==Page.Atlas && selected==(atlas.DestinationTab,atlas.HasParent,atlas.Selected,atlas.SelectedStage),
                    "Reader lost its place");
            }

#if EMBERKEEP_STUDY
            Check(!GameObject.Find("Keep home/Dialog/SHOP Button") &&
                !GameObject.Find("Keep home/Dialog/"+plus+" Button"),"Study exposed the Shop");
#else
            Visit("SHOP",SkyAtlas.Tab.Shop);
            Check(atlas.SelectedOffer==Goods.Mortar,"Shop did not open the catalog");
            Press("EXTRAS","Sky atlas");
            Check(atlas.SelectedOffer==Goods.Pass,"The Extras tab lost its product mapping");
            Press("SKINS","Sky atlas");
            for(int i=0;i<ProgressBook.Skins.Length;i++)
            {
                Press("Card gallery/Viewport/Cards/"+ProgressBook.Skins[i].name,"Sky atlas");
                Check(atlas.SelectedOffer==null && atlas.ShopSlot==i,"Skin mapped to store product "+i);
            }
            Press("Set sail","Sky atlas");
            Check(page==Page.Collection,"Missing Shop preview");
            collection.Render(page,scene.Width,.016f,true);
            Press("BACK","Outfit preview");
            Check(page==Page.Atlas && atlas.SelectedOffer==null && atlas.ShopSlot==ProgressBook.Skins.Length-1,
                "Leaving the preview lost the selected skin");
            Press("GEAR & SUPPLIES","Sky atlas");
            Check(atlas.SelectedOffer==Goods.Mortar,"Returning to Gear lost the selected offer");
            Press("HOME");
            void Supplies()
            {
                Visit(plus,SkyAtlas.Tab.Shop);
                Check(atlas.SelectedOffer==Goods.Materials && !atlas.HasParent,"Expected Smith's supplies");
            }
            Supplies();
            Press("Next","Sky atlas");
            Check(atlas.SelectedOffer==Goods.Guardian,"Could not browse from supplies");
            Supplies();
            // Simulate Android's first Back press and release within the same input update.
            var keyboard=InputSystem.AddDevice<Keyboard>("ShopBack");
            try
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.Update();
                InputFrame();
                Check(page==Page.Home,"First Shop Back did not return Home");
                InputSystem.Update();
                InputFrame();
                Check(page==Page.Home,"Shop Back also dismissed Home");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
#endif
            Visit("CAMPAIGN",SkyAtlas.Tab.Map);
            Check(!atlas.HasParent,"Campaign must open Books first");
            Check(!GameObject.Find("Sky atlas/Dialog/BONUS LEVEL Button"),"Separate escort picker is still visible");
            ReadAndReturn("Alternative");
            ReadAndReturn("Reading");
            Press("Island 3","Sky atlas");
            Check(atlas.HasParent && SkyRoute.Region(atlas.Selected)==2,"Book did not open its chapters");
            int chapter=atlas.Selected-SkyRoute.First(2)+1;
            int slot=atlas.SelectedStage;
            if(slot>0)
            {
                Press($"Chapter {chapter} Stage 1","Sky atlas");
                Check(atlas.SelectedStage==0 && game==null,"Selecting a stage launched combat");
                Press($"Chapter {chapter} Stage {slot+1}","Sky atlas");
                Check(atlas.SelectedStage==slot,"Could not reselect the saved stage");
            }
            if(atlas.Selected>progress.Next)
                Check(!GameObject.Find("Sky atlas/Dialog/Set sail Button").GetComponent<UnityEngine.UI.Button>().IsInteractable(),
                    "Locked chapter offered combat");
            var gallery=GameObject.Find("Sky atlas/Dialog/Card gallery").GetComponent<UnityEngine.UI.ScrollRect>();
            gallery.content.anchoredPosition=new Vector2(0,127);
            ReadAndReturn("Reading");
            Check(Mathf.Abs(gallery.content.anchoredPosition.y-127)<.5f,"Reader reset the scroll");
            Press("Card gallery/Viewport/Cards/Flock escort","Sky atlas");
            Check(atlas.EscortSelected && atlas.DestinationTab==SkyAtlas.Tab.Map && atlas.HasParent &&
                !GameObject.Find("Sky atlas/Dialog/Reading Button").activeInHierarchy && game==null,
                "Escort left the chapter gallery");
            Check(GameObject.Find("Sky atlas/Dialog/Set sail Button").GetComponent<UnityEngine.UI.Button>().IsInteractable()
                ==progress.CanEscort(2),"Escort ignored book eligibility");
            Press("Previous","Sky atlas");
            Check(!atlas.EscortSelected && atlas.Selected==SkyRoute.BeforeEscort(2) &&
                atlas.SelectedStage==SkyRoute.Stages(atlas.Selected)-1,"Expected the end of chapter 4");
            Press("Next","Sky atlas");
            Check(atlas.EscortSelected,"Stage navigation skipped the escort");
            Press("Next","Sky atlas");
            Check(!atlas.EscortSelected && atlas.Selected==SkyRoute.First(2)+4 && atlas.SelectedStage==0,
                "Escort changed chapter 5 numbering");
            ReadAndReturn("Reading");
            Press("BACK");
            Check(page==Page.Atlas && !atlas.HasParent && SkyRoute.Region(atlas.Selected)==2,"Back lost Book 3");
            Press("HOME");
            Visit("DAILY MISSIONS",SkyAtlas.Tab.Daily);
            if(!progress.Daily.Done)
            {
                Press("FIND FIGHT","Pip's sticker book");
                Check(atlas.HasParent && atlas.Selected==0 && game==null,"Expected a fight preview");
                ReadAndReturn("Reading");
                Press("BACK");
                Check(page==Page.Atlas && atlas.DestinationTab==SkyAtlas.Tab.Daily && !atlas.HasParent,"Lost Daily Missions");
            }
            Press("HOME");
            Visit("FORGE",SkyAtlas.Tab.Forge);
            var action=GameObject.Find("Sky atlas/Dialog/Set sail Button").GetComponent<UnityEngine.UI.Button>();
            Check(action.IsInteractable()==(atlas.ForgeOptions().ready>0),"Forge opened on an unavailable recipe");
#if !EMBERKEEP_STUDY
            Supplies();
#endif
            Press("HOME");
            Visit("NIGHT WATCH",SkyAtlas.Tab.Watch);
            Check(action.IsInteractable()==progress.WatchUnlocked,"Watch gate differs from Book 1 progress");
            if(progress.Watch!=null && progress.WatchUnlocked)
            {
                var run=progress.Watch;
                var label=action.GetComponentInChildren<TMPro.TMP_Text>().text;
                Check(label==(run.choosing?WatchRun.Describe(run.Offer(true)):"CONTINUE"),"Missing saved Watch action");
                if(!run.choosing)
                {
                    Press("Alternative","Sky atlas");
                    Check(atlas.Confirming && progress.Watch==run,"End Run skipped confirmation");
#if !EMBERKEEP_STUDY
                    CheckBalances();
                    Check(!GameObject.Find("Keep home/Dialog/"+plus+" Button").GetComponent<UnityEngine.UI.Button>()
                        .IsInteractable(),"Resource shortcut bypassed confirmation");
#endif
                    Press("BACK");
                    Check(!atlas.Confirming && progress.Watch==run,"Back abandoned the run");
                }
            }
            atlas.Back();
            CheckBalances();
            Check(page==Page.Home && before==(save.CanResume,save.InForge,progress.Gold,progress.Ore,wallet.Balance,JsonUtility.ToJson(progress.Watch)),
                "Browsing changed the save, balances or Watch");
        }

#if EMBERKEEP_CHECK
        IEnumerator Capture(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../..",name+".png"));
            File.WriteAllBytes(path,image.EncodeToPNG());
            Destroy(image);
            Debug.Log("Captured "+name);
        }

        IEnumerator Playtest()
        {
            yield return null;
            scene.Resize();
            Advance(.055f,default);
            yield return Capture("Title");
            CheckNavigation();
            yield return Capture("Home");
            Act(Choice.Guide);
            yield return Capture("Guide");
            Act(Choice.Close);
            CheckCombat();
            Act(Choice.Play);
            const float dt=1/60f;
            for(int i=0;i<130;i++) Advance(dt,default);
            Act(Choice.Pause);
            float paused=game.Time;
            Advance(.05f,default);
            bool froze=game.Time==paused;
            yield return Capture("Pause");
            Act(Choice.Resume);

            bool[] captured=new bool[Encounter.All.Length];
            int upgrades=0;
            bool defensive=scene.Width>1800;
            bool farmed=false, shieldSeen=false;
            var pilot=new Pilot();
            for(int i=0;i<48000 && page==Page.Battle;i++)
            {
                var orders=pilot.Decide(game,dt);
                int eggs=game.Eggs;
                Advance(dt,orders);
                bool danger=game.Shots.Exists(p=>p.spell==Spell.Fire);
                if(!captured[game.Round] && danger && game.Elapsed>2.97f)
                {
                    captured[game.Round]=true;
                    yield return Capture("Round"+(game.Round+1));
                }
                if(game.Eggs>eggs && !farmed)
                {
                    farmed=true;
                    yield return Capture("Pickup");
                }
                if(game.Guard>.24f && game.Returns>0 && !shieldSeen)
                {
                    shieldSeen=true;
                    yield return Capture("Shield");
                }
                if(page==Page.Report) FinishReport(false);
                if(page==Page.Upgrade)
                {
                    upgrades++;
                    Debug.Log("Round cleared at "+game.Elapsed+"s with "+game.Health+" hearts.");
                    yield return Capture("Forge"+upgrades);
                    Act(defensive?Choice.Second:Choice.First);
                }
                if(i%90==0) yield return null;
            }
            bool won=farmed && game.ShotsHit>0 && game.Phase==Phase.Victory && upgrades==Encounter.All.Length-1 && game.Returns>0 &&
                (defensive?game.FullLife==6 && game.CooldownMax==Siege.SwiftSeconds:game.FullLife==5);
            Debug.Log($"Playtest win={won} accuracy={game.Accuracy} total={game.Score} reflects={game.Returns}");
            yield return Capture("Result");
            Act(Choice.Play);
            if(won && page!=Page.Atlas) throw new System.InvalidOperationException("Victory did not open the world map");
            Act(Choice.Home);
            Act(Choice.Play);
            for(int i=0;i<2400 && page==Page.Battle;i++) Advance(dt,default);
            bool lost=game?.Phase==Phase.Defeat && game.Health==0;
            yield return Capture("Defeat");
            Act(Choice.Play);
            bool ok=won && lost && froze && game?.Health==5 && game.Score==0 && page==Page.Battle;
            Debug.Log($"Playtest defeat={lost} pause={froze} overall={ok}");
            Application.Quit(ok?0:1);
        }
#endif
    }
}
#endif
