using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // This panel reads the completed round before the forge, story or map
    // replaces it. Only the reward code writes stars or pays out supplies.
    internal sealed class BattleReport
    {
        readonly GildedPanel ui;
        readonly TMP_Text heading,subtitle,summary,reminder;
        readonly TMP_Text[] values=new TMP_Text[4], goals=new TMP_Text[3], states=new TMP_Text[3];
        readonly RawImage[] icons=new RawImage[3];
        readonly Button replay,next;
        readonly Material pending;

        internal BattleReport(Hud hud,Action<bool> finish)
        {
            ui=new GildedPanel(hud,"Battle report");
            pending=new Material(Resources.Load<Shader>("Emberkeep/PendingGoal"));
            hud.destroyCancellationToken.Register(()=>UnityEngine.Object.Destroy(pending));
            TMP_Text Line(string name,int color,int y,int w,int size,bool bold=false)
            {
                var label=ui.Text(name,color,bold);
                Type(label,0,y,w,size+20,size);
                return label;
            }
            heading=Line("Outcome",Gold,309,790,57,true);
            subtitle=Line("Encounter",White,250,867,29);
            Box(ui.Art("Stats wash",hud.effects.glow,0x203e67),0,155,970,147);
            string[] captions={"SCORE","HITS / SHOTS","REFLECTS","TIME"};
            for(int i=0;i<4;i++)
            {
                int x=219*i-328;
                var title=ui.Text(captions[i],Aqua,true);
                title.text=captions[i];
                Type(title,x,184,206,39,24);
                values[i]=ui.Text("Value "+i,White,true);
                Type(values[i],x,136,206,62,43);
                if(i>0) Box(ui.Art("Divider",hud.effects.spark,Gold),x-110,155,14,20);
            }
            summary=Line("Star progress",Gold,64,923,32,true);
            for(int i=0;i<3;i++)
            {
                int y=1-67*i;
                Box(ui.Art("Rule",null,0x3b5276),0,y+34,896,2);
                icons[i]=ui.Art("Goal "+(i+1),null);
                Box(icons[i],-413,y,51,51);
                var text=goals[i]=ui.Text("Requirement "+(i+1),White);
                Type(text,-82,y,590,58,31);
                text.alignment=TextAlignmentOptions.Left;
                var state=states[i]=ui.Text("Outcome "+(i+1),Aqua,true);
                Type(state,335,y,212,58,28);
                state.alignment=TextAlignmentOptions.Right;
            }
            reminder=Line("Replay hint",White,-214,922,27);
            replay=ui.Link("REPLAY",()=>finish(true));
            next=ui.Link("CONTINUE",()=>finish(false),true);
            Fit(replay,-216,-298,396,92,34);
        }

        internal void Show(Siege g,SkyProgress progress,string loot)
        {
            var m=g.Mission;
            heading.text=m.watch?"WAVE CLEARED":g.Escorting?"FLOCK ESCORT":g.StarStage?"CHAPTER CLEARED":"STAGE CLEARED";
            int chapter=m.watch?0:m.number-SkyRoute.First(m.region);
            subtitle.text=(m.watch?$"Night Watch   •   Wave {m.number}":g.Escorting?$"Book {m.region+1}":
                $"Book {m.region+1}   •   Chapter {chapter}   •   {m.title}")+
                (string.IsNullOrEmpty(loot)?"":"    <color=#FFDA80>"+loot+"</color>");
            values[0].text=g.RoundScore.ToString("N0");
            values[1].text=$"{g.RoundHits} / {g.RoundShots}";
            values[2].text=g.RoundReturns.ToString();
            values[3].text=TimeSpan.FromSeconds(g.Elapsed).ToString(@"m\:ss");
            string hearts=$"{g.Health:0.#} hearts, {g.ReviveCount} revive"+(g.ReviveCount==1?"":"s");
            void Row(int i,string label,string state,bool earned,KeeperIcon icon=KeeperIcon.Star)
            {
                KeeperIcons.Set(icons[i],icon);
                icons[i].material=earned?null:pending;
                goals[i].text=label;
                states[i].text=state;
                states[i].color=C(earned?0x7af7c7:0xffac92);
            }
            if(g.StarStage)
            {
                int saved=g.Escorting?progress.EscortStars(m.region):progress.Stars(m.number-1);
                int count=0;
                void Goal(int i,StarGoal goal,string description)
                {
                    bool hit=(g.CurrentGoals&goal)!=0;
                    if(hit) count++;
                    Row(i,description,hit?"ACHIEVED":(g.SavedGoals&goal)!=0?"MISSED • SAVED":"MISSED",hit);
                }
                Goal(0,StarGoal.Win,g.Escorting?$"Save 2 hens   •   {g.Rescued} safe":
                    g.Bells?$"Play {m.BellGoal} notes   •   {g.Rung} played":"Win the battle");
                Goal(1,StarGoal.Accuracy,g.Escorting?$"Save all 3 hens   •   {g.Rescued} safe":
                    $"Reach {SkyProgress.StarAccuracy}% accuracy   •   {g.RoundAccuracy}%");
                Goal(2,StarGoal.Hearts,g.Escorting?$"Interrupt 2 casts   •   {g.Interrupts} interrupted":
                    $"{SkyProgress.StarHearts}+ hearts, no revives   •   {hearts}");
                summary.text=$"{count} / 3 THIS BATTLE     •     {saved} / 3 STARS SAVED";
                reminder.text=saved==3?"All three stars are yours to keep.":
                    "Replay for the missing stars. You keep every star you earn.";
            }
            else
            {
                int stages=m.watch?0:SkyRoute.Stages(m.number-1);
                summary.text=m.watch?"NIGHT WATCH":$"STAGE {m.stage+1} OF {stages}";
                Row(0,"Accuracy",g.RoundAccuracy+"%",true,KeeperIcon.Target);
                Row(1,"Hearts remaining",g.Health.ToString("0.#"),true,KeeperIcon.Heart);
                Row(2,"Revives used",g.ReviveCount.ToString(),true,KeeperIcon.Shield);
                reminder.text=m.watch?"Night Watch waves do not award chapter stars.":
                    $"Earn all three chapter stars on stage {stages}.";
            }
            replay.gameObject.SetActive(g.StarStage);
            Fit(next,g.StarStage?216:0,-298,396,92,34);
            ui.root.SetActive(true);
            ui.root.transform.SetAsLastSibling();
        }

        internal void Layout(float width) => ui.Resize(width);
        internal void Close() => ui.root.SetActive(false);
    }
}
