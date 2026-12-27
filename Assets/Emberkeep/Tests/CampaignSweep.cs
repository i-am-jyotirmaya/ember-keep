#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System;
using System.IO;
using UnityEngine;

namespace Emberkeep
{
    public sealed partial class EmberGame
    {
        // Run in a disposable Play Mode session. Independent progress and RNG for
        // each pass. Pilot samples the rendered rigs, never their future poses.
        internal void CampaignSweep(string name,int passes,int firstPass=0)
        {
            enabled=false;
            StartCoroutine(Sweep(name,passes,firstPass));
        }

        static IEnumerable<Mission> Schedule()
        {
            for(int chapter=0;chapter<SkyRoute.Count;chapter++)
            {
                int region=SkyRoute.Region(chapter);
                for(int stage=0;stage<SkyRoute.Stages(chapter);stage++)
                    yield return SkyRoute.Stage(chapter,stage);
                if(chapter==SkyRoute.BeforeEscort(region)) yield return SkyRoute.FlockEscort(region);
            }
        }

        IEnumerator Sweep(string name,int passes,int firstPass)
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
            using var csv=new StreamWriter(Path.Combine("Temp",Path.GetFileName(name)+".csv"));
            csv.AutoFlush=true;
            csv.WriteLine("pass,book,mission,stage,trial,opponent,try,result,seconds,hearts,accuracy,shots,returns,pickups,dry,remaining,lost,rescued,interrupts,goals,cleared,mortar,shield");
            for(int run=firstPass;run<firstPass+passes;run++)
            {
                var save=new SkyProgress(new ProgressBook(false));
                // Less frequent decisions and larger pointing error on alternating passes.
                int ticks=run%2==0?10:16;
                int error=run%2==0?15:38;
                bool blocked=false;
                foreach(var m in Schedule())
                {
                    if(blocked) break;
                    foreach(var gear in new[]{Gear.Mortar,Gear.Shield,Gear.Armor,Gear.Basket,Gear.Companion,Gear.Carriage})
                        save.Craft(gear);
                    for(int attempt=1;attempt<=4;attempt++)
                    {
                        int seed=1234+run*19331+m.number*71+m.stage*13+attempt;
                        var noise=new System.Random(seed);
                        var duel=new Siege(scene.ResolveEgg,seed,save.Wallet,m.number-1,save,m)
                        {
                            PrepareCast=scene.ProjectDragon,
                            CreditHits=hits=>save.Credit(hits,m)
                        };
                        var pilot=new Pilot();
                        scene.Show(duel);
                        float dry=0;
                        while((duel.Phase==Phase.Arrival || duel.Phase==Phase.Fight) && duel.Elapsed<120)
                        {
                            var input=pilot.Decide(duel,ticks*.01f);
                            if(input.firing && input.aimPoint.HasValue)
                            {
                                var aim=input.aimPoint.Value;
                                aim.x=Mathf.Clamp01(aim.x+noise.Next(-error,error+1)/duel.Width);
                                aim.y=Mathf.Clamp(aim.y+noise.Next(-error,error+1),0,689);
                                input.aimPoint=aim;
                            }
                            scene.Aim(duel,input);
                            for(int t=0;t<ticks;t++)
                            {
                                if(duel.Phase!=Phase.Arrival && duel.Phase!=Phase.Fight) break;
                                if(duel.Eggs==0) dry+=.01f;
                                duel.Step(.01f,input);
                                input.firing=input.pickup=input.guard=false;
                            }
                            scene.Show(duel);
                            if(timer.ElapsedMilliseconds>160)
                            {
                                yield return null;
                                timer.Restart();
                            }
                        }
                        bool won=duel.Phase==Phase.Falling;
                        if(won) save.Reward(duel);
                        var result=won?"win":duel.Phase==Phase.Defeat?"loss":"timeout";
                        csv.WriteLine(FormattableString.Invariant($"{run},{m.region+1},{m.number},{(duel.Escorting?0:m.stage+1)},{(m.boss?"Boss":m.trial.ToString())},{m.fight.Label},{attempt},{result},{duel.Elapsed:F1},{duel.Health},{duel.RoundAccuracy},{duel.ShotsFired},{duel.Returns},{duel.Pickups},{dry:F1},{duel.Enemy},{duel.LostHens},{duel.Rescued},{duel.Interrupts},{(int)duel.CurrentGoals},{save.Cleared},{save.Rank(Gear.Mortar)},{save.Rank(Gear.Shield)}"));
                        if(won) break;
                        // Do not simulate later books with gear stuck at an old unlock.
                        if(attempt==4 && !duel.Escorting) blocked=true;
                    }
                }
            }
        }
    }
}
#endif
