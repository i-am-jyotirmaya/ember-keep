using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // Opening is deliberately independent of the dragon rigs, scenery and HUD.
    // Only the overlay survives the hand-off to the actual campaign scene.
    public sealed class GameOpening : MonoBehaviour
    {
        public TMP_FontAsset heading,body;
        public Texture spark,glow;
        bool preview;
        RectTransform root;
        CanvasGroup curtain;
        RawImage painting,logo,halo,fill,jewel,glint;
        readonly RawImage[] motes=new RawImage[22];
        RectTransform footer;
        CanvasGroup details;
        Texture2D wash;

#if UNITY_EDITOR
        // Artists can still press Play in the already loaded gameplay scene.
        internal static GameOpening Preview(Hud hud)
        {
            var show=new GameObject("Opening preview",typeof(RectTransform)).AddComponent<GameOpening>();
            show.heading=hud.best.font;
            show.body=hud.panels[(int)ScreenPanel.Guide].transform.Find("Dialog/Diamond rule").GetComponent<TMP_Text>().font;
            show.spark=hud.effects.spark;
            show.glow=hud.effects.glow;
            show.preview=true;
            return show;
        }
#endif
        RawImage Art(string label,Texture texture,int color=0xffffff,RectTransform parent=null)
        {
            var go=new GameObject(label,typeof(RectTransform),typeof(RawImage));
            go.layer=gameObject.layer;
            go.transform.SetParent(parent?parent:root,false);
            var image=go.GetComponent<RawImage>();
            image.texture=texture;
            image.color=C(color);
            image.raycastTarget=false;
            return image;
        }

        void Label(string label,TMP_FontAsset font,float y,float size,int color)
        {
            var go=new GameObject(label,typeof(RectTransform),typeof(TextMeshProUGUI));
            go.layer=gameObject.layer;
            go.transform.SetParent(footer,false);
            var text=go.GetComponent<TextMeshProUGUI>();
            text.font=font;
            text.color=C(color);
            text.text=label;
            Type(text,0,y,1150,58,size);
            if(font==heading) text.characterSpacing=6;
        }

        void Compose()
        {
            gameObject.layer=5;
            root=(RectTransform)transform;
            var canvas=gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=200;
            var scaler=gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);
            scaler.matchWidthOrHeight=1;
            gameObject.AddComponent<GraphicRaycaster>();
            curtain=gameObject.AddComponent<CanvasGroup>();
            var night=Art("Midnight",null,0x090e29);
            night.raycastTarget=true;
            night.rectTransform.anchorMin=Vector2.zero;
            night.rectTransform.anchorMax=Vector2.one;
            night.rectTransform.offsetMin=night.rectTransform.offsetMax=Vector2.zero;
            painting=Art("The rampart",Resources.Load<Texture>("Emberkeep/Rampart"));
            halo=Art("Halo",glow);
            logo=Art("Emberkeep",Resources.Load<Texture>("Emberkeep/Crest"));
            glint=Art("Crest glint",spark);
            for(int i=0;i<motes.Length;i++) motes[i]=Art("Ember",spark);
            wash=new Texture2D(1,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<64;i++) wash.SetPixel(0,i,C(0x070d28,1-SmoothStep(0,1,(i-10)/53f)));
            wash.Apply(false,true);
            var dim=Art("Ink",wash);
            dim.rectTransform.anchorMin=Vector2.zero;
            dim.rectTransform.anchorMax=Vector2.right;
            dim.rectTransform.pivot=new Vector2(.5f,0);
            dim.rectTransform.sizeDelta=new Vector2(0,355);
            dim.rectTransform.anchoredPosition=Vector2.zero;
            footer=new GameObject("Loading",typeof(RectTransform)).GetComponent<RectTransform>();
            footer.SetParent(root,false);
            details=footer.gameObject.AddComponent<CanvasGroup>();
            Label("LOADING",heading,45,33,Gold);
            Box(Art("Brass",null,0xdba555,footer),0,0,800,15);
            Box(Art("Track",null,Ink,footer),0,0,796,11);
            fill=Art("Progress",null,Aqua,footer);
            foreach(int x in new[]{-403,403})
            {
                var cap=Art("Finial",null,Gold,footer);
                Box(cap,x,0,17,17);
                cap.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            jewel=Art("Gleam",spark,White,footer);
            Label("Stop to aim. Fire where the dragon will be when the egg arrives.",body,-53,30,White);
        }

        IEnumerator Start()
        {
            Application.targetFrameRate=60;
            DontDestroyOnLoad(gameObject);
            Compose();
            // In the player Unity displays the crest while starting the engine.
            // Show it here too when previewing inside the Editor.
            float intro=Application.isEditor?1.15f:0;
            float elapsed=0,progress=0,outro=0;
            bool skip=false;
            void Draw()
            {
                float w=900f*Screen.width/Max(1,Screen.height);
                float unit=900f/Max(1,Screen.height);
                Rect safe=Screen.safeArea;
                float side=unit*Max(safe.xMin,Screen.width-safe.xMax);
                float scale=Min(1,(w-2*side)/1190);
                float blend=SmoothStep(0,1,(elapsed-intro)/.46f);
                float wide=Max(1800,w);
                Box(painting,0,0,wide,wide*.5f);
                painting.color=C(0xffffff,blend);
                float y=blend*(268-(Screen.height-safe.yMax)*unit);
                float size=Lerp(670,438,blend)*scale;
                Box(halo,0,y,1200,1080);
                halo.color=C(0x3674c5,.62f*(1-blend));
                Box(logo,0,y,size,size*2/3);
                float shine=Sin(PI*Clamp01((elapsed-intro+.1f)/1.2f));
                Box(glint,0,y-size*.271f,95*shine,114*shine);
                glint.color=C(0xb9fcff,shine);
                details.alpha=blend;
                footer.anchoredPosition=new Vector2(0,-335+safe.yMin*unit);
                footer.localScale=Vector3.one*scale;
                Box(fill,396*(progress-1),0,792*progress,7);
                Box(jewel,-396+792*progress,0,41+6*Sin(elapsed*9),43);
                for(int i=0;i<motes.Length;i++)
                {
                    float p=Repeat(i*.743f+elapsed*(.13f+i%4*.014f),1);
                    float x=w*(Repeat(i*.382f+.32f,1)-.5f)+24*Sin(i+elapsed);
                    float d=5+4*(i%4);
                    Box(motes[i],x,Lerp(-440,390,p),d,d);
                    motes[i].color=C(0xffdc83,Sin(p*PI)*(.43f+.24f*Sin(i+elapsed*4)));
                }
                curtain.alpha=1-SmoothStep(0,1,outro/.38f);
            }
            Draw();
            yield return null;
            // The same overlay tracks an opening story sheet on a direct
            // Editor preview and the full asynchronous level in a build.
            AsyncOperation load=preview?Resources.LoadAsync<Texture>("Emberkeep/Bell"):
                SceneManager.LoadSceneAsync("SampleScene",LoadSceneMode.Single);
            while(outro<.38f)
            {
                float dt=Min(Time.unscaledDeltaTime,.08f);
                elapsed+=dt;
                skip|=Keyboard.current?.anyKey.wasPressedThisFrame==true ||
                    Pointer.current?.press.wasPressedThisFrame==true ||
                    Gamepad.current?.buttonSouth.wasPressedThisFrame==true;
                if(skip) elapsed=Max(elapsed,intro+.46f);
                // Reveal progress with the painting, even when the level
                // finished loading behind the crest on a fast device.
                if(elapsed>=intro+.17f)
                    progress=MoveTowards(progress,load.isDone?1:load.progress,dt*1.12f);
                if(load.isDone && (skip || (progress>=1 && elapsed>=intro+1.8f))) outro+=dt;
                Draw();
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if(wash) Destroy(wash);
        }
    }
}
