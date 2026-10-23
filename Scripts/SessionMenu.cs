using Godot;
using System.Linq;

namespace SantaDrift;

public partial class SessionMenu : Control
{
    public Race Race;
    private Control _layout,_modes,_room,_pause;
    private LineEdit _name,_address,_port;
    private OptionButton _circuit;
    private Label _status,_roomTitle,_roomCircuit,_roomStatus,_roomAddress;
    private readonly Label[] _players=new Label[Race.MaxRacers];
    private Button _ready,_start,_customize;
    private static readonly Color Ink=new("0d202e"),Muted=new("abc3d2");
    private static StyleBoxFlat Style(Color color)=>new() {BgColor=color,CornerRadiusTopLeft=14,CornerRadiusTopRight=14,CornerRadiusBottomLeft=14,CornerRadiusBottomRight=14};
    private Label Text(Control parent,string text,float x,float y,int size=20,Color? color=null,float width=1100)
    {
        var label=new Label {Text=text,Position=new(x,y),Size=new(width,36),MouseFilter=MouseFilterEnum.Ignore};
        label.AddThemeFontSizeOverride("font_size",size);label.AddThemeColorOverride("font_color",color??Colors.White);parent.AddChild(label);return label;
    }
    private Button Button(Control parent,string text,float x,float y,float width,System.Action action,bool primary=false)
    {
        var button=new Button {Text=text,Position=new(x,y),Size=new(width,50),FocusMode=FocusModeEnum.None};
        button.AddThemeFontSizeOverride("font_size",18);button.AddThemeStyleboxOverride("normal",Style(primary?Art.Red:new("294758")));
        button.AddThemeStyleboxOverride("hover",Style(primary?new("f46571"):new("3c697e")));
        button.AddThemeStyleboxOverride("disabled",Style(new("182e3a")));button.Pressed+=action;parent.AddChild(button);return button;
    }
    private LineEdit Field(Control parent,string value,float x,float y,float width)
    {
        var field=new LineEdit {Text=value,Position=new(x,y),Size=new(width,44),MaxLength=253};
        field.AddThemeFontSizeOverride("font_size",18);parent.AddChild(field);return field;
    }
    private Control Page()
    {
        var page=new Control {Size=new(1280,720),MouseFilter=MouseFilterEnum.Ignore};_layout.AddChild(page);return page;
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);MouseFilter=MouseFilterEnum.Ignore;
        _layout=new Control {Size=new(1280,720),MouseFilter=MouseFilterEnum.Ignore};AddChild(_layout);
        _layout.AddChild(new ColorRect {Size=new(1280,720),Color=Ink,MouseFilter=MouseFilterEnum.Ignore});
        _modes=Page();_room=Page();_pause=Page();
        Text(_modes,"SANTA DRIFT",52,30,16,Art.Ice);
        Text(_modes,"COM VOLS JUGAR?",49,68,43,Art.Gold);
        Text(_modes,"Prepara el teu equip i corre per repartir el Nadal.",52,129,19,Muted);
        Text(_modes,"LOCAL",52,202,30,Art.Ice);
        Text(_modes,"Tu contra set rivals de la màquina.",52,247,18,Muted,430);
        Text(_modes,"CIRCUIT",52,309,13,Art.Gold);
        _circuit=new OptionButton {Position=new(52,348),Size=new(420,48)};
        _circuit.AddThemeFontSizeOverride("font_size",20);
        foreach(var name in SnowTrack.CircuitNames)_circuit.AddItem(name);_modes.AddChild(_circuit);
        Button(_modes,"LOCAL · PERSONALITZA I CORRE",52,438,420,()=>Race.ChooseLocal(_circuit.Selected),true);
        Text(_modes,"Sense connexió · Un jugador en aquest equip",52,504,15,Muted,440);
        Text(_modes,"ONLINE · SALA",540,202,30,Art.Ice);
        Text(_modes,$"De 2 a {Race.MaxRacers} jugadors · Circuit aleatori per a tothom",540,247,18,Muted,680);
        Text(_modes,"EL TEU NOM",540,302,13,Art.Gold);Text(_modes,"PORT DE LA SALA",1032,302,13,Art.Gold,200);
        _name=Field(_modes,"Noel",540,339,460);_name.MaxLength=20;
        _port=Field(_modes,OnlineSession.DefaultPort.ToString(),1032,339,196);_port.MaxLength=5;
        Text(_modes,"ADREÇA DE L'AMFITRIÓ · PER UNIR-T'HI",540,397,13,Art.Gold);
        _address=Field(_modes,"127.0.0.1",540,434,688);
        Button(_modes,"CREA UNA SALA",540,505,330,()=>Connect(true),true);
        Button(_modes,"UNEIX-T'HI",898,505,330,()=>Connect(false));
        Text(_modes,"A la mateixa xarxa: IP local. Des de fora: IP pública i port UDP accessible.",540,574,14,Muted,700);
        _status=Text(_modes,"",52,637,17,Art.Gold,1176);_status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Text(_room,"SANTA DRIFT · ONLINE",52,30,16,Art.Ice);
        _roomTitle=Text(_room,"SALA DE NADAL",49,70,40,Art.Gold);
        _roomCircuit=Text(_room,"Circuit aleatori",52,132,22,Art.Ice);
        _roomAddress=Text(_room,"",52,171,15,Muted);
        // Vuit places en dues columnes.
        for(int i=0;i<Race.MaxRacers;i++)
        {
            float x=52+(i/4)*596,y=222+(i%4)*68;
            var panel=new Panel {Position=new(x,y),Size=new(580,58),MouseFilter=MouseFilterEnum.Ignore};
            panel.AddThemeStyleboxOverride("panel",Style(new("203a4c")));_room.AddChild(panel);
            _players[i]=Text(_room,"",x+18,y+11,17,Colors.White,550);
        }
        _roomStatus=Text(_room,"",52,503,18,Art.Gold,1176);
        Text(_room,"Els llocs lliures els ocuparà la màquina. L'amfitrió inicia quan tothom està preparat.",52,557,16,Muted);
        Button(_room,"SURT DE LA SALA",52,628,240,()=>Race.Online.Leave());
        _customize=Button(_room,"PERSONALITZA",318,628,250,()=>{Race.Online.UpdateLocalStyle();Race.RoomOpen=false;Race.Garage.Refresh();});
        _ready=Button(_room,"PREPARAT",594,628,260,()=>Race.Online.ToggleReady());
        _start=Button(_room,"INICIA LA CURSA",880,628,348,()=>Race.Online.StartRoomRace(),true);
        Text(_pause,"OPCIONS ONLINE",365,220,37,Art.Gold);
        Text(_pause,"La cursa continua mentre tens aquest menú obert.",365,295,18,Muted,700);
        Button(_pause,"CONTINUA · ESC",365,369,550,()=>Race.OnlineMenuOpen=false,true);
        Button(_pause,"SURT DE LA SALA",365,441,550,()=>Race.Online.Leave());
    }
    private void Connect(bool host)
    {
        _name.ReleaseFocus();_address.ReleaseFocus();_port.ReleaseFocus();
        if(!int.TryParse(_port.Text,out int port)||port<1024||port>65535){Race.Online.Status="El port ha de ser un número entre 1024 i 65535.";return;}
        var result=host?Race.Online.Host(_name.Text,port):Race.Online.Join(_address.Text,_name.Text,port);
        if(result==Error.InvalidParameter)Race.Online.Status="Revisa l'adreça i el port de la sala.";
    }
    public override void _Process(double delta)
    {
        Visible=Race.ModeScreen||Race.RoomOpen||Race.OnlineMenuOpen;
        if(!Visible)return;
        var size=GetViewportRect().Size;float scale=Mathf.Min(size.X/1280,size.Y/720);
        _layout.Scale=Vector2.One*scale;_layout.Position=(size-new Vector2(1280,720)*scale)/2;
        _modes.Visible=Race.ModeScreen;_room.Visible=Race.RoomOpen&&!Race.OnlineMenuOpen;_pause.Visible=Race.OnlineMenuOpen;
        _status.Text=Race.Online.Status;
        if(!_room.Visible)return;
        var online=Race.Online;
        _roomTitle.Text=online.IsHost?$"SALA DE {online.LocalName.ToUpper()}":"SALA DE NADAL";
        _roomCircuit.Text=$"CIRCUIT SORTEJAT · {SnowTrack.CircuitNames[online.Circuit]}";
        _roomAddress.Text=$"{(online.IsHost?online.HostAddresses:online.Address)} · Port UDP {online.Port} · {online.Players.Count}/{Race.MaxRacers} jugadors";
        foreach(int i in Enumerable.Range(0,Race.MaxRacers))
        {
            var player=online.Players.FirstOrDefault(p=>p.Slot==i);
            _players[i].Text=player==null?$"{i+1}.  Màquina · Plaça lliure":$"{i+1}.  {player.Name} {(player.Slot==online.LocalSlot?"(tu)":"")} · {GarageConfig.Options[0][player.Style[0]]} · {(player.Ready?"PREPARAT":"Preparant…")}";
            _players[i].Modulate=player?.Ready==true?Art.Ice:Colors.White;
        }
        _roomStatus.Text=online.Status;
        var local=online.Players.FirstOrDefault(p=>p.Slot==online.LocalSlot);
        _ready.Text=local?.Ready==true?"ENCARA NO ESTIC A PUNT":"ESTIC PREPARAT";
        _ready.Disabled=online.Connecting||local==null||online.StylePending;
        _customize.Disabled=online.Connecting||local==null;
        _start.Text=online.IsHost?"INICIA LA CURSA":"ESPERANT L'AMFITRIÓ";_start.Disabled=!online.CanStart;
    }
}
