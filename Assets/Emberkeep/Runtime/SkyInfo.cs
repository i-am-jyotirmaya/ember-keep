using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed partial class SkyAtlas
    {
        const int InfoSize=44, InfoGap=62, MarkSpace=44;
        RectTransform infoStrip;
        readonly float[] noteWidths=new float[4];
        readonly TMP_Text[] notes=new TMP_Text[4];
        readonly RawImage[] symbols=new RawImage[4], dividers=new RawImage[3];
        readonly RawImage[] ticks=new RawImage[3], circles=new RawImage[3];
        readonly TMP_Text[] unknown=new TMP_Text[3];

        // A fixed, non-interactive caption below the scroll view. The first
        // group names the kind of information. The rest are individual facts.
        void MakeInfo()
        {
            var strip=ImageAt(ui.dialog,"Information strip",null,0,-382,1500,74,0x101b39);
            var root=infoStrip=strip.rectTransform;
            ImageAt(root,"Wash",ink.glow,0,0,1498,74,0x1d3760);
            for(int side=-1;side<=1;side+=2)
            {
                ImageAt(root,"Fine rule",null,0,side*36,1500,2,0x51618a);
                ImageAt(root,"Filigree",null,side*719,0,43,2,0xb68a4a);
                ImageAt(root,"Finial",ink.spark,side*696,0,21,26,Gold);
            }
            for(int i=0;i<notes.Length;i++)
            {
                var label=notes[i]=Label(i==0?"Category":"Detail "+i,0,0,1,60,27,i==0?Gold:White,i==0);
                label.transform.SetParent(root,false);
                symbols[i]=ImageAt(root,"Symbol "+i,null,0,0,InfoSize,InfoSize);
                if(i==0) continue;
                int goal=i-1;
                var name=i==1?"Win":i==2?"Accuracy":"Hearts";
                ticks[goal]=ImageAt(root,name+" tick",goalTick,0,0,36,36);
                circles[goal]=ImageAt(root,name+" pending",ink.ring,0,0,28,28,0x8593a7);
                var question=unknown[goal]=Label(name+" unknown",0,0,36,44,29,Gold,true);
                question.transform.SetParent(root,false);
                question.text="?";
                var divider=dividers[i-1]=ImageAt(root,"Diamond",ink.spark,0,0,i==1?22:16,i==1?26:20,Gold);
                if(i==1)
                    for(int side=-1;side<=1;side+=2)
                        ImageAt(divider.transform,"Accent",null,0,side*17,2,11,0xc2904d);
            }
        }

        void Info(KeeperIcon icon,string category,string message) =>
            Info((icon,category),(null,message));

        void Info(params (KeeperIcon? icon,string text)[] parts) => LayoutInfo(false,parts);

        void LayoutInfo(bool completed,params (KeeperIcon? icon,string text)[] parts)
        {
            // Measure at design size only when the selection or store status changes.
            // The whole dialog already scales to the phone's safe area.
            float width=0;
            for(int i=0;i<notes.Length;i++)
            {
                bool used=i<parts.Length;
                notes[i].gameObject.SetActive(used);
                symbols[i].gameObject.SetActive(used && parts[i].icon.HasValue);
                if(i>0)
                {
                    dividers[i-1].gameObject.SetActive(used);
                    ticks[i-1].gameObject.SetActive(false);
                    circles[i-1].gameObject.SetActive(false);
                    unknown[i-1].gameObject.SetActive(false);
                    notes[i].color=C(White);
                    symbols[i].material=null;
                    symbols[i].color=Color.white;
                }
                if(!used) continue;
                var t=notes[i];
                t.text=parts[i].text;
                noteWidths[i]=t.GetPreferredValues(t.text,Mathf.Infinity,Mathf.Infinity).x+6;
                width+=noteWidths[i];
            }
            float reserved=(parts.Length-1)*InfoGap;
            if(completed) reserved+=3*MarkSpace;
            foreach(var part in parts) if(part.icon.HasValue) reserved+=InfoSize+12;
            float scale=Mathf.Min(1,(1350-reserved)/width);
            float x=-(width*scale+reserved)*.5f;
            for(int i=0;i<parts.Length;i++)
            {
                if(i>0)
                {
                    dividers[i-1].rectTransform.anchoredPosition=new Vector2(x+InfoGap*.5f,0);
                    x+=InfoGap;
                }
                if(parts[i].icon is KeeperIcon icon)
                {
                    KeeperIcons.Set(symbols[i],icon);
                    symbols[i].rectTransform.anchoredPosition=new Vector2(x+InfoSize*.5f,0);
                    x+=InfoSize+12;
                }
                var t=notes[i];
                float w=noteWidths[i]*scale;
                Box(t,x+w*.5f,0,w,60);
                x+=w;
                if(completed && i>0)
                {
                    var center=new Vector2(x+MarkSpace*.5f+3,0);
                    ticks[i-1].rectTransform.anchoredPosition=center;
                    circles[i-1].rectTransform.anchoredPosition=center;
                    unknown[i-1].rectTransform.anchoredPosition=center;
                    x+=MarkSpace;
                }
            }
        }

        void StarGoals(int chapter,bool escort=false)
        {
            var earned=escort?progress.EscortGoals(Region):progress.Goals(chapter);
            int stars=escort?progress.EscortStars(Region):progress.Stars(chapter);
            bool legacy=stars==2 && earned==StarGoal.Win;
            string heading=stars==0?"1 STAR PER GOAL":$"{stars} OF 3 STARS";
            if(legacy) heading+="\n<size=75%>Replay to confirm</size>";
            else if(stars is 1 or 2) heading+="\n<size=75%>Stars carry over</size>";
            if(escort) LayoutInfo(stars>0,(KeeperIcon.Star,heading),(KeeperIcon.Trophy,"Save 2 hens"),
                (KeeperIcon.Hen,"Save all 3"),(KeeperIcon.Target,"Interrupt 2 casts"));
            else LayoutInfo(stars>0,(KeeperIcon.Star,heading),
                 (KeeperIcon.Trophy,"Win"),
                 (KeeperIcon.Target,$"{SkyProgress.StarAccuracy}%+ accuracy"),
                 (KeeperIcon.Heart,$"Finish with {SkyProgress.StarHearts}+ hearts, no revives"));
            if(stars==0) return;
            void Mark(int slot,StarGoal goal)
            {
                if((earned&goal)!=0) ticks[slot].gameObject.SetActive(true);
                else if(legacy) unknown[slot].gameObject.SetActive(true);
                else
                {
                    circles[slot].gameObject.SetActive(true);
                    notes[slot+1].color=C(0xa2adbf);
                    symbols[slot+1].material=pendingGoal;
                    symbols[slot+1].color=C(0xc4c9d1);
                }
            }
            Mark(0,StarGoal.Win);
            Mark(1,StarGoal.Accuracy);
            Mark(2,StarGoal.Hearts);
        }

        // The original campaign goes straight to an upgrade or victory panel.
        // Share the same strip there, under the panel that owns its visibility.
        internal void ReturnGoals()
        {
            if(resultProgress) resultProgress.gameObject.SetActive(false);
            if(resultGoal) resultGoal.gameObject.SetActive(false);
            if(infoStrip.parent==ui.dialog) return;
            infoStrip.SetParent(ui.dialog,false);
            infoStrip.localScale=Vector3.one;
            infoStrip.anchoredPosition=new Vector2(0,-382);
        }

        internal void RoundGoals(Transform panel,int chapter,float width)
        {
            if(infoStrip.parent!=panel)
            {
                infoStrip.SetParent(panel,false);
                StarGoals(chapter);
            }
            float unit=900f/Mathf.Max(1,Screen.height);
            var safe=Screen.safeArea;
            float available=width-2*unit*Mathf.Max(safe.xMin,Screen.width-safe.xMax);
            float scale=Mathf.Min(1,available/1560);
            infoStrip.localScale=Vector3.one*scale;
            infoStrip.anchoredPosition=new Vector2(0,Mathf.Max(-382,-440+safe.yMin*unit+37*scale));
        }
    }
}
