using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using static UnityEngine.Object;
using static UnityEngine.Mathf;
using static Emberkeep.Inlay;
using static Emberkeep.GildedPanel;

namespace Emberkeep
{
    // The camera sees a second Warden, outside the level. No outfit, shield
    // pose or camera change leaks back into a paused fight on cancellation.
    internal sealed class OutfitPreview : IDisposable
    {
        readonly GildedPanel ui;
        readonly Button back,primary,prev,next,guard;
        readonly TMP_Text title,status,balance,index,hint;
        readonly RawImage gem,view;
        readonly GameObject studio;
        readonly Bastion model,player;
        readonly Camera lens;
        readonly Material backdrop;
        readonly Transform quad;
        Action<int> close;
        readonly Action<Cue> sound;
        readonly Diamonds wallet;
        ProgressBook book;
        int id;
        bool confirming,shield;
        float angle,age,lift,turnRemaining,raised;
        BreathFX ward;
        RenderTexture frame;
        internal bool Visible => ui.root.activeSelf;

        public OutfitPreview(Hud hud,Bastion source,Diamonds wallet,Action<Cue> sound)
        {
            this.wallet=wallet;
            player=source;
            this.sound=sound;
            ui=new GildedPanel(hud,"Outfit preview");
            title=ui.Text("Outfit name",Gold,true);
            index=ui.Text("Outfit number",Aqua,true);
            status=ui.Text("Unlock",White);
            balance=ui.Text("Balance",White,true);
            hint=ui.Text("Turn hint",0xc1e4ff);
            gem=ui.Art("Diamond",Resources.Load<Texture>("Emberkeep/Diamond"));
            view=ui.Art("Turntable",null);
            view.raycastTarget=true;
            var drag=view.gameObject.AddComponent<EventTrigger>();
            var listener=new EventTrigger.Entry{eventID=EventTriggerType.Drag};
            listener.callback.AddListener(e=>{
                turnRemaining=0;
                angle-=((PointerEventData)e).delta.x*315/Max(1,Screen.height);
            });
            drag.triggers.Add(listener);
            // A tap on either side of the model steps through eighth turns.
            var tap=new EventTrigger.Entry{eventID=EventTriggerType.PointerClick};
            tap.callback.AddListener(e=>{
                var pointer=(PointerEventData)e;
                if(!pointer.dragging) turnRemaining+=pointer.position.x<Screen.width*.5f?45:-45;
            });
            drag.triggers.Add(tap);
            prev=ui.Link("<",()=>Cycle(-1));
            next=ui.Link(">",()=>Cycle(1));
            guard=ui.Link("SHIELD",Shield);
            back=ui.Link("BACK",Back);
            primary=ui.Link("EQUIP",Use,true);

            studio=new GameObject("Outfit studio");
            studio.SetActive(false);
            studio.transform.position=new Vector3(0,400,0);
            model=Instantiate(source,studio.transform,false);
            model.transform.localPosition=Vector3.zero;
            model.transform.localScale=Vector3.one;
            var camera=new GameObject("Portrait camera");
            camera.transform.SetParent(studio.transform,false);
            camera.transform.localRotation=Quaternion.Euler(6,0,0);
            lens=camera.AddComponent<Camera>();
            lens.orthographic=true;
            lens.nearClipPlane=.2f;
            lens.farClipPlane=11;
            lens.depth=hud.lens.depth-1;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.allowHDR=false;
            var stage=GameObject.CreatePrimitive(PrimitiveType.Quad);
            stage.name="Enamel dial";
            Destroy(stage.GetComponent<Collider>());
            quad=stage.transform;
            quad.SetParent(lens.transform,false);
            quad.localPosition=Vector3.forward*9;
            backdrop=new Material(Resources.Load<Shader>("Emberkeep/Showcase"));
            stage.GetComponent<Renderer>().sharedMaterial=backdrop;
        }

