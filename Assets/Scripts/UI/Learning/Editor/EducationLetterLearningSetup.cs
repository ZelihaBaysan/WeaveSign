using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace WeaveSign.UI.Learning.Editor
{
    public static class EducationLetterLearningSetup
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
        [MenuItem("WeaveSign/Education UI/Apply Letter Learning")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying){Debug.LogError("Stop Play Mode first.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return; var scene=EditorSceneManager.OpenScene("Assets/Scenes/Learning/LetterLearning.unity");
            canvas=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).First(c=>c.isRootCanvas).transform;content=Find("ContentLayer");
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Education word learning design");
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Common/WeaveSignFont.asset");material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/UI/Learning/Mystic/MysticText.mat");
            // The old decoration is kept inactive for reversible migration.
            foreach(var t in canvas.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Mystic")).ToArray()){Undo.RecordObject(t.gameObject,"Retire fantasy decoration");t.gameObject.SetActive(false);}
            foreach(var n in new[]{"PreviewBorder","PreviewLabel","CameraBackdrop","SignImageLabel","SignBackdrop","SignFrame","FeedbackFrame"}){var old=Find(n);if(old!=null){Undo.RecordObject(old.gameObject,"Hide legacy frame");old.gameObject.SetActive(false);}}
            var legacy=Find("LearningContentPanel").GetComponent<Image>();if(legacy!=null){Undo.RecordObject(legacy,"Legacy panel");legacy.enabled=false;}
            Stretch(content);Stretch(Find("OverlayLayer"));
            var scaler=canvas.GetComponent<CanvasScaler>();Undo.RecordObject(scaler,"Canvas scale");scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var bg=Find("BackgroundLayer");Stretch(bg);var bgImage=bg.GetComponent<Image>();if(bgImage!=null){Undo.RecordObject(bgImage,"Backdrop");bgImage.enabled=false;}
            var g=Make("EducationBackdrop",bg);Stretch(g.transform);var backdrop=g.GetComponent<EducationBackdrop>()??Undo.AddComponent<EducationBackdrop>(g);backdrop.raycastTarget=false;
            var left=Surface("EducationWordCard",content,-440,-6,820,790,Color.white,38);left.transform.SetAsFirstSibling();
            var right=Surface("EducationPracticeCard",content,440,-6,860,790,Panel,38);right.transform.SetAsFirstSibling();
            Surface("EducationWordBadge",content,-665,326,280,48,new Color(.92f,.90f,1),24);
            var badge=Label("EducationWordBadgeText","Harf 1 / 29",content,-665,326,260,44,21,Purple,TextAlignmentOptions.Center,true);
            Label("EducationImageLabel","Görseli incele",content,-657,159,300,35,23,Muted,TextAlignmentOptions.Left);
            Surface("EducationImageWell",content,-440,-35,740,340,new Color(.94f,.95f,1),28);
            Surface("EducationDescriptionWell",content,-440,-278,740,115,Pale,24);
            Surface("EducationCameraWell",content,440,81,788,406,new Color(.07f,.065f,.20f),28);
            Surface("EducationFeedbackWell",content,440,-190,788,112,new Color(.17f,.15f,.39f),24);
            Surface("EducationCameraBadge",content,664,327,300,46,new Color(.10f,.25f,.32f),23);
            var cameraStatus=Label("EducationCameraStatus","Kamera bekleniyor",content,664,327,284,42,21,Teal);
            Label("EducationBrand","W E A V E S I G N",content,0,480,650,30,18,Teal,TextAlignmentOptions.Center,true);
            Existing("TittleText",0,431,800,76,49,Color.white,TextAlignmentOptions.Center,true).text="Harf Öğren";
            Existing("LetterText",-440,240,740,112,86,Ink,TextAlignmentOptions.Left,true);
            Label("EducationPracticeTitle","Pratik alanı",content,244,327,380,50,29,Color.white,TextAlignmentOptions.Left,true);
            var sign=Find("SignImage");Place(sign,content,-440,-35,708,312);Undo.RecordObject(sign.GetComponent<Image>(),"Word image");sign.GetComponent<Image>().preserveAspect=true;sign.GetComponent<Image>().color=Color.white;sign.GetComponent<Image>().raycastTarget=false;sign.SetAsLastSibling();
            var camera=Find("CameraPreview");Place(camera,content,440,81,752,374);camera.SetAsLastSibling();var fit=camera.GetComponent<MysticCameraAspect>();if(fit==null)fit=Undo.AddComponent<MysticCameraAspect>(camera.gameObject);if(fit!=null){Undo.RecordObject(fit,"Camera size");fit.availableSize=new Vector2(752,374);}
            Label("EducationLetterTip","Elin şeklini ve parmakların yönünü incele.\nSonra aynı işareti kameranın karşısında uygula.",content,-440,-278,688,95,25,Ink,TextAlignmentOptions.Left);
            Label("EducationLearningTip","İncele, hareketi uygula ve pratikle pekiştir.",content,-440,-366,740,38,21,Muted,TextAlignmentOptions.Left);
            var feedback=Existing("FeedbackText",440,-190,728,96,25,Color.white,TextAlignmentOptions.Left);
            var hint=Label("EducationPracticeHint","Ellerini kamera çerçevesinde tut.\nHazır olduğunda Pratik yap'a bas.",content,440,-190,728,96,25,new Color(.80f,.80f,.95f),TextAlignmentOptions.Left);
            Button("PracticeButton",content,315,-326,530,80,"Pratik yap",Purple,Color.white);
            Button("SelectLetterButton",content,705,-326,216,80,"Harf seç",new Color(.23f,.21f,.43f),Color.white);
            Button("BackButton",content,-775,451,160,64,"Geri",new Color(.20f,.19f,.35f),Color.white);
            var settings=Find("SettingsButton");if(settings!=null){Button("SettingsButton",settings.parent,0,0,170,64,"Ayarlar",new Color(.20f,.19f,.35f),Color.white);settings.position=content.TransformPoint(new Vector3(775,451,0));foreach(var c in settings.GetComponentsInChildren<Component>(true))if(c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
            Button("PreviousButton",content,-360,-472,210,68,"Önceki",new Color(.20f,.19f,.35f),Color.white);
            var progress=Existing("ProgressText",0,-454,340,45,27,Color.white,TextAlignmentOptions.Center,true);
            var track=Surface("EducationProgressTrack",content,0,-493,290,8,new Color(.27f,.25f,.40f),4);
            var fill=Surface("EducationProgressFill",track.transform,0,0,290,8,Teal,4);var fr=(RectTransform)fill.transform;fr.anchorMin=Vector2.zero;fr.anchorMax=new Vector2(.03f,1);fr.offsetMin=fr.offsetMax=Vector2.zero;
            Button("NextButton",content,360,-472,210,68,"Sonraki",Teal,Ink);
            var readouts=content.GetComponent<EducationLetterReadouts>()??Undo.AddComponent<EducationLetterReadouts>(content.gameObject);Undo.RecordObject(readouts,"Education readouts");readouts.progress=progress;readouts.badge=badge;readouts.cameraStatus=cameraStatus;readouts.preview=camera.GetComponent<RawImage>();readouts.progressFill=fr;readouts.feedback=feedback;readouts.hint=hint;
            Selection();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(undo);Debug.Log("EDUCATION_UI_SAVED: LetterLearning. Existing gameplay references preserved.");
        }
        static void Selection()
        {
            var selection=Find("LetterSelectionPanel");Undo.RecordObject(selection.gameObject,"Selection visibility");selection.gameObject.SetActive(false);var img=selection.GetComponent<Image>();Undo.RecordObject(img,"Selection backdrop");img.sprite=null;img.color=new Color(.065f,.065f,.18f);
            Surface("EducationSelectionCard",selection,0,0,1120,960,Color.white,38).transform.SetAsFirstSibling();
            var title=Find("SelectionTitleText");Place(title,selection,0,401,1000,65);Type(title.GetComponent<TMP_Text>(),40,Ink,TextAlignmentOptions.Center,true);title.GetComponent<TMP_Text>().text="Bir harf seç";
            Button("CloseSelectionButton",selection,0,-416,290,70,"Kapat",Purple,Color.white);
            var grid=Find("LetterGrid");Place(grid,selection,0,-5,960,680);var layout=grid.GetComponent<GridLayoutGroup>();if(layout!=null){Undo.RecordObject(layout,"Letter grid");layout.cellSize=new Vector2(160,100);layout.spacing=new Vector2(25,25);layout.constraint=GridLayoutGroup.Constraint.FixedColumnCount;layout.constraintCount=5;layout.childAlignment=TextAnchor.MiddleCenter;}var old=grid.GetComponent<MysticWordGridStyle>();if(old!=null){Undo.RecordObject(old,"Grid style");old.enabled=false;}
            var style=grid.GetComponent<EducationWordGrid>()??Undo.AddComponent<EducationWordGrid>(grid.gameObject);style.material=material;style.font=font;
        }
    }
}

