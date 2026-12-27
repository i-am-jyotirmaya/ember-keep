using UnityEngine;
using UnityEngine.UI;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // Match the 24-pixel corner of the 548 x 118 balance plate. Avoid
    // painting under its translucent face when large balances stretch it.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SupplyCap : Graphic
    {
        float bevel;

        internal void MatchPlate(float width)
        {
            bevel=width*24/548;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            float h=r.height/2,corner=r.height*24/118;
            float Left(float y) => r.xMin-1-bevel*Mathf.InverseLerp(h-corner,h,Mathf.Abs(y));
            void Band(float bottom,float top,float lowerCut,float upperCut,int lower,int upper)
            {
                int i=mesh.currentVertCount;
                mesh.AddVert(new Vector2(Left(bottom),bottom),C(lower),Vector2.zero);
                mesh.AddVert(new Vector2(Left(top),top),C(upper),Vector2.zero);
                mesh.AddVert(new Vector2(r.xMax-upperCut,top),C(upper),Vector2.zero);
                mesh.AddVert(new Vector2(r.xMax-lowerCut,bottom),C(lower),Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }

            float flat=h-corner;
            Band(-h,-flat,24,0,Ink,Ink);
            Band(-flat,flat,0,0,Ink,Ink);
            Band(flat,h,0,24,Ink,Ink);

            // A deeper lower bevel and a crisp reflection across the upper half.
            Band(-h+3,-h+8,25,18,0x064c38,0x087141);
            Band(-h+8,-flat,18,3,0x078543,0x089743);
            Band(-flat,0,3,3,0x089743,0x0cad44);
            Band(0,flat,3,3,0x34c85d,0x53d96b);
            Band(flat,h-6,3,20,0x53d96b,0x91f58c);
            Band(h-6,h-3,20,25,0xbbffc0,0xe0ffdd);
        }
    }
}
