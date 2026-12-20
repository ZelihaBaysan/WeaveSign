using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace WeaveSign.UI.Battle
{
    // Read-only presentation: never writes health, turn state or recognition results.
    [RequireComponent(typeof(CanvasRenderer))]
    public class PixelDuelStage : MaskableGraphic
    {
        public BattleManager battle;
        public bool leftFemale, rightFemale;
        public int previewPlayer;
        public TMP_Text leftNumber,rightNumber;
        public int EffectPlayer {get;private set;}
        public int EffectAmount {get;private set;}
        public int EffectCount {get;private set;}
        int health1,health2,activePlayer=1;
        bool initialized;
        string lastStatus="";
        float effectStarted=-10;
        readonly Color teal=new Color(.13f,.85f,.74f),purple=new Color(.65f,.43f,1),ink=new Color(.055f,.055f,.15f);
        static readonly string[] Hero={
            "      HHHHHH        ",
            "     HHHHHHHH       ",
            "    HHHHHHHHHH      ",
            "    HHSSSSSSSH      ",
            "    HSSSSSSSSS      ",
            "    HSSSSISISS      ",
            "     SSSSSSSSS      ",
            "      SSSSSSS       ",
            "       SSSS         ",
            "     DDDCCDDD       ",
            "    DCCCCCCCCD      ",
            "   DCCCCCCCCCCD     ",
            "   DCCCLLCCLCCD     ",
            "   DCCCLLCCLCCD     ",
            "   DCCCLLCCLCCD     ",
            "   DSSCCCCCCSSD     ",
            "   SSSCCCCCCSSS     ",
            "   SSSCCCCCCSSS     ",
            "     DDDDDDDD       ",
            "     PPPPPPPP       ",
            "     PPPPPPPP       ",
            "     PPP  PPP       ",
            "     PPP  PPP       ",
            "     PPP  PPP       ",
            "     PPP  PPP       ",
            "    BBBB  BBBB      ",
            "    BBBB  BBBBB     ",
            "    LLLL  LLLLL     "};
        public void ObserveHealth(int first,int second)
        {
            if(!initialized){health1=first;health2=second;initialized=true;return;}
            if(first!=health1)ShowEffect(1,first-health1);
            if(second!=health2)ShowEffect(2,second-health2);
            health1=first;health2=second;
        }
        public void ShowEffect(int player,int amount)
        {
            EffectPlayer=player;EffectAmount=amount;EffectCount++;effectStarted=Time.unscaledTime;
            if(leftNumber)leftNumber.text="";if(rightNumber)rightNumber.text="";
            var label=player==1?leftNumber:rightNumber;
            if(label){label.text=amount==0?"CAN DOLU":(amount>0?"+":"")+amount;label.color=amount<0?new Color(1,.48f,.54f):teal;}
            SetVerticesDirty();
        }
        void LateUpdate()
        {
            if(battle)
            {
                int previousTurn=activePlayer;
                ObserveHealth(battle.player1Health,battle.player2Health);
                string status=battle.battleStatusText?battle.battleStatusText.text:"";
                if(status!=lastStatus&&status.Contains("CAN: +0"))ShowEffect(previousTurn,0);
                lastStatus=status;
                if(battle.turnText)activePlayer=battle.turnText.text.Contains("OYUNCU 2")?2:1;
            }
            float elapsed=Time.unscaledTime-effectStarted;
            foreach(var label in new[]{leftNumber,rightNumber})
                if(label){var p=label.rectTransform.anchoredPosition;p.y=265+Mathf.Clamp01(elapsed/1.25f)*55;label.rectTransform.anchoredPosition=p;label.alpha=1-Mathf.Clamp01((elapsed-.7f)/.65f);}
            SetVerticesDirty();
        }
        void Box(VertexHelper vh,float x,float y,float w,float h,Color c)
        {
            var r=rectTransform.rect;float sx=r.width/(previewPlayer>0?360:1920),sy=r.height/(previewPlayer>0?360:1080);int n=vh.currentVertCount;
            float a=r.center.x+x*sx,b=r.center.y+y*sy;
            vh.AddVert(new Vector2(a,b),c,Vector2.zero);vh.AddVert(new Vector2(a+w*sx,b),c,Vector2.zero);
            vh.AddVert(new Vector2(a+w*sx,b+h*sy),c,Vector2.zero);vh.AddVert(new Vector2(a,b+h*sy),c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        void Person(VertexHelper vh,int player,float x,float t)
        {
            Color accent=player==1?teal:purple;
            Box(vh,x-104,-56,208,13,new Color(.04f,.035f,.13f,.75f));
            Box(vh,x-85,-49,170,5,activePlayer==player?accent:new Color(.36f,.34f,.52f,.5f));
            bool hit=EffectAmount<0&&EffectPlayer==player&&t>.35f&&t<.8f;
            bool attack=EffectAmount<0&&EffectPlayer!=player&&t>=0&&t<.65f;
            if(attack)x+=(player==1?1:-1)*Mathf.Sin(t/.65f*Mathf.PI)*75;
            if(hit)x+=Mathf.Sin(t*80)*8;
            float bounce=Mathf.Round(Mathf.Sin(Time.unscaledTime*2.6f+player)*1.4f)*2;
                        bool female=player==1?leftFemale:rightFemale;
            if(female)
            {
                var hair=new Color(.23f,.10f,.13f);
                Box(vh,x-52,73+bounce,24,109,hair);Box(vh,x+24,73+bounce,24,109,hair);
                Box(vh,x-44,177+bounce,80,16,hair);
                Box(vh,x+(player==1?-61:37),157+bounce,24,16,accent);
            }
            for(int row=0;row<Hero.Length;row++)for(int col=0;col<Hero[row].Length;col++)
            {
                char p=Hero[row][col];if(p==' ')continue;
                Color c=p=='H'?new Color(.11f,.08f,.14f):p=='S'?new Color(.94f,.68f,.49f):p=='I'?ink:p=='C'?accent:p=='L'?new Color(.83f,.96f,1):p=='P'?new Color(.18f,.20f,.32f):ink;
                if(female&&p=='H')c=new Color(.23f,.10f,.13f);
                if(hit)c=Color.Lerp(c,Color.white,.6f);
                int column=player==1?col:19-col;
                Box(vh,x+(column-10)*8,-39+(27-row)*8+bounce,8,8,c);
            }
            if(attack){float dir=player==1?1:-1;Box(vh,x+(dir>0?46:-94),81+bounce,48,17,accent);Box(vh,x+(dir>0?94:-110),81+bounce,16,17,new Color(.94f,.68f,.49f));}
            if(EffectAmount>=0&&EffectPlayer==player&&t>=0&&t<1.3f)
            {
                for(int i=0;i<7;i++){float px=x-100+i*31,py=-20+Mathf.Repeat(t*155+i*37,230);Color c=teal;c.a=1-t/1.4f;Box(vh,px-9,py,26,8,c);Box(vh,px,py-9,8,26,c);}
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();float t=Time.unscaledTime-effectStarted;
            if(previewPlayer>0){Person(vh,previewPlayer,0,-10);return;}
            Person(vh,1,-440,t);Person(vh,2,440,t);
            if(EffectAmount<0&&t>=.12f&&t<.48f)
            {
                float start=EffectPlayer==2?-355:355,end=-start;
                float x=Mathf.Lerp(start,end,(t-.12f)/.36f);Color c=EffectPlayer==2?teal:purple;
                Box(vh,x-25,80,50,18,c);Box(vh,x-12,72,24,34,Color.white);
            }
            if(EffectAmount<0&&t>=.45f&&t<.8f)
            {
                float x=EffectPlayer==1?-440:440;
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;float d=30+(t-.45f)*210;Box(vh,x+Mathf.Cos(a)*d,90+Mathf.Sin(a)*d,12,12,new Color(1,.75f,.4f));}
            }
        }
    }
}

