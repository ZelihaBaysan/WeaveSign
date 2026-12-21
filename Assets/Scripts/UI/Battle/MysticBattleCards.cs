using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WeaveSign.UI.Common;
using WeaveSign.UI.Learning;
namespace WeaveSign.UI.Battle
{
    // Adapts spawned UI only; leaves CardView and card selection callbacks intact.
    public class MysticBattleCards : MonoBehaviour
    {
        public TMP_FontAsset font;
        public Material textMaterial;
        readonly HashSet<Transform> styled = new HashSet<Transform>();
        void LateUpdate()
        {
            styled.RemoveWhere(t=>t==null);
            foreach(Transform card in transform)
            {
                if(card.GetComponentInChildren<Button>(true)==null || !styled.Add(card))continue;
                Style(card);
            }
        }
        static void Place(Transform t,float x,float y,float w,float h)
        {if(t==null)return;var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
        void Text(TMP_Text t,float size){t.font=font;t.fontSharedMaterial=textMaterial;t.color=new Color(.98f,.9f,.77f);t.enableVertexGradient=false;t.enableAutoSizing=true;t.fontSizeMin=size*.72f;t.fontSizeMax=t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;}
        void Style(Transform card)
        {
            var type=card.Find("TypeText")?.GetComponent<TMP_Text>();bool attack=type!=null && type.text.Contains("SALDIRI");
            var accent=attack?new Color(.93f,.49f,.57f):new Color(.35f,.87f,.75f);
            var root=card.GetComponent<Image>();if(root!=null){root.color=Color.clear;root.raycastTarget=true;}
            var go=new GameObject("MysticCardSurface",typeof(RectTransform),typeof(CanvasRenderer),typeof(MysticPanel));go.layer=5;go.transform.SetParent(card,false);Place(go.transform,0,0,260,360);go.transform.SetAsFirstSibling();
            var panel=go.GetComponent<MysticPanel>();panel.topColor=attack?new Color(.24f,.09f,.18f):new Color(.06f,.22f,.23f);panel.bottomColor=new Color(.055f,.035f,.10f);panel.borderColor=accent;panel.raycastTarget=false;panel.corner=17;
            var layout=card.GetComponent<LayoutElement>()??card.gameObject.AddComponent<LayoutElement>();layout.preferredWidth=260;layout.preferredHeight=360;layout.flexibleWidth=0;layout.flexibleHeight=0;
            foreach(var t in card.GetComponentsInChildren<TMP_Text>(true))Text(t,23);
            Place(card.Find("CardTitleText"),0,133,230,43);
            Place(card.Find("TypeText"),0,94,220,30);if(type!=null){type.fontSizeMax=17;type.color=accent;}
            Place(card.Find("PowerText"),0,-55,230,36);
            Place(card.Find("DifficultyText"),0,-91,220,27);
            var icon=new GameObject("MysticCardEmblem",typeof(RectTransform),typeof(CanvasRenderer),typeof(MysticEmblem));icon.layer=5;icon.transform.SetParent(card,false);Place(icon.transform,0,21,102,102);var glyph=icon.GetComponent<MysticEmblem>();glyph.symbol=attack?MysticEmblem.Symbol.Swords:MysticEmblem.Symbol.Heal;glyph.color=accent;glyph.raycastTarget=false;
            var button=card.Find("SelectButton");if(button!=null)
            {
                Place(button,0,-137,208,48);var bi=button.GetComponent<Image>();if(bi!=null){bi.sprite=null;bi.color=attack?new Color(.35f,.14f,.24f):new Color(.07f,.34f,.31f);}
                var outline=button.GetComponent<Outline>()??button.gameObject.AddComponent<Outline>();outline.effectColor=accent;outline.effectDistance=new Vector2(1,-1);
                foreach(var text in button.GetComponentsInChildren<TMP_Text>(true))Text(text,22);
            }
        }
    }
}

