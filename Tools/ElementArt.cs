// Bake original, small-screen projectile textures in Unity with
// unity command script run --file Tools/ElementArt.cs --entry ElementArt.Main
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

public static class ElementArt
{
    const string Folder="Assets/Emberkeep/Resources/Emberkeep/";
    static Color RGB(int hex) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    static float Noise(Vector2 uv,float freq) => PerlinNoise(uv.x*freq+8.67f,uv.y*freq+2.91f)-.5f;
    static float Hash(float x,float y) => Repeat(Sin(x*71.12f+y*17.38f+8.711f)*3428.91f,1);

    // Return the seam distance on the curved shell, plus the slope and
    // brightness of each rock or crystal facet.
    static float Cells(Vector2 p,out Vector2 slope,out float seed)
    {
        float u=Floor(p.x), v=Floor(p.y), nearest=20, second=20;
        seed=0;
        slope=Vector2.zero;
        for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++)
        {
            float a=u+i,b=v+j;
            var d=new Vector2(a+.09f+.82f*Hash(a,b),b+.09f+.82f*Hash(b,a+51))-p;
            float r=d.sqrMagnitude;
            if(r<nearest)
            {
                slope=d;
                second=nearest;
                nearest=r;
                seed=Hash(b+3,a);
            }
            else if(r<second) second=r;
        }
        return Sqrt(second)-Sqrt(nearest);
    }

    static Color Shell(Vector2 p,string name)
    {
        float y=p.y/.935f,x=p.x/(.705f-.115f*y);
        float rr=x*x+y*y;
        if(rr>=1) return Color.clear;
        float z=Sqrt(1-rr);
        var uv=new Vector2(x,y)*(1+.2f*(1-z));
        var n=new Vector3(x,y*.81f+.07f,z).normalized;
        var sun=new Vector3(-.52f,.68f,.53f).normalized;
        float light=Clamp01(.29f+.74f*Vector3.Dot(n,sun));
        float sheen=Pow(Clamp01(Vector3.Dot(n,(sun+Vector3.forward).normalized)),55);
        float edge=Pow(1-z,2.6f);
        float rock=Noise(uv,4.1f)+.57f*Noise(uv,11)+.27f*Noise(uv,31);
        float speck=Noise(uv,61);
        float warp=name=="Ice"?.007f:.11f;
        var bent=uv+new Vector2(rock,Noise(uv,6)+speck*.3f)*warp;
        float seam=Cells(bent*(name=="Ice"?2.8f:1.79f),out var plane,out float seed);
        float face=Clamp01(.77f*light+.39f*seed+.22f*(plane.x-plane.y));
        Color c;
        switch(name)
        {
            case "Fire":
                // Basalt plates with white-hot cores and wider ember margins.
                float lava=Exp(-7*seam),heat=Exp(-22*seam);
                c=Color.Lerp(RGB(0x210a21),RGB(0x883025),face+.17f*rock);
                c+=RGB(0xff3502)*(lava*1.87f+edge+.6f*rock)+RGB(0xffcc29)*(heat*1.52f+lava*.4f);
                c+=RGB(0xffd287)*(.4f*sheen+.35f*edge);
                break;
            case "Ice":
                float split=Clamp01(.26f+plane.x+.65f*plane.y+.46f*seed);
                c=Color.Lerp(RGB(0x0947ab),RGB(0x7df7ff),.69f*face+.41f*split);
                c=Color.Lerp(c,RGB(0xeeffff),.34f*face+Exp(-16*seam)*.93f);
                c+=RGB(0x61eaff)*(sheen+.86f*edge+.54f*Max(0,rock)+.31f*Pow(1-split,3));
                break;
            case "Earth":
                float moss=SmoothStep(0,1,(rock+seed*.33f-.15f)*3.1f);
                c=Color.Lerp(RGB(0x663429),RGB(0xf6b362),face);
                c=Color.Lerp(c,RGB(0x82c844),moss*.81f);
                c*=.57f+.55f*light+.30f*rock+.25f*speck;
                c+=RGB(0xddd076)*(.37f*Exp(-Abs(seam-.13f)*29)+.21f*sheen+.30f*edge);
                c=Color.Lerp(RGB(0x26161a),c,SmoothStep(0,1,(seam-.033f)*12));
                break;
            case "Shock":
                float fork=Abs(Sin(uv.x*5+uv.y*2.3f+rock*1.3f+Noise(uv,24)*.68f));
                float bolt=Max(Exp(-7*fork),Exp(-20*seam));
                c=Color.Lerp(RGB(0x502043),RGB(0xffac09),face);
                c+=RGB(0xffd822)*(bolt*2.6f+.53f*edge)+Color.white*(Pow(bolt,2)+.67f*sheen);
                break;
            default:
                float wave=Sin(10*uv.y+rock*3+uv.x*2.5f+rr*5);
                float cloud=Clamp01(.43f+.59f*rock+.28f*wave);
                c=Color.Lerp(RGB(0x281157),RGB(0xc74eff),cloud*.84f+.27f*light);
                c+=RGB(0xbfeeff)*(.92f*Pow(Max(0,wave),6)+.6f*edge+sheen);
                break;
        }
        c+=RGB(0xfff1c6)*(.24f*sheen+.27f*edge);
        c.a=Clamp01((1-rr)*63);
        return c;
    }

    static Color Diamond(Vector2 p)
    {
        float y=(p.y+.025f)/.85f,x=Abs(p.x)/.96f;
        float width=y<.39f?(y+1)/1.39f:1-.67f*(y-.39f);
        if(y>1 || x>width) return Color.clear;
        float k=x/Max(.01f,width);
        Color c;
        if(y>.39f)
        {
            float h=(y-.39f)/.61f;
            c=RGB(x<.49f*(1-h)?0xb7ffff:x<.52f+.05f*h?0x5cddff:0x1382da);
            if(x<.51f*h) c=RGB(0xf4ffff);
            if(Abs(x-.49f*(1-h))<.023f) c=Color.white;
        }
        else
        {
            c=RGB(k<.47f?0x32d9ff:k<.73f?0x0879db:0x1550b4);
            if(p.x<0 && k>.46f) c=RGB(k<.73f?0x08a8ec:0x8effff);
            if(Abs(k-.47f)<.031f) c=RGB(0xafffff);
        }
        if(Abs(y-.39f)<.035f || x>width-.037f || y>.95f) c=RGB(0xe1ffff);
        return c;
    }

    static void Bake(string name)
    {
        int size=name=="Diamond"?112:160;
        string file=Folder+(name=="Diamond"?name:name+" egg")+".asset";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        bool create=texture==null;
        if(create) texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
        texture.name=System.IO.Path.GetFileNameWithoutExtension(file);
        texture.wrapMode=TextureWrapMode.Clamp;
        texture.filterMode=FilterMode.Trilinear;
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++) for(int x=0;x<size;x++)
        {
            var p=new Vector2((x+.5f)*2/size-1,(y+.5f)*2/size-1);
            pixels[y*size+x]=name=="Diamond"?Diamond(p):Shell(p,name);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        if(create) AssetDatabase.CreateAsset(texture,file);
        else EditorUtility.SetDirty(texture);
    }

    public static int Main()
    {
        var names=new[]{"Fire","Ice","Shock","Thunder","Earth","Diamond"};
        foreach(string name in names) Bake(name);
        AssetDatabase.SaveAssets();
        return names.Length;
    }
}
