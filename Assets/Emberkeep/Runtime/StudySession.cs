#if EMBERKEEP_STUDY || UNITY_EDITOR
using System;
using UnityEngine;

namespace Emberkeep
{
    internal sealed class StudySession
    {
        readonly string install,version,arm;
        readonly Action<StudyEvent> send;
        readonly Func<long> now;
        readonly SkyProgress progress;
        readonly ProgressBook book;
        string session,attempt="",parent="",mode="menu",band="unknown",blocked;
        int sequence,mission,stage,region,trial,gear,errors,lastPage=-1,frames;
        int catches,shots,hits,returns,kills,revives,gems,awards,skins,gold,ore,diamonds,stars;
        long away;
        double elapsed,play,sample;
        float position,cooldown;
        bool focused=true,paused,ended,firstAction,firstKill,dead,done,playing,resuming,moved,lastStand,retry;
        Siege duel;
        Page? screen;
        Practice.Step? lesson;
        internal bool Background => !focused || paused;
        internal static long Utc() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        static string Id() => Guid.NewGuid().ToString("N");

        internal StudySession(string id,string app,string variant,bool first,SkyProgress profile,ProgressBook collection,
            Action<StudyEvent> sink,Func<long> clock=null)
        {
            install=id; version=app; arm=variant; send=sink; now=clock??Utc;
            progress=profile; book=collection;
            Economy(true);
            Start(first?"opt_in":"launch");
            if(first) Emit("first_observed");
        }

        void Start(string why)
        {
            session=Id();
            sequence=errors=frames=0;
            elapsed=play=sample=0;
            firstAction=firstKill=false;
            band="unknown";
            screen=null;
            Emit("session_started",why);
        }

        internal void Emit(string kind,string detail="",int value=0)
        {
            if(ended) return;
            send(new StudyEvent {
                install=install,version=version,arm=arm,session=session,id=Id(),seq=++sequence,utc=now(),
                elapsed=(long)(elapsed*1000),play=(long)(play*1000),kind=kind,detail=detail,value=value,
                mode=mode,attempt=attempt,parent=parent,mission=mission,stage=stage,book=region,trial=trial,
                cleared=progress.Cleared,best=progress.Best,gear=gear,band=band,
                enemy=duel?.Enemy??0,hearts=Mathf.RoundToInt((duel?.Health??0)*2),
                eggs=duel?.Eggs??0,cooldown=Mathf.RoundToInt((duel?.Cooldown??0)*1000)
            });
        }

        internal void Visibility(bool? focus=null,bool? pause=null)
        {
            bool old=Background;
            if(focus.HasValue) focused=focus.Value;
            if(pause.HasValue) paused=pause.Value;
            if(Background==old) return;
            if(Background)
            {
                away=now();
                Emit("application_backgrounded");
                return;
            }
            if(now()-away>=1800000)
            {
                Emit("session_ended","timeout");
                Start("resume");
                resuming=playing; playing=false;
            }
            Emit("application_resumed");
        }

        internal void Quit()
        {
            Emit("session_ended","quit");
            ended=true;
        }

        internal void Error(string reason)
        {
            if(!Background && errors++<5) Emit("application_error",reason);
        }

        void Action(string name)
        {
            if(!firstAction && name is "move" or "fire" or "catch" or "guard")
            {
                firstAction=true;
                Emit("first_meaningful_interaction",name);
            }
            Emit("ability_used",name);
        }

        internal void FinishLesson(bool ready)
        {
            if(duel==null || !duel.Practice || done) return;
            Emit(ready?"tutorial_completed":"tutorial_skipped");
            done=true;
        }

        internal void Retrying() => retry=dead;

        void Leave(string reason)
        {
            if(duel!=null && !done)
            {
                if(duel.Practice) Emit("tutorial_abandoned","home");
                else Emit("level_abandoned",reason);
            }
            duel=null;
            mission=region=stage=trial=0;
            parent=attempt="";
            mode="menu";
            retry=dead=playing=false;
        }

        void Enter(Siege g,bool campaign,bool replay)
        {
            var m=g.Mission;
            string route=g.Practice?"practice":m.watch?"watch":campaign?"campaign":
                m.trial.ToString()=="Escort"?"escort":"map";
            string previous=retry && mode==route && mission==m.number && stage==m.stage ? attempt : "";
            Leave(previous!=""?"retry":dead?"loss":"exit");
            resuming=false; mode=route; parent=previous; attempt=Id(); duel=g;
            mission=m.number; stage=m.stage; trial=(int)m.trial; region=m.region;
            done=moved=lastStand=false;
            position=g.Player; cooldown=g.Cooldown;
            catches=g.Pickups; shots=g.ShotsFired; hits=g.ShotsHit; returns=g.Returns; kills=g.Kills;
            revives=g.ReviveCount; gems=g.DiamondRevives;
            lesson=null; blocked=null;
            if(g.Practice) Emit("tutorial_started",replay?"replay":"initial");
            else
            {
                if(parent!="") Emit("retry_initiated");
                Emit("level_started",parent!=""?"retry":"fresh");
                if(m.boss) Emit("boss_encountered");
            }
        }

