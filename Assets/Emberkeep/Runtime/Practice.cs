using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static UnityEngine.Mathf;
using static UnityEngine.Object;
using static Emberkeep.GildedPanel;

namespace Emberkeep
{
    // A real, isolated encounter. The lesson watches the same pickup, hit
    // and reflection outcomes as combat, regardless of input device.
    internal sealed class Practice
    {
        internal enum Step { Move, Catch, Aim, Watch, Reflect, Return, Ready, Dialogue }
        internal Step Lesson { get; private set; }
        internal bool CanFinishManually => Lesson!=Step.Dialogue && (!rescue || Lesson!=Step.Ready);
        internal bool AutoFinish => rescue && Lesson==Step.Ready && timer<=0;
        const float ReactionSeconds=1.2f;
        const float GuidanceShade=.18f;
        static readonly int ShadeAspect=Shader.PropertyToID("_Aspect");
        static readonly int PrimaryFocus=Shader.PropertyToID("_PrimaryFocus");
        static readonly int SecondaryFocus=Shader.PropertyToID("_SecondaryFocus");
        float timer;
        float shadeOpacity;
        readonly Hud hud;
        readonly RectTransform panel;
        readonly RawImage shade;
        readonly Material shadeMaterial;
        readonly TMP_Text title,tip;
        readonly Button action,acknowledge,guide,done;
        int last=-1;
        bool replay,rescue;

        internal Practice(Hud hud,Action<Choice> send)
        {
            this.hud=hud;
            var source=hud.panels[(int)ScreenPanel.Guide].transform.Find("Dialog");
            var battle=hud.panels[(int)ScreenPanel.Battle].transform;
            var pause=hud.panels[(int)ScreenPanel.Pause].transform.Find("Dialog");
            var navy=pause.Find("HOW TO PLAY Button").GetComponent<Button>();
            done=source.Find("GOT IT Button").GetComponent<Button>();
            Button Link(Transform parent,string name,Choice choice,Button template=null)
            {
                var link=Instantiate(template?template:navy,parent,false);
                link.name=name;
                link.navigation=new Navigation {mode=Navigation.Mode.None};
                link.onClick=new Button.ButtonClickedEvent();
                link.onClick.AddListener(()=>send(choice));
                Caption(link,name);
                return link;
            }
            guide=Link(source,"PRACTICE",Choice.Practice);
            Fit(guide,-158,-282,298,90,33);
            var shader=Resources.Load<Shader>("Emberkeep/PracticeShade");
            if(shader)
            {
                var layer=new GameObject("Practice guidance shade",typeof(RectTransform),typeof(RawImage));
                layer.layer=battle.gameObject.layer;
                shade=layer.GetComponent<RawImage>();
                shadeMaterial=new Material(shader);
                hud.destroyCancellationToken.Register(()=>Destroy(shadeMaterial));
                shade.material=shadeMaterial;
                shade.raycastTarget=false;
                shade.maskable=false;
                var rect=shade.rectTransform;
                rect.SetParent(battle,false);
                rect.anchorMin=Vector2.zero;
                rect.anchorMax=Vector2.one;
                rect.offsetMin=rect.offsetMax=Vector2.zero;
                shade.enabled=false;
            }
            panel=(RectTransform)Instantiate(source.Find("Frame"),battle,false);
            panel.name="Pip's training";
            Box(panel,0,0,808,116);
            title=Instantiate(source.Find("Heading").GetComponent<TMP_Text>(),panel,false);
            tip=Instantiate(source.Find("Diamond rule").GetComponent<TMP_Text>(),panel,false);
            Type(title,-82,22,592,42,31);
            Type(tip,-82,-20,594,48,27);
            title.color=Inlay.C(Inlay.Gold);
            tip.color=Inlay.C(Inlay.White);
            action=Link(panel,"SKIP",Choice.FinishPractice);
            Fit(action,306,0,150,76,27);
            acknowledge=Link(panel,"OK",Choice.AcknowledgePractice,pause.Find("RESUME Button").GetComponent<Button>());
            Fit(acknowledge,306,0,150,76,32);
            panel.gameObject.SetActive(false);
        }

