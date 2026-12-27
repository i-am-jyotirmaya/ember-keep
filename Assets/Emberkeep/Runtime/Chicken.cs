using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // A short independent foraging route for each bird. The deck, the net,
    // collateral damage and the projected shadow all use the same lane x.
    internal sealed class Chicken
    {
        enum Activity { Look, Walk, Peck, Ruffle }
        readonly System.Random random;
        readonly int slot;
        Activity activity;
        float home, radius, offset, destination, speed, elapsed, length, clock, nextBlink;
        float startled, rest;
        bool watching;

        public float x => home+offset*radius;
        public float roasted;
        public Element element;
        public bool Present { get; private set; }
        public bool Live => Present && roasted<=0;
        public float Yaw { get; private set; }
        public float Hop { get; private set; }
        public float Peck { get; private set; }
        public float Flap { get; private set; }
        public float Stride { get; private set; }
        public float Walk { get; private set; }
        public float Alert { get; private set; }
        public float Blink => 1-SmoothStep(0,1,Abs(clock-nextBlink)/.082f);
        public float Breath => Sin(clock*4.9f+.4f*Sin(clock*1.7f));

        public Chicken(int slot)
        {
            this.slot=slot;
            random=new System.Random(731+113*slot);
        }

        float Range(float low,float high)=>Lerp(low,high,(float)random.NextDouble());

        public void Place(float center,float travel)
        {
            home=center;
            radius=Max(0,travel);
        }

        public void Cross(float lane,bool reverse,float dt)
        {
            Place(lane,0);
            clock+=dt;
            Walk=1;
            Stride=Repeat(Stride+dt*17,2*PI);
            Yaw=reverse?170:10;
        }

        public void Spawn(Element kind)
        {
            element=kind;
            Present=true;
            roasted=0;
            offset=destination=0;
            watching=false;
            Walk=Stride=Alert=Peck=Flap=Hop=startled=rest=0;
            clock=slot*1.31f;
            nextBlink=clock+Range(.42f,2.8f);
            Yaw=slot%2==0?12:168;
            Start(slot switch { 0=>Activity.Look, 1=>Activity.Peck, 3=>Activity.Ruffle, _=>Activity.Walk });
        }

        public void Remove()
        {
            Present=false;
            roasted=0;
        }

        void Start(Activity next)
        {
            activity=next;
            elapsed=0;
            length=next switch {
                Activity.Look=>Range(.46f,1.38f), Activity.Peck=>Range(.81f,1.17f),
                Activity.Ruffle=>Range(.5f,.73f), _=>2.8f
            };
            if(next!=Activity.Walk) return;
            destination=(Abs(offset)<.2f ? (Yaw<90?1:-1) : -Sign(offset))*Range(.46f,1);
            speed=Range(.52f,.81f);
        }

        // UnitsPerLane is the width of the viewport at the hen's depth
        // in hen-local units. Drive the leg cycle by the actual distance.
        public bool Forage(float dt,float player,float reach,float unitsPerLane)
        {
            clock+=dt;
            if(clock>nextBlink+.1f) nextBlink=clock+Range(1.6f,4.4f);
            rest=Max(0,rest-dt);
            float gap=Abs(player-x);
            // Keep a short buffer outside the net. A cart at one bird's
            // feet shouldn't alarm the next perch across a phone screen.
            float approach=Max(reach,Min(Min(1.56f*reach,.14f),Abs(home-.5f)-radius-.002f));
            bool surprised=!watching && gap<=approach && rest<=0;
            if(surprised)
            {
                watching=true;
                startled=.64f;
                rest=2.1f;
                Start(Activity.Look);
            }
            if(watching && gap>approach+.22f*reach) watching=false;
            // Stop at net range. A player who has lined up a catch (or
            // baited a breath) must have time to act before the hen walks.
            if(gap<=reach || watching) rest=Max(rest,1.12f);
            if(rest>0 && activity==Activity.Walk) Start(Activity.Look);
            startled=Max(0,startled-dt);
            float alarm=Clamp01(startled/.64f);
            float air=Clamp01((.60f-startled)/.32f);
            Hop=4*air*(1-air);
            Alert=MoveTowards(Alert,Max(alarm,watching?.46f:0),dt*(alarm>.5f?10:3));

            elapsed+=dt;
            if(elapsed>=length)
            {
                float choice=Range(0,1);
                if(rest==0 && activity!=Activity.Walk && choice<.62f) Start(Activity.Walk);
                else if(activity!=Activity.Peck && choice<.83f) Start(Activity.Peck);
                else if(choice>.9f && activity!=Activity.Ruffle) Start(Activity.Ruffle);
                else Start(Activity.Look);
            }
            bool walking=activity==Activity.Walk;
            float t=Clamp01(elapsed/length);
            float side=watching ? player-x : walking ? destination-offset : Cos(Yaw*Deg2Rad);
            float turn=watching ? 31 : walking ? 9 : 16+8*Sin(2.11f*clock);
            float heading=side<0 ? 180-turn : turn;
            Yaw=MoveTowards(Yaw,heading,dt*(watching?810:535));
            float distance=0;
            if(walking && Abs(Yaw-heading)<30 && radius>0)
            {
                float before=offset;
                float stride=speed*dt/Max(.001f,unitsPerLane*radius);
                offset=MoveTowards(offset,destination,stride);
                distance=Abs(offset-before)*radius*unitsPerLane;
                Stride=Repeat(Stride+distance*(2*PI/.29f),2*PI);
                if(offset==destination) Start(Activity.Look);
            }
            Walk=MoveTowards(Walk,distance>0?1:0,dt*7);
            // Two pecks, with a short hold on the floor and a longer
            // pause looking up. An approaching cart interrupts both.
            float beat=Repeat(t*2,1);
            float peck=activity==Activity.Peck && startled<=0 ?
                SmoothStep(0,1,beat/.33f)*(1-SmoothStep(0,1,(beat-.41f)/.39f)) : 0;
            Peck=MoveTowards(Peck,peck,dt*11);
            float ruffle=activity==Activity.Ruffle ? .77f*Sin(PI*t)*(.5f-.5f*Cos(6*PI*t)) : 0;
            float burst=SmoothStep(0,1,alarm*2)*(.55f-.45f*Cos(alarm*8*PI));
            Flap=Max(ruffle,burst);
            return surprised;
        }
    }
}
