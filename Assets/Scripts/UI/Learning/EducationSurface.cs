using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Learning
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public class EducationSurface : MaskableGraphic
    {
        public float radius=32;
        public Color lowerColor=Color.white;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Rect r=rectTransform.rect;float k=Mathf.Min(radius,Mathf.Min(r.width,r.height)/2);
            vh.AddVert(r.center,Color.Lerp(lowerColor,color,.5f),Vector2.zero);
            for(int corner=0;corner<4;corner++)
            {
                var center=new Vector2(corner==0||corner==3?r.xMax-k:r.xMin+k,corner<2?r.yMax-k:r.yMin+k);
                for(int j=0;j<=12;j++){float a=(corner*90+j*7.5f)*Mathf.Deg2Rad;Vector2 p=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*k;vh.AddVert(p,Color.Lerp(lowerColor,color,Mathf.InverseLerp(r.yMin,r.yMax,p.y)),Vector2.zero);}
            }
            int count=vh.currentVertCount-1;for(int i=1;i<=count;i++)vh.AddTriangle(0,i,i==count?1:i+1);
        }
    }
}