        internal void Menu(bool canReplay)
        {
            if(guide.gameObject.activeSelf!=canReplay)
            {
                guide.gameObject.SetActive(canReplay);
                Fit(done,canReplay?158:0,-282,canReplay?298:322,90,33);
            }
        }

        internal void Begin(bool replay,bool rescue=false)
        {
            this.replay=replay;
            this.rescue=rescue;
            last=-1;
            shadeOpacity=0;
            Lesson=rescue?Step.Dialogue:Step.Move;
            timer=0;
        }

        internal void Acknowledge()
        {
            if(Lesson==Step.Dialogue) Lesson=Step.Watch;
        }

        internal bool Over(Vector2 point) => panel.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(panel,point,hud.lens);

        // Pause the incoming fireball in the actual reflect window.
        // A premature press cannot put a first-time player on cooldown.
        internal bool Prepare(Siege g,ref Orders orders,float dt)
        {
            if(Lesson==Step.Dialogue)
            {
                // Let Cinder arrive while Pip speaks. The attack and player
                // controls wait for the acknowledgement.
                orders=default;
                return g.Phase==Phase.Arrival;
            }
            if(rescue && g.ShotsHit>0)
            {
                if(Lesson!=Step.Ready)
                {
                    Lesson=Step.Ready;
                    timer=ReactionSeconds;
                }
                else timer-=dt;
                orders=default;
                return true;
            }

            // In the study, reverse the rehearsal. Stage only the perch.
            // Cinder targets Pip and the regular simulation resolves the rescue.
            if(rescue && g.Returns==0)
            {
                g.Flock[1].Place(g.Player-.71f*g.PickupRange,0);
                if(g.Phase==Phase.Fight && g.Shots.Count==0) g.Cast(g.Lead);
            }
            else if(rescue && g.Pickups==0 && g.Shots.Count>0) Lesson=Step.Return;
            else if(g.Pickups==0) Lesson=g.Nearby!=null?Step.Catch:Step.Move;
            else if(g.ShotsHit==0) Lesson=Step.Aim;
            else if(Lesson==Step.Aim)
            {
                Lesson=Step.Watch;
                timer=.75f;
            }
            if(Lesson==Step.Watch)
            {
                if(timer>0 && (timer-=dt)<=0) g.Cast(g.Lead);
                if(g.Shots.Count>0 && g.Shots[0].spell==Spell.Fire && g.Shots[0].progress>=Siege.ReflectAt)
                    Lesson=Step.Reflect;
            }
            if(!rescue && g.Returns>0)
                Lesson=g.Shots.Count>0?Step.Return:Step.Ready;
            if(Lesson>=Step.Watch)
            {
                bool guard=orders.guard && Lesson==Step.Reflect;
                orders=new Orders {guard=guard};
                return Lesson!=Step.Reflect || guard;
            }
            orders.guard=false;
            orders.pickup&=Lesson==Step.Catch;
            orders.firing&=Lesson==Step.Aim && g.Shots.Count==0;
            return true;
        }

