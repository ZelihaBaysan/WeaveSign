using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace WeaveSign.UI.Learning.Editor
{
    public static class MysticWordLearningSetup
    {
        static Transform canvas, content;
        static TMP_FontAsset font; static Material textMaterial;
        static readonly Color Cream = new Color(.98f,.90f,.77f);
        static readonly Color Lilac = new Color(.80f,.70f,.91f);
        static Transform Find(string name) => canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.Trim()==name);
        static RectTransform RectOf(Transform t) => (RectTransform)t;
        static void Place(Transform t,Transform parent,float x,float y,float w,float h)
        {
            if(t==null) return;
            Undo.RecordObject(t,"Mystic UI layout");
            if(t.parent!=parent) Undo.SetTransformParent(t,parent,"Mystic UI layout");
            var r=RectOf(t); r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);
            r.localScale=Vector3.one;r.localRotation=Quaternion.identity;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);
        }
        static void Stretch(Transform t)
        { var r=RectOf(t);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one; }
        static GameObject Make(string name,Transform parent)
        { var t=parent.Find(name); if(t!=null)return t.gameObject;var go=new GameObject(name,typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go,"Mystic UI");go.transform.SetParent(parent,false);go.layer=5;return go; }
        static MysticPanel Panel(string name,Transform parent,float x,float y,float w,float h,bool teal=false)
        {
            var go=Make(name,parent);Place(go.transform,parent,x,y,w,h);
            if(go.GetComponent<CanvasRenderer>()==null)Undo.AddComponent<CanvasRenderer>(go); var p=go.GetComponent<MysticPanel>()??Undo.AddComponent<MysticPanel>(go);Undo.RecordObject(p,"Mystic panel");p.raycastTarget=false;
            p.topColor=teal?new Color(.055f,.28f,.30f,.96f):new Color(.16f,.095f,.23f,.96f);
            p.bottomColor=teal?new Color(.025f,.12f,.18f,.99f):new Color(.055f,.045f,.10f,.98f);
            p.borderColor=teal?new Color(.36f,.85f,.79f):new Color(.66f,.47f,.74f);p.SetAllDirty();return p;
        }
        static void TextStyle(TMP_Text text,float size,Color color)
        { if(text==null)return;Undo.RecordObject(text,"Mystic typography");text.font=font;text.fontSharedMaterial=textMaterial;text.enableVertexGradient=false;text.color=color;text.fontSize=size;text.enableAutoSizing=true;text.fontSizeMin=size*.72f;text.fontSizeMax=size;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.margin=new Vector4(8,4,8,4); }
        static TMP_Text Label(string name,string value,float x,float y,float w,float h,float size,Color color)
        { var go=Make(name,content);Place(go.transform,content,x,y,w,h);var t=go.GetComponent<TextMeshProUGUI>()??Undo.AddComponent<TextMeshProUGUI>(go);TextStyle(t,size,color);t.text=value;return t; }
        static void ExistingText(string name,float x,float y,float w,float h,float size,Color color)
        { var t=Find(name);if(t==null)return;Place(t,content,x,y,w,h);TextStyle(t.GetComponent<TMP_Text>(),size,color);t.SetAsLastSibling(); }
        static void ButtonStyle(string name,float x,float y,float w,float h,bool teal=false)
        {
            var t=Find(name);if(t==null)return;Place(t,content,x,y,w,h);Undo.RecordObject(t.gameObject,"Mystic button");t.gameObject.SetActive(true);
            var img=t.GetComponent<Image>();if(img!=null){Undo.RecordObject(img,"Mystic button");img.sprite=null;img.color=new Color(1,1,1,0);img.raycastTarget=true;}
            var p=Panel("MysticSurface",t,0,0,w,h,teal);p.transform.SetAsFirstSibling();p.ornaments=false;Stretch(p.transform);
            var b=t.GetComponent<Button>();if(b!=null){Undo.RecordObject(b,"Mystic button");b.targetGraphic=p;b.transition=Selectable.Transition.ColorTint;var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.12f,1.12f,1.12f);colors.pressedColor=new Color(.72f,.72f,.80f);colors.disabledColor=new Color(.45f,.45f,.45f);b.colors=colors;}
            foreach(var txt in t.GetComponentsInChildren<TMP_Text>(true)){TextStyle(txt,name=="WeakWordsButton"?24:27,Cream);Stretch(txt.transform);txt.transform.SetAsLastSibling();}
            t.SetAsLastSibling();
        }
        [MenuItem("WeaveSign/Mystic UI/Apply Word Learning Theme")]
        public static void Apply()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/Learning/WordLearning.unity"||EditorApplication.isPlaying){Debug.LogError("Open WordLearning in Edit mode first.");return;}
            canvas=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).First(c=>c.isRootCanvas).transform;
            content=Find("ContentLayer");font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Common/WeaveSignFont.asset");
            textMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/UI/Learning/Mystic/MysticText.mat"); if(textMaterial==null){textMaterial=new Material(font.material);textMaterial.SetColor("_FaceColor",Color.white);textMaterial.SetFloat("_OutlineWidth",0);AssetDatabase.CreateAsset(textMaterial,"Assets/Art/UI/Learning/Mystic/MysticText.mat");} Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Apply mystical word learning theme");
            var scaler=canvas.GetComponent<CanvasScaler>();Undo.RecordObject(scaler,"Canvas scale");scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
            Stretch(content);Stretch(Find("OverlayLayer"));
            var bg=Find("BackgroundLayer");Stretch(bg);var old=bg.GetComponent<Image>();if(old!=null){Undo.RecordObject(old,"Background");old.enabled=false;}
            var backdrop=Make("MysticAcademyBackdrop",bg);Stretch(backdrop.transform);var raw=backdrop.GetComponent<RawImage>()??Undo.AddComponent<RawImage>(backdrop);raw.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/Learning/Mystic/AcademyNight.png");raw.color=Color.white;raw.raycastTarget=false;
            // Preserve the controller's image, text, camera and Button references.
            string[] hide={"SignImageLabel","SignBackdrop","SignFrame","FeedbackFrame","PreviewBorder","PreviewLabel","CameraBackdrop"};
            foreach(string n in hide){var t=Find(n);if(t!=null){Undo.RecordObject(t.gameObject,"Hide legacy decoration");t.gameObject.SetActive(false);}}
            var oldPanel=Find("LearningContentPanel").GetComponent<Image>();if(oldPanel!=null){Undo.RecordObject(oldPanel,"Legacy surface");oldPanel.enabled=false;}
            Panel("MysticLeftPanel",content,-405,-4,760,744).transform.SetAsFirstSibling();
            Panel("MysticRightPanel",content,405,-4,760,744).transform.SetAsFirstSibling();
            Panel("MysticImageFrame",content,-405,27,678,440);
            Panel("MysticCameraFrame",content,405,27,678,440,true);
            Panel("MysticDescriptionPanel",content,-405,-281,678,112);
            Panel("MysticFeedbackPanel",content,405,-248,678,80);
            Panel("MysticFooter",content,0,-449,1570,100);
            Panel("MysticStreakPanel",content,530,453,230,55);
            ExistingText("TittleText",0,449,720,86,51,Cream);var title=Find("TittleText")?.GetComponent<TMP_Text>();if(title!=null)title.text="KELİME ÖĞREN";
            Label("MysticSubtitle","WEAVESIGN  /  İŞARET DİLİ ATÖLYESİ",0,395,800,32,18,Lilac);
            ExistingText("WordText",-405,299,600,70,50,Cream);
            Label("MysticPracticeTitle","PRATİK ALANI",405,299,620,70,36,Cream);
            var caption=Find("MysticImageCaption");if(caption!=null){Undo.RecordObject(caption.gameObject,"Simplify caption");caption.gameObject.SetActive(false);}
            var sign=Find("SignImage");Place(sign,content,-405,27,624,394);var si=sign.GetComponent<Image>();Undo.RecordObject(si,"Sign aspect");si.preserveAspect=true;si.color=Color.white;si.raycastTarget=false;
            var camera=Find("CameraPreview");Place(camera,content,405,27,624,394);var cr=camera.GetComponent<RawImage>();Undo.RecordObject(cr,"Camera presentation");cr.color=Color.white;cr.raycastTarget=false;
            var aspect=camera.GetComponent<AspectRatioFitter>()??Undo.AddComponent<AspectRatioFitter>(camera.gameObject);aspect.aspectMode=AspectRatioFitter.AspectMode.None; if(camera.GetComponent<MysticCameraAspect>()==null)Undo.AddComponent<MysticCameraAspect>(camera.gameObject);
            ExistingText("SignDescriptionText",-405,-281,630,92,25,Cream);
            ExistingText("FeedbackText",405,-248,630,70,24,Cream);
            ExistingText("ProgressText",-380,-449,160,52,30,Cream);
            ExistingText("StreakText",530,453,220,48,22,Cream);
            ButtonStyle("BackButton",-700,453,190,64);
            ButtonStyle("PracticeButton",245,-329,322,66,true);
            ButtonStyle("SelectWordButton",590,-329,322,66);
            ButtonStyle("PreviousButton",-635,-449,236,65);
            ButtonStyle("NextButton",-130,-449,236,65);
            ButtonStyle("WeakWordsButton",405,-449,678,65);
            // Settings remain attached to their existing prefab and callbacks.
            var settings=canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name.ToLowerInvariant().Contains("settings") && !b.name.ToLowerInvariant().Contains("close"));
            if(settings!=null)ButtonStyle(settings.name.Trim(),735,453,175,64);
            // Add a scene-local style for generated word selection buttons.
            var grid=Find("WordGrid");if(grid!=null && grid.GetComponent<MysticWordGridStyle>()==null)Undo.AddComponent<MysticWordGridStyle>(grid.gameObject);
            var selection=Find("WordSelectionPanel");if(selection!=null){Undo.RecordObject(selection.gameObject,"Hide modal in editor");selection.gameObject.SetActive(false);var img=selection.GetComponent<Image>();if(img!=null){Undo.RecordObject(img,"Modal color");img.sprite=null;img.color=new Color(.065f,.04f,.12f,1);}foreach(var text in selection.GetComponentsInChildren<TMP_Text>(true))TextStyle(text,28,Cream);}
                        if(selection!=null)
            {
                var wall=Make("MysticSelectionBackdrop",selection);Stretch(wall.transform);var wi=wall.GetComponent<RawImage>()??Undo.AddComponent<RawImage>(wall);wi.texture=raw.texture;wi.raycastTarget=false;wall.transform.SetAsFirstSibling();
                var frame=Panel("MysticSelectionFrame",selection,0,0,1100,910);frame.transform.SetSiblingIndex(1);
                var heading=Find("SelectionTitleText");Place(heading,selection,0,394,900,65);TextStyle(heading.GetComponent<TMP_Text>(),38,Cream);
                Place(grid,selection,0,-5,940,620);var layout=grid.GetComponent<GridLayoutGroup>();if(layout!=null){Undo.RecordObject(layout,"Word grid layout");layout.cellSize=new Vector2(220,65);layout.spacing=new Vector2(16,12);layout.constraint=GridLayoutGroup.Constraint.FixedColumnCount;layout.constraintCount=4;layout.childAlignment=TextAnchor.UpperCenter;}
                ButtonStyle("CloseSelectionButton",0,-399,270,62);Place(Find("CloseSelectionButton"),selection,0,-399,270,62);
            }
            var feedback=Find("FeedbackText").GetComponent<TMP_Text>();
            var hint=Label("MysticFeedbackHint","Hazır olduğunda Pratik Yap'a bas.",405,-248,630,64,22,Lilac);
            var hintState=hint.GetComponent<MysticFeedbackHint>()??Undo.AddComponent<MysticFeedbackHint>(hint.gameObject);hintState.result=feedback;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(group);
            Debug.Log("MYSTIC_UI_APPLIED: existing gameplay references preserved; WordLearning saved.");
        }
    }
}



