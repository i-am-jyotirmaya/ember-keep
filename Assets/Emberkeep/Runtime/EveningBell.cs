using System;

namespace Emberkeep
{
    // The chapter boundaries also drive the campaign, the save card and
    // the uninterrupted reading available from the title screen.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class EveningBell
    {
        internal static readonly string[] Sheets={"Bell","Eclipse","Chimes","Silence","Keepers","Dawn"};
        static readonly int[] starts={0,6,8,10,12,14,16,18,20};

        internal static readonly (string title,string story,int tile,Cue? cue)[] Pages={
            ("The bell keeper",
                "Every evening, Pip climbed the tallest tower in Emberkeep. The little fox had a very big job.\nHe rang five notes on the great brass bell, one for each dragon who guarded the floating islands.",0,Cue.Bell),
            ("One extra note",
                "The dragons followed the sound home through the clouds. Then Marigold, the hen who slept beside the bell, sang along.\nHer sixth note came out differently every night. Cinder always waited for it.",12,null),
            ("The stolen song",
                "One evening, the moon slid across the sun. A shadow in the eclipse heard Pip play.\nIt copied each note and sent it back as a violet chain. Five chains caught five dragons. The bell fell silent.",13,null),
            ("A familiar face",
                "Cinder had taught Pip how to toast an apple on the tip of a claw. Now he was breathing fire at the tower.\n“Duck!” Cinder cried. The chain pulled his head around for another blast.",1,Cue.Warn),
            ("An egg that rang",
                "Marigold rolled an egg against Pip’s boot. It rang with Cinder’s note. A link in his chain cracked.\nFor years, the hens had nested under the bell. Their eggs had soaked up its song.",2,null),
            ("A long shot",
                "The sound faded before it reached the next link. Pip needed to crack the shells right against Cinder’s scales.\nHe loaded his little brass cannon. “Hold still, old friend. I’m getting you out.”",14,null),

            ("A gentler flame",
                "With every splash of yolk, another link snapped. The violet light left Cinder’s eyes.\nHe hurried to warm a nest of frozen eggs. “Glacia’s in trouble, Pip. Look at the lake.”",8,null),
            ("Ice on the tower",
                "A path of ice ran from the lake to the bell tower. Glacia, who kept the mountain springs flowing, was freezing the water solid.\nFrost crept over Pip’s wheels. He had to free her before it reached the barrel.",15,null),

            ("Under the ice",
                "Glacia shook the last link from her wings. As the lake thawed, Pip heard a faint tapping under his feet.\nThree quick beats. A pause. Three more. He knew that signal.",4,null),
            ("A call for help",
                "Vesper used to drum on the roof when she wanted Pip to come out and watch a storm.\nNow she was tapping out a warning. Her chain was steering the next thunderbolt straight at the bell.",16,null),

            ("Follow the roots",
                "Freed from the chain, Vesper raced ahead. “Bramble’s been holding up the east island all night!”\nPip followed her to the old oak. Its roots were lifting the stones right out of the wall.",5,null),
            ("Hold on, Bramble",
                "Bramble held the island in a cradle of roots. Each tug of his chain tore another root loose.\nA boulder smashed beside the cart. Pip reached for another egg. “Just a little longer!”",17,null),

            ("The lost tower",
                "Bramble caught the island and set it gently back in place. Then he lifted a broken tower out of the mist.\nThere, tangled in the last chain, was Volta. Her lightning could wake the bell.",9,null),
            ("A spark of hope",
                "“Can you reach the bell?” Pip called.\nVolta tried. The chain dragged her back and a bolt struck the wall beside him. Pip rolled clear. First he had to give her room to fly.",18,null),

            ("Five notes",
                "The last link broke. Volta touched the bell with a spark. All five notes rang out across the islands.\nPip cheered. Then, from high above the tower, two of those notes rang back.",6,Cue.Chorus),
            ("The echo",
                "The shadow had learned the whole tune. This time it twisted two notes into one chain and caught Cinder and Glacia together.\nPip saw fire and ice rushing toward him. He would have to free them both.",19,null),

            ("A roof of wings",
                "As their chain fell, Cinder and Glacia spread their wings over the keep. Stones and burning sparks bounced off their backs.\nBehind them, Pip heard the bell’s fourth and fifth notes coming back.",10,null),
            ("Earth and lightning",
                "Bramble and Volta were bound together. Every rock Bramble tore from the wall lit up with Volta’s lightning.\n“Keep the roof over us!” Pip called to his friends. “Marigold, I need more eggs!”",20,null),

            ("Listen closely",
                "Pip broke the chain, then sank beside the bell. “We can’t keep doing this all night.”\nMarigold tapped his paw. She sang a tiny, wobbly note. Pip waited. For once, the sky was quiet.",21,null),
            ("One last flight",
                "The shadow could copy the bell, but it had never learned Marigold’s song.\nAnother echo caught Vesper and Glacia. “I’ll break the chain,” Pip told Marigold. “When you hear the bell, sing!”",7,null),

            ("The quiet moment",
                "The last shell burst. Vesper and Glacia pulled apart and the chain broke between them.\nPip dropped the firing lever and grabbed the bell rope. He had just enough time to play five notes.",22,Cue.Chorus),
            ("The sixth note",
                "Marigold took a great breath. Out came a whistle, a squeak and half a hiccup, all in one magnificent squawk.\nHigh above them, the shadow tried to sing it back.",11,Cue.Sixth),
            ("A crack of light",
                "It managed the whistle. It nearly got the squeak. By the time it tried the hiccup, Marigold was already singing something new.\nThe echo lost the tune. Sunlight poured through the cracks in the shadow.",23,null),
            ("Home by morning",
                "Five dragons circled home. Cinder landed on the tower with two toasted apples, one for Pip and one for Marigold.\nThese days, when evening comes, Pip waits for Marigold to sing the first note, too.",3,Cue.Daybreak)
        };

        internal static int Last => Pages.Length-1;
        internal static int Ending => starts[starts.Length-1];
        internal static int Start(int round) => starts[round];
        internal static int BeforeBattle(int round) => starts[round+1]-1;
        internal static int Chapter(int page)
        {
            int i=Array.BinarySearch(starts,page);
            return i>=0?i:~i-1;
        }
    }
}