        internal void Render(Siege g,float width,bool touch,bool pad)
        {
            bool show=g!=null && g.Practice;
            if(panel.gameObject.activeSelf!=show) panel.gameObject.SetActive(show);
            RenderShade(show && rescue && panel.gameObject.activeInHierarchy?g:null,width,touch);
            if(!show) return;
            var safe=Screen.safeArea;
            bool dialogue=Lesson==Step.Dialogue;
            bool reaction=rescue && Lesson==Step.Ready;
            bool speaks=dialogue || reaction;
            float unit=900f/Max(1,Screen.height);
            float inset=Max(safe.xMin,Screen.width-safe.xMax)*unit;
            float scale=Min(1,(width-2*inset)*(speaks?.88f:.57f)/808);
            panel.localScale=Vector3.one*scale;
            float top=(Screen.height-safe.yMax)*unit;
            float y=speaks?-450+safe.yMin*unit+24+58*scale:450-top-12-58*scale;
            panel.anchoredPosition=new Vector2(0,y);
            int key=(int)Lesson*32+(touch?1:0)+(pad?2:0)+(hud.Menu.KeysJL?4:0)+
                (hud.Menu.SwapSticks?8:0)+(g.ShotsFired>0?16:0);
            if(last==key) return;
            last=key;
            string move=touch?"Hold an arrow":pad?(hud.Menu.SwapSticks?"Use the right stick":"Use the left stick"):
                hud.Menu.KeysJL?"Use J or L":"Use A or D";
            string aim=pad && !touch?(hud.Menu.SwapSticks?"Aim with L and release RT":"Aim with R and release RT"):"Drag to aim and release to fire";
            var line=Lesson switch {
                Step.Move=>("1 / 4    MOVE TO A HEN",move+" to roll beside a hen."),
                Step.Catch=>("2 / 4    CATCH A HEN",touch?"Tap the net for three eggs.":"Press "+hud.Menu.PickupKey+" to collect three eggs."),
                Step.Aim=>("3 / 4    HIT CINDER",g.ShotsFired>0?aim+". Lead his movement.":"Stop moving. "+aim+"."),
                Step.Watch=>("4 / 4    WATCH THE FIREBALL","Wait until it’s close to Pip."),
                Step.Reflect=>("4 / 4    REFLECT NOW!",touch?"Tap the shield to send it back.":"Press "+hud.Menu.GuardKey+" to send the fireball back."),
                Step.Return=>("PERFECT TIMING","The shot flies back to Cinder."),
                _=>("TRAINING COMPLETE","Dodge while the shield recharges for "+Siege.ReflectSeconds+" seconds.")
            };
            if(rescue) line=Lesson switch {
                Step.Dialogue=>("PIP","“Cinder, why are you attacking us?”"),
                Step.Watch=>("SAVE MARIGOLD","Watch the fireball. Marigold is in its path!"),
                Step.Reflect=>("SAVE MARIGOLD!",touch?"Tap the shield to send the fireball back.":"Press "+hud.Menu.GuardKey+" to send the fireball back."),
                Step.Return=>("HEN SAVED!","Cinder’s own fire flies back at him."),
                Step.Move=>("FIND A HEN",move+" to roll beside a hen."),
                Step.Catch=>("HEN SAVED!",touch?"Tap the net for three eggs.":"Press "+hud.Menu.PickupKey+" for three eggs."),
                Step.Aim=>("BREAK THE SPELL","Stop moving. "+aim+"."),
                _=>("PIP","“Cinder… what happened to you?”")
            };
            float textX=reaction?0:-82;
            float textWidth=reaction?745:592;
            Type(title,textX,22,textWidth,42,31);
            Type(tip,textX,-20,textWidth,48,speaks?36:27);
            title.text=line.Item1;
            tip.text=line.Item2;
            acknowledge.gameObject.SetActive(dialogue);
            action.gameObject.SetActive(CanFinishManually);
            if(CanFinishManually) Caption(action,Lesson==Step.Ready?(replay?"DONE":"PLAY"):"SKIP");
        }

