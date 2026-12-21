using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace WeaveSign.UI.Learning.Editor
{
    public static class PixelDuelSetup
    {
        static Transform canvas,content;static TMP_FontAsset font;static Material material;
        static readonly Color Ink=new Color(.12f,.10f,.31f),Muted=new Color(.43f,.40f,.61f),Purple=new Color(.41f,.27f,1),Teal=new Color(.13f,.81f,.71f),Pale=new Color(.95f,.94f,1),Panel=new Color(.13f,.12f,.32f);
        static Transform Find(string n)=>canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.Trim()==n);
        static void Place(Transform t,Transform parent,float x,float y,float w,float h)
        {if(t==null)return;Undo.RecordObject(t,"Education layout");if(t.parent!=parent)Undo.SetTransformParent(t,parent,"Education layout");var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.localScale=Vector3.one;r.localRotation=Quaternion.identity;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        static void Stretch(Transform t){var r=(RectTransform)t;Undo.RecordObject(r,"Stretch UI");r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
        static GameObject Make(string n,Transform p){var old=p.Find(n);if(old!=null)return old.gameObject;var go=new GameObject(n,typeof(RectTransform));go.layer=5;go.transform.SetParent(p,false);Undo.RegisterCreatedObjectUndo(go,"Education UI");return go;}
        static EducationSurface Surface(string n,Transform p,float x,float y,float w,float h,Color col,float radius=28)
        {var g=Make(n,p);Place(g.transform,p,x,y,w,h);var s=g.GetComponent<EducationSurface>()??Undo.AddComponent<EducationSurface>(g);Undo.RecordObject(s,"Education surface");s.color=s.lowerColor=col;s.radius=radius;s.raycastTarget=false;s.SetAllDirty();return s;}
        static void Type(TMP_Text t,float size,Color col,TextAlignmentOptions align=TextAlignmentOptions.Center,bool bold=false)
        {if(t==null)return;Undo.RecordObject(t,"Education typography");t.font=font;t.fontSharedMaterial=material;t.color=col;t.enableVertexGradient=false;t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;t.characterSpacing=0;t.enableAutoSizing=true;t.fontSizeMin=size*.75f;t.fontSizeMax=t.fontSize=size;t.alignment=align;t.margin=new Vector4(5,3,5,3);t.raycastTarget=false;}
        static TMP_Text Label(string n,string value,Transform p,float x,float y,float w,float h,float size,Color col,TextAlignmentOptions align=TextAlignmentOptions.Center,bool bold=false)
        {var go=Make(n,p);Place(go.transform,p,x,y,w,h);var t=go.GetComponent<TextMeshProUGUI>()??Undo.AddComponent<TextMeshProUGUI>(go);Type(t,size,col,align,bold);t.text=value;return t;}
        static TMP_Text Existing(string n,float x,float y,float w,float h,float size,Color col,TextAlignmentOptions align=TextAlignmentOptions.Center,bool bold=false)
        {var t=Find(n);Place(t,content,x,y,w,h);var label=t.GetComponent<TMP_Text>();Type(label,size,col,align,bold);t.SetAsLastSibling();return label;}
        static void Button(string n,Transform p,float x,float y,float w,float h,string title,Color fill,Color text)
        {
            var t=Find(n);if(t==null)return;Place(t,p,x,y,w,h);
            var img=t.GetComponent<Image>();Undo.RecordObject(img,"Button hit area");img.sprite=null;img.color=Color.clear;img.raycastTarget=true;
            var surface=Surface("EducationButtonSurface",t,0,0,w,h,fill,22);Stretch(surface.transform);surface.transform.SetAsFirstSibling();
            var button=t.GetComponent<Button>();Undo.RecordObject(button,"Button style");button.targetGraphic=surface;button.transition=Selectable.Transition.ColorTint;var c=button.colors;c.normalColor=Color.white;c.highlightedColor=new Color(.90f,.94f,1);c.pressedColor=new Color(.72f,.76f,.87f);c.disabledColor=new Color(.45f,.45f,.50f);button.colors=c;
            var txt=t.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();if(txt!=null){Type(txt,25,text,TextAlignmentOptions.Center,true);txt.text=title;Stretch(txt.transform);txt.transform.SetAsLastSibling();}
            t.SetAsLastSibling();
        }
        [MenuItem("WeaveSign/Education UI/Add Pixel Duel Characters")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Battle/Battle.unity");
            canvas=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).First(c=>c.isRootCanvas).transform;content=Find("ContentLayer");
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Common/WeaveSignFont.asset");material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/UI/Learning/Mystic/MysticText.mat");
            var go=Make("PixelDuelStage",content);Stretch(go.transform);go.transform.SetAsFirstSibling();
            var stage=go.GetComponent<WeaveSign.UI.Battle.PixelDuelStage>()??Undo.AddComponent<WeaveSign.UI.Battle.PixelDuelStage>(go);stage.raycastTarget=false;
            stage.battle=Object.FindFirstObjectByType<BattleManager>();
            stage.leftNumber=Label("LeftEffect","",go.transform,-440,265,400,75,48,Teal,TextAlignmentOptions.Center,true);
            stage.rightNumber=Label("RightEffect","",go.transform,440,265,400,75,48,Teal,TextAlignmentOptions.Center,true);
            Label("PlayerOneLabel","OYUNCU 1",go.transform,-440,-88,300,36,22,Teal,TextAlignmentOptions.Center,true);
            Label("PlayerTwoLabel","OYUNCU 2",go.transform,440,-88,300,36,22,new Color(.72f,.58f,1),TextAlignmentOptions.Center,true);
            var result=Find("ResultPanel");Undo.RecordObject(result.gameObject,"Hide result preview");result.gameObject.SetActive(false);
                        var lobby=Make("DuelCharacterSelection",canvas);Stretch(lobby.transform);lobby.transform.SetAsLastSibling();
            var selection=lobby.GetComponent<WeaveSign.UI.Battle.DuelCharacterSelection>()??Undo.AddComponent<WeaveSign.UI.Battle.DuelCharacterSelection>(lobby);
            selection.stage=stage;selection.font=font;selection.textMaterial=material;
            var cards=Find("CardArea");selection.cardGroup=cards.GetComponent<CanvasGroup>();if(!selection.cardGroup)selection.cardGroup=Undo.AddComponent<CanvasGroup>(cards.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Validate();Debug.Log("PIXEL_DUEL_SAVED: two characters; health-driven attack and heal presentation.");
        }
        [MenuItem("WeaveSign/Education UI/Validate Pixel Duel Effects")]
        public static void Validate()
        {
            var go=new GameObject("PixelDuelValidation",typeof(RectTransform));go.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                var stage=go.AddComponent<WeaveSign.UI.Battle.PixelDuelStage>();
                stage.ObserveHealth(100,100);if(stage.EffectCount!=0)throw new System.Exception("Initial health must not animate.");
                stage.ObserveHealth(100,70);if(stage.EffectPlayer!=2||stage.EffectAmount!=-30)throw new System.Exception("Attack mismatch.");
                stage.ObserveHealth(100,70);if(stage.EffectCount!=1)throw new System.Exception("Duplicate effect.");
                stage.ObserveHealth(100,90);if(stage.EffectPlayer!=2||stage.EffectAmount!=20)throw new System.Exception("Heal mismatch.");
                stage.ObserveHealth(60,90);if(stage.EffectPlayer!=1||stage.EffectAmount!=-40)throw new System.Exception("Reverse attack mismatch.");
                stage.ObserveHealth(80,90);if(stage.EffectPlayer!=1||stage.EffectAmount!=20)throw new System.Exception("Reverse heal mismatch.");
                Debug.Log("PIXEL_DUEL_VALIDATED: initial sync, duplicate suppression, both attack directions and actual healing amounts passed.");
            }
            finally{Object.DestroyImmediate(go);}
        }
        [MenuItem("WeaveSign/Education UI/Preview Pixel Attack (Visual Only)")]
        public static void PreviewAttack(){if(EditorApplication.isPlaying)Object.FindFirstObjectByType<WeaveSign.UI.Battle.PixelDuelStage>()?.ShowEffect(2,-30);}
        [MenuItem("WeaveSign/Education UI/Preview Pixel Heal (Visual Only)")]
        public static void PreviewHeal(){if(EditorApplication.isPlaying)Object.FindFirstObjectByType<WeaveSign.UI.Battle.PixelDuelStage>()?.ShowEffect(1,20);}
    }
}


