using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal sealed partial class Siege
    {
        internal bool Escorting => Mission.trial==Trial.Escort;
        internal bool Bells => Mission.trial==Trial.Bells;
        internal bool Linked => Mission.trial==Trial.Linked && Dragons[0].Alive && Dragons[1].Alive;
        internal int Rescued { get; private set; }
        internal int Interrupts { get; private set; }
        internal int Rung { get; private set; }
        internal const float EchoSeconds=1.45f;
        internal float BellEcho { get; private set; }
        internal float BellFreeze { get; private set; }
        internal float BellSize => Clamp(Width/12,82,116);
        float swing, crossing;
        int runner, volley;
        bool charging;
        readonly float[] exposedUntil=new float[2];

        void BeginChallenge()
        {
            Rung=Rescued=Interrupts=runner=0;
            swing=BellEcho=BellFreeze=exposedUntil[0]=exposedUntil[1]=0;
            if(!Escorting) return;
            foreach(var hen in Flock) hen.Remove();
            StartRunner();
        }

        void StartRunner()
        {
            charging=false;
            crossing=Lead.Charge=0;
            volley=0;
            HensLeft=1;
            Eggs=StartingEggs;
            Flock[0].Spawn(Element.Plain);
            Flock[0].Cross(Lane(0),Reverse,0);
        }

        bool Reverse => (runner+Mission.region)%2!=0;
        int Attacks => 1+Mission.region/3;
        float Trip => Attacks switch { 1=>6.5f, 2=>8.8f, _=>11.2f };
        float Lane(float t)
        {
            float span=Min(.36f,.84f*Min(.5f-left,right-.5f));
            return .5f+(Reverse?-1:1)*span*Lerp(-1,1,t/Trip);
        }

        void ChallengeStep(float dt)
        {
            if(Bells)
            {
                BellEcho=Max(0,BellEcho-dt);
                BellFreeze=Max(0,BellFreeze-dt);
                if(BellFreeze==0) swing+=dt*(1+.065f*Mission.region);
            }
            if(!Escorting) return;
            var hen=Flock[0];
            // Once the last threat is gone, reward a clean stop with a sprint.
            bool safe=volley>=Attacks && !Shots.Exists(p=>p.spell==Spell.Fire);
            crossing+=dt*(safe?2.2f:1);
            if(hen.Live) hen.Cross(Lane(crossing),Reverse,dt);
            if(crossing>=Trip || !hen.Live && (hen.roasted-=dt)<=9)
            {
                if(hen.Live)
                {
                    Rescued++;
                    Signal?.Invoke(Cue.Reward,new Vector2(hen.x-Scroll,770));
                }
                hen.Remove();
                if(++runner==3)
                {
                    Hit(Lead,Lead.Face,Lead.Health,true);
                    Shots.Clear();
                    return;
                }
                StartRunner();
                Tell("FRESH EGGS");
                return;
            }
            // Later books add a second attack. Lock the warning to the lane
            // the hen will reach on impact, even when the camera scrolls.
            if(!hen.Live || volley>=Attacks) return;
            float release=Attacks switch { 1=>3.9f, 2=>3f+volley*3.45f, _=>2.55f+volley*3.15f };
            float warning=2.55f-.12f*Mission.region;
            if(crossing<release-warning) return;
            if(!charging) Signal?.Invoke(Cue.Warn,Lead.Mouth);
            charging=true;
            Lead.Charge=Clamp01(1-(release-crossing)/warning);
            if(crossing<release) return;
            const float flight=1.48f;
            PrepareCast?.Invoke(this,Lead);
            CastElement=Lead.Breath;
            Shots.Add(new Shot {spell=Spell.Fire,element=CastElement,caster=Lead,
                start=Lead.Mouth,position=Lead.Mouth,target=Lane(crossing+flight),duration=flight});
            Signal?.Invoke(Cue.Flame,Lead.Mouth);
            EndCharge();
        }

        void EndCharge()
        {
            Lead.Charge=0;
            charging=false;
            volley++;
        }

        // Simulation and drawing use the same pendulum position in aim space.
        internal int GoldBell => (Rung+Mission.region)%3;
        internal bool BellDone(int slot) => (slot-Mission.region%3+3)%3<Rung%3;
        internal Vector2 BellAt(int slot,float lead=0)
        {
            float phase=(swing+Max(0,lead-BellFreeze)*(1+.065f*Mission.region))*(1.18f+.13f*slot)+slot*2.2f+Mission.region;
            float x=.56f+(slot-1)*.25f+.072f*Sin(phase);
            return new Vector2(x,315+slot*42+67*Cos(phase*.83f));
        }

        bool RingBell(Vector2 hit)
        {
            if(BellEcho>0) return false;
            var gap=hit-BellAt(GoldBell);
            gap.x*=Width;
            if(gap.magnitude>BellSize*.56f) { Tell("AIM FOR GOLD"); return false; }
            Rung++;
            Signal?.Invoke(Cue.Bell,hit);
            if(Rung==Mission.BellGoal) Hit(Lead,Lead.Face,Lead.Health,true);
            else if(BellFreeze<=0)
            {
                BellEcho=EchoSeconds;
                Tell("NEXT NOTE");
            }
            return true;
        }

        internal bool Shielded(Raider d) => Linked && exposedUntil[d.Slot]<=Elapsed;
        string ShieldLabel
        {
            get
            {
                if(!Linked) return "LINK BROKEN";
                bool first=!Shielded(Dragons[0]),second=!Shielded(Dragons[1]);
                if(!first && !second) return "SHIELDS LINKED";
                int slot=first && (!second || exposedUntil[0]<exposedUntil[1])?0:1;
                string name=first && second?"BOTH":Dragons[slot].Name;
                return $"{name} OPEN  {CeilToInt(exposedUntil[slot]-Elapsed)}s";
            }
        }

        void ChallengeReturn(Raider caster)
        {
            if(Linked)
            {
                exposedUntil[1-caster.Slot]=Elapsed+5;
                Eggs=Min(Capacity,Eggs+2);
                NoticeTime=0; // Show the vulnerable twin immediately.
            }
            if(Bells)
            {
                BellFreeze=3;
                BellEcho=NoticeTime=0;
            }
        }

        void ChallengeHit(Raider victim,Element element)
        {
            if(Linked && element!=Element.Plain) exposedUntil[victim.Slot]=Elapsed+5;
            if(!Escorting || !charging) return;
            EndCharge();
            Interrupts++;
            Tell("CAST STOPPED");
            Signal?.Invoke(Cue.Reward,victim.Face);
        }
    }
}