        public void Show(ProgressBook record,int skin,Action<int> onClose)
        {
            close=onClose;
            book=record;
            id=skin;
            angle=age=lift=turnRemaining=raised=0;
            confirming=shield=false;
            ui.root.SetActive(true);
            Refresh();
        }

        void Refresh()
        {
            bool owned=book.HasSkin(id),worn=book.Skin==id;
            int price=ProgressBook.Price(id);
            bool enough=wallet.Balance>=price;
            var set=ProgressBook.Skins[id];
            title.text=set.name.ToUpperInvariant();
            index.text=(id+1)+" / "+ProgressBook.Skins.Length;
            balance.text=wallet.Balance.ToString();
            Caption(back,confirming?"CANCEL":"BACK");
            Caption(guard,shield?"LOWER":"SHIELD");
            Caption(primary,worn?"EQUIPPED":owned?"EQUIP":confirming?"CONFIRM":
                enough?$"BUY FOR {price}":$"NEED {price-wallet.Balance} MORE");
            primary.interactable=!worn && (owned || enough);
            status.color=C(confirming?Gold:owned?Aqua:White);
            status.text=worn?"Equipped":owned?"In your collection":
                confirming?$"Spend {price} diamonds to buy and equip {set.name}?":
                ProgressBook.Awards[id].task+$" or buy for {price} diamonds";
            model.SetSkin(id);
            var tint=(Vector4)Color.Lerp(C(set.barrel),C(set.scarf),.5f);
            tint.w=frame==null?2:lens.aspect;
            backdrop.SetVector("_Accent",tint);
        }

        void Cycle(int step)
        {
            id=(id+step+ProgressBook.Skins.Length)%ProgressBook.Skins.Length;
            raised=age;
            confirming=false;
            sound(Cue.Click);
            Refresh();
        }

        void Shield()
        {
            shield=!shield;
            if(shield) raised=age;
            sound(shield?Cue.Guard:Cue.Click);
            Refresh();
        }

        void Use()
        {
            if(book.Skin==id) return;
            if(book.HasSkin(id))
            {
                if(!book.Equip(id)) return;
            }
            else
            {
                if(wallet.Balance<ProgressBook.Price(id)) return;
                if(!confirming) { confirming=true; sound(Cue.Click); Refresh(); return; }
                int selected=id;
                confirming=false;
                wallet.Pay(ProgressBook.Price(selected),ok=>
                {
                    if(ok && ui.root.activeSelf && id==selected && book.Buy(selected,wallet))
                    {
                        player.SetSkin(selected);
                        sound(Cue.Reward);
                    }
                    if(ui.root.activeSelf) Refresh();
                });
                return;
            }
            confirming=false;
            player.SetSkin(id);
            sound(Cue.Reward);
            Refresh();
        }

        void Back()
        {
            sound(Cue.Click);
            if(confirming) { confirming=false; Refresh(); return; }
            Hide();
            close(id);
        }

        internal void Hide()
        {
            studio.SetActive(false);
            ui.root.SetActive(false);
            Release();
        }

        internal void Navigate(Keyboard k,Gamepad p)
        {
            if(k?.escapeKey.wasPressedThisFrame==true || p?.buttonEast.wasPressedThisFrame==true) Back();
            else if(k?.leftArrowKey.wasPressedThisFrame==true || p?.dpad.left.wasPressedThisFrame==true) Cycle(-1);
            else if(k?.rightArrowKey.wasPressedThisFrame==true || p?.dpad.right.wasPressedThisFrame==true) Cycle(1);
            else if(k?.sKey.wasPressedThisFrame==true || p?.buttonWest.wasPressedThisFrame==true) Shield();
            else if(k?.enterKey.wasPressedThisFrame==true || k?.spaceKey.wasPressedThisFrame==true ||
                p?.buttonSouth.wasPressedThisFrame==true) Use();
            float turn=p?.rightStick.ReadValue().x??0;
            if(k?.aKey.isPressed==true) turn--;
            if(k?.dKey.isPressed==true) turn++;
            angle-=turn*Time.unscaledDeltaTime*120;
        }

