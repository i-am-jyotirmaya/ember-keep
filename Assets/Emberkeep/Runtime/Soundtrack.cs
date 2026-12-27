using UnityEngine;

namespace Emberkeep
{
    public sealed class Soundtrack : MonoBehaviour
    {
        internal const string Muted="emberkeep.muted";
        public AudioSource music, sfx;
        public AudioClip[] samples;
        enum Piece { Cloudstep, PaperWings, SilverInk, Windward, CinderRush, NightCurrent, Chainbreaker, LastEclipse, FirstFlight, SkyGallop }
        Piece piece;
        AudioSource outgoing, ambience;
        AudioClip title, paper;
        bool started, airStarted;
        int region=-1, leaf=-1;
        float nextLeaf, duck;
        readonly AudioClip[] impacts=new AudioClip[(int)Element.Earth+1];
        struct Voice
        {
            public AudioClip first,second;
            public bool alternate;
            public float ready;
        }
        static readonly int Pip=System.Enum.GetValues(typeof(Species)).Length;
        readonly Voice[] voices=new Voice[Pip+1];
        Voice flock;
        AudioClip flutter;
        AudioClip diamond, revive, bell, daybreak, chorus, sixth;
        internal static AudioClip Load(string name)
        {
            var clip=Resources.Load<AudioClip>("Emberkeep/Audio/"+name);
            Prepare(clip);
            return clip;
        }
        float titleVolume;

