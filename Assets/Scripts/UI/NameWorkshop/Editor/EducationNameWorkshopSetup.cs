using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace WeaveSign.UI.Learning.Editor
{
    public static class EducationNameWorkshopSetup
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
        [MenuItem("WeaveSign/Education UI/Apply Name Workshop")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying){Debug.LogError("Stop Play Mode first.");return;}
            if(SceneManager.GetActiveScene().path!="Assets/Scenes/NameWorkshop/NameWorkshop.unity")
            {if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;EditorSceneManager.OpenScene("Assets/Scenes/NameWorkshop/NameWorkshop.unity");}
            var scene=SceneManager.GetActiveScene();canvas=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).First(c=>c.isRootCanvas).transform;content=Find("ContentLayer");
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Education name workshop");
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Common/WeaveSignFont.asset");material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/UI/Learning/Mystic/MysticText.mat");
            Stretch(content);Stretch(Find("OverlayLayer"));
            foreach(string n in new[]{"EducationLeftPanel","EducationRightPanel","PreviewBorder","PreviewLabel","CameraBackdrop","SignImageLabel","SignBackdrop","SignFrame","FeedbackFrame"})
            {var t=Find(n);if(t!=null){Undo.RecordObject(t.gameObject,"Retire old decoration");t.gameObject.SetActive(false);}}
            var legacy=Find("WorkshopContentPanel").GetComponent<Image>();if(legacy!=null){Undo.RecordObject(legacy,"Legacy surface");legacy.enabled=false;}
            var scaler=canvas.GetComponent<CanvasScaler>();Undo.RecordObject(scaler,"Canvas scale");scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var bg=Find("BackgroundLayer");Stretch(bg);var old=bg.GetComponent<Image>();if(old!=null){Undo.RecordObject(old,"Backdrop");old.enabled=false;}
            var wall=Make("EducationBackdrop",bg);Stretch(wall.transform);var backdrop=wall.GetComponent<EducationBackdrop>()??Undo.AddComponent<EducationBackdrop>(wall);backdrop.raycastTarget=false;
            Surface("WorkshopWordCard",content,-440,-6,820,790,Color.white,38).transform.SetAsFirstSibling();
            Surface("WorkshopPracticeCard",content,440,-6,860,790,Panel,38).transform.SetAsFirstSibling();
            Label("WorkshopBrand","W E A V E S I G N",content,0,480,650,30,18,Teal,TextAlignmentOptions.Center,true);
            Existing("TitleText",0,430,1080,76,48,Color.white,TextAlignmentOptions.Center,true).text="İsmini Yaz Atölyesi";
            var phase=Label("WorkshopPhase","İsmini işaretlerle anlat",content,-440,321,740,52,28,Ink,TextAlignmentOptions.Left,true);
            var well=Surface("WorkshopImageWell",content,-440,-48,740,420,Pale,28).gameObject;
            var sign=Find("SignImage");Place(sign,content,-440,-48,688,382);var image=sign.GetComponent<Image>();Undo.RecordObject(image,"Image presentation");image.preserveAspect=true;image.color=Color.white;image.raycastTarget=false;sign.SetAsLastSibling();
            var target=Existing("TargetLetterText",-440,226,740,112,83,Ink,TextAlignmentOptions.Left,true);
            var placeholder=Label("WorkshopImageMessage","",content,-440,-48,660,210,29,Muted);
            var welcome=Make("WorkshopWelcome",content);Place(welcome.transform,content,-440,-48,740,420);
            Label("WorkshopWelcomeTitle","İsminle öğrenmeye başla.",welcome.transform,0,-80,700,60,30,Ink,TextAlignmentOptions.Left,true);
            Label("WorkshopWelcomeSteps","1. İsmini yaz ve Başla'ya bas.\n2. Her harfin el işaretini inceleyip uygula.\n3. İkinci turda görsele bakmadan tekrar et.",welcome.transform,0,-172,700,145,25,Muted,TextAlignmentOptions.Left);
            var input=Find("NameInputField").GetComponent<TMP_InputField>();Place(input.transform,content,-440,191,740,90);
            Undo.RecordObject(input,"Name field");var inputImage=input.GetComponent<Image>();Undo.RecordObject(inputImage,"Name field surface");inputImage.sprite=null;inputImage.color=Color.clear;
            var inputSurface=Surface("WorkshopInputSurface",input.transform,0,0,740,90,new Color(.94f,.93f,1),22);Stretch(inputSurface.transform);inputSurface.transform.SetAsFirstSibling();input.targetGraphic=inputSurface;
            Type(input.textComponent,32,Ink,TextAlignmentOptions.Left);Type(input.placeholder as TMP_Text,29,Muted,TextAlignmentOptions.Left);if(input.placeholder is TMP_Text p)p.text="İsmini buraya yaz";
            var viewport=input.textViewport;Stretch(viewport);viewport.offsetMin=new Vector2(24,10);viewport.offsetMax=new Vector2(-24,-10);
            Button("StartButton",content,-440,73,740,78,"Başla",Purple,Color.white);
            Button("ResetButton",content,-440,-332,740,72,"Yeni isimle başla",new Color(.92f,.90f,1),Purple);
            Surface("WorkshopCameraWell",content,440,66,788,420,new Color(.07f,.065f,.20f),28);
            Label("WorkshopCameraTitle","Pratik alanı",content,235,325,370,52,29,Color.white,TextAlignmentOptions.Left,true);
            Surface("WorkshopCameraBadge",content,662,325,300,46,new Color(.10f,.25f,.32f),23);
            var cameraStatus=Label("WorkshopCameraStatus","Kamera bekleniyor",content,662,325,284,42,21,Teal);
            var camera=Find("CameraPreview");Place(camera,content,440,66,752,388);camera.SetAsLastSibling();var fit=camera.GetComponent<MysticCameraAspect>()??Undo.AddComponent<MysticCameraAspect>(camera.gameObject);Undo.RecordObject(fit,"Camera aspect");fit.availableSize=new Vector2(752,388);
            Surface("WorkshopFeedbackWell",content,440,-209,788,116,new Color(.17f,.15f,.39f),24);
            var feedback=Existing("FeedbackText",440,-209,728,105,25,Color.white,TextAlignmentOptions.Left);
            var hint=Label("WorkshopHint","",content,440,-209,728,105,25,new Color(.80f,.80f,.95f),TextAlignmentOptions.Left);
            Button("PracticeButton",content,440,-332,788,78,"Pratik yap",Purple,Color.white);
            var progress=Existing("ProgressText",0,-462,1500,55,26,Color.white,TextAlignmentOptions.Center,true);
            Button("BackButton",content,-775,451,160,64,"Geri",new Color(.20f,.19f,.35f),Color.white);
            var settings=Find("SettingsButton");if(settings!=null){Button("SettingsButton",settings.parent,0,0,170,64,"Ayarlar",new Color(.20f,.19f,.35f),Color.white);settings.position=content.TransformPoint(new Vector3(775,451,0));foreach(var c in settings.GetComponentsInChildren<Component>(true))if(c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
            var view=content.GetComponent<WeaveSign.UI.NameWorkshop.NameWorkshopView>()??Undo.AddComponent<WeaveSign.UI.NameWorkshop.NameWorkshopView>(content.gameObject);Undo.RecordObject(view,"Name workshop bindings");view.input=input;view.targetLetter=target;view.signImage=image;view.progress=progress;view.feedback=feedback;view.phaseTitle=phase;view.imageMessage=placeholder;view.welcome=welcome;view.imageWell=well;view.cameraPreview=camera.GetComponent<RawImage>();view.cameraStatus=cameraStatus;view.practiceHint=hint;
            foreach(var t in new[]{input.transform,Find("StartButton")}){Undo.RecordObject(t.gameObject,"Initial input screen");t.gameObject.SetActive(true);}
            foreach(var t in new[]{target.transform,sign,progress.transform,Find("PracticeButton"),Find("ResetButton")}){Undo.RecordObject(t.gameObject,"Initial input screen");t.gameObject.SetActive(false);}
            view.Refresh();ValidateLetters();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(undo);Debug.Log("EDUCATION_NAME_WORKSHOP_SAVED: visual bindings repaired; original controller preserved.");
        }
        [MenuItem("WeaveSign/Education UI/Validate Name Letter Images")]
        public static void ValidateLetters()
        {
            const string letters="ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ";
            foreach(char c in letters)if(WeaveSign.UI.NameWorkshop.NameWorkshopView.LoadLetterSprite(c.ToString())==null)throw new System.InvalidOperationException("Missing sign image: "+c);
            if(WeaveSign.UI.NameWorkshop.NameWorkshopView.LoadLetterSprite("I")==WeaveSign.UI.NameWorkshop.NameWorkshopView.LoadLetterSprite("İ"))throw new System.InvalidOperationException("I and İ must use different signs.");
            var test=new GameObject("NameWorkshopViewValidation");test.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                var view=test.AddComponent<WeaveSign.UI.NameWorkshop.NameWorkshopView>();
                var inputObject=new GameObject("Input",typeof(RectTransform));inputObject.transform.SetParent(test.transform);view.input=inputObject.AddComponent<TMP_InputField>();inputObject.SetActive(false);
                var targetObject=new GameObject("Target",typeof(RectTransform));targetObject.transform.SetParent(test.transform);view.targetLetter=targetObject.AddComponent<TextMeshProUGUI>();
                var progressObject=new GameObject("Progress",typeof(RectTransform));progressObject.transform.SetParent(test.transform);view.progress=progressObject.AddComponent<TextMeshProUGUI>();view.progress.text="ÖĞRENME TURU 1 / 29";
                var imageObject=new GameObject("Image",typeof(RectTransform));imageObject.transform.SetParent(test.transform);view.signImage=imageObject.AddComponent<Image>();
                foreach(char c in letters)
                {
                    view.targetLetter.text=c.ToString();view.signImage.sprite=null;view.signImage.enabled=false;view.Refresh();
                    if(!view.signImage.enabled || view.signImage.sprite!=WeaveSign.UI.NameWorkshop.NameWorkshopView.LoadLetterSprite(c.ToString()))throw new System.InvalidOperationException("Binding failed for "+c);
                }
                view.progress.text="EZBER TURU 1 / 29";imageObject.SetActive(false);view.Refresh();
                if(imageObject.activeSelf)throw new System.InvalidOperationException("Memory round image must remain hidden.");
                inputObject.SetActive(true);view.Refresh();if(imageObject.activeSelf)throw new System.InvalidOperationException("Reset must keep image hidden.");
            }
            finally{Object.DestroyImmediate(test);}
            Debug.Log("NAME_LETTER_IMAGES_VALIDATED: 29 sprite bindings passed; I/İ distinct; memory and reset keep images hidden.");
        }
    }
}

