using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using WeaveSign.UI.Learning;
namespace WeaveSign.UI.Battle
{
    // A presentation-only lobby. Underlying card input is gated until both confirm.
    public class DuelCharacterSelection : MonoBehaviour
    {
        public PixelDuelStage stage;
        public TMP_FontAsset font;
        public Material textMaterial;
        public CanvasGroup cardGroup;
        readonly bool[] female={true,false},ready={false,false};
        readonly PixelDuelStage[] previews=new PixelDuelStage[2];
        readonly Button[,] choices=new Button[2,2];
        readonly TMP_Text[] readyLabels=new TMP_Text[2];
        GameObject screen;
        bool launched;
        readonly Color ink=new Color(.12f,.10f,.31f),purple=new Color(.41f,.27f,1),teal=new Color(.04f,.51f,.46f);
        RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var g=new GameObject(name,typeof(RectTransform));g.layer=5;var r=g.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
        }
        TMP_Text Text(string name,string value,Transform parent,float x,float y,float w,float h,float size,Color color)
        {
            var r=Rect(name,parent,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSharedMaterial=textMaterial;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;
        }
        EducationSurface Face(RectTransform r,Color color,bool hit=false)
        {var s=r.gameObject.AddComponent<EducationSurface>();s.color=s.lowerColor=color;s.radius=25;s.raycastTarget=hit;return s;}
        Button MakeButton(string name,string title,Transform parent,float x,float y,float w,Color color,UnityEngine.Events.UnityAction action)
        {
            var r=Rect(name,parent,x,y,w,68);var face=Face(r,color,true);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=face;b.onClick.AddListener(action);
            Text("Label",title,r,0,0,w-12,60,27,Color.white);return b;
        }
        void Start()
        {
            if(!stage)return;
            if(!cardGroup){var cards=stage.battle.cardAreaController.gameObject;cardGroup=cards.GetComponent<CanvasGroup>();if(!cardGroup)cardGroup=cards.AddComponent<CanvasGroup>();}
            cardGroup.alpha=0;cardGroup.interactable=false;cardGroup.blocksRaycasts=false;
            var root=Rect("CharacterSelection",transform,0,0,1920,1080);screen=root.gameObject;
            var shield=root.gameObject.AddComponent<Image>();shield.color=new Color(.055f,.05f,.15f,.97f);shield.raycastTarget=true;
            Text("Title","Karakterini seç",root,0,407,1500,90,62,Color.white);
            Text("Subtitle","İkiniz de hazır olduğunuzda düello başlar.",root,0,330,1500,55,28,new Color(.75f,.78f,.90f));
            for(int i=0;i<2;i++)
            {
                int player=i;Color accent=i==0?teal:purple;
                var panel=Rect("Player"+(i+1),root,i==0?-375:375,-20,660,610);Face(panel,new Color(.97f,.96f,1));
                Text("Heading","OYUNCU "+(i+1),panel,0,251,600,50,31,accent);
                var pr=Rect("Preview",panel,0,67,300,300);var preview=pr.gameObject.AddComponent<PixelDuelStage>();preview.raycastTarget=false;preview.previewPlayer=i+1;previews[i]=preview;
                choices[i,0]=MakeButton("Girl","Kız",panel,-145,-122,270,accent,()=>Choose(player,true));
                choices[i,1]=MakeButton("Boy","Erkek",panel,145,-122,270,accent,()=>Choose(player,false));
                var confirm=MakeButton("Ready","Hazırım",panel,0,-224,560,accent,()=>Confirm(player));readyLabels[i]=confirm.GetComponentInChildren<TMP_Text>();
            }
            Text("Footer","Aynı karakteri seçebilirsiniz. Can ve saldırı gücü eşittir.",root,0,-405,1600,60,26,new Color(.75f,.78f,.90f));
            MakeButton("Back","Ana menü",root,0,-481,280,new Color(.23f,.22f,.37f),()=>stage.battle.GoToMainMenu());
            Refresh();EventSystem.current?.SetSelectedGameObject(choices[0,0].gameObject);
        }
        void Choose(int player,bool girl){female[player]=girl;ready[player]=false;Refresh();}
        void Confirm(int player)
        {
            ready[player]=!ready[player];Refresh();
            if(ready[0]&&ready[1])
            {
                launched=true;stage.leftFemale=female[0];stage.rightFemale=female[1];stage.SetVerticesDirty();
                cardGroup.alpha=1;cardGroup.interactable=true;cardGroup.blocksRaycasts=true;
                EventSystem.current?.SetSelectedGameObject(null);Destroy(screen);
            }
        }
        void Refresh()
        {
            for(int i=0;i<2;i++)
            {
                previews[i].leftFemale=previews[i].rightFemale=female[i];previews[i].SetVerticesDirty();
                readyLabels[i].text=ready[i]?"Hazır / Vazgeç":"Hazırım";
                for(int j=0;j<2;j++)
                {
                    bool selected=(j==0)==female[i];var face=choices[i,j].GetComponent<EducationSurface>();
                    face.color=face.lowerColor=selected?(i==0?teal:purple):new Color(.41f,.40f,.52f);face.SetAllDirty();
                    choices[i,j].GetComponentInChildren<TMP_Text>().text=(j==0?"Kız":"Erkek")+(selected?" (Seçili)":"");
                }
            }
        }
        void OnDestroy(){if(!launched&&cardGroup){cardGroup.alpha=1;cardGroup.interactable=true;cardGroup.blocksRaycasts=true;}}
    }
}



