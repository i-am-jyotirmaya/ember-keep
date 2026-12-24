using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // One mesh beneath the combat markers. The same clock as the battle
    // freezes the drift during a pause, without spawning per-flake objects.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FestivalWeather : Graphic
    {
        Occasion theme;
        float width,time;

        internal void Draw(Occasion mode,float span,float seconds)
        {
            if(enabled && theme==mode && width==span && time==seconds) return;
            theme=mode;
            width=span;
            time=seconds;
            enabled=true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            bool snow=theme==Occasion.Christmas;
            int count=Min(230,RoundToInt(width*(snow?.105f:.035f)));
            for(int i=0;i<count;i++)
            {
                float z=Repeat(.7548777f*i+.17f,1);
                float t=time*(.74f+.53f*z);
                float phase=2*PI*Repeat(.56984f*i,1);
                float y=Repeat(i*191.31f+t*((snow?55:41)+64*z),924)-12;
                float drift=Sin(phase+t*1.4f)*(snow?18:44)+14*Cos(t*.56f);
                float x=Repeat(307.63f*i+t*(snow?23:57)+drift,width+40)-20;
                float alpha=(.50f+.42f*z)*SmoothStep(0,1,(913-y)/130);
                var p=new Vector2(x,-y);
                if(snow)
                {
                    // Soft, near flakes and a finer, colder layer in the distance.
                    float r=1.55f+4.6f*z*z;
                    int first=mesh.currentVertCount;
                    var ice=Inlay.C(0xf3fdff,alpha);
                    var edge=Inlay.C(0xacdaff,0);
                    mesh.AddVert(p,ice,Vector2.zero);
                    for(int k=0;k<8;k++)
                    {
                        float a=k*PI*.25f;
                        var ray=new Vector2(Cos(a),Sin(a))*r;
                        mesh.AddVert(p+ray*.46f,ice,Vector2.zero);
                        mesh.AddVert(p+ray,edge,Vector2.zero);
                        int j=first+1+2*k, next=first+1+2*((k+1)%8);
                        mesh.AddTriangle(first,j,next);
                        mesh.AddTriangle(j,j+1,next);
                        mesh.AddTriangle(next,j+1,next+1);
                    }
                }
                else
                {
                    // A folding petal, alternately showing the blush and pale rim.
                    float tilt=phase+t*1.3f+Sin(t*2.7f);
                    var axis=new Vector2(Cos(tilt),Sin(tilt))*(4+6*z);
                    var fold=Vector2.Perpendicular(axis)*(.19f+.37f*Abs(Cos(phase+3*t)));
                    var root=Inlay.C(i%5==0?0xff9949:0xe94e8c,alpha);
                    var face=Inlay.C(i%5==0?0xffe998:0xff9cc1,alpha);
                    var rim=Inlay.C(0xfff7e2,alpha);
                    int start=mesh.currentVertCount;
                    mesh.AddVert(p-axis,root,Vector2.zero);
                    mesh.AddVert(p-fold,face,Vector2.zero);
                    mesh.AddVert(p+axis*.74f-fold*.7f,face,Vector2.zero);
                    mesh.AddVert(p+axis,rim,Vector2.zero);
                    mesh.AddVert(p+axis*.45f+fold,rim,Vector2.zero);
                    mesh.AddVert(p-axis*.35f+fold*.78f,face,Vector2.zero);
                    for(int k=1;k<5;k++) mesh.AddTriangle(start,start+k,start+k+1);
                }
            }
        }
    }
}
