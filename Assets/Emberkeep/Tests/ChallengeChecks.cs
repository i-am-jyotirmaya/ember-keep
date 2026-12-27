#if EMBERKEEP_CHECK || UNITY_EDITOR
using UnityEngine;

namespace Emberkeep
{
    internal sealed partial class SkyProgress
    {
        internal SkyProgress ReloadBonus(ProgressBook book) => new(book,JsonUtility.ToJson(data));
    }

    public sealed partial class EmberGame
    {
        static void CheckChallenges()
        {
            void Check(bool pass,string message)
            {
                if(!pass) throw new System.InvalidOperationException(message);
            }
            var book=new ProgressBook(false);
            var profile=new SkyProgress(book);
            Siege Start(Mission m)
            {
                var g=new Siege((_,_,_)=>HitPart.Head,33,level:m.number-1,mission:m,profile:profile);
                g.SetRail(-.04f,1.04f,.13f);
                for(int i=0;i<150 && g.Phase==Phase.Arrival;i++) g.Step(.01f,default);
                return g;
            }
            void Egg(Siege g,Vector2 at,Element element=Element.Plain)
            {
                g.Shots.Add(new Shot{spell=Spell.Egg,destination=at,duration=.01f,element=element});
                g.Step(.01f,default);
            }
            void Return(Siege g)
            {
                g.Shots.Add(new Shot{spell=Spell.Fire,caster=g.Lead,target=g.Player,duration=.01f});
                g.Step(.01f,new Orders{guard=true});
            }
            for(int r=0;r<SkyRoute.Islands.Length;r++)
            {
                int bells=0,pairs=0;
                for(int i=SkyRoute.First(r);i<SkyRoute.First(r+1);i++)
                for(int j=0;j<SkyRoute.Stages(i);j++)
                {
                    var m=SkyRoute.Stage(i,j);
                    if(m.trial==Trial.Bells)
                    {
                        bells++;
                        var target=Start(m);
                        for(int n=0;n<m.BellGoal;n++)
                        {
                            Check(!target.BellDone(target.GoldBell),"Already rung bell selected");
                            Egg(target,target.BellAt(target.GoldBell));
                            if(n+1<m.BellGoal)
                            {
                                Check(!target.Ready && target.BellEcho>0,"Bell skipped the echo");
                                for(int t=0;t<150 && target.BellEcho>0;t++) target.Step(.01f,default);
                            }
                        }
                        Check(target.Phase==Phase.Falling,"Bell sequence failed in book "+(r+1));
                    }
                    if(m.trial==Trial.Linked && m.fight.Pair) pairs++;
                    Check(m.number==i+1 && m.stage==j && m.region==r,"Chapter assignment changed");
                }
                Check(bells==1 && pairs==1,"Missing special crossing in book "+(r+1));
                int fourth=SkyRoute.First(r)+3;
                var route=new SkyProgress(book,"{\"cleared\":"+(fourth+1)+"}");
                Check(route.CanEscort(r) && route.OfferEscort(fourth) && !route.OfferEscort(fourth-1) &&
                    (r==8 || !route.CanEscort(r+1)),"Wrong escort placement in book "+(r+1));
                var escort=Start(SkyRoute.FlockEscort(r));
                Check(escort.Nearby==null && escort.StarStage && escort.Expedition,"Escort exposed a chapter action");
                for(int frame=0;frame<3500 && escort.Phase==Phase.Fight;frame++)
                {
                    if(escort.Lead.Charge>.15f) Egg(escort,escort.Face);
                    else escort.Step(.01f,default);
                }
                Check(escort.Rescued==3 && escort.Interrupts==3*(1+r/3) && escort.CurrentGoals==StarGoal.All &&
                    escort.Phase==Phase.Falling,"Interrupted escort failed in book "+(r+1));
                if(r!=0)
                {
                    route.Reward(escort);
                    route=route.ReloadBonus(book);
                    Check(route.Next==fourth+1 && route.Stars(fourth)==0 && !route.OfferEscort(fourth) &&
                        route.EscortStars(r)==3 && route.Gold==80 && route.Ore==2,"Escort changed chapter progress or lost its reward");
                    continue;
                }
                int gold=profile.Gold,ore=profile.Ore;
                profile.Reward(escort);
                Check(profile.Reward(escort)=="" && profile.Gold==gold+80 && profile.Ore==ore+2 &&
                    profile.Cleared==0 && profile.Stars(0)==0 && profile.EscortGoals(0)==StarGoal.All,
                    "Bonus reward advanced the campaign or paid twice");
            }
            profile=profile.ReloadBonus(book);
            var idle=Start(SkyRoute.FlockEscort(8));
            for(int i=0;i<2600 && idle.Phase==Phase.Fight;i++) idle.Step(.01f,default);
            Check(idle.Phase==Phase.Defeat && idle.LostHens==2 && !idle.Recoverable,"Idle escort did not fail");
            var guard=Start(SkyRoute.FlockEscort(0));
            for(int i=0;i<2600 && guard.Phase==Phase.Fight;i++)
            {
                var orders=new Orders();
                foreach(var p in guard.Shots)
                    if(p.spell==Spell.Fire && guard.LostHens!=0)
                    {
                        orders.destination=p.target;
                        orders.guard=p.progress>=.78f;
                    }
                guard.Step(.01f,orders);
            }
            Check(guard.Rescued==2 && guard.Returns==2 && guard.CurrentGoals==StarGoal.Win,"Guard escort failed");
            int before=profile.Gold;
            profile.Reward(guard);
            Check(profile.Gold==before+15 && profile.EscortGoals(0)==StarGoal.All,"Escort replay lost stars");
            var bell=Start(SkyRoute.All[2]);
            Egg(bell,bell.BellAt(2));
            var at=bell.BellAt(0);
            for(int i=0;i<40;i++) bell.Step(.01f,default);
            Check(bell.Rung==0 && at!=bell.BellAt(0),"Bell order or swing failed");
            Return(bell);
            at=bell.BellAt(0);
            for(int i=0;i<70;i++) bell.Step(.01f,default);
            Check(bell.BellFreeze>0 && at==bell.BellAt(0) && bell.Enemy==bell.Lead.MaxHealth,"Bell return failed");
            for(int i=0;i<3;i++) Egg(bell,bell.BellAt(i));
            Check(bell.Phase==Phase.Falling && bell.Kills==1 && bell.ShotsHit==3,"Bell victory failed");
            var pair=Start(SkyRoute.All[6]);
            int marks=0;
            pair.Impact=(_,_,shot,part)=>{if(shot.spell==Spell.Egg && part!=HitPart.Miss) marks++;};
            Egg(pair,pair.Face);
            Check(pair.Lead.Health==pair.Lead.MaxHealth && marks==0,"Plain egg crossed the linked barrier");
            int supply=pair.Eggs;
            Return(pair);
            Check(pair.Eggs==supply+2,"Linked return gave no ammo");
            Check(pair.Shielded(pair.Lead) && !pair.Shielded(pair.Dragons[1]),"Return opened wrong shield");
            for(int i=0;i<510;i++) { pair.Shots.Clear(); pair.Step(.01f,default); }
            Check(pair.Shielded(pair.Dragons[1]),"Shield never recovered");
            Egg(pair,pair.Face,Element.Earth);
            Check(!pair.Shielded(pair.Lead) && pair.Lead.Health<pair.Lead.MaxHealth && marks==1,
                "Elemental shield break failed");
        }
    }
}
#endif
