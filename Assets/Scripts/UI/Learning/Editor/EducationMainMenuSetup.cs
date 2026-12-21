using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace WeaveSign.UI.Learning.Editor
{
    public static class EducationMainMenuSetup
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
        [MenuItem("WeaveSign/Education UI/Apply Main Menu")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying){Debug.LogError("Stop Play Mode before applying the main menu theme.");return;}
            if(SceneManager.GetActiveScene().path!="Assets/Scenes/MainMenu/MainMenu.unity")
            {if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;EditorSceneManager.OpenScene("Assets/Scenes/MainMenu/MainMenu.unity");}
            var scene=SceneManager.GetActiveScene();canvas=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).First(c=>c.isRootCanvas).transform;content=Find("ContentLayer");
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Education main menu");
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Common/WeaveSignFont.asset");material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/UI/Learning/Mystic/MysticText.mat");
            foreach(var t in canvas.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Mystic")).ToArray()){Undo.RecordObject(t.gameObject,"Retire fantasy decoration");t.gameObject.SetActive(false);}
            Stretch(content);Stretch(Find("OverlayLayer"));
            var scaler=canvas.GetComponent<CanvasScaler>();Undo.RecordObject(scaler,"Canvas scale");scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var bg=Find("BackgroundLayer");Stretch(bg);var old=bg.GetComponent<Image>();if(old!=null){Undo.RecordObject(old,"Replace pixel background");old.enabled=false;}
            var back=Make("EducationBackdrop",bg);Stretch(back.transform);var backdrop=back.GetComponent<EducationBackdrop>()??Undo.AddComponent<EducationBackdrop>(back);backdrop.raycastTarget=false;
            Existing("TitleText",0,436,1100,52,28,Teal,TextAlignmentOptions.Center,true).text="W E A V E S I G N";
            Label("EducationWelcome","Bir işaretle başla.",content,0,326,1500,115,78,Color.white,TextAlignmentOptions.Center,true);
            Label("EducationSubtitle","Türk İşaret Dili'ni keşfet, pratik yap ve birlikte öğren.",content,0,227,1500,65,29,new Color(.76f,.77f,.90f));
            Card("LearningButton",-475,"Aa","Öğrenme Atölyesi","Harfleri ve kelimeleri keşfet.\nGörsellerle öğren, kamerayla pratik yap.","Öğrenmeye başla",Purple,new Color(.93f,.90f,1));
            Card("NameWorkshopButton",0,"Ad","İsmini Yaz","Adını işaretlerle anlat.\nHarfleri kendi hızında çalış.","İsmini yazmaya başla",new Color(.04f,.51f,.46f),new Color(.87f,.97f,.94f));
            Card("BattleButton",475,"2","Düello","Öğrendiklerini oyuna taşı.\nİki oyunculu kart mücadelesine katıl.","Düelloya katıl",new Color(.22f,.37f,.78f),new Color(.90f,.94f,1));
            Label("EducationFooter","Kendi hızında öğren. Her pratikle bir adım ilerle.",content,0,-454,1500,52,26,new Color(.69f,.72f,.86f));
            var settings=Find("SettingsButton");if(settings!=null)
            {Button("SettingsButton",settings.parent,0,0,190,64,"Ayarlar",new Color(.20f,.19f,.35f),Color.white);settings.position=content.TransformPoint(new Vector3(765,449,0));foreach(var c in settings.GetComponentsInChildren<Component>(true))if(c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(undo);Debug.Log("EDUCATION_MAIN_MENU_SAVED: all three original navigation callbacks preserved.");
        }
        static void Card(string n,float x,string icon,string title,string description,string action,Color accent,Color tint)
        {
            Button(n,content,x,-94,436,510,title,Color.white,Ink);
            var root=Find(n);root.Find("EducationButtonSurface").GetComponent<EducationSurface>().radius=34;
            var heading=root.GetComponentsInChildren<TMP_Text>(true).First(t=>t.name=="Text (TMP)");Place(heading.transform,root,0,3,402,72);Type(heading,34,Ink,TextAlignmentOptions.Center,true);heading.text=title;
            Surface("EducationIconTile",root,0,135,124,112,tint,30);
            Label("EducationIconText",icon,root,0,135,120,105,49,accent,TextAlignmentOptions.Center,true);
            Label("EducationDescription",description,root,0,-82,390,100,25,Muted);
            Surface("EducationAction",root,0,-180,366,70,accent,22);
            Label("EducationActionText",action,root,0,-180,354,62,25,Color.white,TextAlignmentOptions.Center,true);
        }
    }
}
