using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Learning
{
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public class EducationBackdrop : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();Rect r=rectTransform.rect;
            Quad(v,new Vector2(r.xMin,r.yMin),new Vector2(r.xMin,r.yMax),new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin),new Color(.065f,.065f,.18f));
            Circle(v,new Vector2(r.xMax-120,r.yMax-30),370,new Color(.19f,.14f,.40f,.65f));
            Circle(v,new Vector2(r.xMin+100,r.yMin-90),420,new Color(.06f,.23f,.29f,.45f));
            for(float x=r.xMin+30;x<r.xMax;x+=44)for(float y=r.yMin+30;y<r.yMax;y+=44)Circle(v,new Vector2(x,y),1.8f,new Color(.61f,.57f,.92f,.12f),6);
        }
        static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color col){int i=v.currentVertCount;v.AddVert(a,col,Vector2.zero);v.AddVert(b,col,Vector2.zero);v.AddVert(c,col,Vector2.zero);v.AddVert(d,col,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
        static void Circle(VertexHelper v,Vector2 p,float radius,Color col,int count=64){int start=v.currentVertCount;v.AddVert(p,col,Vector2.zero);for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;v.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,col,Vector2.zero);}for(int i=0;i<count;i++)v.AddTriangle(start,start+1+i,start+1+(i+1)%count);}
    }
}