        void RenderShade(Siege g,float width,bool touch)
        {
            if(!shade) return;
            if(g==null || width<=0)
            {
                shadeOpacity=0;
                shade.enabled=false;
                return;
            }

            bool guiding=Lesson is Step.Dialogue or Step.Reflect or Step.Catch or Step.Aim or Step.Move;
            shadeOpacity=MoveTowards(shadeOpacity,guiding?GuidanceShade:0,Time.unscaledDeltaTime*1.5f);
            shade.enabled=shadeOpacity>0;
            if(!shade.enabled) return;
            shade.color=new Color(0,0,0,shadeOpacity);
            shadeMaterial.SetFloat(ShadeAspect,width/900);
            // The prompt is above the shade. Cut soft windows in the shade for
            // the thing to act on and its touch control, using HUD coordinates.
            Vector4 Focus(float x,float y,float radius) => new(x/width,1-y/900,radius/900,0);
            Vector4 primary=default,secondary=default;
            switch(Lesson)
            {
                case Step.Reflect:
                    float henLane=g.ScreenPlayer;
                    foreach(var shot in g.Shots)
                    {
                        if(shot.spell!=Spell.Fire || !g.InGuardLane(shot)) continue;
                        if(g.ThreatenedHen(shot) is Chicken hen) henLane=hen.x-g.Scroll;
                        break;
                    }
                    primary=Focus(henLane*width,780,136);
                    if(touch)
                    {
                        var point=hud.lens.WorldToViewportPoint(hud.shieldGroup.position);
                        secondary=new Vector4(point.x,point.y,106*hud.shieldGroup.localScale.x/900,0);
                    }
                    break;
                case Step.Catch:
                    if(g.Nearby is Chicken nearby) primary=Focus((nearby.x-g.Scroll)*width,810,110);
                    if(touch)
                    {
                        var pickup=hud.PickupPad(width);
                        secondary=Focus(pickup.center.x,pickup.center.y,pickup.diameter*.98f);
                    }
                    break;
                case Step.Aim:
                    primary=Focus(g.Belly.x*width,g.Belly.y-24,146);
                    break;
                case Step.Move:
                    primary=Focus(g.ScreenPlayer*width,805,172);
                    if(touch)
                    {
                        var pads=hud.Pads(width);
                        var midpoint=(pads.left+pads.right)*.5f;
                        secondary=Focus(midpoint.x,midpoint.y,pads.diameter*1.54f);
                    }
                    break;
            }
            shadeMaterial.SetVector(PrimaryFocus,primary);
            shadeMaterial.SetVector(SecondaryFocus,secondary);
        }

        internal void Highlight(Siege g,Inlay ink,float width,float time,bool touch)
        {
            float pulse=Sin(time*5);
            void Ring(float x,float y,float size)
            {
                float d=size*(1+.06f*pulse);
                ink.Mark(ink.ring,x,y,d+5,Inlay.Ink,.8f);
                ink.Mark(ink.ring,x,y,d,Inlay.Aqua,.91f);
            }
            void Shield()
            {
                var center=RectTransformUtility.WorldToScreenPoint(hud.lens,hud.shieldGroup.position);
                var v=hud.lens.ScreenToViewportPoint(center);
                Ring(width*v.x,900*(1-v.y),145*hud.shieldGroup.localScale.x);
            }
            if(!g.Practice || Lesson is Step.Watch or Step.Reflect)
            {
                foreach(var shot in g.Shots)
                {
                    if(shot.spell!=Spell.Fire || !g.InGuardLane(shot) || g.Cooldown>0 || g.PlayerStatus.Stunned) continue;
                    if(g.ThreatenedHen(shot) is Chicken hen)
                        Ring((hen.x-g.Scroll)*width,833,98*Lookout.DeckScale(width,g.Size));
                    if(g.Practice?Lesson==Step.Reflect:g.ShowGuardCue(shot)) Shield();
                    break;
                }
                return;
            }
            if(Lesson==Step.Move)
            {
                foreach(var bird in g.Flock)
                {
                    float x=(bird.x-g.Scroll)*width;
                    if(x<12 || x>width-12) continue;
                    float y=766-8*pulse;
                    for(int i=-1;i<=1;i+=2)
                        ink.Stamp(Texture2D.whiteTexture,x+7*i,y,22,7,Inlay.Gold,1,i*43);
                }
            }
            else if(Lesson==Step.Catch && touch)
            {
                var pad=hud.PickupPad(width);
                Ring(pad.center.x,pad.center.y,pad.diameter*1.15f);
            }
            else if(Lesson==Step.Aim && g.Shots.Count==0)
                Ring(g.Belly.x*width,g.Belly.y,82*g.Size);
        }
    }
}
