using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Common
{
    /// <summary>Resolution independent decorative UI symbols. No game state.</summary>
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public class MysticEmblem : MaskableGraphic
    {
        public enum Symbol { Book, Rune, Swords, Heal }
        public Symbol symbol;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for(int i=0;i<64;i++){float a=i*Mathf.PI/32,b=(i+1)*Mathf.PI/32;Line(vh,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.46f,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*.46f,.008f);}
            if(symbol==Symbol.Book)
            {
                Line(vh,new Vector2(0,-.23f),new Vector2(0,.22f),.018f);
                foreach(float s in new[]{-1f,1f})
                {Line(vh,new Vector2(0,.22f),new Vector2(s*.28f,.28f),.016f);Line(vh,new Vector2(s*.28f,.28f),new Vector2(s*.28f,-.16f),.016f);Line(vh,new Vector2(s*.28f,-.16f),new Vector2(0,-.23f),.016f);
                for(int k=0;k<3;k++)Line(vh,new Vector2(s*.07f,.12f-k*.09f),new Vector2(s*.21f,.15f-k*.09f),.01f);}
            }
            else if(symbol==Symbol.Rune)
            {Line(vh,new Vector2(0,.32f),new Vector2(.22f,0),.02f);Line(vh,new Vector2(.22f,0),new Vector2(0,-.32f),.02f);Line(vh,new Vector2(0,-.32f),new Vector2(-.22f,0),.02f);Line(vh,new Vector2(-.22f,0),new Vector2(0,.32f),.02f);Line(vh,new Vector2(0,.20f),new Vector2(0,-.20f),.014f);}
            else if(symbol==Symbol.Heal)
            {Line(vh,new Vector2(0,-.27f),new Vector2(0,.27f),.065f);Line(vh,new Vector2(-.27f,0),new Vector2(.27f,0),.065f);}
            else
            {foreach(float s in new[]{-1f,1f}){Line(vh,new Vector2(s*-.25f,-.27f),new Vector2(s*.27f,.28f),.025f);Line(vh,new Vector2(s*-.25f,-.11f),new Vector2(s*-.08f,-.27f),.035f);Line(vh,new Vector2(s*.27f,.28f),new Vector2(s*.12f,.23f),.02f);Line(vh,new Vector2(s*.27f,.28f),new Vector2(s*.23f,.13f),.02f);}}
        }
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width)
        {var r=rectTransform.rect;float scale=Mathf.Min(r.width,r.height);a=a*scale+r.center;b=b*scale+r.center;var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*scale*.5f;int i=vh.currentVertCount;vh.AddVert(a-n,color,Vector2.zero);vh.AddVert(a+n,color,Vector2.zero);vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
    }
}
