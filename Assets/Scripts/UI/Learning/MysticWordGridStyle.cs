using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Learning
{
    // Styles only this scene's dynamically populated word grid, without changing its shared prefab.
    public class MysticWordGridStyle : MonoBehaviour
    {
        void OnEnable(){ Apply(); }
        void OnTransformChildrenChanged(){ Apply(); }
        void Apply()
        {
            foreach(Transform child in transform)
            {
                var button=child.GetComponent<Button>();if(button==null)continue;
                var image=child.GetComponent<Image>();if(image!=null){image.sprite=null;image.color=new Color(.20f,.12f,.30f,1);}
                var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.75f,.62f,.90f);colors.pressedColor=new Color(.45f,.8f,.75f);button.colors=colors;
                foreach(var text in child.GetComponentsInChildren<TMP_Text>())text.color=new Color(.98f,.9f,.77f);
            }
        }
    }
}
