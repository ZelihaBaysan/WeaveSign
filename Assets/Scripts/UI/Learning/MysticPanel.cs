using UnityEngine;
using UnityEngine.UI;

namespace WeaveSign.UI.Learning
{
    // Geometry-based ornament: stays sharp at every Canvas scale.
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasRenderer))]
    [AddComponentMenu("WeaveSign/UI/Mystic Panel")]
    public class MysticPanel : MaskableGraphic
    {
        public Color topColor = new Color(.17f,.10f,.25f,.96f);
        public Color bottomColor = new Color(.055f,.045f,.105f,.97f);
        public Color borderColor = new Color(.70f,.50f,.78f,1);
        public float corner = 22f;
        public bool ornaments = true;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2[] outer = Points(r,0);
            Vector2[] inner = Points(r,1.6f);
            for (int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                Quad(vh,outer[i],outer[j],inner[j],inner[i],borderColor);
                Triangle(vh,r.center,inner[i],inner[j],r);
            }
            if (!ornaments) return;
            var gold = new Color(.88f,.70f,.47f,.9f);
            foreach(float x in new[]{r.xMin+25,r.xMax-25})
            foreach(float y in new[]{r.yMin+25,r.yMax-25})
            {
                var p = new Vector2(x,y);
                Quad(vh,p+Vector2.up*8,p+Vector2.right*3,p-Vector2.up*8,p-Vector2.right*3,gold);
            }
            foreach(float y in new[]{r.yMin,r.yMax})
            {
                var p = new Vector2(r.center.x,y);
                Quad(vh,p+Vector2.up*9,p+Vector2.right*6,p-Vector2.up*9,p-Vector2.right*6,gold);
            }
        }
        Vector2[] Points(Rect r,float inset)
        {
            float l=r.xMin+inset, b=r.yMin+inset, t=r.yMax-inset, q=r.xMax-inset;
            float c=Mathf.Min(corner,Mathf.Min(r.width,r.height)*.22f);
            return new[]{new Vector2(l+c,b),new Vector2(q-c,b),new Vector2(q,b+c),new Vector2(q,t-c),new Vector2(q-c,t),new Vector2(l+c,t),new Vector2(l,t-c),new Vector2(l,b+c)};
        }
        Color Shade(Vector2 p,Rect r) => Color.Lerp(bottomColor,topColor,Mathf.InverseLerp(r.yMin,r.yMax,p.y));
        void Triangle(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Rect r)
        { int n=v.currentVertCount; v.AddVert(a,Shade(a,r),Vector2.zero); v.AddVert(b,Shade(b,r),Vector2.zero); v.AddVert(c,Shade(c,r),Vector2.zero); v.AddTriangle(n,n+1,n+2); }
        void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color col)
        { int n=v.currentVertCount; v.AddVert(a,col,Vector2.zero);v.AddVert(b,col,Vector2.zero);v.AddVert(c,col,Vector2.zero);v.AddVert(d,col,Vector2.zero);v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3); }
    }
}


