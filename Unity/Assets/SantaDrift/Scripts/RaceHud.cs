using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Linq;

namespace SantaDrift.UnityDemo
{
    public sealed class RaceHud : MonoBehaviour
    {
        public DemoRace Race;
        private Transform canvas,game,menu,results,pause;
        private Font font;
        private Text speed,gifts,lap,clock,place,drift,toast,resultTable,resultTitle;
        private Image toastPanel;
        private readonly Image[] meters=new Image[3];
        private Button replay;
        private static Sprite rounded;
        private readonly Color ink=new Color(.045f,.115f,.17f,.91f),muted=new Color(.68f,.81f,.88f),gold=new Color(1,.83f,.46f),ice=new Color(.48f,.91f,1);
        private RectTransform Rect(GameObject go,Transform parent,float x,float y,float w,float h)
        {
            var rect=go.GetComponent<RectTransform>()??go.AddComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
        }
        private Image Panel(Transform parent,float x,float y,float w,float h,Color? color=null)
        {
            var go=new GameObject("Panel",typeof(RectTransform),typeof(Image));Rect(go,parent,x,y,w,h);
            var image=go.GetComponent<Image>();image.sprite=rounded;image.type=Image.Type.Sliced;image.color=color??ink;image.raycastTarget=false;return image;
        }
        private Text Label(Transform parent,string text,float x,float y,float w,float h,int size,Color? color=null,TextAnchor anchor=TextAnchor.UpperLeft)
        {
            var go=new GameObject(text.Length<25?text:"Label",typeof(RectTransform),typeof(Text));Rect(go,parent,x,y,w,h);
            var label=go.GetComponent<Text>();label.font=font;label.text=text;label.fontSize=size;label.color=color??Color.white;label.alignment=anchor;label.raycastTarget=false;label.horizontalOverflow=HorizontalWrapMode.Wrap;return label;
        }
        private Button Button(Transform parent,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
        {
            var image=Panel(parent,x,y,w,h,new Color(.89f,.21f,.31f));image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            var colors=button.colors;colors.highlightedColor=new Color(1,.85f,.88f);colors.pressedColor=new Color(.75f,.6f,.65f);button.colors=colors;
            Label(image.transform,text,10,0,w-20,h,21,Color.white,TextAnchor.MiddleCenter);return button;
        }
        private Transform Group(string name)
        {
            var go=new GameObject(name,typeof(RectTransform));Rect(go,canvas,0,0,1280,720);return go.transform;
        }
        private void Start()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(!rounded)
            {
                var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);texture.name="Rounded UI panel";
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {
                    float dx=Mathf.Max(0,Mathf.Abs(x-31.5f)-17),dy=Mathf.Max(0,Mathf.Abs(y-31.5f)-17);
                    texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(15-Mathf.Sqrt(dx*dx+dy*dy))));
                }
                texture.Apply();rounded=Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(24,24,24,24));
            }
            var canvasGo=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvasGo.transform.SetParent(transform,false);canvas=canvasGo.transform;
            canvasGo.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            if(!FindFirstObjectByType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            game=Group("Race HUD");menu=Group("Start menu");results=Group("Results");pause=Group("Pause");
            Panel(game,24,22,275,80);Label(game,"SANTA DRIFT",42,35,240,34,26,gold);Label(game,"POLAR SPRINT · UNITY / URP",42,74,250,20,12,muted);
            Panel(game,317,22,190,80);lap=Label(game,"",336,43,160,48,22);
            Panel(game,524,22,224,80);clock=Label(game,"",544,38,195,48,29,gold);
            Panel(game,765,22,298,80);gifts=Label(game,"",786,37,260,50,29,gold);
            Panel(game,1080,22,176,80);place=Label(game,"",1099,35,150,50,32);
            Panel(game,24,560,250,132);speed=Label(game,"0",44,574,150,70,55);Label(game,"km/h",182,609,72,30,18,muted);Label(game,"W / ↑ accelera · S / ↓ frena",44,661,220,22,12,muted);
            Panel(game,390,601,500,91);drift=Label(game,"ESPAI + GIR · DERRAPA",412,615,456,29,17,ice);
            for(int i=0;i<3;i++)
            {
                Panel(game,412+i*151,658,140,6,new Color(.2f,.32f,.4f));meters[i]=Panel(game,412+i*151,658,0,6,i==0?ice:i==1?gold:new Color(1,.3f,.4f));
            }
            Panel(game,968,584,288,108);Label(game,"E · LLANÇA UN REGAL",988,602,250,29,20,gold);Label(game,"Cada tret costa 1 regal.\nRecull els que cauen dels rivals.",988,641,250,43,14,muted);
            Label(game,"A / D gira · ESPAI derrapa i allibera per impulsar · R recol·loca · M so · ESC pausa",305,699,650,20,11,muted,TextAnchor.MiddleCenter);
            toastPanel=Panel(game,365,124,550,44,new Color(.04f,.1f,.16f,.8f));toast=Label(toastPanel.transform,"",10,0,530,44,19,gold,TextAnchor.MiddleCenter);
            Panel(menu,0,0,1280,720,new Color(.025f,.07f,.12f,.3f));
            Label(menu,"UNA CURSA AL POL NORD",74,147,620,30,17,ice);
            Label(menu,"SANTA\nDRIFT",66,190,650,190,82,gold);
            Label(menu,"Porta el Nadal a la meta.",74,402,620,54,30);
            Label(menu,"Corre, derrapa i dispara regals.\nConserva'n tants com puguis per guanyar.",76,464,580,75,20,new Color(.85f,.94f,1));
            Panel(menu,748,158,452,416);
            Label(menu,"PROTOTIP WEB · UNIVERSAL RP",776,184,400,25,13,ice);
            Label(menu,"POLAR SPRINT",776,229,400,54,37,gold);
            Label(menu,"1 circuit nevat · 4 trineus · 3 voltes\n\nWASD o fletxes per conduir\nEspai + gir per derrapar\nDeixa anar Espai per fer un turbo\nE per llançar un regal",778,296,396,180,18);
            Button(menu,"COMENÇA LA CURSA · ENTER",776,489,396,59,()=>Race.Begin());
            Label(menu,"Cada regal entregat resta 1 segon al temps final.",76,637,1030,35,18,gold);
            Panel(results,227,124,826,480);
            resultTitle=Label(results,"REPARTIMENT COMPLETAT",259,152,760,56,32,gold,TextAnchor.MiddleCenter);
            Label(results,"TEMPS FINAL = TEMPS − REGALS ENTREGATS",265,221,748,32,16,ice,TextAnchor.MiddleCenter);
            resultTable=Label(results,"",275,280,730,206,23);
            replay=Button(results,"TORNA A CÓRRER · ENTER",350,513,580,58,()=>Race.Begin());
            Panel(pause,360,224,560,280);Label(pause,"PAUSA",390,251,500,62,43,gold,TextAnchor.MiddleCenter);
            Button(pause,"CONTINUA · ESC",400,338,480,57,()=>Race.Paused=false);
            Button(pause,"TORNA AL MENÚ",400,414,480,57,()=>Race.ResetRace());
        }
        private static string TimeLabel(float value)=>$"{(int)value/60:00}:{value%60:00.00}";
        private void Update()
        {
            if(!canvas||Race.Racers.Count==0)return;var player=Race.Player;
            game.gameObject.SetActive(Race.Started);menu.gameObject.SetActive(!Race.Started);pause.gameObject.SetActive(Race.Paused);results.gameObject.SetActive(player.FinishTime>=0);
            speed.text=Mathf.RoundToInt(player.Speed*3.6f).ToString();lap.text=$"VOLTA  {Mathf.Min(player.Laps+1,DemoRace.TotalLaps)} / {DemoRace.TotalLaps}";clock.text=TimeLabel(Race.Elapsed);gifts.text=$"{player.Cargo} REGALS";place.text=$"{Race.Place} / 4";
            int level=player.DriftLevel;drift.text=player.Boost>0?"IMPULS! SOM-HI, EQUIP!":player.Drifting?level>0?$"NIVELL {level} · DEIXA ANAR ESPAI":"CARREGANT DERRAPATGE…":"ESPAI + GIR · DERRAPA";
            float[] levels={0,.75f,1.5f,2.4f};for(int i=0;i<3;i++){var rect=meters[i].rectTransform;rect.sizeDelta=new Vector2(140*Mathf.Clamp01((player.Charge-levels[i])/(levels[i+1]-levels[i])),6);}
            bool count=Race.Started&&Race.Countdown>-.6f&&player.FinishTime<0;
            toastPanel.gameObject.SetActive(count||Race.MessageTime>0);
            toast.text=count?Race.Countdown>0?$"PREPARA'T… {Mathf.CeilToInt(Race.Countdown)}":"SOM-HI!":Race.Message;
            if(player.FinishTime>=0)
            {
                resultTitle.text=Race.Finished?Race.Standings[0]==player?"BON NADAL, CAMPIÓ!":"REPARTIMENT COMPLETAT":"HAS ARRIBAT! · ESPERANT ELS RIVALS";
                resultTable.text=string.Join("\n\n",Race.Standings.Select((r,i)=>$"{i+1}. {r.Name.PadRight(12)}  "+(r.FinishTime>=0?$"{TimeLabel(r.FinishTime)}   −{r.Delivered} regals   = {r.Score:0.00} s":"En cursa…")));
                replay.interactable=Race.Finished;
            }
        }
    }
}
