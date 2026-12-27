using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // One performance per carriage. Use siege time throughout, including
    // secondary motion, so pause, preview and independent replays agree.
    public sealed partial class Bastion
    {
        static readonly int Actor=Shader.PropertyToID("_Actor"), Act=Shader.PropertyToID("_Act"),
            Look=Shader.PropertyToID("_Look"), Sight=Shader.PropertyToID("_Sight"),
            Seat=Shader.PropertyToID("_Seat"), Breeze=Shader.PropertyToID("_Breeze"), Reach=Shader.PropertyToID("_Reach");
        Siege battle;
        float lastTime=-1, lastLane, speed, excitement, joy, sting, focus, worry, tired;
        int successes;
        Vector3 head, bodyShift;
        Vector2 sight;
        Vector2 previousAim;
        float aimedAt=-10;
        Vector3 netGrip;
        float grasp;
        Vector4 expression, response, airflow;
        Renderer face, ribbons, brush;

        internal void Watch(Siege current)
        {
            if(battle!=current) lastTime=-1;
            battle=current;
            grasp=0;
        }

        internal void Grab(Vector3 point,float open)
        {
            netGrip=point;
            grasp=open;
        }

        // Quick close, a short hold, slower opening. A double blink is
        // deliberately rare and offset from the breathing cycle.
        static float Blink(float t)
        {
            float phase=Repeat(t,10.37f);
            float at=phase<2 ? 1.34f : phase<5 ? 4.68f : phase<5.6f ? 5.01f : 8.58f;
            return SmoothStep(0,1,(phase-at+.076f)/.064f)*(1-SmoothStep(0,1,(phase-at)/.108f));
        }

        Vector2 Attention(float time, float facing, bool aiming)
        {
            if(battle==null)
            {
                float glance=SmoothStep(0,1,.5f+.9f*Sin(time*1.31f));
                return new Vector2(Lerp(-.16f,.92f,glance),.29f+.43f*Cos(time*1.14f));
            }
            // Prefer the active sights. Otherwise anticipate the next
            // breath, including the second attacker in a paired encounter.
            var threat=battle.Lead;
            foreach(var other in battle.Dragons)
                if(other.Alive && other.Focus>threat.Focus+.05f) threat=other;
            var point=aiming ? battle.Target : threat.Face;
            float dx=facing*(point.x-battle.ScreenPlayer)*battle.Width;
            float dy=720-point.y;
            var target=new Vector2(Clamp(dx/530,-1,1),Clamp(dy/(525+.4f*Abs(dx)),-.7f,1));
            if(!aiming && threat.Focus<.2f)
            {
                var bird=battle.Nearby;
                if(bird!=null && (battle.Eggs==0 || (battle.Health<battle.FullLife && !bird.Live)))
                {
                    float peek=SmoothStep(0,1,.5f+1.25f*Cos(time*2.7f));
                    target=Vector2.Lerp(target,new Vector2(Clamp((bird.x-battle.Player)*facing*8,-1,1),-.83f),peek);
                }
                target.x=Lerp(target.x,Sign(speed),Abs(speed)*.47f);
            }
            if(battle.NetTime>0)
            {
                float lift=SmoothStep(0,1,(battle.PickupPhase-.29f)/.32f);
                target=Vector2.Lerp(target,new Vector2(.51f,Lerp(-.76f,.18f,lift)),crouch);
            }
            if(battle.Phase==Phase.Defeat) target=new Vector2(.12f,-.9f);
            return target;
        }

        void Perform(float time,float turn)
        {
            float dt=time-lastTime;
            bool reset=lastTime<0 || dt<0 || dt>.35f;
            if(dt==0 && !reset) return;
            float Ease(float rate)=>reset ? 1 : 1-Exp(-rate*dt);
            float facing=FacingLeft ? -1 : 1;
            // A parked mouse leaves the reticle live. Return attention to
            // the battle after a beat without touching the actual aim.
            if(reset) aimedAt=-10;
            if(battle!=null && battle.Aimed && (reset || previousAim!=battle.Target || kick>0))
            {
                previousAim=battle.Target;
                aimedAt=time;
            }
            bool aiming=battle!=null && battle.Aimed && time-aimedAt<1.08f;
            bool lost=battle?.Phase==Phase.Defeat;
            bool won=battle?.Phase is Phase.Victory or Phase.Forge or Phase.Falling;
            float lane=battle?.Player??0;
            float drive=reset ? 0 : Clamp((lane-lastLane)*facing/(dt*.56f),-1,1);
            speed=Lerp(speed,drive,Ease(10));
            float brake=drive-speed;
            lastTime=time;
            lastLane=lane;
            int tally=battle==null?0:battle.ShotsHit+battle.Returns+battle.Pickups;
            excitement=reset?0:tally>successes?1:Max(0,excitement-dt*1.32f);
            successes=tally;
            float hurt=battle?.Hurt??0;
            sting=Max(hurt,reset?0:Max(0,sting-dt*1.75f));
            joy=won ? 1 : SmoothStep(0,1,excitement*1.38f)*(1-sting);
            float danger=lost?1:battle==null?0:battle.Health<=1 || battle.PlayerStatus.Stunned?.85f:battle.Eggs==0?.66f:0;
            worry=Lerp(worry,Max(danger,sting),Ease(10));
            // Results hold the simulation on its final frame. Settle into
            // the defeated pose immediately and rise on a diamond revive.
            tired=lost?1:Lerp(tired,0,Ease(6));
            float brace=battle?.Guard>0 ? 1 : 0;
            focus=Lerp(focus,(1-joy)*(1-sting)*(aiming||brace>0 ? 1 : battle==null||lost ? 0 : .38f),Ease(13));
            var target=Attention(time,facing,aiming);
            float breath=Sin(3.35f*time+.34f*Sin(1.6f*time));
            float gait=Abs(speed);
            float bump=Sin(lane*51)*gait;
            float flinch=SmoothStep(0,1,hurt*1.8f);
            float blink=Max(Blink(time),Max(flinch,Max(tired,.79f*kick)));
            float jaw=battle==null ? .37f+.28f*breath : Lerp(.57f+.43f*focus,.21f,worry);
            jaw=Lerp(jaw,.08f,joy);
            jaw=lost?1:Lerp(jaw,.18f,Max(flinch,kick));
            float fold=Clamp01(.075f+.55f*worry+.47f*sting+.21f*brace+.22f*gait+.38f*tired-.13f*joy);
            expression=new Vector4(blink,focus,worry,1);
            response=new Vector4(Clamp01(jaw),fold,sting,gait);
            airflow=new Vector4(time,speed,Clamp01(kick+hurt+.48f*Abs(brake)),1);

            // Lead with the eyes, settle the skull, then follow through
            // with the shoulders. Positive local yaw turns towards camera.
            sight=Vector2.Lerp(sight,new Vector2(Max(-.12f,-.34f*target.x),.225f*target.y),Ease(24));
            var angles=new Vector3(23-27*target.x+30*Max(0,-target.x),
                4-24*target.y-6*joy+8*sting-9*crouch, -5*target.x+3.6f*Sin(2.35f*time)+9*sting);
            head=Vector3.Lerp(head,angles*Deg2Rad,lost?1:Ease(8.5f));
            bodyShift=new Vector3(.043f*speed-.074f*hurt-.018f*brake,
                .017f*breath+.012f*bump-.072f*tired-.031f*sting+.032f*joy,0);
            fox.Rotate(-8+2*breath+7*speed-8*brake-11*kick+15*crouch+11*tired+8*brace-11*hurt,
                123+turn*.21f+head.x*Rad2Deg*.136f+(catchLean<0?79:10)*crouch,
                1.7f*breath+2*bump-catchLean*15+9*hurt-5*speed);
            scarf.Rotate(0,2*Sin(time*2.1f)+6*crouch,-5*kick-5*crouch);
            tail.Rotate(0,7*Sin(time*3.1f)-10*crouch+7*brake,
                5*Cos(time*3.6f)-12*kick-11*crouch+7*tired-7*joy-5*speed);
        }

        void DressPose()
        {
            face??=fox.bone.GetComponent<Renderer>();
            brush??=tail.bone.GetComponent<Renderer>();
            ribbons??=scarf.bone.GetComponent<Renderer>();
            glow.SetVector(Look,new Vector4(head.x,head.y,head.z,lastTime));
            glow.SetVector(Sight,new Vector4(sight.x,sight.y,joy,seated?1:0));
            glow.SetVector(Act,response);
            if(seated)
            {
                // Anchor the heels in carriage space even while the jacket
                // leans into recoil or turns to reach down with the net.
                var rest=Matrix4x4.TRS(standing.Value+new Vector3(.022f,.059f,.036f),
                    Quaternion.Euler(0,93,0),Vector3.one);
                glow.SetMatrix(Seat,fox.bone.worldToLocalMatrix*fox.bone.parent.localToWorldMatrix*rest);
            }
            var delta=grasp>0 ? fox.bone.InverseTransformPoint(netGrip)-Grip : Vector3.zero;
            glow.SetVector(Reach,new Vector4(delta.x,delta.y,delta.z,grasp));
        }

        void SetPart(Renderer item, bool fitting)
        {
            expression.w=item==face ? 1 : item==brush ? 3 : fitting && item==metalwork[0] ? 2 : 0;
            glow.SetVector(Actor,expression);
            glow.SetVector(Breeze,item==ribbons ? airflow : Vector4.zero);
        }
    }
}
