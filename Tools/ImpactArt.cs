// Bake the original impact artwork at edit time with
// unity command script run --file Tools/ImpactArt.cs --entry ImpactArt.Main
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static class ImpactArt
{
    const string Folder="Assets/Emberkeep/Resources/Emberkeep/";
    static Color RGB(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

    static Color Yolk(Vector2 p)
    {
        // Soft lobes and little jets on an oval sheet of egg white.
        float a=Atan2(p.y,p.x);
        float r=p.magnitude;
        float edge=.72f+.063f*Sin(5*a)+.04f*Cos(8*a)
            +.16f*Pow(Max(0,Cos(11*a+.75f*Sin(4*a))),6);
        float d=edge-r;
        if(d<0) return Color.clear;
        Color white=Color.Lerp(RGB(0xb8bed3),RGB(0xfffbe8),SmoothStep(0,1,d*20+.18f+p.y*.39f));
        white=Color.Lerp(white,Color.white,Max(0,p.y)*.9f);
        white.a=.87f+.12f*SmoothStep(0,1,d*9);
        var q=(p-new Vector2(-.042f,.046f))/.423f;
        float radius=q.magnitude;
        float shadow=(q+new Vector2(-.064f,.17f)).magnitude;
        white=Color.Lerp(white,RGB(0xde833c),.68f*Clamp01((1.21f-shadow)*5));
        if(radius>1) return white;
        float z=Sqrt(1-radius*radius);
        float light=Clamp01(.67f*z+.53f*q.y-.39f*q.x);
        Color amber=Color.Lerp(RGB(0xf47800),RGB(0xffda10),SmoothStep(0,1,light));
        amber=Color.Lerp(RGB(0xcb4e06),amber,SmoothStep(0,1,(1-radius)*18));
        // Wet curved specular and a second pin light.
        var glint=q+new Vector2(.34f,-.49f);
        float oval=Pow(4.1f*glint.x+2.4f*glint.y,2)+Pow(-6*glint.x+10*glint.y,2);
        float dot=(q-new Vector2(-.66f,.22f)).sqrMagnitude;
        return Color.Lerp(amber,RGB(0xfffee6),Max(Clamp01(2-oval),Clamp01(2-215*dot)));
    }

    static Color Star(Vector2 p)
    {
        float a=Atan2(p.y,p.x);
        float spikes=1-Abs(Sin(4*a));
        float ray=.23f+(.73f-.21f*Abs(Sin(2*a)))*spikes*spikes;
        float d=p.magnitude/ray;
        if(d>1) return Color.clear;
        var c=Color.Lerp(RGB(0xfffcff),RGB(0xf799ff),SmoothStep(0,1,(d-.5f)*4));
        return Color.Lerp(c,RGB(0x6413c6),SmoothStep(0,1,(d-.75f)*4));
    }

    // Segment distance for the lightning bolt and its side branch.
    static float Line(Vector2 p,float x,float y,float u,float v)
    {
        var d=p-new Vector2(x,y);
        var axis=new Vector2(u-x,v-y);
        return (d-axis*Clamp01(Vector2.Dot(d,axis)/axis.sqrMagnitude)).magnitude;
    }

    static Color Arc(Vector2 p)
    {
        float d=Min(Line(p,-.94f,0,-.31f,.20f),Line(p,-.31f,.20f,-.43f,-.18f));
        d=Min(d,Line(p,-.43f,-.18f,.32f,.08f));
        d=Min(d,Line(p,.32f,.08f,.20f,-.27f));
        d=Min(d,Line(p,.20f,-.27f,.96f,.04f));
        d=Min(d,Line(p,.05f,-.03f,.34f,.52f)+.028f);
        d=Min(d,Line(p,.34f,.52f,.67f,.68f)+.04f);
        d+=.019f*p.x;
        var c=Color.Lerp(Color.white,RGB(0xffa521),SmoothStep(0,1,(d-.037f)*19));
        c.a=Clamp01((.131f-d)*13);
        return c;
    }

    static Color Shard(Vector2 p)
    {
        // Asymmetric pointed prism with an angled cleavage plane and a glassy bevel.
        float y=InverseLerp(-.93f,.96f,p.y);
        float left=Lerp(-.88f,.41f,y);
        float right=Min(.96f-.55f*y,-.88f+5.9f*y);
        if(y<=0 || y>=1 || p.x<left || p.x>right) return Color.clear;
        float t=InverseLerp(left,right,p.x);
        var c=Color.Lerp(RGB(0x20bcff),RGB(0xebffff),y);
        if(t>.44f) c=Color.Lerp(RGB(0x0063b4),RGB(0x76dfff),y);
        if(y<.31f-.097f*p.x) c=Color.Lerp(c,RGB(0x1356c7),.73f);
        if(t<.11f || t>.89f || Abs(t-.44f)<.07f || Abs(y+.097f*p.x-.31f)<.028f)
            c=RGB(0xe5ffff);
        return c;
    }

    static void Bake(string name,int size,System.Func<Vector2,Color> paint)
    {
        string file=Folder+name+".asset";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        bool create=texture==null;
        if(create) texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
        texture.name=name;
        texture.wrapMode=TextureWrapMode.Clamp;
        texture.filterMode=FilterMode.Trilinear;
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            pixels[y*size+x]=paint(new Vector2((x+.5f)*2/size-1,(y+.5f)*2/size-1));
        texture.SetPixels32(pixels);
        texture.Apply();
        if(create) AssetDatabase.CreateAsset(texture,file);
        else EditorUtility.SetDirty(texture);
    }

    public static int Main()
    {
        Bake("Yolk splash",192,Yolk);
        Bake("Thunder star",160,Star);
        Bake("Shock arc",128,Arc);
        Bake("Ice shard",96,Shard);
        AssetDatabase.SaveAssets();
        return 4;
    }
}
