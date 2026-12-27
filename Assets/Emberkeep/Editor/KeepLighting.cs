using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep.Editor
{
    // Offline bake for the moving, vertex-painted stage. Coordinates are in
    // mesh space, so the bake follows the battlement on different aspect ratios.
    public static class KeepLighting
    {
        const string Folder="Assets/Emberkeep/Resources/Emberkeep/";
        const int Width=2048, Height=128;

        // Native mesh LODs share one vertex buffer, including the pose data
        // for the hens. Regenerate only after replacing the source meshes.
        [MenuItem("Emberkeep/Bake battlement mesh LODs")]
        public static void BakeLods()
        {
            foreach(var name in new[]{"White hen","Timber Deck"})
            {
                var path="Assets/Emberkeep/Meshes/Battlement/"+name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh.lodCount>1) continue;
                Undo.RegisterCompleteObjectUndo(mesh,"Bake battlement LODs");
                MeshLodUtility.GenerateMeshLods(mesh,name=="White hen"?3:2);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
        }

        [MenuItem("Emberkeep/Bake battlement lighting and relief")]
        public static void Bake()
        {
            var lookout=Object.FindAnyObjectByType<Lookout>();
            if(!lookout) throw new System.InvalidOperationException("Open SampleScene to bake the battlement.");
            var stage=lookout.rail.parent.Find("Battlement");
            var packed=new Color32[Width*Height];
            BakeSurface(stage.Find("Sky wall").GetComponent<MeshFilter>().sharedMesh,packed,true);
            BakeSurface(stage.Find("Timber Deck").GetComponent<MeshFilter>().sharedMesh,packed,false);
            Write("KeepShadows",Width,Height,packed,false);
            Relief();
            Probes();
            Grade();
        }

        static void Write(string name,int width,int height,Color32[] pixels,bool tile)
        {
            string path=(name=="KeepGrade"?"Assets/Emberkeep/Materials/":Folder)+name+".png";
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path,texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;
            importer.sRGBTexture=false;
            importer.alphaIsTransparency=false;
            importer.mipmapEnabled=tile;
            importer.wrapMode=tile?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=tile?FilterMode.Trilinear:FilterMode.Bilinear;
            importer.anisoLevel=tile?2:1;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        // Project visible triangles onto the front of the wall and the top
        // of the deck. Integrate the horizon over a soft, upper-left key and
        // a wider ambient hemisphere. B/A hold non-repeating weathering decals.
        static void BakeSurface(Mesh mesh,Color32[] packed,bool wall)
        {
            var depth=new float[packed.Length];
            var verts=mesh.vertices;
            var ids=mesh.triangles;
            float span=wall?1.75f:4.5f;
            for(int i=0;i<verts.Length;i++)
            {
                var v=verts[i];
                verts[i]=new Vector3((v.x/34+.5f)*Width,(wall?v.y+3.8f:v.z-8)*Height/span,
                    wall?13-v.z:4.2f+v.y);
            }
            int originalCount=mesh.lodCount>1?(int)mesh.GetLod(0,0).indexCount:ids.Length;
            for(int i=0;i<originalCount;i+=3)
            {
                var a=verts[ids[i]];
                var b=verts[ids[i+1]];
                var c=verts[ids[i+2]];
                float det=(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
                if(Abs(det)<.0001f) continue;
                int x0=Max(0,FloorToInt(Min(a.x,Min(b.x,c.x))));
                int x1=Min(Width-1,CeilToInt(Max(a.x,Max(b.x,c.x))));
                int y0=Max(0,FloorToInt(Min(a.y,Min(b.y,c.y))));
                int y1=Min(Height-1,CeilToInt(Max(a.y,Max(b.y,c.y))));
                for(int y=y0;y<=y1;y++)
                for(int x=x0;x<=x1;x++)
                {
                    float u=((x+.5f-a.x)*(c.y-a.y)-(y+.5f-a.y)*(c.x-a.x))/det;
                    float v=((y+.5f-a.y)*(b.x-a.x)-(x+.5f-a.x)*(b.y-a.y))/det;
                    if(u<0 || v<0 || u+v>1) continue;
                    int p=y*Width+x;
                    depth[p]=Max(depth[p],a.z+u*(b.z-a.z)+v*(c.z-a.z));
                }
            }

            var directions=new Vector2Int[12,8];
            for(int i=0;i<12;i++)
            for(int j=0;j<8;j++)
            {
                float angle=(wall?2.16f:3.88f)+(i-1)*PI/6;
                float dist=.024f*Pow(1.58f,j);
                directions[i,j]=new Vector2Int(RoundToInt(Cos(angle)*dist*Width/34),RoundToInt(Sin(angle)*dist*Height/span));
            }
            for(int y=0;y<Height;y++)
            for(int x=0;x<Width;x++)
            {
                int p=y*Width+x;
                float key=0,ambient=0;
                if(depth[p]>0)
                for(int i=0;i<12;i++)
                {
                    float obstruction=0;
                    for(int j=0;j<8;j++)
                    {
                        var d=directions[i,j];
                        if(x+d.x<0 || x+d.x>=Width || y+d.y<0 || y+d.y>=Height) continue;
                        float rise=depth[p+d.x+Width*d.y]-depth[p]-.012f;
                        obstruction=Max(obstruction,rise*36/(1+d.magnitude));
                    }
                    ambient+=Clamp01(obstruction)/12;
                    if(i<3) key+=Clamp01((obstruction-.17f)*1.8f)/3;
                }
                float u=x*34f/Width-17,v=(y+.5f)*span/Height;
                float broken=PerlinNoise(7.1f*u+130,4*v);
                float stain=PerlinNoise(1.3f*u+49,wall?v*.65f:v*3);
                float dirt=wall?Clamp01(1.13f-v*1.87f)*(.6f*broken+stain):
                    Clamp01(1.15f-Abs(Abs(v-1.94f+.025f*broken)-.235f)*11)*(.75f*broken+.56f*stain);
                Color c=packed[p];
                if(wall) { c.r=1-.31f*key-.37f*ambient; c.b=dirt; }
                else { c.g=1-.35f*key-.45f*ambient; c.a=dirt; }
                packed[p]=c;
            }
        }

        // Two tileable horizontal trims. RG = signed normal slopes, B =
        // height, A = chips or splits. Bake the octaves once, never per frame.
        static void Relief()
        {
            const int w=512,h=256;
            var pixels=new Color32[w*h*2];
            for(int strip=0;strip<2;strip++)
            {
                var field=new float[w*h];
                var mask=new float[w*h];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float u=(float)x/w,v=(float)y/h;
                    float Noise(float sx,float sy)
                    {
                        float a=51+u*sx,b=83+v*sy;
                        return Lerp(Lerp(PerlinNoise(a,b),PerlinNoise(a-sx,b),u),
                            Lerp(PerlinNoise(a,b-sy),PerlinNoise(a-sx,b-sy),u),v)-.5f;
                    }
                    float grit=Noise(182,99),grain=Noise(63,30);
                    int p=y*w+x;
                    if(strip==0)
                    {
                        float seam=Abs(Noise(6,3)+.08f*grain+.034f*grit);
                        float crack=Clamp01(1-seam*69)*Clamp01(Noise(11,6)*5+.28f);
                        mask[p]=Clamp01(crack+Max(0,-grit-.22f)*3);
                        field[p]=.55f+.29f*Noise(18,10)+.34f*grain+.42f*grit-.4f*mask[p];
                    }
                    else
                    {
                        float fiber=Noise(164,5);
                        mask[p]=Clamp01((-fiber-.21f)*6)*Clamp01(.67f+Noise(21,8)*4);
                        field[p]=.55f+.42f*fiber+.23f*grit+.17f*Noise(37,3)-.45f*mask[p];
                    }
                }
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float At(int i,int j)=>field[((j+h)%h)*w+(i+w)%w];
                    int p=y*w+x;
                    pixels[strip*w*h+p]=new Color(.5f+At(x-1,y)-At(x+1,y),
                        .5f+At(x,y-1)-At(x,y+1),field[p],mask[p]);
                }
            }
            Write("KeepRelief",w,h*2,pixels,true);
        }

        // A 32-cube display LUT for the high tier. Lift cool shadow detail
        // and warm the upper midtones without tinting black or clipping white.
        static void Grade()
        {
            const int n=32;
            var pixels=new Color32[n*n*n];
            for(int b=0;b<n;b++)
            for(int g=0;g<n;g++)
            for(int r=0;r<n;r++)
            {
                Color c=new Color(r,g,b)/(n-1);
                float l=c.grayscale;
                float lift=l*(1-l);
                c.r+=lift*Lerp(-.08f,.18f,l);
                c.g+=lift*.044f;
                c.b+=lift*Lerp(.21f,-.14f,l);
                c.a=1;
                pixels[r+b*n+g*n*n]=c;
            }
            Write("KeepGrade",n*n,n,pixels,false);
        }

        // One strip per sky, including practice and title. The first 32 rows
        // hold a filtered reflection. The next three store a 5x3 grid of
        // diffuse light probes convolved with a broad Gaussian footprint.
        static void Probes()
        {
            const int w=64,h=32,rows=36;
            var pixels=new Color32[w*rows*12];
            var sources=new[]{"Valley","Frost","Dusk","IslandSkies1","IslandSkies2","IslandSkies3"};
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            for(int i=0;i<sources.Length;i++)
            {
                tex.LoadImage(File.ReadAllBytes(Folder+sources[i]+".png"));
                int count=i<3?1:3;
                for(int panel=0;panel<count;panel++)
                {
                    int start=(i<3?i:3+3*(i-3)+panel)*w*rows;
                    for(int y=0;y<h;y++)
                    for(int x=0;x<w;x++)
                    {
                        Color sum=Color.clear;
                        for(int a=0;a<4;a++)
                        for(int b=0;b<4;b++)
                            sum+=tex.GetPixelBilinear((x+.125f+.25f*a)/w,(count-1-panel+(y+.125f+.25f*b)/h)/count).linear;
                        pixels[start+y*w+x]=(sum/16).gamma;
                    }
                    for(int py=0;py<3;py++)
                    for(int px=0;px<5;px++)
                    {
                        float weights=0;
                        Color sum=Color.clear;
                        for(int y=0;y<h;y++)
                        for(int x=0;x<w;x++)
                        {
                            float dx=x-15.75f*px,dy=y-15.5f*py;
                            float weight=Exp(-.0045f*(dx*dx+dy*dy));
                            sum+=((Color)pixels[start+y*w+x]).linear*weight;
                            weights+=weight;
                        }
                        pixels[start+(h+py)*w+px]=(sum/weights).gamma;
                    }
                }
            }
            Object.DestroyImmediate(tex);
            Write("KeepProbes",w,rows*12,pixels,false);
        }
    }
}