        internal void Render(float width,float dt)
        {
            if(ui.Resize(width) || frame==null)
            {
                bool tall=ui.Tall;
                float y=tall?493:338;
                Type(title,0,y,tall?530:645,70,53);
                float center=tall?114:56;
                float w=tall?680:990,h=tall?585:455;
                Box(view,0,center,w,h);
                float x=tall?296:421;
                Fit(prev,-x,tall?342:center,80,88,42);
                Fit(next,x,tall?342:center,80,88,42);
                float strip=tall?-240:-208;
                Type(index,tall?-250:-389,strip,130,50,30);
                Box(gem,tall?218:342,strip,47,47);
                Type(balance,tall?279:410,strip,92,52,31);
                hint.text=Gamepad.current!=null?"Right stick to rotate":
                    Application.isMobilePlatform?"Tap or drag to turn":"Tap, drag or A / D to turn";
                Type(hint,0,strip,355,54,tall?34:25);
                Type(status,0,tall?-336:-260,tall?660:930,tall?118:50,tall?33:28,true);
                float bottom=tall?-471:-327;
                float space=tall?226:307;
                Fit(back,-space,bottom,tall?192:250,tall?105:78,32);
                Fit(guard,0,bottom,tall?207:245,tall?105:78,31);
                Fit(primary,space,bottom,tall?231:298,tall?105:78,32);
                Release();
                lens.aspect=w/h;
                lens.orthographicSize=tall?1.48f:1.34f;
                lens.transform.localPosition=new Vector3(0,tall?1.12f:1.02f,0)-lens.transform.forward*6;
                int pixels=tall?864:590;
                frame=new RenderTexture(RoundToInt(pixels*lens.aspect),pixels,24,RenderTextureFormat.ARGB32)
                    {name="Pip preview",antiAliasing=2};
                view.texture=lens.targetTexture=frame;
                quad.localScale=new Vector3(lens.aspect,1,1)*(lens.orthographicSize*2.001f);
                studio.SetActive(true);
                Refresh();
            }
            age+=dt;
            float step=turnRemaining*(1-Exp(-15*dt));
            angle+=step;
            turnRemaining-=step;
            model.transform.localRotation=Quaternion.Euler(0,angle+14+7*Sin(age*.81f),0);
            model.Pose(age,0,0,36);
            // Display the crest beside Pip. The battle block covers his face.
            lift=MoveTowards(lift,shield?1:0,dt*5);
            model.Defend(lift>0 ? .37f : 0,lift>0 ? lift*.077f : 1f,null,Element.Plain);
            if(ward) ward.Begin();
            if(lift>0)
            {
                model.shield.localPosition+=new Vector3(-1.11f,-.696f,0)*SmoothStep(0,1,lift);
                if(!ward)
                {
                    ward=Inlay.Layer<BreathFX>("Shield light",view.transform);
                    ward.Prepare();
                }
                var rect=view.rectTransform.rect;
                var pose=WardPose.Project(lens,model.shield,rect.width,rect.height);
                // Canvas effects have no depth buffer from the turntable.
                // Fade the light before the crest rotates behind the rider.
                float facing=Vector3.Dot(lens.transform.forward,model.shield.forward);
                Fireworks.Raise(ward,pose,id,age,age-raised,lift*SmoothStep(0,1,(facing-.1f)/.45f));
            }
        }

        void Release()
        {
            if(frame==null) return;
            if(lens) lens.targetTexture=null;
            if(view) view.texture=null;
            frame.Release();
            Destroy(frame);
            frame=null;
        }

        public void Dispose()
        {
            Release();
            if(backdrop) Destroy(backdrop);
            if(studio) Destroy(studio);
        }
    }
}
