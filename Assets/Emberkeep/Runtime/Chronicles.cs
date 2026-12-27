using System.Collections.Generic;

namespace Emberkeep
{
    // The original campaign still stores the eight encounter IDs. Bind illustrated
    // interludes to those IDs, so an old checkpoint stays on its original fight.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class Chronicles
    {
        internal readonly struct Leaf
        {
            internal readonly string title, text, sheet;
            internal readonly int tile, columns, chapter;
            internal readonly Cue? cue;

            internal void Paint(UnityEngine.UI.RawImage image,float aspect=16f/9)
            {
                var texture=image.texture=UnityEngine.Resources.Load<UnityEngine.Texture>("Emberkeep/"+sheet);
                const float bleed=.0045f;
                float cell=1f/columns,w=cell-2*bleed;
                float h=UnityEngine.Mathf.Min(w,w*texture.width/texture.height/aspect);
                image.uvRect=new UnityEngine.Rect(tile%columns*cell+bleed,1-(tile/columns+.5f)*cell-h*.5f,w,h);
            }

            internal Leaf(string title,string text,int chapter,string sheet,int tile,int columns=3,Cue? cue=null)
            {
                this.title=title;
                this.text=text;
                this.chapter=chapter;
                this.sheet=sheet;
                this.tile=tile;
                this.columns=columns;
                this.cue=cue;
            }
        }

        internal static readonly Leaf[][] Books=Build();
        internal static readonly Leaf[] Opening={
            new Leaf("The Evening Bell","Every evening, Pip rang five notes to guide Emberkeep’s dragons home. Marigold, his hen, always sang a sixth.",0,"Bell",0,2,Cue.Bell),
            new Leaf("Linn’s promise","Before sailing east, Pip’s grandmother Linn gave him the bell key. “Leave a little room at the end. I’ll hear you.”",0,"Chronicle1",1),
            new Leaf("The stolen song","An eclipse twisted the bell’s notes into chains. One caught Pip’s friend Cinder and dragged him toward the tower.",0,"Bell",1,2,Cue.Warn),
            new Leaf("An egg that rang","Marigold’s golden egg rang with Cinder’s note and cracked a link. Pip loaded the cannon. “Hold still, old friend.”",0,"Bell",2,2)
        };
        internal static int Start(int region,int chapter)
            => System.Array.FindIndex(Books[region],leaf=>leaf.chapter==chapter);
        internal static int End(int region,int chapter)
            => System.Array.FindLastIndex(Books[region],leaf=>leaf.chapter==chapter);
        internal static int Last(int region) => Books[region].Length-1;
        internal static string Name(int region) => SkyRoute.Islands[region];

        static Leaf[][] Build()
        {
            var books=new Leaf[9][];
            var pages=new List<Leaf>();
            int region=0,tile=0;
            void Page(int chapter,string title,string text,Cue? cue=null) =>
                pages.Add(new Leaf(title,text,chapter,"Chronicle"+(region+1),tile++,3,cue));
            void Crossing(int chapter,int panel,string title,string text) =>
                pages.Add(new Leaf(title,text,chapter,"Crossing"+(panel/9+1),panel%9));
            void Legacy(int first,int last)
            {
                for(int i=first;i<=last;i++)
                {
                    var old=EveningBell.Pages[i];
                    pages.Add(new Leaf(old.title,old.story,EveningBell.Chapter(i),
                        EveningBell.Sheets[old.tile/4],old.tile%4,2,old.cue));
                }
            }
            void Close(string title,string text)
            {
                pages.Add(new Leaf(title,text,10,"SkyEndings",region,3,Cue.Daybreak));
                books[region++]=pages.ToArray();
                pages.Clear();
                tile=0;
            }

            Page(-1,"Before the bells","Long ago, the islands drifted so far apart that a birthday present could arrive three winters late. Then someone hung a bell between them. When it rang, every island turned toward the sound.",Cue.Bell);
            Page(-1,"The spare key","Pip’s grandmother Linn kept the bell. She gave Pip her brass key the morning she sailed east.\n“If I miss supper, ring the five notes. Leave a little room at the end. I’ll hear you.”");
            Page(-1,"Two cups","He rang them that night. And the next. Winter came. Each evening Pip poured two cups of tea and practiced until the notes were exactly right. Each morning he emptied one cold cup.");
            Page(-1,"A noisy arrival","One spring a shell split under the bell. A small white hen tumbled out, sneezed into the spare cup and spent the night asleep in it. Pip named her Marigold. He stopped emptying the cup.");
            Legacy(0,1);
            Page(0,"Apple lessons","Cinder could toast an apple without scorching its stem. He taught Pip by burning eighteen.\n“Try listening to the apple,” he said. On the nineteenth try Pip heard the skin begin to sing.");
            Legacy(2,2);
            Page(0,"On the other side","From the parapet, the shadow looked like a claw closing over the town. High above, something was reaching for the bell with both hands. From so far away it could barely hear the song.");
            Legacy(3,6);
            Page(1,"The smallest shield","A spark struck the nest. Marigold spread her wings over one last egg. The shell answered with a knock.\n“Right,” said Pip, scooping them both into the cart. “No one gets left in the cold.”");
            Legacy(7,17);
            Page(7,"The long swing","Pip caught the rope just as the parapet gave way. He swung out over a mile of empty air. Marigold stayed on the broken ledge, beating time with one foot. She was waiting for her turn.");
            Legacy(18,23);
            Page(8,"An answer","Between the apples lay a brass petal stamped with Linn’s little crooked star. A distant bell answered from the east. Pip put both cups in his bag. This time he would carry the song to her.",Cue.Bell);
            books[region++]=pages.ToArray();
            pages.Clear();
            tile=0;

            Page(-1,"The old promise","Before the islands had chimneys, Cinder carried live coals from door to door. A mole called Moss built a furnace that could warm the whole valley. Cinder promised it would never go cold.");
            Page(-1,"The missing keeper","Linn arrived with a broken petal from the great sky bell. Moss put it in the furnace to mend. A second flame woke beneath the first. He locked the door and sent Linn north for help.");
            Page(0,"The falling bridge","Pip bolted a sail to the carriage. The first gust took the bridge away beneath them. Far below, the furnace coughed. An island’s worth of smoke rose in the shape of Cinder’s head.");
            Page(1,"Chimney chicks","“Heads down!” Pip cried. Marigold dove headfirst into a chimney. Out came six sooty chicks, one by one. The seventh thing she pulled out was a tiny metal foot.");
            Crossing(2,0,"The hot nails","One by one the nails popped out of the deck. Pip caught the first in a glove and dropped it just as quickly. “That’s how to find the vents,” he told the chicks. “Watch the nails!”");
            Page(3,"The brass courier","The foot belonged to a clockwork swift. Pip wound it with Linn’s key. It tapped a message against his glove, two hard knocks and a trill. The same signal came back from under the floor.");
            Page(4,"A borrowed face","Out of the lava rose a perfect copy of Cinder, down to his chipped left horn. Pip held up an apple. The copy crushed it.\n“The real one would have asked for two,” Pip said.");
            Page(5,"Behind the door","Glacia’s ice stopped the flames and froze the hinges. Pip and a young mole hammered from opposite sides. The door fell flat. “I’m Kit,” she said. “Grandpa Moss is still down there.”");
            Crossing(6,1,"The egg chute","Kit drew a chute with a piece of charcoal. Pip bent the brass. Every time a fireball bounced off his shield, three eggs tumbled into the basket. Marigold tested it with a potato.");
            Page(7,"An open window","Kit found the vent wheel. Pip read the warning scratched into its rim. “Opening this lets the fire out.”\n“Exactly,” said Kit. “What do you think a chimney is for?”");
            Crossing(8,2,"Fire from below","The swift flew into the furnace. By the light of each passing spoke Pip caught a glimpse of a white mustache. Moss was still there. He was turning the great wheel by himself.");
            Page(9,"The Furnace Heart","The false dragon wore the petal in its chest. Behind it, Moss was wedging a vent open with his hammer. “Save the fire,” he shouted. “Just get that dreadful song out of it!”",Cue.Warn);
            Close("True north","Cinder caught the little flame as his double fell apart. Kit put it in a lantern for Moss. The repaired petal spun in Pip’s paw like a compass, pointing toward a sea of ice.");

            Page(-1,"The last ferry","Captain Fen took the mail across Frostglass Sea. On her last crossing she carried a sack of letters, a silver fox and a crate that hummed whenever the wind blew from the east.");
            Page(-1,"A second too long","A wave rose over the mast. Glacia froze it to give Fen time to turn. An echo kept singing the freezing note. One second stretched into a year. Even the spray hung still.");
            Page(0,"North by whistle","Pip’s compass stopped beside a silver fish, halfway through a jump. Marigold whistled to it. The fish blinked. Whatever was keeping it here was beginning to wear thin.");
            Page(1,"The glass keel","Beneath the clear ice Pip saw an upside-down ship. Someone in its cabin had lit a lamp. He pressed his ear to the ice and heard a kettle come to the boil.");
            Page(2,"A warm pocket","Cinder melted a circle just big enough for three seal pups and a nest. Every time the circle grew, the ship slipped deeper. They would have to thaw the sea in the right order.");
            Crossing(3,3,"The swinging anchor","Somewhere below, the anchor swung once each time the captain took a breath. Its point tapped the ice above the keel. One more tap and a crack would run all the way to the nest.");
            Page(4,"Two lanterns","Pip raised a blue lamp. His reflection raised a red one. “That’s not me,” he whispered. He flashed twice. The stranger flashed back, then pointed to a gap between the cliffs.");
            Crossing(5,4,"A blue trail","Marigold took the lamp in her beak. Its light found a path of blue scales set into the ice. On the underside of the path someone was walking beside them, step for step.");
            Crossing(6,5,"The empty hold","A squeal came from the hold. Two of the seals had taken the egg crate for a test run. The crate shot down a snowbank, turned neatly and stopped at Pip’s feet. He looked at the slope.");
            Page(7,"Needle passage","A sled made from a borrowed egg crate carried them down the gap. Icicles burst behind the runners. At the bottom Marigold stood on the brake. The brake came off.");
            Page(8,"A letter for Pip","Fen caught them through a porthole. “Your gran went ashore before the wave. Left you this.” The letter was soaked. Just two words remained. “Follow Bramble.”");
            Page(9,"Winter’s eye","The ship’s anchor was caught in Glacia’s crown. Pip saw the way out. Free the anchor, ring the ship’s bell, then let the wave finish falling. Fen grinned. “Everyone hold something!”",Cue.Warn);
            Close("Delivery at last","The fish landed with a plop. A hundred late letters sailed into harbor. The receding water revealed a root, as thick as a tower, tied to the next island with a red bow.");

            Page(-1,"The first knot","Every spring Bramble tied the islands a little closer together. Every summer a village grew on his branches. He loved hearing children run up and down his back.");
            Page(-1,"The red ribbon","One morning a squirrel named Rue heard a branch cry out. She tied her best ribbon around the split. By supper, the split had swallowed the ribbon and one of her mittens.");
            Page(0,"The green bow","Pip followed the root from the sea to a knot bigger than his cart. There was a mitten in it. A small voice from somewhere overhead said, “If you pull that, the bakery falls off.”");
            Page(1,"A terrible map","Rue drew a map in the mud. The bakery was balanced on the school, the school hung from the mill and the mill hung from a single tired claw. “That part’s Bramble,” she said.");
            Crossing(2,6,"The east root","A stone rolled free. Rue landed on top of it. Pip jumped after her. They ran backward as fast as they could, and the boulder carried them straight to the source of the trembling.");
            Page(3,"Acorn patrol","A hollow acorn full of chicks rolled past. Marigold jumped aboard and steered it into a moss bank. The chicks were sticky with something that shone like honey.");
            Page(4,"The thirsty machine","Golden sap was climbing uphill through brass pipes. Someone had built a pump to help the tree. The shadow had turned it around. Pip recognized the crooked star on its casing.");
            Page(5,"The price of a turn","Rue lowered Pip into the fork of the tree. Each turn of his wrench gave a branch its leaves back. Each turn also loosened Bramble’s grip. The bakery began to slide.");
            Crossing(6,7,"Sparrow rations","The sparrows had hidden three eggs in Pip’s cap for an emergency. They had also hidden a thimble, a button and the bakery key. Rue kept the key. “For after,” she said.");
            Crossing(7,8,"Under the oak","A spark caught in the dry bark. Pip threw his drinking water over it. A voice inside the tree said, “Thank you.” Bramble was awake. Why hadn’t he answered them before?");
            Page(8,"A face of bark","The wooden mask on Bramble’s face had grown over his eyes. “I can’t see where to put them,” he said. “Tell me where there’s room.” Pip looked down. There wasn’t any.");
            Page(9,"Many small hands","Rue ran to the school bell. At its sound every door opened. “Get him out of that mask,” she called to Pip. “Leave the weight to us.” A thousand paws took up the ropes.",Cue.Chorus);
            Close("The island stands","Bramble let go for the first time in a hundred years. The village held. Inside Linn’s pump Pip found a red kite string. It pulled straight up into a gathering storm.");

            Page(-1,"The storm post","Long before Pip was born, Nimbus carried messages through storms. A whisper in a bottle could cross the sky in one flash of lightning. Vesper taught him the best places to listen.");
            Page(-1,"The last delivery","Linn sent him two bottles. “If these arrive together, open them together.” A gust took one. Nimbus uncorked the other. Half a message started repeating inside his head.");
            Page(0,"A kite string","Rue’s kite carried Pip above the tallest trees. A voice as loud as a splitting mast cried, “Keep the sky bell shut!” Then it started again. Even the thunder sounded tired.");
            Page(1,"Bottle lightning","The second bottle was tangled in the string. A tiny voice inside it whispered, “You must never…” Pip put the two halves together. Vesper went very still.");
            Page(2,"High roost","Lightning struck the tallest rod. At the top sat Marigold, feathers standing straight up. She opened her beak. Out came the entire message in Linn’s voice, followed by a startled cluck.");
            Page(3,"The copper pear","The voice had come from a copper pear on the weather tree. Each fruit remembered a sound. Pip picked the smallest and heard his grandmother laughing. He tucked it into his pocket.");
            Crossing(4,9,"Split current","Two gold currents crossed beneath the wheels. In the instant they touched, the pear spoke again. “I can see your tower from here.” Linn had left a trail of sounds for him to follow.");
            Crossing(5,10,"Racing the rain","The storm was running east. Pip put every scrap of cloth he owned into the sail. On the far side of the rain he could make out a lighthouse flashing the first five notes of home.");
            Crossing(6,11,"Windfall","A gust turned the basket upside down. Marigold swung out by one foot and came back with a third bottle in her beak. It was so full of voices that the cork had started to sing.");
            Page(7,"Two signatures","Vesper and Volta wrote a path through the squall in forks of light. There was one more bottle above them. Inside, five voices spoke over one another so loudly the glass shook.");
            Page(8,"Five stolen voices","Nimbus had been carrying the guardians’ cries ever since the eclipse. Every time he tried to speak, a different dragon answered. Pip knew what it was like to wait for a familiar voice.");
            Page(9,"Return to sender","“You can set those down now,” Pip called. He held up the empty bottles. A great indigo wing folded around the lighthouse. They would have to catch each voice as it came.",Cue.Warn);
            Close("One dry page","Nimbus spoke a single word in his own voice. “Below.” He gave Pip a book soaked through with rain. On its only dry page, a lighthouse shone straight down into the sea.");

            Page(-1,"A sinking library","When the first bell cracked, its keepers hid the repair plans in a library. They lowered it under the sea, where the wandering echo could never hear the pages turn.");
            Page(-1,"The last borrower","The gold librarian remembered every borrower. Linn had taken out a book called The Care of Sleeping Suns. She returned the book on time, with one page carefully cut out.");
            Page(0,"The reading light","Pip steered the diving bell down the lighthouse beam. Behind a forest of coral, a thousand lamps came on. Marigold pressed her beak to the glass. Someone was waving eight arms.");
            Crossing(1,12,"Salt in the gears","The lift stopped between floors. Pip scraped salt from its winch with the edge of his key. Beneath the crust was a nick exactly the size of his grandmother’s old turning tool.");
            Page(2,"Overdue","A crab in spectacles stamped the soggy book. “One egg for water damage. One for the page. One for the inconvenience.”\n“Whose inconvenience?” Pip asked.\n“Mine. I missed lunch.”");
            Page(3,"An inkling","A drop of ink slid off the counter. It spread two wings and tried to crawl into the book. The crab dropped his stamp. “Oh dear. Your shadow has learned to read.”");
            Crossing(4,13,"Twin bookmarks","The crab brought out an atlas fastened with two ribbons. “Open them at the same time, please. Last time someone opened just one, the western half of the sky fell out.”");
            Page(5,"Islands of paper","The atlas unfolded until it covered the floor. Every island on it had a little bronze petal. The biggest space was empty. Marigold pulled the missing page out of her nest.");
            Page(6,"The sleeping sun","In the picture a dark dragon sheltered the sun beneath her wings. Once, at dusk, she kept its last ember warm until morning. The eclipse was the oldest guardian of them all.");
            Crossing(7,14,"Rising water","A window cracked. Water poured down the stacks. The crab saved the books in alphabetical order until Pip gave him the other end of a shelf and together they floated the entire alphabet to safety.");
            Page(8,"The iron index","The gold librarian barred the vault with a hundred brass clasps. Each bore a name. One had been scratched blank. “What do you call someone,” he asked, “when everyone has forgotten her?”");
            Page(9,"Keeper of Names","Pip tried the five notes. Each opened a clasp and slammed the last one shut. The crab rattled his stamp in time. “Try the colors,” he said. “That’s how we shelve the songs.”",Cue.Chorus);
            Close("A name in the margin","Behind the last clasp was a picture of Linn cradling a tiny dark dragon. In the margin she had written, “Her name is Morrow. I’m going to bring her voice home.”");

            Page(-1,"The evening choir","Morrow once knew a hundred lullabies. The choir of the Hollow Isles taught her a new one every night. She sang until the last light went to sleep. Then she listened for an answer.");
            Page(-1,"The empty seats","When the bell broke, the choir’s voices flew into the crack. Morrow tried to sing both parts. After a hundred lonely nights all she could do was repeat the last sound she heard.");
            Page(0,"The whisper ferry","The ferryman asked for a song in payment. Pip started his grandmother’s favorite. He got as far as the second word. The ferryman sighed. “That’s one word farther than most.”");
            Page(1,"Borrowed breath","Pip tried to whistle. A blue curl of mist slipped from his lips. Across the water someone finished the tune for him. He knew that particular squeak on the high note.");
            Page(2,"The white garden","Marigold followed a trail of glowing footprints beneath a garden of upside-down flowers. Pip kept losing the trail. The prints were getting smaller with every step.");
            Crossing(3,15,"Ember moths","Tiny flames came up between the planks. Marigold caught one on the tip of her beak. It opened two orange wings and hummed the missing ending of Pip’s song.");
            Page(4,"A stowaway","His satchel hiccuped. Inside was a scrap of night with two enormous eyes. “Morrow?” Pip whispered. “Morrow?” she whispered back. When he offered his paw, she took just one finger.");
            Crossing(5,16,"The long silence","Pip offered the little dragon half his supper. She waited for him to take the first bite. When he did, she swallowed her half, the shell and one of the buckles on his satchel.");
            Page(6,"A seat for Linn","The old amphitheater was full of shadows, all still in their seats. On the front bench lay a blue shawl. Pip sat beside it and waited. There was no one left to tell him what to do.");
            Crossing(7,17,"Lost at dusk","Lightning lit a path across the gulf for the length of a blink. The birds’ shadows rose from their seats. For just an instant Pip could see what they had all been facing.");
            Page(8,"The understudy","A shape rose over the stage, wearing all the voices Morrow had lost. It spoke in Linn’s voice. “Stay here with me.” For a moment Pip wanted that more than anything in the world.");
            Page(9,"Voice of Night","Then it said exactly the same thing, in exactly the same way. Linn never sang a song twice alike. Pip stood. “You can keep the echo. We came for the singers.”",Cue.Warn);
            Close("Her first word","Marigold sang one wobbly note. Morrow tried it, missed and laughed. A hundred birds took flight. The little dragon pointed toward a broken ring of gold and said a word of her own. “Linn.”");

            Page(-1,"The careful king","The king of the high islands was made of brass. His people built him to keep perfect time. For three hundred years he never missed a beat. Then the ground shook, and the sky bell cracked.");
            Page(-1,"A perfect repair","He bolted every petal shut so the bell could never break again. The islands stopped hearing one another. They drifted apart, pulling the king’s beautiful crown into nine pieces.");
            Page(0,"The missing center","From a distance the crown looked like a ring of ruins. Up close Pip saw doorways, lamps and a clothesline. Someone had been living here. Two cups stood on the sill.");
            Page(1,"A stubborn hinge","Cinder heated the first hinge. Pip tried the brass key. From inside came a complaint. “You’re turning it the wrong way, little fox.” Pip nearly dropped his wrench into the clouds.");
            Crossing(2,18,"The windlass","Two pins held the door shut. Pip drew them both. The door rose an inch, then stuck. A familiar gray muzzle appeared between the bars. “I see you’ve grown into those goggles.”");
            Page(3,"Express delivery","Linn was alive, trapped in the clock chamber. She had kept the islands from drifting farther apart with hairpins and bits of wire. Marigold put the whole flock to work carrying rivets.");
            Crossing(4,19,"Fault lines","The ground gave a great lurch. A chick hopped from one stone to the next. Between the two stones a crack opened wide enough for Pip to see the stars below the world.");
            Crossing(5,20,"The last rivet","Pip searched his empty pockets. Behind him came a tiny determined peep. The smallest chick had carried the last rivet all the way across the gap. He held out his paw.");
            Page(6,"A crooked halo","They fitted the petals back into the crown. With every click Pip heard another island. The last socket waited under his paw. “Go on,” said the king. “Make it perfect.”");
            Page(7,"One scared heart","Behind the statue’s chest plate, a tiny clockwork heart was racing. “If I let it ring and it breaks again,” the king whispered, “what will become of my people?”");
            Page(8,"The royal guard","Two metal dragons rose on lengths of chain. Linn pushed the second pin back through the bars. “I’ve spent years trying to quiet that heart. Can you show it how to miss a beat?”");
            Page(9,"The last bolt","The guards struck in perfect time. Marigold caught Pip’s scarf and pulled just as he raised the wrench. A blow missed. In the little gap that followed, the king heard his people singing.",Cue.Bell);
            Crossing(10,24,"Two cups","When the door opened Pip tried to tell Linn everything at once. He managed half a word. She folded her shawl around his shoulders, and for a little while the two of them simply breathed.");
            Close("Room at the end","Pip left the last hinge loose. The bell could change its tune with every breeze. For once the king forgot to count the seconds. The sound of his people was enough.");

            Page(-1,"One small ember","Before there were bells or kings, Morrow woke alone in the dark. She found a spark too small to warm even her nose. All night she breathed on it. In the morning it rose as the sun.");
            Page(-1,"What Linn heard","The night she left Emberkeep, Linn heard that same small breath inside the bell. She had followed it all the way to the crown. “I thought I had to mend everything before I could come home.”");
            Page(0,"Before sunrise","The sky bell hung free. A ray of light crossed the ice and stopped just short of it. Little Morrow looked up. High above her, the rest of her enormous shadow spread its wings.");
            Page(1,"A small flame","Cinder offered one apple-sized flame. The shadow sent back a mountain of fire. Pip did something he had never tried in a fight. He set a cold apple on the parapet for afterward.");
            Crossing(2,21,"The second note","Glacia tapped the frozen falls. Two rings of light traveled back through the ice. The second arrived just a little late. It was beautiful. Pip put the tuning key away.");
            Page(3,"A falling note","Glacia let the waterfall finish falling. Vesper drummed three beats and a pause. Pip answered with his wrench. The shadow copied the beats perfectly. It still could not understand the pause.");
            Page(4,"The last root","Bramble opened his claws. For one delicious, terrifying moment the islands floated loose. Then Volta lit the tower. One by one the other islands lit lamps of their own.");
            Crossing(5,22,"The fifth note","From the top of the white tower Volta sent one bright spark across the valley. A moment later a window shone in the house where Pip had grown up. Someone had left a light for them.");
            Page(6,"A whole choir","Five chicks climbed onto the bell rope. Marigold puffed out her chest. Each chick sang a different, thoroughly dreadful note. For the first time Pip heard his grandmother laugh in person again.");
            Page(7,"The long shadow","Morrow climbed out of Pip’s satchel. Her great shadow bent down to meet her. As they joined, five bright chains pulled tight across the sun. The bell began to crack along the old seam.");
            Crossing(8,23,"The loose hinge","The great bell swung crookedly. Pip’s first instinct was to straighten it. Linn slipped her paw into his. “If you’d played the tune perfectly,” she said, “how would I have known it was you?”");
            Page(9,"The sixth note","Pip laid down his wrench. “One more flight,” he told the five dragons. “Send me your notes. When the chains fall, leave her the last one.” Morrow took a long, trembling breath.",Cue.Chorus);
            Crossing(10,25,"A song of her own","The last link fell. Morrow sang a low note that turned warm at the edges. It belonged to none of the five guardians. The small gold sun stirred under her wing and opened one sleepy eye.");
            Crossing(10,26,"The spare cup","Back in the attic, Linn set out two cups. Pip fetched a third, just big enough for Marigold. “We can stay a little longer,” Linn said. There was no ship waiting this time.");
            Close("Home by nightfall","Every island answered in a different key. Out on the parapet Pip hung up his wrench and fell asleep against Marigold’s warm feathers. Tonight, for the first time, the bell sang him home.");
            return books;
        }
    }
}
