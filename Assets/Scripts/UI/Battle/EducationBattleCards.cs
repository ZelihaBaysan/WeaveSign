using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Battle
{
    // Presentation of spawned cards only; no gameplay or selection changes.
    public class EducationBattleCards : MonoBehaviour
    {
        public TMP_FontAsset font;
        public Material textMaterial;
        readonly HashSet<Transform> styled=new HashSet<Transform>();
        void LateUpdate()
        {
            styled.RemoveWhere(t=>t==null);
            foreach(Transform card in transform)
            {
                if(card.GetComponentInChildren<Button>(true)==null||!styled.Add(card))continue;
                var face=card.GetComponent<Image>();
                if(face!=null){face.sprite=null;face.color=new Color(.96f,.95f,1);}
                foreach(var t in card.GetComponentsInChildren<TMP_Text>(true))
                {t.font=font;t.fontSharedMaterial=textMaterial;t.color=new Color(.12f,.10f,.31f);t.enableVertexGradient=false;}
                foreach(var b in card.GetComponentsInChildren<Button>(true))
                {
                    var img=b.GetComponent<Image>();if(img!=null){img.sprite=null;img.color=new Color(.41f,.27f,1);}
                    foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))t.color=Color.white;
                }
            }
        }
    }
}
