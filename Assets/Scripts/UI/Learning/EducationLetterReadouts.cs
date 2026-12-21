using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Learning
{
    // Presentation only: all displayed progress comes from existing scene UI.
    [ExecuteAlways]
    public class EducationLetterReadouts : MonoBehaviour
    {
        public TMP_Text progress, badge, cameraStatus;
        public RawImage preview;
        public RectTransform progressFill;
        public TMP_Text feedback, hint;
        void LateUpdate()
        {
            if(progress!=null && badge!=null)
            {
                badge.text="Harf "+progress.text;
                var parts=progress.text.Split('/');
                if(parts.Length==2 && int.TryParse(parts[0].Trim(),out int n) && int.TryParse(parts[1].Trim(),out int total) && total>0 && progressFill!=null)
                    progressFill.anchorMax=new Vector2(Mathf.Clamp01((float)n/total),1);
            }
            if(cameraStatus!=null)
            {
                var cam=preview!=null?preview.texture as WebCamTexture:null;
                cameraStatus.text=cam!=null && cam.isPlaying && cam.width>16?"Kamera açık":"Kamera bekleniyor";
            }
            if(hint!=null)hint.enabled=feedback==null || string.IsNullOrWhiteSpace(feedback.text);
        }
    }
}

