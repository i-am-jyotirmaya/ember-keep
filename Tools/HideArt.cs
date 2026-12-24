// unity command script run --file Tools/HideArt.cs --entry HideArt.Main
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

public static class HideArt
{
    const int Size=384, Rows=10;
    const string Folder="Assets/Emberkeep/Materials/";
    static float Seed(int x,int y) => Repeat(Sin((x+Rows)%Rows*78.23f+(y+Rows)%Rows*21.74f)*1734.72f,1);

    static float Height(float x,float y,out float vein)
    {
        float u=x*PI*2, v=y*PI*2;
        float s=x*Rows+.16f*Sin(u-2*v)+.071f*Sin(3*v+2*u);
        float t=y*Rows+.143f*Cos(u*3-v)+.061f*Cos(v*5+u*3);
        // Thin veins in the softer membranes, following the finger bones.
        float shaft=Sin(PI*(s+.24f*t+.04f*Sin(4*v)));
        float fork=Sin(PI*(t*2+.28f*s+.44f*Abs(shaft)));
        vein=.59f-.41f*Exp(-shaft*shaft*23)-.21f*Exp(-fork*fork*12)+.083f*shaft;
        float h=0;
        // Rounded, overlapping teardrops with a raised lip and a shadow
        // underneath. Jitter neighbouring plates on a repeating lattice.
        for(int row=FloorToInt(t)-1;row<=FloorToInt(t)+1;row++)
        {
            float center=s-.5f*(row&1);
            for(int col=FloorToInt(center);col<=FloorToInt(center)+1;col++)
            {
                float seed=Seed(col,row);
                float a=(center-col+.105f*(seed-.5f))*1.78f;
                float b=(t-row+.094f*(Seed(row+1,col+2)-.5f))*1.21f;
                float r=Sqrt(a*a*(1-.33f*b)+b*b);
                float lip=Exp(-Pow((r-.85f)*12,2));
                float plate=(.84f-.39f*r+.23f*lip-.153f*b+.17f*(seed-.5f))*
                    SmoothStep(1,0,InverseLerp(.9f,1.08f,r));
                h=Lerp(h,plate,SmoothStep(1,0,InverseLerp(.91f,1.09f,r)));
            }
        }
        return h;
    }

    public static int Main()
    {
        const string path=Folder+"Drake hide.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool create=tex==null;
        if(create) tex=new Texture2D(Size,Size,TextureFormat.RGBA32,true,true);
        tex.name="Drake hide";
        tex.wrapMode=TextureWrapMode.Repeat;
        tex.filterMode=FilterMode.Trilinear;
        var field=new float[Size*Size];
        var pixels=new Color32[field.Length];
        int At(int x,int y) => (x+Size)%Size+Size*((y+Size)%Size);
        for(int y=0;y<Size;y++)
            for(int x=0;x<Size;x++)
            {
                int k=At(x,y);
                field[k]=Height(x/(float)Size,y/(float)Size,out float vein);
                pixels[k]=new Color(0,0,field[k],vein);
            }
        byte Slope(float a,float b) => (byte)Clamp(128+490*(a-b),0,255);
        for(int y=0;y<Size;y++)
            for(int x=0;x<Size;x++)
            {
                int k=At(x,y);
                pixels[k].r=Slope(field[At(x-1,y)],field[At(x+1,y)]);
                pixels[k].g=Slope(field[At(x,y-1)],field[At(x,y+1)]);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        if(create) AssetDatabase.CreateAsset(tex,path);
        EditorUtility.SetDirty(tex);
        int count=0;
        foreach(var drake in new[]{"Cinder","Glacia","Vesper"})
            foreach(var suffix in new[]{""," wings"})
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+drake+suffix+".mat");
                m.SetTexture("_Scutes",tex);
                EditorUtility.SetDirty(m);
                count++;
            }
        AssetDatabase.SaveAssets();
        return count;
    }
}
