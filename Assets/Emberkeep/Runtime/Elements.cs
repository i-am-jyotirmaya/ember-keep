using UnityEngine;

namespace Emberkeep
{
    internal enum Element { Plain, Fire, Ice, Shock, Thunder, Earth }

    internal static class Elements
    {
        public static int Color(Element e) => e switch
        {
            Element.Fire=>0xff6426, Element.Ice=>0x66eaff, Element.Shock=>0xffdc39,
            Element.Thunder=>0xcd89ff, Element.Earth=>0x99df63, _=>Inlay.White
        };

        static readonly int Aura=Shader.PropertyToID("_Aura");
        public static void Tint(Renderer mesh,MaterialPropertyBlock block,Element element,float strength)
        {
            block.SetVector(Aura,element==Element.Plain ? Vector4.zero : (Vector4)Inlay.C(Color(element),strength));
            mesh.SetPropertyBlock(block);
        }

        static readonly int Coat=Shader.PropertyToID("_Coat");
        static readonly int Pattern=Shader.PropertyToID("_Pattern");
        public static void Overlay(MaterialPropertyBlock block,Conditions state)
        {
            var element=state?.Latest??Element.Plain;
            var color=element==Element.Ice?0x289cff:Color(element);
            block.SetVector(Coat,element==Element.Plain ? Vector4.zero :
                (Vector4)Inlay.C(color,state.Pulse));
            block.SetFloat(Pattern,(int)element);
        }

        public static string Name(Element e) => e switch
        {
            Element.Fire=>"FIRE", Element.Ice=>"ICE", Element.Shock=>"SHOCK",
            Element.Thunder=>"THUNDER", Element.Earth=>"EARTH", _=>"EGGS"
        };

        public static string Effect(Element e) => e switch
        {
            Element.Fire=>"BURNING", Element.Ice=>"CHILLED", Element.Shock=>"JAMMED",
            Element.Thunder=>"STAGGERED", Element.Earth=>"ROOTED", _=>""
        };

        // Each drake has a primary element and a second attack in its pattern.
        public static Element Attack(int round,int index) => round switch
        {
            0=>index%3==2?Element.Earth:Element.Fire,
            1=>index%4==3?Element.Thunder:Element.Ice,
            2=>index%2==0?Element.Shock:Element.Thunder,
            3=>index%3==2?Element.Fire:Element.Earth,
            _=>Element.Shock
        };

        public static Element Hen(int round,int serial) =>
            serial%2==0 ? (Element)(1+(round*2+serial/2)%5) : Element.Plain;
    }

    // Each combatant has its own clocks. Reapplying a status refreshes it.
    internal sealed class Conditions
    {
        readonly float[] timers=new float[(int)Element.Earth+1];
        public Element Latest { get; private set; }
        public bool Stunned => timers[(int)Element.Thunder]>0;
        public float Movement => Stunned || timers[(int)Element.Earth]>0 ? 0 :
            timers[(int)Element.Ice]>0 ? .48f : 1;
        public float AttackRate => Stunned || timers[(int)Element.Shock]>0 ? 0 : 1;

        public void Clear()
        {
            System.Array.Clear(timers,0,timers.Length);
            Latest=Element.Plain;
        }

        public void Apply(Element element)
        {
            if(element==Element.Plain) return;
            Latest=element;
            timers[(int)element]=Duration(element);
        }

        public float Pulse
        {
            get
            {
                if(Latest==Element.Plain) return 0;
                float left=timers[(int)Latest],age=Duration(Latest)-left;
                // A localized flash followed by a slower swell. Use simulation
                // time so the material holds its pose while paused.
                float wave=.68f+.31f*Mathf.Cos(age*11);
                return wave*Mathf.SmoothStep(0,1,left/.15f);
            }
        }

        static float Duration(Element element) => element switch
        {
            Element.Fire=>.54f, Element.Ice=>1.55f, Element.Shock=>.55f,
            Element.Thunder=>.32f, Element.Earth=>.48f, _=>0
        };

        public bool Tick(float dt)
        {
            bool burn=false;
            for(int i=1;i<timers.Length;i++)
            {
                if(timers[i]<=0) continue;
                timers[i]=Mathf.Max(0,timers[i]-dt);
                if(timers[i]==0 && i==(int)Element.Fire) burn=true;
            }
            if(timers[(int)Latest]==0)
            {
                Latest=Element.Plain;
                for(int i=1;i<timers.Length;i++)
                    if(timers[i]>0) Latest=(Element)i;
            }
            return burn;
        }
    }
}
