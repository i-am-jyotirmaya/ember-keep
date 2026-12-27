using System;
using System.Collections.Generic;
using UnityEngine;
using static Emberkeep.Species;
using static Emberkeep.Trial;

namespace Emberkeep
{
    internal enum Trial { Duel, Nest, Vents, Mirror, Armor, Ration, Surge, Frost, Roots, Storm, Tide, Eclipse, Crown, Dawn, Streak, Rally, Refill, Escort, Bells, Linked }

    // The first eight IDs are also the original campaign's checkpoint indices.
    internal readonly struct Mission
    {
        internal readonly int number, region, stage;
        internal readonly string title, story;
        internal readonly Encounter fight;
        internal readonly Trial trial;
        internal readonly bool boss, watch;
        internal readonly float pace;
        internal int BellGoal => 3+(region+1)/3;
        internal float Grace => watch?0:Mathf.Clamp01((5-number)*.25f);
        internal string Opponent => boss && !watch?BossPatterns.Title(region):fight.Label;
        internal bool Elite => boss || trial==Armor || trial==Surge;
        internal int Gold => watch ? (boss?90:Elite?45:15)+5*Math.Min(5,(number-1)/10) : (boss?240:80+region*5);
        internal int Ore => boss?5:Elite?3:1;
        internal string BonusRule => trial switch {
            Escort=>"Hit the charging dragon",
            Bells=>"Shoot when gold",
            Linked=>"Reflect to open its twin",
            Streak=>"2 hits in a row = +1 egg",
            Rally=>"Catch a hen to reset shield",
            Refill=>"Reflect to gain 3 eggs",
            _=>null
        };
        internal string Objective => trial==Bells?$"Play {BellGoal} notes. Hit gold bells. Reflect to freeze them.":
            trial==Linked?"Reflect for eggs and expose the twin for 5s. Elemental eggs break shields.":
            trial==Escort?"Save two hens. Hit the charging dragon or shield the marked lane. Each hen brings fresh eggs.":
            BonusRule ?? (boss && !watch?BossPatterns.Hint(region):trial switch {
            Nest=>"Protect the flock. Lose fewer than 6 hens to fire.",
            Vents=>"Watch for eruptions below your wheels.",
            Mirror=>"Reflect twice to break the last link.",
            Armor=>"Reflect to crack the armor for 6 seconds.",
            Ration=>"Small clutches. A return loads 3 eggs.",
            Surge=>"Rapid volleys. Watch for shorter pauses.",
            Frost=>"Dodge ice falling on alternating lanes.",
            Roots=>"Earth waves split on impact. Return the stone.",
            Storm=>"Step out of the marked lightning column.",
            Tide=>"The glowing element deals double damage.",
            Eclipse=>"A shadow hides the dragon between volleys.",
            Crown=>"Break the shell with returns or elemental eggs.",
            Dawn when region==8=>"Allied dragons send you elemental eggs.",
            Dawn=>"The guardian cycles through all five attacks.",
            _=>"Break the chains with eggs and reflections."
        });

        internal Mission(int number,int region,string title,string story,Encounter fight,Trial trial,
            bool boss=false,bool watch=false,float pace=1,int stage=0)
        {
            this.number=number;
            this.stage=stage;
            this.region=region;
            this.title=title;
            this.story=story;
            this.fight=fight;
            this.trial=trial;
            this.boss=boss;
            this.watch=watch;
            this.pace=pace;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class SkyRoute
    {
        internal const int Count=88;
        internal static readonly string[] Islands={
            "The Evening Bell","Cinderfall","Frostglass Sea","The Briar Crown","Stormreach",
            "The Sunken Library","The Hollow Isles","The Broken Crown","The First Dawn"
        };
        internal static int First(int region) => region==0?0:8+10*(region-1);
        internal static int Region(int index) => index<8?0:1+(index-8)/10;
        internal static readonly string[] Endings={
            "Marigold sings first now. On the first morning of peace, a bell answers her from beyond the clouds.",
            "Inside the furnace Pip finds a bronze petal. When Marigold taps it, a tiny compass turns north.",
            "The thaw reveals a root as broad as the keep. Someone has tied the next island to it with a bow.",
            "The bow was a bandage. Bramble has held the world together for a hundred years, one root at a time.",
            "The storm guardian puts a wet book in Pip's paws. The only dry page is a drawing of a sleeping sun.",
            "The eclipse was a guardian too. It once sang the islands to sleep until the first bell cracked.",
            "Marigold gives the shadow back its voice. It whispers a name, then points to the broken crown.",
            "All the pieces fit. Pip leaves one hinge loose so the bell can change its tune with every breeze.",
            "The eclipse opens its wings. A hundred islands answer in a hundred keys. Pip hangs up his wrench. Tonight, for the first time, the bell sings him to sleep."
        };
        internal static readonly Mission[] All=Build();

        // The escort occupies a gallery slot between chapters 4 and 5.
        // Keep the original mission IDs and per-book escort saves intact.
        internal const int EscortSlot=4;
        internal static int BeforeEscort(int region) => First(region)+EscortSlot-1;
        internal static Mission FlockEscort(int region) => new Mission(First(region)+1,region,
            "Flock escort","Marigold leads three hens across the bridge, one at a time. Guard their crossing.",
            new Encounter((Species)(region%5),1,All[First(region)].fight.sky),Escort);

        static Mission[] Build()
        {
            var route=new List<Mission>(Count);
            for(int i=0;i<Encounter.All.Length;i++)
            {
                int page=EveningBell.BeforeBattle(i);
                var trial=i switch { 1=>Streak, 2=>Bells, 3=>Rally, 5=>Refill, 6=>Linked, _=>Duel };
                route.Add(new Mission(i+1,0,EveningBell.Pages[page].title,EveningBell.Pages[page].story,
                    Encounter.All[i],trial,i==7,pace:Mathf.Min(1,.8f+.05f*i)));
            }
            void Add(string name,Species first,Trial rule,string story,Species? second=null)
            {
                int region=Region(route.Count), step=route.Count-First(region);
                bool boss=step==9;
                int sky=region switch { 2 or 5=>1, 4 or 6 or 8=>2, _=>0 };
                int hp=52+8*region+step*2+(boss?36:0);
                var encounter=second.HasValue
                    ?new Encounter(first,hp*2/3,sky,second.Value,hp*3/5)
                    :new Encounter(first,hp,sky);
                route.Add(new Mission(route.Count+1,region,name,story,encounter,rule,boss,false,
                    1+.012f*region+(rule==Surge?Mathf.Min(.13f,.04f*region):0)));
            }

            Add("The falling bridge",Cinder,Bells,"A bell rings beyond the valley. Pip bolts a sail to his cart and follows the sound across a bridge of ash.");
            Add("Marigold's rescue",Cinder,Nest,"Marigold hears peeping in a chimney. She sets the chicks down on deck, right in the path of a fireball.");
            Add("The smoldering deck",Volta,Vents,"The boards turn red under the wheels. A second later, the first iron nail sails past Pip's nose.");
            Add("The brass courier",Vesper,Mirror,"A little brass bird carries a message sealed with two links. Each return loosens one.");
            Add("Ashwing duel",Cinder,Armor,"Cinder's reflection climbs out of the lava wearing a coat of cooled stone.");
            Add("Ice over flame",Glacia,Frost,"Glacia tries to douse the fire. Her echo freezes the steam into a shower of knives.",Cinder);
            Add("The trapped bell",Bramble,Ration,"The last crate slips overboard. Pip rigs a chute to catch eggs whenever the shield rings.");
            Add("The broken span",Bramble,Linked,"The bridge gives way. Two enormous silhouettes rise through the gap.",Cinder);
            Add("Fire from below",Volta,Surge,"The furnace spins up. Volta races its flywheel to keep the door from closing.");
            Add("The Furnace Heart",Cinder,Armor,"Behind the door, a giant copy of Cinder guards the furnace. Something brass glints between its claws.");

            Add("North by whistle",Glacia,Duel,"The compass points at a frozen wave. Inside, a silver fish is trying to finish a jump.");
            Add("Thin ice",Glacia,Frost,"Pip tests the ice with a spanner. The ceiling answers first.");
            Add("A warm pocket",Cinder,Nest,"The chicks huddle in a warm patch. Pip steers the fire away from their nest.");
            Add("The glass keel",Bramble,Roots,"An old ship drifts past upside down. Its anchor cracks the ice from below.");
            Add("Two reflections",Glacia,Mirror,"A mirrored gate has no handle. Two chimes will open it.",Vesper);
            Add("The blue lantern",Volta,Tide,"A lantern under the deck changes color. The eggs in Pip's basket glow in reply.");
            Add("The empty hold",Vesper,Ration,"A family of seals has borrowed the egg crate for a sled.");
            Add("Needle passage",Glacia,Frost,"Reflected cliffs make a second sky. Ice drops out of both.",Volta);
            Add("The pearl diver",Bramble,Armor,"A diver made of stone will not let go of the bell rope.");
            Add("Winter's eye",Glacia,Crown,"The storm closes around Glacia. Under her icy crown the lost bell is still swinging.");

            Add("The green bow",Bramble,Duel,"A knot in the roots is bigger than the cart. Pip finds a child's mitten caught in it.");
            Add("Sap runners",Volta,Surge,"Golden sap runs uphill to feed the branches. Something is drinking it dry.");
            Add("Roots on the rail",Bramble,Roots,"The east root shivers. Loose stones begin to roll in both directions.");
            Add("Acorn patrol",Cinder,Nest,"Marigold finds a hollow acorn full of eggs and adopts the entire clutch.");
            Add("The gardener",Glacia,Tide,"A gardener's lamp blinks from a hollow trunk. Match its color to stir the seeds.");
            Add("A divided trunk",Bramble,Mirror,"Two roots are pulling the same branch apart. Send the echoes back.",Glacia);
            Add("Sparrow rations",Volta,Ration,"The last three eggs fit in Pip's cap. The sparrows keep the rest.");
            Add("Under the oak",Cinder,Roots,"One stray spark could set the oak alight. Bramble tears up the paving to smother it.",Bramble);
            Add("Bark and brass",Vesper,Armor,"A wooden mask grows around the last free bell. Its eyes flash with lightning.");
            Add("The root keeper",Bramble,Crown,"Bramble's shadow has both claws on the trunk. Free him before he uproots the island.");

            Add("The kite string",Vesper,Storm,"A kite hooks the mast and pulls the carriage into the clouds.");
            Add("Bottle lightning",Volta,Mirror,"Pip finds a message trapped in two bottles of lightning.");
            Add("The high roost",Vesper,Nest,"The chickens have chosen the tallest lightning rod for a perch.");
            Add("Thunder orchard",Bramble,Storm,"Every thunderclap knocks another copper fruit loose.");
            Add("Split current",Volta,Tide,"Two currents circle the mast. A single color flashes where they meet.",Glacia);
            Add("Racing the rain",Glacia,Surge,"The only way through the squall is to keep pace with its leading edge.");
            Add("Windfall",Cinder,Ration,"A gust carries off the basket. Marigold catches it, upside down.");
            Add("Parallel sparks",Vesper,Storm,"The storm writes two names in the sky. Neither belongs to a dragon Pip knows.",Volta);
            Add("The weathervane",Volta,Armor,"A golden weathercock turns to face Pip no matter which way the wind blows.");
            Add("Nimbus",Vesper,Dawn,"Nimbus, the forgotten storm guardian, has stitched five voices into a single thunderhead.");

            Add("The reading light",Volta,Tide,"The soaked book opens at a picture of a lighthouse. Its beam sweeps across the real sea.");
            Add("Salt in the gears",Glacia,Frost,"The lift sticks halfway down. Pip clears salt crystals from the winch.");
            Add("A shelf of shells",Bramble,Ration,"A librarian crab fines Pip three eggs for dripping on the floor.");
            Add("The ink pool",Vesper,Eclipse,"An ink stain slides off the paper and spreads its wings.");
            Add("Twin bookmarks",Cinder,Mirror,"Two ribbons hold the atlas shut. Their metal tips ring like tiny bells.",Glacia);
            Add("A nest of maps",Bramble,Nest,"Someone has shredded the oldest map for bedding. Marigold knows exactly where it went.");
            Add("The index",Volta,Tide,"The shelves sort themselves by the color of the last note played.");
            Add("Rising water",Glacia,Roots,"The sea pushes the floor up. Books break loose like startled fish.",Bramble);
            Add("The locked page",Vesper,Crown,"A page bound in silver holds the original drawing of the bell.");
            Add("Keeper of names",Volta,Armor,"The last librarian wears an iron shell covered in the names of forgotten guardians.");

            Add("Whisper ferry",Vesper,Eclipse,"The ferryman asks for a song. The moment Pip starts, his voice disappears.");
            Add("The empty choir",Glacia,Mirror,"Two echoes are all that remains of a hundred singers.");
            Add("The white garden",Bramble,Roots,"The flowers grow upside down. A buried drum rolls under the path.");
            Add("Ember moths",Cinder,Vents,"Little lights flare below the cart. Marigold warns Pip to move.");
            Add("Borrowed voices",Vesper,Eclipse,"A voice like Pip's calls for help. A second voice answers from his pocket.",Cinder);
            Add("The long silence",Volta,Ration,"Even the cannon is silent. Only a clean return can shake loose a full clutch.");
            Add("The ghost rookery",Glacia,Nest,"The hens are very real. Their shadows have already fled the nest.");
            Add("Lost at dusk",Bramble,Storm,"Lightning briefly shows a path across the gulf.",Volta);
            Add("The stolen song",Vesper,Surge,"Pip's own song comes racing back, far too fast to sing.");
            Add("Voice of night",Glacia,Eclipse,"Marigold follows a hiccup into the dark. Someone has been practicing her sixth note.");

            Add("A crown in pieces",Bramble,Crown,"The crown is a ring of islands. Its empty sockets are exactly the size of Pip's bronze petals.");
            Add("Falling embers",Cinder,Vents,"Pip heats the first hinge. The broken metal sparks back.");
            Add("The windlass",Volta,Mirror,"Two locking pins hold the highest island out of reach.");
            Add("An urgent delivery",Vesper,Nest,"Marigold's flock carries the pins across the deck one nail at a time.");
            Add("Fault lines",Bramble,Roots,"The islands pull apart as Pip turns the wrench.",Glacia);
            Add("The last rivet",Cinder,Ration,"One rivet, one hammer, and a basket that feels much too light.");
            Add("A crooked halo",Glacia,Tide,"The crown tilts. Pip tunes each petal by its light.");
            Add("Two for the rope",Volta,Surge,"The last two guardians take the strain together.",Vesper);
            Add("Royal guard",Bramble,Armor,"A statue steps off the plinth. It has kept watch for a thousand years.");
            Add("The broken king",Cinder,Crown,"The crown remembers its old master. Pip hears the bell crying out beneath the gold.",Volta);

            Add("Before sunrise",Glacia,Frost,"A sliver of sunlight shines through the hinge. Everything above it is still frozen.");
            Add("The first note",Cinder,Vents,"Cinder offers a flame small enough to warm an apple. The echo makes a mountain of it.");
            Add("The second note",Glacia,Mirror,"Two clear chimes turn the frozen waterfall back into a river.");
            Add("The third note",Vesper,Storm,"Vesper drums on the roof again. This time Pip knows the answer.");
            Add("The fourth note",Bramble,Roots,"Bramble lets go of the last root. For a moment, the whole world floats.");
            Add("The fifth note",Volta,Tide,"Volta lights the tower from within. The old bell shows its true colors.");
            Add("One last clutch",Cinder,Nest,"Beneath the bell, five small beaks join Marigold's chorus.",Bramble);
            Add("The long shadow",Glacia,Eclipse,"Two dark wings stretch from horizon to horizon. The sun has almost gone.",Vesper);
            Add("A loose hinge",Volta,Crown,"The wrench slips. The bell swings crookedly, making a sound the shadow has never heard.",Cinder);
            Add("The eclipse guardian",Vesper,Dawn,"Pip puts down the wrench. The guardian must hear all five notes, and the one that changes every night.");
            return route.ToArray();
        }

        // Later crossings revisit one island mechanic before the story battle.
        // A region finale also includes a second, paired gate guard.
        internal static int Stages(int index) => index<8?1:All[index].boss?3:Region(index)>=2?2:1;
        static readonly Trial[] crossings={Duel,Vents,Frost,Roots,Storm,Tide,Eclipse,Crown,Mirror};
        static readonly string[] approaches={
            "", "A furnace gate rattles. Marigold points to two bright eyes in the smoke.",
            "Pip follows a trail of feathers over the ice. Every third footprint belongs to something much bigger.",
            "A root rises to lift the cart. Another curls around the wheels and refuses to let go.",
            "The lightning picks out a shortcut through the clouds. Pip steers between the flashes.",
            "A book floats up from below. Its pages turn the color of a dragon's breath.",
            "A lantern swings from a thread of shadow. Marigold can see wings beating behind it.",
            "A gold leaf blows across the deck. When Pip picks it up, the whole sky starts to shake.",
            "Pip hears a familiar echo from the valley. It races up the tower ahead of him."
        };
        static readonly string[] fragments={
            "", "", "The silver fish finishes its jump. Something is following it through the ice.",
            "A tiny hand takes the mitten. Its owner points up into the highest branches.",
            "The kite string snaps. A burst of lightning shows Pip where to land.",
            "The lighthouse opens one enormous eye. A winding stair drops into the sea.",
            "Pip can hear his song now, coming from the far shore.",
            "The first petal clicks into place. A second socket glows above the clouds.",
            "The first ray of sunlight misses the bell by a whisker. Pip nudges the sail."
        };
        internal static Mission Stage(int index,int stage)
        {
            var last=All[index];
            if(stage>=Stages(index)-1)
            {
                if(stage==0) return last;
                if(last.boss) return new Mission(last.number,last.region,last.title,last.story,last.fight,last.trial,true,false,last.pace,stage);
                string answer=index==First(last.region)?fragments[last.region]:Reply(last);
                return new Mission(last.number,last.region,last.title,answer,last.fight,last.trial,false,false,last.pace,stage);
            }
            int region=last.region;
            var first=(Species)(((int)last.fight.first+1+(index+stage)%4)%5);
            int hp=44+7*region;
            bool pair=stage==1;
            var trial=pair?Mirror:crossings[region];
            if(trial==last.trial || trial==Mirror && last.boss && !pair)
                trial=pair?Ration:region%2==0?Surge:Nest;
            // Use the mission's own text on regular crossings. Save the reveal for the boss.
            var story=pair?"Two guardians bar the belfry. Marigold taps a rhythm on the brass. The lock clicks in time.":
                last.boss?approaches[region]:last.story;
            // Rotate the two special crossings through different chapters in each book.
            int offset=index-First(region);
            if(region>=2 && stage==0 && offset==(5*region+1)%9)
            {
                trial=Bells;
                story="Three bells swing above the bridge. Marigold hears the golden one calling.";
            }
            if(region>=2 && stage==0 && offset==(5*region+5)%9)
            {
                trial=Linked;
                pair=true;
                story="Two guardians share a shield. When one hears its own echo, the other's shield flickers.";
            }
            var fight=pair?new Encounter(first,hp*2/3,last.fight.sky,(Species)(((int)first+2)%5),hp*2/3):
                new Encounter(first,hp,(last.fight.sky+1)%3);
            return new Mission(last.number,region,last.title,story,fight,trial,false,false,
                1+.01f*region+(trial==Surge?.13f:0),stage);
        }

        static string Reply(Mission m) => m.trial switch {
            Nest=>"Marigold counts the flock twice. Pip rolls his cart between the hens and the next burst of flame.",
            Vents=>"A spark lands on Pip's nose. He can feel the next blast through the soles of his boots.",
            Mirror=>"Pip polishes his shield with the end of his scarf. Marigold lifts two feathers.",
            Armor=>"A seam of light flashes across the armor each time the shield rings. Pip takes aim.",
            Ration=>"Marigold peers into the empty basket. Pip turns the brass chute toward the sky.",
            Surge=>"The beating of wings grows faster. Pip tightens the brake and waits for a gap.",
            Frost=>"The ice sings first on the left, then on the right. Pip starts tapping his foot in time.",
            Roots=>"Marigold hops onto the wheel. Two waves of stone roll across the deck below her.",
            Storm=>"Pip's fur stands on end. A thin column of light marks the deck at his feet.",
            Tide=>"Pip holds up an egg. Its shell turns the same color as the light above them.",
            Eclipse=>"A shadow flickers across Marigold's eyes. Pip waits for the wings to catch the light.",
            _=>"A crack appears in the shell. A flash of color opens it a little wider."
        };

        internal static Mission Wave(int seed,int wave)
        {
            var random=new System.Random(unchecked(seed+wave*7919));
            bool boss=wave%10==0, elite=wave%5==0;
            var first=(Species)random.Next(5);
            var second=(Species)(((int)first+random.Next(1,5))%5);
            bool pair=boss || wave%5==4 || (wave>20 && random.Next(5)==0);
            int hp=Mathf.RoundToInt((elite?80:58)*(1+.03f*Math.Min(20,wave-1)));
            var fight=pair?new Encounter(first,hp*2/3,random.Next(3),second,hp*3/5)
                          :new Encounter(first,hp,random.Next(3));
            Trial trial=boss?Dawn:elite?Armor:wave<6?Duel:(Trial)random.Next((int)Vents,(int)Crown+1);
            float pace=1+Mathf.Min(.25f,(wave-1)*.007f+(trial==Surge?.1f:0));
            return new Mission(wave,0,boss?"Midnight bell":elite?"Elite flight":"Night Watch","",fight,trial,boss,true,pace);
        }
    }
}
