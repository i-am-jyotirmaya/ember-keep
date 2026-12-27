using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Emberkeep
{
    // Only transient effects need instances. The prefab artwork, styles and
    // drawing plane are serialized on the Canvas, including the fireballs.
    public sealed class Inlay : MonoBehaviour
    {
        public const int Ink=0x101333, White=0xfff8df, Gold=0xffd45e, Aqua=0x55f8ff;
        // TextMesh Pro resolves this inline icon from Resources/Sprite Assets.
        internal const string Divider="   <sprite=\"StarDivider\" index=0 color=#ffda72>   ";
        public Texture spark,disc,ring,glow,gem,vignette,exclamation;
        public RawImage particle;
        public RectTransform returnShot;
        public RectTransform[] fireballs;

        [Range(.25f,2f)] public float projectileScale=1;
        readonly List<RawImage> pool=new();
        readonly Dictionary<RectTransform,List<RectTransform>> groups=new();
        readonly Dictionary<RectTransform,int> used=new();
        int count, previous;
        Lightning lightning;
        BreathFX breath;
        FestivalWeather weather;
        internal Vector2 GemTarget;
        public static Color C(int hex,float alpha=1) =>
            new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)(Mathf.Clamp01(alpha)*255));

        public void BeginFrame()
        {
            count=0;
            used.Clear();
            if(lightning) lightning.Begin();
            if(breath) breath.Begin();
        }

        T Layer<T>(string label) where T:Graphic => Layer<T>(label,transform);

        internal static T Layer<T>(string label,Transform parent) where T:Graphic
        {
            var obj=new GameObject(label,typeof(RectTransform),typeof(T));
            obj.layer=parent.gameObject.layer;
            var layer=obj.GetComponent<T>();
            layer.raycastTarget=false;
            var rect=layer.rectTransform;
            rect.SetParent(parent,false);
            rect.pivot=Vector2.up;
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            return layer;
        }

        internal BreathFX Breath
        {
            get
            {
                if(!breath)
                {
                    breath=Layer<BreathFX>("Elemental breath");
                    breath.Prepare();
                }
                return breath;
            }
        }

        internal void Weather(Occasion theme,float width,float time)
        {
            if(theme is Occasion.Off or Occasion.Halloween)
            {
                if(weather && weather.enabled) weather.enabled=false;
                return;
            }
            if(!weather)
            {
                weather=Layer<FestivalWeather>("Seasonal weather");
                weather.transform.SetAsFirstSibling();
            }
            weather.Draw(theme,width,time);
        }

        // Keep both meshes beneath the touch controls even when the
        // number of pooled wisps and warning rings varies from frame to frame.
        internal void StackCasts()
        {
            if(count==0 || (!breath || !breath.Active) && (!lightning || !lightning.Active)) return;
            var last=pool[count-1].transform;
            if(breath && breath.Active) last=After(last,breath.transform);
            if(lightning && lightning.Active) After(last,lightning.transform);

            static Transform After(Transform previous,Transform item)
            {
                int index=item.GetSiblingIndex(),anchor=previous.GetSiblingIndex();
                if(index!=anchor+1) item.SetSiblingIndex(index<anchor?anchor:anchor+1);
                return item;
            }
        }

        internal void Zap(Vector2 from,Vector2 to,float size,float opacity,float time,bool violet=false,Vector2? split=null)
        {
            if(!lightning) lightning=Layer<Lightning>("Lightning");
            lightning.Trace(from,to,size,opacity,time,violet,split);
        }

        public void EndFrame()
        {
            if(lightning) lightning.Illuminate();
            for(int i=count;i<previous;i++) pool[i].enabled=false;
            previous=count;
            foreach(var pair in groups)
            {
                used.TryGetValue(pair.Key,out int n);
                for(int i=n;i<pair.Value.Count;i++) pair.Value[i].gameObject.SetActive(false);
            }
        }

        public void Place(RectTransform asset,float x,float y,float size)
        {
            if(!groups.TryGetValue(asset,out var items)) groups.Add(asset,items=new());
            used.TryGetValue(asset,out int n);
            if(n==items.Count) items.Add(Instantiate(asset,transform,false));
            var item=items[n];
            used[asset]=n+1;
            item.gameObject.SetActive(true);
            item.anchoredPosition=new Vector2(x,-y);
            item.localScale=asset.localScale*(size/100);
            item.SetAsLastSibling();
        }

        public void Stamp(Texture tex,float x,float y,float w,float h,int tint=0xffffff,float alpha=1,float rotation=0)
        {
            if(w<=.1f || h<=.1f || alpha<=0) return;
            if(count==pool.Count) pool.Add(Instantiate(particle,transform,false));
            var p=pool[count++];
            p.enabled=true;
            p.texture=tex;
            p.color=C(tint,alpha);
            p.rectTransform.localRotation=Quaternion.Euler(0,0,rotation);
            p.rectTransform.anchoredPosition=new Vector2(x,-y);
            p.rectTransform.sizeDelta=new Vector2(w,h);
        }

        public void Net(float x,float y,float size,int color)
        {
            Stamp(Texture2D.whiteTexture,x-.21f*size,y+.21f*size,.44f*size,.065f*size,Gold,1,45);
            x+=size*.09f;
            y-=size*.09f;
            Mark(disc,x,y,.58f*size,Ink,.7f);
            for(int i=-1;i<=1;i++)
            {
                float offset=i*size*.11f;
                Stamp(Texture2D.whiteTexture,x+offset,y,size*.023f,size*.49f,color,.76f);
                Stamp(Texture2D.whiteTexture,x,y+offset,size*.49f,size*.023f,color,.76f);
            }
            Mark(ring,x,y,.61f*size,color);
        }

        public void Mark(Texture tex,float x,float y,float size,int tint=White,float alpha=1) =>
            Stamp(tex,x,y,size,size,tint,alpha);
    }
}
