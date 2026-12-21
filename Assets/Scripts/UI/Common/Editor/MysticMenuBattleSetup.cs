using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using WeaveSign.UI.Learning;
using WeaveSign.UI.Battle;
namespace WeaveSign.UI.Common.Editor
{
    public static class MysticMenuBattleSetup
    {
        const string Root="Assets/Art/UI/Learning/Mystic/";
        static Transform canvas,content,overlay;
        static TMP_FontAsset font; static Material material;
        static readonly Color Cream=new Color(.98f,.9f,.77f), Lilac=new Color(.78f,.68f,.88f), Teal=new Color(.35f,.86f,.77f), Gold=new Color(.91f,.72f,.46f);
        static Transform Find(string n)=>canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.Trim()==n);
        static void Place(Transform t,Transform parent,float x,float y,float w,float h)
        {if(t==null)return;Undo.RecordObject(t,"Mystic layout");if(t.parent!=parent)Undo.SetTransformParent(t,parent,"Mystic layout");var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;r.localRotation=Quaternion.identity;}
        static void Stretch(Transform t){if(t==null)return;Undo.RecordObject(t,"Mystic stretch");var r=(RectTransform)t;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
        static GameObject Make(string n,Transform p){var old=p.Find(n);if(old!=null)return old.gameObject;var g=new GameObject(n,typeof(RectTransform));Undo.RegisterCreatedObjectUndo(g,"Mystic decoration");g.transform.SetParent(p,false);g.layer=5;return g;}
        static MysticPanel Panel(string n,Transform p,float x,float y,float w,float h,Color? accent=null)
        {var g=Make(n,p);Place(g.transform,p,x,y,w,h);var v=g.GetComponent<MysticPanel>()??Undo.AddComponent<MysticPanel>(g);Undo.RecordObject(v,"Mystic surface");v.topColor=new Color(.17f,.09f,.25f,.97f);v.bottomColor=new Color(.045f,.035f,.085f,.98f);v.borderColor=accent??new Color(.68f,.48f,.75f);v.raycastTarget=false;v.SetAllDirty();return v;}
        static void Type(TMP_Text t,float size,Color? col=null)
        {if(t==null)return;Undo.RecordObject(t,"Mystic type");t.font=font;t.fontSharedMaterial=material;t.color=col??Cream;t.enableVertexGradient=false;t.enableAutoSizing=true;t.fontSizeMin=size*.72f;t.fontSizeMax=t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.margin=new Vector4(8,3,8,3);}
        static TMP_Text Label(string n,string value,Transform p,float x,float y,float w,float h,float size,Color? col=null)
        {var g=Make(n,p);Place(g.transform,p,x,y,w,h);var t=g.GetComponent<TextMeshProUGUI>()??Undo.AddComponent<TextMeshProUGUI>(g);Type(t,size,col);t.text=value;return t;}
        static void Existing(string n,Transform p,float x,float y,float w,float h,float size)
        {var t=Find(n);if(t==null)return;Place(t,p,x,y,w,h);Type(t.GetComponent<TMP_Text>(),size);t.SetAsLastSibling();}
        static void ClearImage(Transform t){var img=t?.GetComponent<Image>();if(img!=null){Undo.RecordObject(img,"Legacy image");img.sprite=null;img.color=Color.clear;}}
        static void Button(Button b,Transform parent,float x,float y,float w,float h,Color? accent=null)
        {
            if(b==null)return;Place(b.transform,parent,x,y,w,h);ClearImage(b.transform);
            var face=Panel("MysticSurface",b.transform,0,0,w,h,accent);face.ornaments=false;Stretch(face.transform);face.transform.SetAsFirstSibling();
            Undo.RecordObject(b,"Mystic button");b.targetGraphic=face;b.transition=Selectable.Transition.ColorTint;var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1.2f,1.2f,1.2f);c.pressedColor=new Color(.68f,.68f,.78f);b.colors=c;
            foreach(var t in b.GetComponentsInChildren<TMP_Text>(true)){Type(t,25);Stretch(t.transform);t.transform.SetAsLastSibling();}
        }
        static void Emblem(string n,Transform p,float x,float y,float size,MysticEmblem.Symbol symbol,Color col)
        {var g=Make(n,p);Place(g.transform,p,x,y,size,size);var e=g.GetComponent<MysticEmblem>()??Undo.AddComponent<MysticEmblem>(g);Undo.RecordObject(e,"Mystic emblem");e.symbol=symbol;e.color=col;e.raycastTarget=false;e.SetAllDirty();}
        static void Init()
        {
            var scene=SceneManager.GetActiveScene();canvas=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).First(c=>c.isRootCanvas).transform;
            content=Find("ContentLayer");overlay=Find("OverlayLayer");Stretch(content);Stretch(overlay);
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Common/WeaveSignFont.asset");material=AssetDatabase.LoadAssetAtPath<Material>(Root+"MysticText.mat");
            var scale=canvas.GetComponent<CanvasScaler>();Undo.RecordObject(scale,"Canvas scale");scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1920,1080);scale.matchWidthOrHeight=.5f;
            var bg=Find("BackgroundLayer");Stretch(bg);ClearImage(bg);var g=Make("MysticAcademyBackdrop",bg);Stretch(g.transform);var raw=g.GetComponent<RawImage>()??Undo.AddComponent<RawImage>(g);raw.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"AcademyNight.png");raw.raycastTarget=false;
        }
        static void Settings()
        {
            var settings=Find("SettingsButton");if(settings!=null){var parent=settings.parent;Button(settings.GetComponent<Button>(),parent,0,0,210,64);settings.position=content.TransformPoint(new Vector3(745,456,0));foreach(var c in settings.GetComponentsInChildren<Component>(true))if(c!=null && PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
        }
        static void Finish(){var s=SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);Debug.Log("MYSTIC_THEME_SAVED: "+s.name);}
        [MenuItem("WeaveSign/Mystic UI/Apply Main Menu and Battle")]
        public static void ApplyBoth()
        {
            if(EditorApplication.isPlaying){Debug.LogError("Stop Play Mode before applying the theme.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu/MainMenu.unity");ApplyMain();
            EditorSceneManager.OpenScene("Assets/Scenes/Battle/Battle.unity");ApplyBattle();
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu/MainMenu.unity");
        }
        static void ApplyMain()
        {
            Init();Existing("TitleText",content,0,322,1400,140,100);
            Label("MysticMainEyebrow","TÜRK İŞARET DİLİ ATÖLYESİ",content,0,423,1000,40,23,Gold);
            Label("MysticMainSubtitle","Her işaret, yeni bir bağ.",content,0,215,1100,55,31,Lilac);
            MainCard("LearningButton",-470,"ÖĞRENME ATÖLYESİ","Harfleri ve kelimeleri keşfet.\nGör, öğren ve pratik yap.","ÖĞRENMEYE BAŞLA",MysticEmblem.Symbol.Book,Teal);
            MainCard("NameWorkshopButton",0,"İSMİNİ YAZ","Adını işaretlerle anlat.\nKendi ritminde çalış.","ATÖLYEYE GİR",MysticEmblem.Symbol.Rune,Gold);
            MainCard("BattleButton",470,"DÜELLO","Kartını seç, işaretini yap.\nİki oyunculu mücadeleye katıl.","ARENAYA GİR",MysticEmblem.Symbol.Swords,new Color(.90f,.52f,.70f));
            Label("MysticMainFooter","KEŞFET  /  ÖĞREN  /  BİRLİKTE GELİŞ",content,0,-423,1200,42,21,Lilac);Settings();Finish();
        }
        static void MainCard(string n,float x,string title,string description,string cta,MysticEmblem.Symbol icon,Color col)
        {
            var b=Find(n).GetComponent<Button>();Button(b,content,x,-76,422,480,col);var text=b.GetComponentsInChildren<TMP_Text>(true).First(t=>t.name=="Text (TMP)");Place(text.transform,b.transform,0,-13,385,70);Type(text,30);text.text=title;
            var face=b.transform.Find("MysticSurface").GetComponent<MysticPanel>();face.ornaments=true;
            Emblem("MysticModeEmblem",b.transform,0,116,142,icon,col);
            Label("MysticDescription",description,b.transform,0,-88,365,77,24,Lilac);
            Panel("MysticActionFrame",b.transform,0,-176,342,60,col).ornaments=false;
            Label("MysticAction",cta,b.transform,0,-176,330,52,23,col);
        }
        static void ApplyBattle()
        {
            Init();var hud=Find("HUDLayer");Stretch(hud);ClearImage(Find("TopHUD"));ClearImage(Find("Player1Panel"));ClearImage(Find("Player2Panel"));ClearImage(Find("CardArea"));
            Label("MysticArenaTitle","İŞARET DÜELLOSU",hud,0,455,1250,80,57);
            Label("MysticArenaSubtitle","WEAVESIGN  /  İKİ OYUNCULU ARENA",hud,0,396,1000,33,19,Lilac);
            Health(1,-520,hud,Teal);Health(2,520,hud,new Color(.91f,.49f,.70f));
            Panel("MysticTurnFrame",hud,0,303,410,142,Gold);
            Existing("TurnText",hud,0,303,385,123,28);
            Panel("MysticBattleStatusFrame",hud,0,155,1050,108);
            Existing("BattleStatusText",hud,0,155,990,94,32);
            var hint=Label("MysticBattleHint","Elinden bir kart seç ve işaretini yap.",hud,0,155,990,70,28,Lilac);
            var follow=hint.GetComponent<MysticBattleHint>()??Undo.AddComponent<MysticBattleHint>(hint.gameObject);follow.status=Find("BattleStatusText").GetComponent<TMP_Text>();
            Label("MysticHandTitle","KARTLARIN",content,0,62,900,42,25,Gold);
            var area=Find("CardArea");Place(area,content,0,-173,1436,390);
            var layout=area.GetComponent<HorizontalLayoutGroup>();Undo.RecordObject(layout,"Card layout");layout.spacing=25;layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=layout.childForceExpandHeight=false;layout.childAlignment=TextAnchor.MiddleCenter;
            var style=area.GetComponent<MysticBattleCards>()??Undo.AddComponent<MysticBattleCards>(area.gameObject);style.font=font;style.textMaterial=material;
            Label("MysticBattleFooter","KART SEÇ  /  İŞARETİ YAP  /  HAMLEYİ TAMAMLA",content,0,-426,1400,44,23,Lilac);
            var result=Find("ResultPanel");ClearImage(result);var ri=result.GetComponent<Image>();if(ri!=null)ri.color=new Color(.035f,.02f,.07f,.98f);
            Panel("MysticResultFrame",result,0,0,1160,740,Gold).transform.SetAsFirstSibling();
            Existing("WinnerText",result,0,222,1040,100,48);Existing("WeakSignsText",result,0,0,1030,270,27);
            Button(Find("RestartButton").GetComponent<Button>(),result,-230,-252,400,80,Teal);
            var main=result.GetComponentsInChildren<Button>(true).First(b=>b.name=="MainMenuButton");Button(main,result,230,-252,400,80,Gold);
            Undo.RecordObject(result.gameObject,"Result preview");result.gameObject.SetActive(false);Settings();Finish();
        }
        static void Health(int player,float x,Transform hud,Color accent)
        {
            Panel("MysticPlayer"+player,hud,x,303,560,142,accent);
            Existing("Player"+player+"HealthText",hud,x,336,505,43,26);
            var t=Find("Player"+player+"HPBar");Place(t,hud,x,286,484,26);var slider=t.GetComponent<Slider>();Undo.RecordObject(slider,"HP appearance");slider.interactable=false;
            foreach(var img in t.GetComponentsInChildren<Image>(true)){Undo.RecordObject(img,"HP appearance");img.sprite=null;img.color=img.transform==slider.fillRect?accent:new Color(.045f,.025f,.08f,1);img.raycastTarget=false;}
            Existing("Player"+player+"HPText",hud,x,251,400,27,19);
        }
    }
}

