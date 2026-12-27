using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal static class BossPatterns
    {
        internal static string Title(int region) => region switch {
            0=>"Eclipse Twins", 1=>"Furnace Heart", 2=>"Winter's Eye",
            3=>"Root Keeper", 4=>"Nimbus", 5=>"Keeper of Names",
            6=>"Voice of Night", 7=>"Broken King", _=>"Eclipse Guardian"
        };

        internal static string Hint(int region) => region switch {
            0=>"Free a twin for eggs and a fresh shield.",
            1=>"Reflect a vent to crack the armor.",
            2=>"Dodge the ice fan. Returns give fire eggs.",
            3=>"Reflect the stone before the roots split.",
            4=>"Move after the bolt. Thunder echoes.",
            5=>"Match the seal or reflect to open it.",
            6=>"Reflect to reveal the shadow for 6s.",
            7=>"Aim at the crown. It changes heads.",
            _=>"Land five different elements for a chorus."
        };
    }

    internal sealed partial class Siege
    {
        internal bool StoryBoss => Mission.boss && !Mission.watch;
        internal bool LastStand => finalPhase;
        internal float PhasePulse { get; private set; }
        internal int Notes { get; private set; }
        int noteCount;
        internal int CrownBearer => FloorToInt(Elapsed/4)%2;

        // A pair's turning point is the first rescue. Breaking the link
        // changes the survivor even if the player split their damage evenly.
        void BossTurn()
        {
            if(finalPhase || (Mission.fight.Pair ? Dragons[0].Alive && Dragons[1].Alive : LifeRatio>.5f)) return;
            finalPhase=true;
            PhasePulse=.78f;
            if(Mission.region==0)
            {
                Cooldown=0;
                int supply=Min(3,Capacity-Eggs);
                Eggs+=supply;
                Tell(supply>0?$"SHIELD +{supply} EGGS":"SHIELD READY");
                Signal?.Invoke(Cue.Sixth,Lead.Face);
                return;
            }
            Lead.Enrage();
            Tell(Mission.region switch {
                1=>"TWIN VENTS", 2=>"ICE FAN", 3=>"ROOTS RETURN", 4=>"STORM ECHO",
                5=>"FORKED ARC", 6=>"LONG NIGHT", 7=>"CROWN BROKEN", _=>"FINAL CHORD"
            });
            Signal?.Invoke(Cue.Bell,Lead.Face);
        }

        string BossStatus => Mission.region switch {
            4=>finalPhase?"TWIN ECHO":"ECHO BOLT",
            5 when Armored=>Elements.Name(Resonance)+" SEAL",
            6=>armorTime>0?"REVEALED  "+CeilToInt(armorTime)+"s":"REFLECT TO REVEAL",
            7=>finalPhase?"CROWN BROKEN":"HIT THE CROWN",
            8=>noteCount==5?"FULL CHORUS":"NOTES   "+noteCount+" / 5",
            _=>null
        };

        // Signature volleys replace the regular special on the same clock.
        // All targets use world lanes captured at release, even if Pip moves.
        void BossCast(Shot shot)
        {
            float lane=shot.target;
            float direction=lane>.5f?-1:1;
            float span=right-left;
            switch(Mission.region)
            {
                case 1:
                    // A leading fireball and a clearly marked rising vent.
                    Shots.Add(shot);
                    shot.vent=true;
                    shot.target=lane+direction*span*.25f;
                    shot.duration=1.72f;
                    Shots.Add(shot);
                    if(finalPhase && Min(right-lane,lane-left)>span*.22f)
                    {
                        shot.target=lane-direction*span*.22f;
                        Shots.Add(shot);
                    }
                    break;
                case 2:
                    // One simultaneous fan replaces Glacia's rapid triple.
                    shot.duration=1.55f;
                    shot.spread=-direction*.10f;
                    Shots.Add(shot);
                    shot.target=lane+direction*span*.22f;
                    shot.spread=direction*.10f;
                    Shots.Add(shot);
                    if(finalPhase)
                    {
                        shot.target=lane+direction*span*.44f;
                        shot.spread=direction*.16f;
                        Shots.Add(shot);
                    }
                    break;
                case 3:
                    shot.duration=1.48f;
                    shot.rebound=finalPhase;
                    Shots.Add(shot);
                    break;
                case 4:
                    Shots.Add(shot);
                    // A second flash strikes the same spot. In the last
                    // phase the echo forks towards the middle of the deck.
                    shot.duration+=1.05f;
                    shot.start=shot.ThunderSource(Scroll);
                    Shots.Add(shot);
                    if(finalPhase)
                    {
                        shot.target=lane+direction*.26f*span;
                        Shots.Add(shot);
                    }
                    break;
                case 5:
                    Shots.Add(shot);
                    if(finalPhase)
                    {
                        shot.target=lane+direction*.34f*span;
                        shot.spread=-shot.spread;
                        shot.duration+=.26f;
                        Shots.Add(shot);
                    }
                    break;
                case 6:
                    // A reflected silhouette shoots from across the sky.
                    shot.start.x=1-shot.start.x;
                    shot.duration=1.48f;
                    Shots.Add(shot);
                    if(finalPhase && armorTime<=0)
                    {
                        shot.target=lane+direction*.30f*span;
                        shot.start.x=1-shot.start.x;
                        Shots.Add(shot);
                    }
                    break;
                case 7 when finalPhase:
                    Shots.Add(shot);
                    // The survivor has inherited the other half of the crown.
                    bool fire=shot.caster.Kind==Species.Cinder;
                    shot.technique=fire?Technique.Arc:Technique.Inferno;
                    shot.element=fire?Element.Shock:Element.Fire;
                    shot.target=lane+direction*.31f*span;
                    shot.duration=1.64f;
                    Shots.Add(shot);
                    break;
                default:
                    Shots.Add(shot);
                    break;
            }
        }

        int BossBonus(Raider target,Element element)
        {
            if(!StoryBoss) return 0;
            switch(Mission.region)
            {
                case 5 when element==Resonance:
                    armorTime=6;
                    Tell("SEAL BROKEN");
                    return 5;
                case 6 when armorTime>0:
                    return 3;
                case 7 when !finalPhase && target.Slot==CrownBearer:
                    return 4;
                case 8 when element!=Element.Plain:
                    int bit=1<<(int)element;
                    if((Notes&bit)!=0) return 0;
                    Notes|=bit;
                    noteCount++;
                    if(noteCount<5) return 3;
                    PhasePulse=.78f;
                    Signal?.Invoke(Cue.Sixth,target.Face);
                    Tell("FULL CHORUS");
                    return 18;
                default:
                    return 0;
            }
        }
    }
}
