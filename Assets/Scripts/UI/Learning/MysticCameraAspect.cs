using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Learning
{
    [ExecuteAlways]
    [RequireComponent(typeof(RawImage))]
    public class MysticCameraAspect : MonoBehaviour
    {
        public Vector2 availableSize = new Vector2(624,394);
        RawImage preview;
        void OnEnable(){preview=GetComponent<RawImage>();}
        void LateUpdate()
        {
            if(preview==null)return; preview.color=preview.texture==null?Color.clear:Color.white; if(preview.texture==null || preview.texture.width<=16)return;
            float ratio=(float)preview.texture.width/preview.texture.height;
            float width=Mathf.Min(availableSize.x,availableSize.y*ratio);
            preview.rectTransform.sizeDelta=new Vector2(width,width/ratio);
        }
    }
}