        void Combat(Siege g,Practice.Step step,bool moving)
        {
            if(g.Practice && lesson!=step)
            {
                lesson=step;
                Emit("tutorial_step",step.ToString().ToLowerInvariant());
                if(step==Practice.Step.Ready) FinishLesson(true);
            }
            if(g.ReviveCount>revives)
            {
                Emit("revive",g.DiamondRevives>gems?"gems":"rewarded");
                revives=g.ReviveCount; gems=g.DiamondRevives;
                dead=false;
            }
            if(!moved && moving && Mathf.Abs(position-g.Player)>.0001f) { Action("move"); moved=true; }
            position=g.Player;
            if(g.Cooldown>cooldown+.01f) Action("guard");
            cooldown=g.Cooldown;
            if(g.Returns>returns)
            {
                Action("reflect");
                if(g.Notice=="HEN SAVED!") Action("rescue");
            }
            if(g.Pickups>catches) Action("catch");
            if(g.ShotsFired>shots) Action("fire");
            if(g.ShotsHit>hits) Action("hit");
            // The tap releasing Skip can also reach an arriving dragon in
            // the same frame. Do not classify that UI gesture as a missed shot.
            if(g.Phase==Phase.Fight && g.BlockedShot!=null && blocked!=g.BlockedShot)
                Emit("release_blocked",g.BlockedShot switch {
                    "STOP TO AIM"=>"moving","NO AMMO"=>"empty","STUNNED" or "JAMMED"=>"disabled",_=>"early"});
            blocked=g.BlockedShot;
            catches=g.Pickups; shots=g.ShotsFired; hits=g.ShotsHit; returns=g.Returns;
            if(g.Practice || done) return;
            if(!firstKill && g.Kills>kills && mode!="escort" && g.Mission.trial.ToString()!="Bells")
            {
                firstKill=true;
                Emit("first_enemy_defeated");
            }
            kills=g.Kills;
            if(g.Mission.boss && !lastStand && g.LastStand) { lastStand=true; Emit("boss_phase","last_stand"); }
            if(g.Phase==Phase.Defeat && !dead)
            {
                dead=true;
                Emit("player_death",g.NestLost?"nest":g.FatalElement switch {
                    null=>"burn",Element.Plain=>"impact",_=>g.FatalElement.Value.ToString().ToLowerInvariant()});
            }
            if(g.Phase is Phase.Falling or Phase.Forge or Phase.Victory)
            {
                if(g.Mission.boss) Emit("boss_defeated");
                Emit("level_completed");
                done=true;
            }
        }

        // Observe net credits and ownership changes after mutation, never hydration.
        void Economy(bool initial)
        {
            void Delta(ref int old,int current,string resource)
            {
                if(!initial && current!=old) Emit(current>old?"reward_received":"resource_spent",resource,Math.Abs(current-old));
                old=current;
            }
            Delta(ref gold,progress.Gold,"gold");
            Delta(ref ore,progress.Ore,"ore");
            Delta(ref diamonds,progress.Wallet.Balance,"diamonds");
            int ranks=0;
            for(int i=0;i<SkyProgress.Equipment.Length;i++) ranks+=progress.Rank((Gear)i);
            if(!initial && ranks>gear) Emit("item_unlocked","gear",ranks-gear);
            gear=ranks;
            for(int i=0;i<ProgressBook.Awards.Length;i++)
                if((awards&(1<<i))==0 && book.HasAward(i))
                { awards|=1<<i; if(!initial) Emit("achievement_unlocked","award",i); }
            for(int i=0;i<ProgressBook.Skins.Length;i++)
                if((skins&(1<<i))==0 && book.HasSkin(i))
                { skins|=1<<i; if(!initial) Emit("item_unlocked","skin",i); }
            if(initial || duel?.Phase==Phase.Falling && !done)
            {
                int total=0;
                for(int i=0;i<SkyRoute.Count;i++) total+=progress.Stars(i);
                if(!initial && total>stars) Emit("achievement_unlocked","stars",total-stars);
                stars=total;
            }
        }

        internal void Frame(double dt,Page page,int story,Siege g,bool campaign,bool replay,Practice.Step step,bool moving)
        {
            if(Background || ended) return;
            elapsed+=dt;
            if(page==Page.Battle && g!=null && (g!=duel || g.Mission.number!=mission || g.Mission.stage!=stage))
                Enter(g,campaign,replay);
            if(screen!=page)
            {
                if(page is Page.Title or Page.Home or Page.Atlas) Leave(dead?"loss":"home");
                screen=page;
                Emit("screen",page.ToString().ToLowerInvariant());
                lastPage=-1;
            }
            if(page==Page.Story && story>=0 && lastPage!=story) { lastPage=story; Emit("story_page","",story); }
            if(page!=Page.Battle || g==null)
            {
                if(!done && duel!=null && page==Page.Result) Combat(duel,step,false);
                if(dt>0 && page!=Page.Story && page!=Page.Pause) Economy(false);
                return;
            }
            // Pip's dialogue, story and the post-hit transition are foreground time only.
            bool active=g.Phase==Phase.Fight && (!g.Practice || step<Practice.Step.Ready);
            if(!playing && active)
            {
                Emit("gameplay_started",resuming?"resume":"entry");
                playing=true;
            }
            if(dt>0 && active)
            {
                play+=dt;
                sample+=dt;
                frames++;
                if(sample>=10)
                {
                    double fps=frames/sample;
                    string next=fps<25?"slow":fps<45?"fair":"smooth";
                    bool degraded=next=="slow" && band!=next;
                    band=next;
                    Emit("performance_sample","",Math.Min(240,(int)Math.Round(fps)));
                    if(degraded) Emit("performance_degradation");
                    frames=0; sample=0;
                }
            }
            if(g.Phase==Phase.Falling && !done || g.Wallet==progress.Wallet && diamonds!=g.Wallet.Balance)
                Economy(false);
            Combat(g,step,moving);
        }
    }
}
#endif
