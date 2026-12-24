using UnityEngine;

namespace Emberkeep
{
    public sealed partial class EmberGame
    {
        SkyProgress progress;
        SkyAtlas atlas;
        KeeperStore store;
        string lastLoot;
        bool singleDuel;

        void OpenAtlas(int index=-1,bool won=false,bool night=false,bool library=false,int selectedStage=-1)
        {
            if(game!=null && game.Mission.watch && game.Phase==Phase.Defeat) progress.EndWatch();
            int hitRate=won && game!=null?game.RoundAccuracy:-1;
            afterPractice=null;
            game=null;
            singleDuel=campaign=false;
            fx.Reset();
            Change(Page.Atlas);
            atlas.Open(index,won || selectedStage>0?lastLoot:"",won,night,library,selectedStage,hitRate);
        }

        void StageWon(Mission mission)
        {
            if(mission.watch) { OpenAtlas(progress.Next,true,true); return; }
            int index=mission.number-1;
            if(mission.stage+1<SkyRoute.Stages(index))
                OpenAtlas(index,selectedStage:mission.stage+1);
            else if(mission.boss && mission.region==0)
                Chapter(8,()=>OpenAtlas(index,true));
            else if(mission.boss && Chronicles.Start(mission.region,10)<Chronicles.Last(mission.region))
            {
                // Final art and text are displayed by the book-complete card.
                Change(Page.Story);
                story.Open(mission.region,Chronicles.Start(mission.region,10),Chronicles.Last(mission.region)-1,
                    ()=>OpenAtlas(index,true));
            }
            else OpenAtlas(index,true);
        }

        void ReadBook(int region,bool continuous,bool library,int chapter)
        {
            int selection=atlas.Selected;
            lastLoot="";
            Change(Page.Story);
            int first=chapter<=0?0:Chronicles.Start(region,chapter);
            int last=chapter<0?Chronicles.Last(region):Chronicles.End(region,chapter);
            int selectionStage=atlas.SelectedStage;
            story.Open(region,first,last,()=>OpenAtlas(selection,library:library,selectedStage:selectionStage),true,continuous);
        }

        // A chapter selected from the map is a single duel. The original sequential
        // campaign retains its independent forge choices and resumable checkpoint.
        void SelectStage(int index,int stage)
        {
            if(index==-2) { ResumeCampaign(); return; }
            if(index==-1)
            {
                var run=progress.Watch;
                if(run!=null && !run.choosing) LaunchMission(SkyRoute.Wave(run.seed,run.wave));
                return;
            }
            if(index<0 || index>progress.Next || stage<0 || stage>progress.Furthest(index)) return;
            if(index==0 && FirstTime) { NewCampaign(); return; }
            var mission=SkyRoute.Stage(index,stage);
            int chapter=index-SkyRoute.First(mission.region);
            int first=chapter==0?0:Chronicles.Start(mission.region,chapter);
            int end=Chronicles.End(mission.region,chapter);
            if(stage==0 && index>=progress.Cleared && first>=0 && end>=first)
            {
                Change(Page.Story);
                story.Open(mission.region,first,end,()=>LaunchMission(mission));
            }
            else LaunchMission(mission);
        }

        void LaunchMission(Mission m)
        {
            campaign=false;
            singleDuel=!m.watch && m.region==0;
            startLevel=m.number-1;
            game=EncounterGame(startLevel,wallet,m);
            game.CreditHits=hits=>progress.Credit(hits,m);
            previousBest=best;
            lastLoot="";
            fx.Reset();
            Change(Page.Battle);
            audioBed.Play(Cue.Start);
        }

        bool JourneyResult()
        {
            if(game==null || page!=Page.Result) return false;
            if(game.Phase==Phase.Victory)
            {
                OpenAtlas(7,true);
                return true;
            }
            if(!game.Expedition && !singleDuel) return false;
            if(game.Mission.watch) OpenAtlas(night:true);
            else LaunchMission(game.Mission);
            return true;
        }
    }
}
