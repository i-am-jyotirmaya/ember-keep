using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Object;
using static UnityEngine.Mathf;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // Shared by the storybook and outfit viewer, using the game's own
    // nine-slice artwork, fonts and shadow settings from the Guide.
    internal sealed class GildedPanel
    {
        public readonly GameObject root;
        public readonly RectTransform dialog;
        readonly RectTransform frame;
        readonly TMP_Text heading,body;
        readonly Button primary,secondary;
        public bool Tall { get; private set; }
        Vector2 last;

        public GildedPanel(Hud hud,string name,bool framed=true)
        {
            var source=hud.panels[(int)ScreenPanel.Guide];
            root=Instantiate(source,source.transform.parent,false);
            root.name=name;
            root.SetActive(false);
            dialog=(RectTransform)root.transform.Find("Dialog");
            frame=(RectTransform)dialog.Find("Frame");
            foreach(RectTransform part in dialog)
                part.gameObject.SetActive(framed && part.name is ("Frame" or "Star Left" or "Star Right" or "Gold" or "Setting" or "Turquoise"));
            heading=source.transform.Find("Dialog/Heading").GetComponent<TMP_Text>();
            body=source.transform.Find("Dialog/Diamond rule").GetComponent<TMP_Text>();
            primary=source.transform.Find("Dialog/GOT IT Button").GetComponent<Button>();
            secondary=hud.panels[(int)ScreenPanel.Pause].transform.Find("Dialog/HOW TO PLAY Button").GetComponent<Button>();
        }

        public static void Box(Component item,float x,float y,float w,float h)
        {
            var r=(RectTransform)item.transform;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
            r.anchoredPosition=new Vector2(x,y);
            r.sizeDelta=new Vector2(w,h);
        }

        public static void Type(TMP_Text t,float x,float y,float w,float h,float px,bool wrap=false)
        {
            Box(t,x,y,w,h);
            t.alignment=TextAlignmentOptions.Center;
            t.enableAutoSizing=true;
            t.fontSizeMin=px*.72f;
            t.fontSizeMax=t.fontSize=px;
            t.textWrappingMode=wrap?TextWrappingModes.Normal:TextWrappingModes.NoWrap;
            t.raycastTarget=false;
        }

        public TMP_Text Text(string name,int color,bool bold=false)
        {
            var t=Instantiate(bold?heading:body,dialog,false);
            t.name=name;
            t.text="";
            t.color=C(color);
            return t;
        }

        public RawImage Art(string name,Texture texture,int color=0xffffff)
        {
            var o=new GameObject(name,typeof(RectTransform),typeof(RawImage));
            o.layer=dialog.gameObject.layer;
            o.transform.SetParent(dialog,false);
            var art=o.GetComponent<RawImage>();
            art.raycastTarget=false;
            art.texture=texture;
            art.color=C(color);
            return art;
        }

        public Button Link(string name,Action action,bool gold=false)
        {
            var button=Instantiate(gold?primary:secondary,dialog,false);
            button.name=name+" Button";
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            Caption(button,name);
            button.onClick=new Button.ButtonClickedEvent();
            button.onClick.AddListener(()=>action());
            return button;
        }

        public static void Caption(Button b,string label) => b.GetComponentInChildren<TMP_Text>(true).text=label;

        public static void Fit(Button b,float x,float y,float w,float h,float px)
        {
            Box(b,x,y,w,h);
            Type(b.GetComponentInChildren<TMP_Text>(true),0,2,w-22,h-10,px);
        }

        public bool Resize(float width)
        {
            var safe=Screen.safeArea;
            float scale=900f/Max(1,Screen.height);
            var available=new Vector2(width-2*scale*Max(safe.xMin,Screen.width-safe.xMax),
                900-2*scale*Max(safe.yMin,Screen.height-safe.yMax));
            if(last==available) return false;
            last=available;
            Tall=available.y>1.18f*available.x;
            float w=Tall?772:1096, h=Tall?1168:796;
            dialog.sizeDelta=frame.sizeDelta=new Vector2(w,h);
            dialog.localScale=Vector3.one*Min(1,Min(available.x/(w+28),available.y/(h+55)));
            foreach(string trim in new[]{"Gold","Setting","Turquoise"})
                ((RectTransform)dialog.Find(trim)).anchoredPosition=new Vector2(0,h/2);
            foreach(string star in new[]{"Star Left","Star Right"})
                ((RectTransform)dialog.Find(star)).anchoredPosition=new Vector2((star=="Star Left"?-1:1)*(w/2-78),h/2-(Tall?87:60));
            return true;
        }
    }
}
