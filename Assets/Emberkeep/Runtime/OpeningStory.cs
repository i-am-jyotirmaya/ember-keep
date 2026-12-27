using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal sealed class OpeningStory
    {
        const float Dissolve=.8f;
        const int Night=0x0a1026;
        readonly GildedPanel ui;
        readonly Button back,next,skip,auto;
        readonly RawImage top,bottom;
        readonly TMP_Text timeCaption;
        readonly Texture2D shade;
        Shot current,previous;
        bool transitioning,practice,flashback;
        float age,previousAge,aspect,titleY,copyY;
        Rect lastSafe;
        Vector2Int lastScreen;

        sealed class Shot
        {
            internal readonly RawImage art;
            internal readonly TMP_Text title,copy;
            internal Rect tile;

            internal Shot(GildedPanel ui)
            {
                art=ui.Art("Opening painting",null);
                title=ui.Text("Opening title",Gold,true);
                copy=ui.Text("Opening narration",White);
                copy.lineSpacing=8;
            }

            internal void Paint(Chronicles.Leaf beat)
            {
                beat.Paint(art);
                tile=art.uvRect;
                title.text=beat.title;
                copy.text=beat.text;
            }
        }

        internal OpeningStory(Hud hud,Action goBack,Action advance,Action leave,Action toggle)
        {
            ui=new GildedPanel(hud,"The evening bell opening",false);
            var dimmer=ui.root.transform.Find("Dimmer").GetComponent<RawImage>();
            dimmer.texture=null;
            dimmer.color=C(Night);
            dimmer.raycastTarget=true;
            current=new Shot(ui);
            previous=new Shot(ui);
            Bleed(current.art,1);
            Bleed(previous.art,2);

            shade=new Texture2D(1,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<64;i++) shade.SetPixel(0,i,C(Night,.96f*(1-SmoothStep(0,1,(i/63f-.26f)/.74f))));
            shade.Apply(false,true);
            bottom=ui.Art("Bottom shading",shade);
            top=ui.Art("Top shading",shade);
            top.uvRect=new Rect(0,1,1,-1);
            Bleed(bottom,3);
            Bleed(top,4);

            timeCaption=ui.Text("Flashback caption",Gold,true);
            timeCaption.text="EARLIER THAT DAY";
            back=ui.Link("BACK",goBack);
            next=ui.Link("NEXT",advance,true);
            skip=ui.Link("SKIP STORY",leave);
            auto=ui.Link("PAUSE AUTO",toggle);
        }

        void Bleed(RawImage art,int order)
        {
            var rect=art.rectTransform;
            rect.SetParent(ui.root.transform,false);
            rect.SetSiblingIndex(order);
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }

        internal void Open(bool withPractice,bool isFlashback)
        {
            practice=withPractice;
            flashback=isFlashback;
            ui.root.SetActive(true);
        }

        internal void Close() => ui.root.SetActive(false);
        internal void Dispose() => UnityEngine.Object.Destroy(shade);

        internal void SetAutoplay(bool enabled,bool available)
        {
            auto.gameObject.SetActive(available);
            Caption(auto,enabled?"PAUSE AUTO":"PLAY AUTO");
        }

        internal void Show(Chronicles.Leaf beat,bool dissolve,bool canGoBack,bool last)
        {
            // Keep the stronger of the two paintings if someone advances during a dissolve.
            if(!transitioning || age>=Dissolve*.5f || !dissolve)
            {
                previousAge=age;
                (current,previous)=(previous,current);
            }
            transitioning=dissolve;
            age=0;
            current.Paint(beat);
            current.art.transform.SetSiblingIndex(2);
            current.art.gameObject.SetActive(true);
            previous.art.gameObject.SetActive(dissolve);
            previous.title.alpha=previous.copy.alpha=0;
            timeCaption.gameObject.SetActive(flashback && !canGoBack);
            back.gameObject.SetActive(canGoBack);
            Caption(next,last?(practice?"START PRACTICE":"DEFEND"):"NEXT");
            Render(Screen.width*900f/Max(1,Screen.height),0);
        }

        void Layout(float width)
        {
            var screen=new Vector2Int(Screen.width,Screen.height);
            Rect safe=Screen.safeArea;
            if(screen==lastScreen && safe==lastSafe) return;
            lastScreen=screen;
            lastSafe=safe;
            aspect=width/900f;
            float unit=900f/Max(1,screen.y);
            float scale=Min(1,Min(safe.width*unit/812,safe.height*unit/750));
            var room=safe.size*(unit/scale);
            ui.dialog.localScale=Vector3.one*scale;
            ui.dialog.anchoredPosition=(safe.center-(Vector2)screen*.5f)*unit;
            titleY=room.y*.5f-122;
            copyY=-room.y*.5f+160;
            foreach(var shot in new[]{current,previous})
            {
                Type(shot.title,0,titleY,Min(1080,room.x-80),82,72);
                Type(shot.copy,0,copyY,Min(1020,room.x-88),112,43,true);
            }
            Type(timeCaption,0,titleY+63,Min(540,room.x-80),38,27);
            Fit(skip,room.x*.5f-154,room.y*.5f-55,224,74,30);
            Fit(auto,-room.x*.5f+154,-room.y*.5f+58,224,82,28);
            Fit(back,-room.x*.5f+366,-room.y*.5f+58,168,82,30);
            Fit(next,room.x*.5f-173,-room.y*.5f+58,262,82,34);
            bottom.rectTransform.anchorMax=new Vector2(1,0);
            bottom.rectTransform.offsetMax=new Vector2(0,345*scale+safe.yMin*unit);
            top.rectTransform.anchorMin=new Vector2(0,1);
            top.rectTransform.offsetMin=new Vector2(0,-260*scale-(screen.y-safe.yMax)*unit);
        }

        void Draw(Shot shot,float time,float artAlpha,float textAlpha)
        {
            // Crop within the selected atlas tile, even on ultrawide and portrait displays.
            float framing=Max(.05f,aspect)/(16f/9);
            float movement=SmoothStep(0,1,time/9);
            float zoom=Lerp(1.025f,1.10f,movement);
            float w=shot.tile.width*Min(1,framing)/zoom;
            float h=shot.tile.height*Min(1,1/framing)/zoom;
            float drift=Lerp(-.25f,.23f,movement)*(shot.tile.width-w);
            shot.art.uvRect=new Rect(shot.tile.center.x-w*.5f+drift,shot.tile.center.y-h*.5f,w,h);
            shot.art.color=C(0xffffff,artAlpha);

            float title=SmoothStep(0,1,(time-.52f)/.5f);
            float copy=SmoothStep(0,1,(time-1.04f)/.5f);
            shot.title.alpha=textAlpha*title;
            shot.copy.alpha=textAlpha*copy;
            shot.title.rectTransform.anchoredPosition=new Vector2(0,titleY+18*(1-title));
            shot.copy.rectTransform.anchoredPosition=new Vector2(0,copyY-15*(1-copy));
        }

        internal void Render(float width,float dt)
        {
            Layout(width);
            age+=Min(.2f,dt);
            float mix=SmoothStep(0,1,age/Dissolve);
            if(timeCaption.gameObject.activeSelf) timeCaption.alpha=mix;
            if(transitioning)
            {
                Draw(previous,previousAge,1,1-SmoothStep(0,1,age/.3f));
                if(age>=Dissolve)
                {
                    previous.art.gameObject.SetActive(false);
                    transitioning=false;
                }
            }
            Draw(current,age,mix,1);
        }
    }
}
