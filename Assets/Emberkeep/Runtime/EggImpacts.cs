using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // Attached marks use the projected head, jaw or torso as their frame of
    // reference. Broken fragments depart from the original point of contact.
    internal sealed partial class EggImpacts
    {
        struct Contact
        {
            public Element kind;
            public Fireworks.Style style;
            public HitPart part;
            public Raider target;
            public Vector2 point, offset;
            public float age, bank, size, tilt;
        }

        readonly List<Contact> contacts=new(3);
        readonly Texture yolk=Resources.Load<Texture>("Emberkeep/Yolk splash");
        readonly Texture shard=Resources.Load<Texture>("Emberkeep/Ice shard");
        readonly Texture star=Resources.Load<Texture>("Emberkeep/Thunder star");
        readonly Texture arc=Resources.Load<Texture>("Emberkeep/Shock arc");
        readonly Inlay ink;

        public EggImpacts(Inlay ink) => this.ink=ink;
        public void Clear() => contacts.Clear();

        static Vector2 Screen(Vector2 p,float width) => new(p.x*width,p.y);
        static Vector2 Direction(float angle) => new(Cos(angle),Sin(angle));

        static Vector2 Anchor(Raider game,HitPart part) => part switch
        {
            HitPart.Head=>game.Face,
            HitPart.Jaw=>game.Chin,
            _=>game.Belly
        };

        public void Break(Siege g,Raider dragon,Shot shot,HitPart part)
        {
            var point=shot.destination;
            var delta=Screen(point-Anchor(dragon,part),g.Width);
            contacts.Add(new Contact {
                point=point,kind=shot.element,style=(Fireworks.Style)shot.outfit,
                part=part,target=dragon,bank=dragon.Bank,size=dragon.Scale,
                offset=delta/Max(1,dragon.Scale),
                tilt=Sin(g.ShotsHit*3.75f+1)*12
            });
        }

        public void Tick(float dt)
        {
            for(int i=contacts.Count-1;i>=0;i--)
            {
                var c=contacts[i];
                c.age+=dt;
                if(c.age>.85f) contacts.RemoveAt(i);
                else contacts[i]=c;
            }
        }

        public void Draw(Siege game,float time,Texture flame,Texture smoke,Texture stone)
        {
            foreach(var c in contacts)
            {
                float t=c.age;
                float angle=(c.bank-c.target.Bank)*Deg2Rad;
                var rotated=Direction(angle)*c.offset.x+Direction(angle+PI*.5f)*c.offset.y;
                var center=Screen(Anchor(c.target,c.part),game.Width);
                center+=rotated*c.target.Scale*Lerp(1,.72f,SmoothStep(0,1,t/.12f));
                var origin=Screen(c.point,game.Width);
                float size=Clamp(c.target.Scale,29,82);
                float core=size*(c.part==HitPart.Torso?.73f:.59f);
                float burstSize=Clamp(c.size,29,82);
                float pop=.37f+.63f*SmoothStep(0,1,t/.073f)+.17f*Exp(-20*Abs(t-.08f));
                float light=1-SmoothStep(0,1,t/.27f);
                var dye=Fireworks.Palette(c.style);
                int color=c.kind==Element.Plain?dye.hot:Elements.Color(c.kind);
                ink.Mark(ink.glow,center.x,center.y,4.2f*core*pop,color,.79f*light);

                switch(c.kind)
                {
                    case Element.Plain:
                        Splat(center,core,t,c.tilt-angle*Rad2Deg,pop);
                        break;
                    case Element.Thunder:
                        Thunder(center,core,t,c.tilt,pop);
                        break;
                    case Element.Ice:
                        ink.Mark(ink.ring,center.x,center.y,core*(.42f+8*t),0xc5ffff,light*.84f);
                        ink.Mark(ink.glow,center.x,center.y,2*core,White,light);
                        break;
                    case Element.Shock:
                        Shock(center,core,t,c.tilt);
                        break;
                    case Element.Fire:
                        ink.Stamp(flame,center.x,center.y-t*core,core*1.98f*pop,core*1.98f*pop,
                            0xffdd81,1-SmoothStep(0,1,t/.39f),t*345);
                        break;
                    case Element.Earth:
                        ink.Stamp(smoke,center.x,center.y,core*(1.5f+4*t),core*(1+3*t),
                            0xab783d,.87f*(1-t/.49f),c.tilt);
                        break;
                }
                Scatter(c,origin,burstSize,flame,stone);
                Burst(ink.Breath,time,c,dye,center,size,origin,burstSize);
            }
        }

        void Splat(Vector2 center,float s,float t,float tilt,float pop)
        {
            float f=.94f*(1-SmoothStep(0,1,(t-.27f)/.48f));
            if(f<=0) return;
            float slide=SmoothStep(0,1,(t-.12f)/.55f);
            float width=2.03f*s*pop*(1-.17f*slide);
            float y=center.y+.27f*slide*s;
            // A pair of wet trails pulls down from the edge as the yolk slides.
            for(int i=0;i<2;i++)
            {
                float extent=slide*s*(i==0?.77f:.51f);
                float x=center.x+(i==0?-.34f:.42f)*s;
                float start=y+.39f*s;
                ink.Stamp(ink.disc,x,start+.48f*extent,.098f*s,1.18f*extent,White,f);
                ink.Mark(ink.disc,x,start+extent,.16f*s*slide,White,f);
            }
            ink.Stamp(yolk,center.x,y,width,width*(.76f+.21f*slide),0xffffff,f,tilt);
        }

        void Thunder(Vector2 center,float s,float t,float tilt,float pop)
        {
            float fade=1-SmoothStep(0,1,(t-.12f)/.35f);
            if(fade<=0) return;
            float d=s*1.65f*pop*fade;
            ink.Mark(ink.ring,center.x,center.y,s*(.6f+5.8f*t),0xeaa4ff,fade*.65f);
            ink.Stamp(star,center.x,center.y,d*1.43f,d*1.43f,0xad6aff,fade*.87f,-tilt-t*98+24);
            ink.Stamp(star,center.x,center.y,d,d,0xffffff,fade,tilt+t*42);
        }

        void Shock(Vector2 center,float s,float t,float tilt)
        {
            float fade=1-SmoothStep(0,1,(t-.15f)/.29f);
            if(fade<=0) return;
            float wave=t*16;
            for(int i=0;i<5;i++)
            {
                float a=tilt*Deg2Rad+2*PI*i/5+.24f*Sin(5*i+wave);
                float d=s*(1.2f+.35f*Sin(i*2+wave));
                var p=center+Direction(a)*d*.63f;
                ink.Stamp(arc,p.x,p.y,d,d*.87f,0xfff088,fade,-a*Rad2Deg);
            }
            ink.Mark(ink.glow,center.x,center.y,1.7f*s,White,fade);
        }

        void Scatter(Contact c,Vector2 origin,float s,Texture fire,Texture stone)
        {
            // A few shell or elemental fragments share the space with the
            // outfit particles. Keep the elemental cue strongest at the core.
            int count=c.kind==Element.Ice?8:c.kind==Element.Plain?4:5;
            for(int i=0;i<count;i++)
            {
                // Golden-angle spread, with a stable spin and flight time for each piece.
                float a=i*2.4f+c.tilt*Deg2Rad;
                float variation=.5f+.5f*Sin(10.3f*i+c.tilt);
                float t=c.age;
                float f=Clamp01(1-t/(.38f+.26f*variation));
                if(f<=0) continue;
                float r=(1-Exp(-5*t))*(1.12f+variation*.92f);
                var p=origin+s*(Direction(a)*r+Vector2.up*t*(c.kind==Element.Fire?-2.7f:t*4.1f-.62f));
                float spin=-a*Rad2Deg+t*(i%2==0?360:-470);
                float d=s*(.2f+.28f*variation)*Sqrt(f);
                float opacity=Min(1,f*4);
                switch(c.kind)
                {
                    case Element.Ice:
                        ink.Stamp(shard,p.x,p.y,d*(.36f+.34f*Abs(Cos(14*t+i))),1.28f*d,
                            0xffffff,opacity,spin);
                        if(i%4==0) ink.Mark(ink.spark,p.x,p.y,.61f*d,0xeaffff,opacity);
                        break;
                    case Element.Thunder:
                        ink.Stamp(star,p.x,p.y,.62f*d,.84f*d,0xffffff,opacity,spin);
                        break;
                    case Element.Fire:
                        ink.Stamp(fire,p.x,p.y,.84f*d,1.1f*d,0xffdf83,opacity*.84f,spin);
                        break;
                    case Element.Earth:
                        ink.Stamp(stone,p.x,p.y,d,d*.85f,0xffe4ae,opacity,spin);
                        break;
                    case Element.Shock:
                        ink.Mark(ink.spark,p.x,p.y,.71f*d,0xffee83,opacity);
                        break;
                    default:
                        ink.Stamp(ink.disc,p.x,p.y,.53f*d,.29f*d,i%3==0?0xffb20e:White,
                            opacity,-a*Rad2Deg);
                        break;
                }
            }
        }
    }
}
