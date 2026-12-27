using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // Screen coordinates have a fixed logical height of 900. Each piece is moved
    // in perspective space at its own depth. The cannon rail is the only input axis.
    public sealed class Lookout : MonoBehaviour
    {
        public const float Focal=1114;
        public float Width { get; private set; }
        public float Size => Clamp(Width/1400,.58f,1.17f);
        public bool Tall => Width<1020;
        public Vector2 Mouth { get; private set; }
        public Vector2 Muzzle { get; private set; }
        public Camera lens;
        [Tooltip("Animation parents. Edit the prefabs underneath to offset the artwork.")]
        public Transform rail, flight, sky;
        public Bastion keep;
        public Drake[] drakes;
        [Header("Use original models on the next start")]
        public bool useLegacyCinder, useLegacyGlacia, useLegacyVesper, useLegacyBramble, useLegacyVolta;
        public bool useLegacyPip;
        public GameObject[] skies;
        public float parallax = .31f;
        [Header("Battlement")]
        public BoxCollider watchtower;
        public GameObject hen, roast;
        const float Extension=.18f;
        Transform deck,battlement;
        Vector3 originalScale;
        BoxCollider west, east;
        Transform[] hens, roasts;
        Renderer[] plumage;
        MaterialPropertyBlock colors;
        Renderer boards,wall;
        MaterialPropertyBlock shadows;
        static readonly int Track=Shader.PropertyToID("_Track");
        static readonly int Footprints=Shader.PropertyToID("_Footprints");
        static readonly int Penumbra=Shader.PropertyToID("_Penumbra");
        HarvestRig net;
        Transform caught, meal;
        Renderer caughtFeathers;
        readonly Texture[] shells=new Texture[(int)Element.Earth+1];
        static readonly int Plume=Shader.PropertyToID("_Plume");
        static readonly int Breed=Shader.PropertyToID("_Breed");
        static readonly int HenPose=Shader.PropertyToID("_HenPose");
        static readonly int HenStep=Shader.PropertyToID("_HenStep");
        float deckWidth;
        internal const float HenDepth=9.25f;
        internal static float DeckScale(float width,float size) => Min(Clamp(size,.68f,1),width/800);
        float RailScale => DeckScale(Width,Size);
        int selected=-1;
        Encounter current;
        Transform secondFlight;
        MaterialPropertyBlock atmosphere,panorama;
        readonly Texture[] skySheets=new Texture[3];
        int islandSky=-1,skyPhase;
        static readonly int SkyPaint=Shader.PropertyToID("_MainTex");
        static readonly int SkyPanel=Shader.PropertyToID("_SkyPanel");
        static readonly int SkyLight=Shader.PropertyToID("_SkyLight");
        static readonly int SkyLamp=Shader.PropertyToID("_SkyLamp");
        static readonly int Realm=Shader.PropertyToID("_Realm");
        static readonly int FestivalId=Shader.PropertyToID("_Festival");
        public Occasion Festival { get; private set; }
        FestivalCalendar calendar;
        SeasonalDeck decor;
        FestivalWardrobe wardrobe;
        NightFlight bats;
        float nextDateCheck;
        Occasion preview=Occasion.Automatic;
        Vector3 origin;
        static Vector3 V(float x,float y,float z=0) => new Vector3(x,y,z);

        internal bool UseLegacy(Species kind) => kind switch
        {
            Species.Cinder => useLegacyCinder,
            Species.Glacia => useLegacyGlacia,
            Species.Vesper => useLegacyVesper,
            Species.Bramble => useLegacyBramble,
            Species.Volta => useLegacyVolta,
            _ => true
        };

        public void Initialize()
        {
            var rider=useLegacyPip?null:Resources.Load<Bastion>("Emberkeep/PipV2");
            if(rider)
            {
                var previous=keep.transform;
                keep=Instantiate(rider,previous.parent,false);
                keep.name=rider.name;
                keep.transform.SetLocalPositionAndRotation(previous.localPosition,previous.localRotation);
                keep.transform.localScale=previous.localScale;
                previous.gameObject.SetActive(false);
            }
            keep.CompleteCarriage();
            origin=lens.transform.localPosition;
            atmosphere=new MaterialPropertyBlock();
            panorama=new MaterialPropertyBlock();
            for(int i=0;i<skySheets.Length;i++)
                skySheets[i]=Resources.Load<Texture>("Emberkeep/IslandSkies"+(i+1));
            secondFlight=new GameObject("Second flight").transform;
            secondFlight.SetParent(flight.parent,false);
            System.Array.Resize(ref drakes,5);
            for(int i=0;i<drakes.Length;i++)
            {
                var kind=(Species)i;
                var prefab=UseLegacy(kind)?null:Resources.Load<Drake>("Emberkeep/"+kind+"V2");
                // The original three rigs are scene instances used by StagePreview.
                // Bramble and Volta have their original prefabs in Resources.
                if(!prefab && !drakes[i]) prefab=Resources.Load<Drake>("Emberkeep/"+kind);
                if(prefab)
                {
                    if(drakes[i]) drakes[i].gameObject.SetActive(false);
                    drakes[i]=Instantiate(prefab,flight);
                    drakes[i].name=prefab.name;
                }
                drakes[i].species=kind;
            }
            battlement=rail.parent.Find("Battlement");
            originalScale=battlement.localScale;
            wall=battlement.Find("Sky wall").GetComponent<Renderer>();
            boards=battlement.Find("Timber Deck").GetComponent<Renderer>();
            shadows=new MaterialPropertyBlock();
            // The preview mesh is replaced in play by soft contact shadows
            // on the planks, so the wood grain continues under the wheels.
            var contact=keep.transform.Find("Contact");
            if(contact!=null) contact.gameObject.SetActive(false);
            Resize();
            deck=new GameObject("Tower walk").transform;
            deck.SetParent(rail.parent,false);
            west=Instantiate(watchtower,deck);
            east=Instantiate(watchtower,deck);
            west.name="West tower";
            east.name="East tower";
            wardrobe=new FestivalWardrobe(keep,drakes.Length);
            decor=new SeasonalDeck(battlement,west.transform,east.transform);
            calendar=Resources.Load<FestivalCalendar>("Emberkeep/FestivalCalendar");
            RefreshFestival();
            selected=-1;
        }

        void Update()
        {
            if(decor!=null && Time.unscaledTime>=nextDateCheck) RefreshFestival();
        }

#if UNITY_EDITOR
        public void PreviewFestival(Occasion theme)
        {
            preview=theme;
            RefreshFestival();
        }
#endif

        void RefreshFestival()
        {
            nextDateCheck=Time.unscaledTime+30;
            var theme=preview==Occasion.Automatic?
                (calendar?calendar.OnDate(System.DateTime.Now):Occasion.Off):preview;
            if(theme==Festival) return;
            Festival=theme;
            decor.Set(theme);
            atmosphere.SetFloat(FestivalId,(int)theme);
            bats?.Dispose();
            bats=null;
            if(theme==Occasion.Halloween)
            {
                atmosphere.SetTexture("_MoonRock",wall.sharedMaterial.GetTexture("_Patina"));
                bats=new NightFlight(sky,wall.sharedMaterial);
            }
            shadows.SetFloat(FestivalId,(int)theme);
            wardrobe.Set(theme);
            if(selected>=0) ShadeRound(selected);
        }

        void OnDestroy()
        {
            decor?.Dispose();
            wardrobe?.Dispose();
            bats?.Dispose();
        }

        public void Resize() => Width=900*lens.aspect;

        Vector3 Place(float x,float y,float z) => V((x-Width*.5f)*z/Focal,(450-y)*z/Focal,z);
        Vector2 Project(Vector3 p)
        {
            var q=lens.WorldToViewportPoint(p);
            return new Vector2(q.x*Width, (1-q.y)*900);
        }

        public void SetRound(int round) => SetStage(round,Encounter.All[round]);

        static int IslandFor(Mission mission) => mission.watch?1+(mission.number-1)/10%8:mission.region;

        void SetStage(int round,Encounter fight,int island=-1,int phase=0)
        {
            selected=round;
            islandSky=island;
            skyPhase=phase;
            current=fight;
            for(int i=0;i<drakes.Length;i++)
            {
                bool partner=fight.Pair && i==(int)fight.second;
                drakes[i].transform.SetParent(partner?secondFlight:flight,false);
                drakes[i].gameObject.SetActive(i==(int)fight.first || partner);
            }
            for(int i=0;i<skies.Length;i++) skies[i].SetActive(i==fight.sky);
            ShadeRound(round);
        }

        void ShadeRound(int round)
        {
            if(round>=8) round=(int)current.first;
            atmosphere.SetFloat(Realm,round);
            wall.SetPropertyBlock(atmosphere);
            west.GetComponent<Renderer>().SetPropertyBlock(atmosphere);
            east.GetComponent<Renderer>().SetPropertyBlock(atmosphere);
            shadows.SetFloat(Realm,round);
            Shader.SetGlobalFloat("_KeepSky",islandSky<0?current.sky:3+islandSky);
            var skyRenderer=skies[current.sky].GetComponent<Renderer>();
            if(islandSky<0 || !skySheets[islandSky/3])
            {
                skyRenderer.SetPropertyBlock(atmosphere);
                return;
            }
            // The original title and practice materials are shared. Override
            // only the battle renderer, never the wall or the material asset.
            panorama.Clear();
            panorama.SetFloat(FestivalId,(int)Festival);
            if(Festival==Occasion.Halloween)
                panorama.SetTexture("_MoonRock",wall.sharedMaterial.GetTexture("_Patina"));
            panorama.SetTexture(SkyPaint,skySheets[islandSky/3]);
            // Each vertical sheet contains three 2:1 paintings, top to bottom.
            // Inset the corners to exclude adjacent rows, even with compression.
            const float gutter=10f/512f;
            int row=2-islandSky%3;
            panorama.SetVector(SkyPanel,new Vector4((row+gutter)/3,(1-2*gutter)/3,islandSky,skyPhase));
            if(skyPhase>0)
            {
                // Light anchors match the painted sun, vent, shafts, and ruins.
                var (x,y,pigment)=islandSky switch {
                    0=>(.734f,.55f,0xff9355), 1=>(.144f,.744f,0xff5f13),
                    2=>(.571f,.84f,0x25dafa), 3=>(.355f,.957f,0xffdc63),
                    4=>(.392f,.725f,0x9689ff), 5=>(.539f,.985f,0x57ffe4),
                    6=>(.183f,.631f,0xb551ff), 7=>(.785f,.814f,0xffb338),
                    _=>(.254f,.811f,0xffb45d)
                };
                panorama.SetVector(SkyLamp,new Vector4(x,y,0,0));
                panorama.SetVector(SkyLight,(Vector4)Inlay.C(pigment));
            }
            skyRenderer.SetPropertyBlock(panorama);
        }

        public void Stage(int round,float time,float player,float recoil,float hurt,float shake,bool menu,float scroll=0)
        {
            if(selected!=round || menu && islandSky>=0) SetRound(round);
            float pan=player-.5f;
            float cameraTravel=scroll*Width*10/Focal;
            float tall=Max(900,Width*9/16)*1.067f;
            // Preserve the island at the edge of the view on narrow phone screens.
            float narrow=1-SmoothStep(0,1,InverseLerp(500,1450,Width));
            float span=Max(Width*1.1f,tall*16/9*(1-.24f*narrow));
            bool landmarkLeft=islandSky<0?current.sky==1:islandSky is not (1 or 4 or 7);
            float bias=(landmarkLeft?1:-1)*(span-Width)*.41f*narrow;
            sky.localPosition=Place(Width*.5f+pan*35+scroll*Width*.076f+Sin(time*.27f)*9+bias,447+3*Sin(time*.46f),80);
            sky.localScale=V(span,tall,1)*80/Focal;
            bats?.Draw(time,span/tall);
            lens.transform.localPosition=origin+V(cameraTravel+pan*parallax+shake*Sin(time*133),shake*Cos(time*192),0);
            float s=menu?Min(Tall?.59f:1.26f,Width/940):RailScale;
            float x=Width*player;
            rail.localPosition=Place(x-23*s,850-hurt*24,10)+V(pan*parallax,0);
            rail.localScale=Vector3.one*s;
            rail.localRotation=Quaternion.Euler(0,menu?21:-pan*33,hurt*9);
            keep.Pose(time,x,recoil,menu?21:-pan*10);
            wardrobe?.DressPip(keep);
            Muzzle=Project(keep.muzzle.position);
        }

        public void Fly(float time,Vector2 pos,float pixelsPerUnit,float yaw,float bank,float charge,float flash)
        {
            var d=drakes[(int)current.first];
            d.SetModel(0);
            FlyRig(d,flight,time,pos,pixelsPerUnit,yaw,bank,charge,flash);
            Mouth=Project(d.mouth.position);
        }

        void FlyRig(Drake d,Transform rig,float time,Vector2 pos,float pixelsPerUnit,
            float yaw,float bank,float charge,float flash,float focus=0,float pipX=.5f)
        {
            float z=Focal*1.46f/pixelsPerUnit;
            rig.localScale=Vector3.one*1.46f;
            rig.localPosition=Place(Width*pos.x,pos.y,z)+V((lens.transform.localPosition.x-origin.x)*.72f,0);
            // Keep the arc of the wings visible even at the edge of the
            // perspective frustum. Bank and steer about the local sightline.
            var view=Quaternion.LookRotation(rig.position-lens.transform.position,lens.transform.up);
            float pitch=d.species switch
            {
                Species.Glacia=>-3, Species.Bramble=>-4, Species.Vesper=>-13,
                Species.Volta=>-9, _=>-10
            };
            rig.rotation=view*Quaternion.Euler(pitch+3*Sin(time*d.wingSpeed),yaw,bank);
            Vector3 bearing=default;
            if(focus>0)
            {
                // The stage compresses depth. Use Pip's on-screen direction
                // from the neck pivot and keep the snout in front of the wings.
                var delta=new Vector2(pipX*Width,850-130*RailScale)-Project(d.head.bone.position);
                bearing=view*new Vector3(delta.x,-delta.y,-650);
            }
            d.Pose(time,yaw,bank,charge,flash,bearing,focus);
            // Attach after Pose has bound the animated hide. Clothing keeps
            // its own fabric material and never participates in egg hits.
            wardrobe?.Dragon(d,skyPhase==0);
        }

        internal void ShowFlight(bool visible)
        {
            if(flight.gameObject.activeSelf!=visible) flight.gameObject.SetActive(visible);
            if(secondFlight.gameObject.activeSelf!=visible) secondFlight.gameObject.SetActive(visible);
        }

        public void Attract(float time,float reveal=0)
        {
            if(deck.gameObject.activeSelf) deck.gameObject.SetActive(false);
            FitBattlement(0);
            keep.FaceLeft(false);
            keep.Watch(null);
            keep.AnimateCatch(1,0);
            Stage(0,time,Lerp(Tall?.29f:.59f,.51f,reveal),0,0,0,true);
            ShadeDeck(null);
            keep.Defend(0,1,null,Element.Plain);
            drakes[0].condition=null;
            drakes[0].aura=Element.Fire;
            float roar=Pow(.5f+.5f*Cos(time*1.46f),4);
            drakes[0].strength=.13f+.27f*roar;
            drakes[0].flinch=0;
            var title=Tall?new Vector2(.49f,317):new Vector2(.704f,378);
            var perch=new Vector2(.76f,396);
            var place=Vector2.Lerp(title,perch,reveal)+new Vector2(.004f*Sin(time),8*Cos(time*2.1f));
            float size=Tall?Min(Width*.082f,44):Min(Width*.041f,74);
            Fly(time,place,Lerp(size,Min(Width*.033f,55),reveal),
                21+6*Cos(time),-2+4*Sin(time),.27f+.68f*roar,0);
        }

        Vector2 Lane(Vector2 p) => new(p.x/Width,p.y);

        void FitBattlement(float extension)
        {
            // The far edge of the wall is 12.5 units from the camera.
            float reach=Width*(.5f*12.5f+extension*10)/Focal+.4f;
            battlement.localScale=Vector3.Scale(originalScale,V(Max(1,reach/15f),1,1));
        }

        Detail detail;

        internal void SetDetail(Detail tier)
        {
            detail=tier;
            // Keep the silhouette on High. Bias the native projected-size
            // selection for the smaller render targets on phones.
            float bias=tier==Detail.Low?2:tier==Detail.Balanced?1:0;
            boards.meshLodSelectionBias=bias;
            if(plumage==null) return;
            caughtFeathers.meshLodSelectionBias=bias;
            foreach(var bird in plumage) bird.meshLodSelectionBias=bias;
        }

        void LayoutDeck(Siege game)
        {
            deck.gameObject.SetActive(true);
            deckWidth=Width;
            float s=RailScale;
            FitBattlement(Extension);
            float inset=50*s-Extension*Width;
            west.transform.localPosition=Place(inset,854,10);
            east.transform.localPosition=Place(Width-inset,854,10);
            west.transform.localScale=east.transform.localScale=Vector3.one*s;
            MeasureTrack(game);
            if(hens!=null) return;
            hens=new Transform[game.Flock.Length];
            roasts=new Transform[hens.Length];
            net=new HarvestRig(deck,keep.barrel.bone.GetComponent<Renderer>().sharedMaterial);
            caught=Instantiate(hen,deck).transform;
            caught.name="Scooped hen";
            caughtFeathers=caught.GetComponent<Renderer>();
            meal=Instantiate(roast,deck).transform;
            meal.name="Scooped roast";
            for(int i=1;i<shells.Length;i++)
                shells[i]=Resources.Load<Texture>("Emberkeep/"+(Element)i+" egg");
            plumage=new Renderer[hens.Length];
            colors=new MaterialPropertyBlock();
            for(int i=0;i<hens.Length;i++)
            {
                hens[i]=Instantiate(hen,deck).transform;
                plumage[i]=hens[i].GetComponent<Renderer>();
                roasts[i]=Instantiate(roast,deck).transform;
            }
            SetDetail(detail);
        }

        void MeasureTrack(Siege game)
        {
            float s=RailScale;
            // Sweep the carriage from the centre of its straight track to each
            // tower. Recalculate contacts if the track or tower placement changes.
            Physics.SyncTransforms();
            var center=rail.parent.TransformPoint(Place(Width*.5f-23*s,850,10)+V(0,.35f*s));
            float span=Width*10/Focal+parallax;
            float Contact(BoxCollider tower,int side)
            {
                var hits=Physics.BoxCastAll(center,V(.75f,.32f,.29f)*s,Vector3.right*side);
                foreach(var hit in hits)
                    if(hit.collider==tower) return .5f+side*hit.distance/span;
                throw new System.InvalidOperationException("Tower is off the carriage track");
            }
            game.SetRail(Contact(west,-1),Contact(east,1),Extension*Width*10/Focal/span);
            west.transform.hasChanged=east.transform.hasChanged=false;
        }

        void Feathers(int index,Renderer piece,Element kind,float peck,float flap,float glint,Vector4 step)
        {
            var pose=new Vector4(peck,flap,glint,1);
            colors.SetVector(HenPose,pose);
            colors.SetFloat(FestivalId,(int)Festival);
            colors.SetVector(HenStep,step);
            colors.SetFloat(Breed,(int)kind);
            if(kind!=Element.Plain) colors.SetTexture(Plume,shells[(int)kind]);
            piece.SetPropertyBlock(colors);
            wardrobe.Hen(index,pose,step);
        }

        internal void ShowCarriage(bool show)
        {
            if(rail.gameObject.activeSelf!=show) rail.gameObject.SetActive(show);
            if(!show) boards.SetPropertyBlock(null);
        }

        void ShadeDeck(Siege game)
        {
            // Intersect the camera rays through the birds' feet with the
            // walkway, accounting for parallax, wide screens and scrolling.
            const float deckY=-3.59f;
            var eye=lens.transform.localPosition-origin;
            float depth=(eye.y-deckY)*Focal/(868-450);
            float scale=rail.localScale.x;
            var seats=Vector4.one*1000;
            if(game!=null)
                for(int i=0;i<game.Flock.Length;i++)
                {
                    var bird=game.Flock[i];
                    if(bird.Present)
                        seats[i]=eye.x+(bird.x-game.Scroll-.5f)*Width*depth/Focal;
                }
            shadows.SetVector(Track,new Vector4(rail.localPosition.x,10,1/scale,battlement.localScale.x));
            shadows.SetVector(Footprints,seats);
            shadows.SetFloat(Penumbra,depth);
            boards.SetPropertyBlock(shadows);
        }

        void ShowCatch(Siege game)
        {
            float t=game.PickupPhase;
            bool alive=game.Collected>0;
            caught.gameObject.SetActive(alive && t<.56f);
            meal.gameObject.SetActive(!alive && t<.73f);
            if(game.NetTime<=0) { net.Hide(); return; }
            float s=RailScale;
            // Project the handle to the near side of the carriage. Catch the
            // bird in its original lane even if Pip moves during the scoop.
            const float z=8.86f;
            var camera=lens.transform.localPosition-origin;
            var shoulder=Place(game.ScreenPlayer*Width+(keep.FacingLeft?9:-55)*s,779,z)+camera;
            var bird=Place((game.NetX-game.Scroll)*Width,868-33*s,z)+camera;
            float follow=SmoothStep(0,1,t/.37f);
            bird.x=Lerp(bird.x,Clamp(bird.x,shoulder.x-.98f*s,shoulder.x+1.25f*s),follow);
            net.Sweep(game,shoulder,bird,s);
            keep.Grab(deck.TransformPoint(net.Hand),net.Size/s);
            game.Hoop=Lane(Project(deck.TransformPoint(net.Center)));
            if(!caught.gameObject.activeSelf && !meal.gameObject.activeSelf) return;
            var item=alive?caught:meal;
            float grab=SmoothStep(0,1,(t-.17f)/.15f);
            float shrink=SmoothStep(0,1,(t-.31f)/(alive?.25f:.42f));
            float size=s*(1+.16f*Sin(grab*PI))*(1-shrink);
            float hop=(Sin(PI*Clamp01(t/.31f))*.21f+.105f*game.CatchHop*(1-grab))*s;
            if(alive) Feathers(hens.Length,caughtFeathers,game.CatchKind,0,.52f-.48f*Cos(t*47),1,new Vector4(0,0,1,0));
            var inside=alive?net.Center:Vector3.Lerp(net.Center,shoulder,shrink);
            item.localPosition=Vector3.Lerp(bird,inside,grab)+V(0,hop-size*(alive?.27f:.145f),.105f);
            item.localScale=Vector3.one*size;
            item.localRotation=Quaternion.AngleAxis(game.ReachSide*(8*Sin(18*t)+26*shrink),Vector3.forward)*
                Quaternion.Euler(0,alive?game.CatchYaw:0,0);
        }

        void ShowFlock(Siege game)
        {
            float s=RailScale;
            for(int i=0;i<hens.Length;i++)
            {
                var bird=game.Flock[i];
                var live=hens[i];
                var cooked=roasts[i];
                live.gameObject.SetActive(bird.Live);
                cooked.gameObject.SetActive(bird.roasted>0);
                if(!bird.Present) continue;
                var item=bird.Live?live:cooked;
                item.localPosition=Place((bird.x-game.Scroll)*Width,868,HenDepth)+V((game.Player-.5f)*parallax+game.Scroll*Width*10/Focal,0);
                if(!bird.Live)
                {
                    cooked.localScale=V(i%2==0?s:-s,s,s);
                    continue;
                }
                Feathers(i,plumage[i],bird.element,bird.Peck,bird.Flap,.5f+.5f*bird.Breath,
                    new Vector4(bird.Stride,bird.Walk,bird.Alert,bird.Blink));
                live.localPosition+=Vector3.up*(.105f*bird.Hop*s);
                live.localRotation=Quaternion.Euler(0,bird.Yaw,0);
                live.localScale=V(s,s*(1+.019f*bird.Breath+.03f*bird.Hop),s);
            }
        }

        internal void Aim(Siege game,Orders input)
        {
            game.Pivot=Lane(Project(keep.barrel.bone.position));
            game.AimAt(input);
            // A small dead band prevents flicker around a vertical aim.
            // Reproject the pivot on a turn before computing the launch ray.
            if(game.Aimed && game.CanAim && Abs(game.Aim.x)>.12f && (game.Aim.x<0)!=keep.FacingLeft)
            {
                keep.FaceLeft(game.Aim.x<0);
                game.Pivot=Lane(Project(keep.barrel.bone.position));
                game.AimAt(default);
            }
            Vector3 sight=(keep.barrel.bone.position-lens.transform.position).normalized;
            keep.Aim(V(game.Aim.x,-game.Aim.y)+sight*.36f,game.Recoil);
            Muzzle=Project(keep.muzzle.position);
            game.Muzzle=Lane(Muzzle);
            game.Outfit=keep.Outfit;
        }

        internal void Show(Siege game)
        {
            game.Size=Size;
            game.Width=Width;
            if(game.Time==0 || deckWidth!=Width || !deck.gameObject.activeSelf) LayoutDeck(game);
            else if(west.transform.hasChanged || east.transform.hasChanged) MeasureTrack(game);
            wardrobe.Flock(hens,caught);
            if(game.Phase==Phase.Arrival) keep.FaceLeft(false);
            keep.Watch(game);
            keep.AnimateCatch(game.PickupPhase,keep.FacingLeft?-game.ReachSide:game.ReachSide);
            var fight=game.Mission.fight;
            int realm=game.Expedition?8+(int)fight.first:game.Round;
            int island=game.Practice?-1:IslandFor(game.Mission);
            int phase=!game.Practice && game.Mission.boss?(game.LastStand?2:1):0;
            if(selected!=realm || current.second!=fight.second || current.Pair!=fight.Pair ||
                current.sky!=fight.sky || islandSky!=island || skyPhase!=phase)
                SetStage(realm,fight,island,phase);
            Stage(realm,game.Time,game.Player,game.Recoil,game.Hurt,game.Shake,false,game.Scroll);
            ShowCatch(game);
            keep.Defend(game.Guard,game.GuardPoseAge,game.PlayerStatus,game.Loaded);
            Aim(game,default);
            game.Ward=keep.shield.gameObject.activeSelf?WardPose.Project(lens,keep.shield,Width,900):default;
            ShowFlock(game);
            ShadeDeck(game);
            foreach(var dragon in game.Dragons) ProjectDragon(game,dragon);
        }

        internal HitPart ResolveEgg(Siege game,Raider dragon,Vector2 destination)
        {
            ProjectDragon(game,dragon);
            var ray=lens.ViewportPointToRay(new Vector3(destination.x,1-destination.y/900f,0));
            return drakes[(int)dragon.Kind].TargetAt(ray);
        }

        internal void ProjectDragon(Siege game,Raider dragon)
        {
            var d=drakes[(int)dragon.Kind];
            bool visible=(dragon.Alive || dragon.Fall<1.45f) && !game.Hidden(dragon);
            if(d.gameObject.activeSelf!=visible) d.gameObject.SetActive(visible);
            if(!visible) return;
            var mission=game.Mission;
            int island=IslandFor(mission);
            // The Broken King's crown changes heads. The remaining twin
            // loses its regalia when the last link snaps.
            bool crowned=!game.StoryBoss || island!=7 || (!game.LastStand && dragon.Slot==game.CrownBearer);
            d.SetModel(island,mission.boss,crowned);
            d.condition=dragon.Status;
            d.aura=game.Mission.trial==Trial.Tide?game.Resonance:dragon.Breath;
            d.strength=dragon.Status.Latest==Element.Plain?.21f+.49f*dragon.Charge:0;
            if(game.Armored || game.Mission.trial==Trial.Tide) d.strength=Max(.72f,d.strength);
            if(game.Mission.trial==Trial.Dawn && !game.Mission.watch)
            {
                d.aura=game.Mission.region==8?game.Resonance:Element.Ice;
                d.strength=.88f;
            }
            d.flinch=dragon.Flinch;
            FlyRig(d,dragon.Slot==0?flight:secondFlight,game.Time,dragon.Boss,dragon.Scale,dragon.Yaw,
                dragon.Bank,dragon.Gape,dragon.Flash,dragon.Focus,game.ScreenPlayer);
            dragon.Mouth=Lane(Project(d.mouth.position));
            dragon.Face=Lane(Project(d.Face));
            dragon.Belly=Lane(Project(d.Belly));
            dragon.Chin=Lane(Project(d.Chin));
        }
    }
}
