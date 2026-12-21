using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Learning
{
    public class EducationWordGrid : MonoBehaviour
    {
        public TMP_FontAsset font;public Material material;
        readonly HashSet<Transform> styled=new HashSet<Transform>();
        void LateUpdate()
        {
            styled.RemoveWhere(t=>t==null);
            foreach(Transform child in transform)
            {
                var button=child.GetComponent<Button>();if(button==null||!styled.Add(child))continue;
                var old=child.GetComponent<Image>();if(old!=null){old.sprite=null;old.color=Color.clear;}
                var g=new GameObject("EducationTile",typeof(RectTransform),typeof(CanvasRenderer),typeof(EducationSurface));g.transform.SetParent(child,false);g.layer=5;g.transform.SetAsFirstSibling();var r=(RectTransform)g.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
                var s=g.GetComponent<EducationSurface>();s.radius=15;s.color=s.lowerColor=new Color(.93f,.91f,1);s.raycastTarget=false;
                button.targetGraphic=s;var c=button.colors;c.normalColor=Color.white;c.highlightedColor=new Color(.82f,.78f,1);c.pressedColor=new Color(.6f,.84f,.82f);button.colors=c;
                foreach(var t in child.GetComponentsInChildren<TMP_Text>()){t.font=font;t.fontSharedMaterial=material;t.color=new Color(.14f,.1f,.33f);t.fontSize=24;t.enableAutoSizing=true;t.fontSizeMax=24;t.fontSizeMin=18;}
            }
        }
    }
}
