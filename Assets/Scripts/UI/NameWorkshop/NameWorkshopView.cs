using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.NameWorkshop
{
    /// <summary>Visual binding only. The controller owns rounds, visibility and scoring.</summary>
    [ExecuteAlways]
    public class NameWorkshopView : MonoBehaviour
    {
        public TMP_InputField input;
        public TMP_Text targetLetter, progress, feedback, phaseTitle, imageMessage, cameraStatus, practiceHint;
        public Image signImage;
        public RawImage cameraPreview;
        public GameObject welcome, imageWell;
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        static readonly CultureInfo Turkish=new CultureInfo("tr-TR");
        public static string SpriteKey(string letter)
        {
            switch((letter??"").Trim().ToUpper(Turkish))
            {case "Ç":return "ch";case "Ğ":return "gh";case "İ":return "ii";case "Ö":return "oe";case "Ş":return "sh";case "Ü":return "ue";case "I":return "i";default:return (letter??"").Trim().ToLowerInvariant();}
        }
        public static Sprite LoadLetterSprite(string letter)=>Resources.Load<Sprite>("LetterSigns/"+SpriteKey(letter));
        void LateUpdate(){Refresh();}
        public void Refresh()
        {
            if(input==null || targetLetter==null || signImage==null)return;
            bool entering=input.gameObject.activeSelf;
            if(welcome!=null && welcome.activeSelf!=entering)welcome.SetActive(entering);
            if(imageWell!=null && imageWell.activeSelf==entering)imageWell.SetActive(!entering);
            bool memory=!entering && progress!=null && progress.text.StartsWith("EZBER");
            bool complete=!entering && progress!=null && progress.text=="TAMAMLANDI";
            if(phaseTitle!=null)phaseTitle.text=entering?"İsmini işaretlerle anlat":complete?"Atölyeyi tamamladın":memory?"Şimdi hatırlama zamanı":"Görseli incele ve uygula";
            bool missing=false;
            // Never reactivate the image GameObject: it is deliberately hidden in memory rounds.
            if(!entering && signImage.gameObject.activeSelf && !memory && !complete)
            {
                string key=SpriteKey(targetLetter.text);
                if(!sprites.TryGetValue(key,out Sprite sprite)){sprite=LoadLetterSprite(targetLetter.text);sprites[key]=sprite;}
                signImage.sprite=sprite;signImage.enabled=sprite!=null;signImage.preserveAspect=true;signImage.color=Color.white;missing=sprite==null;
            }
            if(imageMessage!=null){imageMessage.enabled=!entering&&(memory||complete||missing);imageMessage.text=complete?"İsmini iki turda da tamamladın.\nYeni bir isimle tekrar çalışabilirsin.":memory?"Bu turda görsel gizli.\nHarf işaretini hafızandan uygula.":"Bu harfin görseli bulunamadı.";}
            if(practiceHint!=null){practiceHint.enabled=feedback==null||string.IsNullOrWhiteSpace(feedback.text);practiceHint.text=entering?"Önce ismini yaz ve Başla'ya bas.\nKamera görüntünü burada görebilirsin.":"Ellerini kamera çerçevesinde tut.\nHazır olduğunda Pratik yap'a bas.";}
            if(cameraStatus!=null){var cam=cameraPreview!=null?cameraPreview.texture as WebCamTexture:null;cameraStatus.text=cam!=null&&cam.isPlaying&&cam.width>16?"Kamera açık":"Kamera bekleniyor";}
        }
    }
}
