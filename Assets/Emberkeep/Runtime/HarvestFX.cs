using UnityEngine;
using static UnityEngine.Mathf;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // Eggs fan out of the moving net and settle into the breech. This runs
    // on simulation time so the animation holds when the game is paused.
    internal sealed class HarvestFX
    {
        readonly Texture[] shells=new Texture[(int)Element.Earth+1];

        public HarvestFX()
        {
            shells[0]=Resources.Load<Texture>("Emberkeep/Shell");
            for(int i=1;i<shells.Length;i++)
                shells[i]=Resources.Load<Texture>("Emberkeep/"+(Element)i+" egg");
        }

        internal void Draw(Inlay ink,Siege game,float width,float time)
        {
            if(game.NetTime<=0) return;
            float t=game.PickupPhase;
            float s=Max(.65f,game.Size);
            var source=game.Hoop;
            source.x*=width;
            if(game.Collected==0)
            {
                // A roast releases a pair of warm healing crosses.
                for(int i=0;i<2;i++)
                {
                    float a=Clamp01((t-.42f-i*.095f)/.47f);
                    float x=game.ScreenPlayer*width-(31+i*30)*s;
                    float y=803-(70+a*108-i*30)*s;
                    float d=Sin(a*PI)*37*s;
                    ink.Mark(ink.glow,x,y,3*d,0xff6141);
                    ink.Stamp(Texture2D.whiteTexture,x,y,d,.32f*d,0xfff6cc);
                    ink.Stamp(Texture2D.whiteTexture,x,y,.32f*d,d,0xfff6cc);
                }
                return;
            }
            var end=new Vector2(game.Pivot.x*width,game.Pivot.y);
            int color=game.CatchKind==Element.Plain?Gold:Elements.Color(game.CatchKind);
            for(int i=0;i<game.Collected;i++)
            {
                float a=Clamp01((t-.32f-.073f*i)/.53f);
                if(a<=0 || a>=1) continue;
                float arch=Sin(a*PI);
                var point=Vector2.Lerp(source,end,SmoothStep(0,1,a));
                point+=new Vector2((i-1)*52,-113-22*i)*arch*s;
                float size=42*s*Pow(arch,.41f);
                ink.Mark(ink.glow,point.x,point.y,2*size,color,.8f);
                ink.Stamp(shells[(int)game.CatchKind],point.x,point.y,size,size,0xffffff,1,
                    Lerp(48*game.ReachSide,-17,a)+22*(i-1));
            }
        }
    }
}