        static void Prepare(AudioClip clip)
        {
            // Web Audio decodes each clip asynchronously. Start that work
            // on the title screen so first-use effects don't arrive late.
            if(clip!=null && clip.loadState==AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        public bool Enabled
        {
            get => !music.mute;
            set
            {
                music.mute=sfx.mute=!value;
                if(outgoing) outgoing.mute=!value;
                if(ambience) ambience.mute=!value;
            }
        }

        AudioSource Loop()
        {
            var source=music.gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.outputAudioMixerGroup=music.outputAudioMixerGroup;
            source.volume=0;
            source.loop=true;
            return source;
        }

        public void Initialize(bool audible)
        {
            titleVolume=music.volume;
            title=music.clip;
            Prepare(title);
            outgoing=Loop();
            ambience=Loop();
            paper=Load("PageTurn");
            foreach(var clip in samples) Prepare(clip);
            impacts[(int)Element.Fire]=Load("Kindle");
            impacts[(int)Element.Ice]=Load("Frost");
            impacts[(int)Element.Shock]=Load("Spark");
            impacts[(int)Element.Thunder]=Load("Rumble");
            impacts[(int)Element.Earth]=Load("Shale");
            for(int i=0;i<voices.Length;i++)
            {
                string name=(i==Pip?"Pip":((Species)i).ToString())+"Hurt";
                voices[i].first=Load(name+"A");
                voices[i].second=Load(name+"B");
            }
            flock.first=Load("HenCluck");
            flock.second=Load("HenDouble");
            flutter=Load("HenFlutter");
            diamond=Load("Gem");
            revive=Load("Rise");
            bell=Load("Watchbell");
            daybreak=Load("Daybreak");
            chorus=Load("FiveNotes");
            sixth=Load("Marigold");
            Enabled=audible;
        }

        static Piece Battle(Siege game)
        {
            if(game==null || game.Practice) return Piece.Windward;
            var m=game.Mission;
            if(m.boss)
            {
                bool eclipse=m.watch?m.number%20==0:m.region is 4 or 6 or 8;
                return eclipse?Piece.LastEclipse:Piece.Chainbreaker;
            }
            if(m.trial is Trial.Vents or Trial.Surge) return Piece.CinderRush;
            if(m.trial is Trial.Eclipse or Trial.Tide) return Piece.NightCurrent;
            if(!m.watch && m.region==0) return m.number switch {
                1 or 2=>Piece.FirstFlight, 3 or 4 or 5=>Piece.SkyGallop, _=>Piece.CinderRush
            };
            return ((m.number+m.region+(int)m.fight.first)%3) switch {
                0=>Piece.Windward, 1=>Piece.CinderRush, _=>Piece.NightCurrent
            };
        }

        void Score(Piece requested,float level,float dt,int entry)
        {
            if(piece!=requested)
            {
                // Keep at most two score voices. Brief visits to a menu can
                // reverse a crossfade without restarting the outgoing loop.
                var clip=requested==Piece.Cloudstep?title:Load(requested.ToString());
                (music,outgoing)=(outgoing,music);
                piece=requested;
                started=music.clip==clip && music.isPlaying;
                if(!started)
                {
                    music.Stop();
                    music.volume=0;
                    music.clip=clip;
                }
            }
            if(!started && music.clip!=null && music.clip.loadState==AudioDataLoadState.Loaded)
            {
                // Only the original scores have four equal phrase boundaries.
                if(entry>0 && piece is not (Piece.FirstFlight or Piece.SkyGallop))
                    music.timeSamples=music.clip.samples/4*(entry%4);
                music.Play();
                started=true;
            }
            music.volume=Mathf.MoveTowards(music.volume,level*titleVolume,dt*.57f);
            if(!outgoing.clip) return;
            outgoing.volume=Mathf.MoveTowards(outgoing.volume,0,dt*.46f);
            if(outgoing.volume==0)
            {
                outgoing.Stop();
                outgoing.clip=null;
            }
        }

        void Atmosphere(int island,int page,float dt)
        {
            if(island>=0 && island!=region)
            {
                ambience.Stop();
                ambience.volume=0;
                ambience.clip=Load("IslandAir"+(island+1));
                airStarted=false;
                region=island;
            }
            if(island>=0 && !airStarted && ambience.clip && ambience.clip.loadState==AudioDataLoadState.Loaded)
            {
                ambience.Play();
                airStarted=true;
            }
            ambience.volume=Mathf.MoveTowards(ambience.volume,island>=0?.095f:0f,dt*.23f);
            if(island<0 && region>=0 && ambience.volume==0)
            {
                ambience.Stop();
                ambience.clip=null;
                region=-1;
            }
            if(island>=0 && page!=leaf && page>=0 && leaf>=0 && Time.unscaledTime>=nextLeaf)
            {
                nextLeaf=Time.unscaledTime+.31f;
                if(Enabled && paper && paper.loadState==AudioDataLoadState.Loaded) sfx.PlayOneShot(paper,.12f);
            }
            leaf=island>=0?page:-1;
        }

        internal void Mix(Page page,float dt,Siege game=null,int storyRegion=0,int storyPage=-1)
        {
            duck=Mathf.Max(0,duck-dt);
            Atmosphere(page==Page.Story?storyRegion:-1,storyPage,dt);
            switch(page)
            {
                case Page.Story:
                    bool dark=storyRegion is 2 or 4 or 5 or 6 or 7;
                    Score(dark?Piece.SilverInk:Piece.PaperWings,.49f,dt,storyRegion);
                    break;
                case Page.Atlas:
                case Page.Checkpoint:
                case Page.Report:
                case Page.Upgrade:
                    Score(Piece.PaperWings,.54f,dt,0);
                    break;
                case Page.Battle:
                    var fight=Battle(game);
                    float gain=fight is Piece.Chainbreaker or Piece.LastEclipse?1.03f:.91f;
                    Score(fight,duck>0?gain*.65f:gain,dt,game?.Mission.number-1??0);
                    break;
                case Page.Result:
                    Score(piece,0,dt,0);
                    break;
                case Page.Settings:
                case Page.Pause:
                case Page.Guide:
                    Score(piece,.23f,dt,0);
                    break;
                default:
                    Score(Piece.Cloudstep,1,dt,0);
                    break;
            }
        }

        internal void ElementHit(Element kind,bool dragon)
        {
            if(kind==Element.Plain) return;
            var clip=impacts[(int)kind];
            if(Enabled && clip!=null && clip.loadState==AudioDataLoadState.Loaded)
                sfx.PlayOneShot(clip,dragon?.23f:.38f);
        }

        internal void HurtVoice(Species? dragon)
        {
            if(!Enabled) return;
            // Multiple eggs can land together. Gate each voice independently
            // so the other dragon and Pip can still react on the same beat.
            ref var voice=ref voices[dragon.HasValue?(int)dragon.Value:Pip];
            if(Time.unscaledTime<voice.ready) return;
            var clip=voice.alternate?voice.second:voice.first;
            if(clip==null || clip.loadState!=AudioDataLoadState.Loaded) return;
            voice.ready=Time.unscaledTime+.22f;
            voice.alternate=!voice.alternate;
            sfx.PlayOneShot(clip,dragon.HasValue?.38f:.32f);
        }

        internal void HenVoice(bool caught)
        {
            // Share one cooldown across the flock. A successful scoop has
            // its own net cooldown and can interrupt this quiet interval.
            if(!Enabled || (!caught && Time.unscaledTime<flock.ready)) return;
            var clip=caught ? flutter : flock.alternate ? flock.second : flock.first;
            if(clip==null || clip.loadState!=AudioDataLoadState.Loaded) return;
            flock.ready=Time.unscaledTime+.78f;
            if(!caught) flock.alternate=!flock.alternate;
            sfx.PlayOneShot(clip,caught?.32f:.245f);
        }

        internal void Play(Cue cue)
        {
            if(cue==Cue.Warn) duck=.34f;
            var clip=cue switch { Cue.Diamond=>diamond,Cue.Revive=>revive,
                Cue.Chorus=>chorus,Cue.Sixth=>sixth,
                Cue.Bell=>bell,Cue.Daybreak=>daybreak,_=>samples[(int)cue] };
            float gain=cue switch { Cue.Damage=>.29f,Cue.Diamond=>.24f,Cue.Revive=>.42f,Cue.Bell or Cue.Daybreak or Cue.Chorus or Cue.Sixth=>.44f,Cue.Launch=>.61f,Cue.Splat=>.52f,Cue.Strike=>.16f,Cue.Warn=>.30f,Cue.Flame=>.52f,_=>.55f };
            if(Enabled && clip!=null && clip.loadState==AudioDataLoadState.Loaded) sfx.PlayOneShot(clip,gain);
        }
    }
}
