using Godot;

namespace SantaDrift;

public partial class GarageMenu : Control
{
    public Race Race;
    public Sleigh Preview { get; private set; }
    public int SelectedRow { get; private set; }
    private readonly Label[] _values=new Label[6];
    private readonly Panel[] _rows=new Panel[6];
    private readonly string[] _titles={"PERSONATGE","COLOR DEL TRINEU","MODEL","ACABATS DELS PATINS","ADORN NADALENC","ANIMALS"};
    private Control _layout;
    private Label _caption;
    private Button _start;
    private float _rotation=.3f;
    private static StyleBoxFlat Box(Color color,Color border,int radius=14)=>new() {
        BgColor=color,BorderColor=border,BorderWidthBottom=1,BorderWidthLeft=1,BorderWidthRight=1,BorderWidthTop=1,
        CornerRadiusTopLeft=radius,CornerRadiusTopRight=radius,CornerRadiusBottomLeft=radius,CornerRadiusBottomRight=radius };
    private Label LabelAt(string text,Vector2 at,int size,Color color,Vector2? dimensions=null)
    {
        var label=new Label {Text=text,Position=at,Size=dimensions??new(600,35),MouseFilter=MouseFilterEnum.Ignore};
        label.AddThemeFontSizeOverride("font_size",size);label.AddThemeColorOverride("font_color",color);_layout.AddChild(label);return label;
    }
    private Button ButtonAt(string text,Vector2 at,Vector2 size,System.Action action,bool primary=false)
    {
        var button=new Button {Text=text,Position=at,Size=size,FocusMode=FocusModeEnum.None};
        button.AddThemeFontSizeOverride("font_size",primary?20:24);
        button.AddThemeStyleboxOverride("normal",Box(primary?Art.Red:new("213e51"),new("456173"),10));
        button.AddThemeStyleboxOverride("hover",Box(primary?new("f46571"):new("35647a"),Art.Gold,10));
        button.AddThemeStyleboxOverride("pressed",Box(new("487083"),Art.Ice,10));
        button.Pressed+=action;_layout.AddChild(button);return button;
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter=MouseFilterEnum.Ignore;
        _layout=new Control {Size=new(1280,720),MouseFilter=MouseFilterEnum.Ignore};AddChild(_layout);
        _layout.AddChild(new ColorRect {Color=new("0d202e"),Size=new(1280,720),MouseFilter=MouseFilterEnum.Ignore});
        LabelAt("SANTA DRIFT",new(52,27),15,Art.Ice);
        LabelAt("PREPARA EL TEU EQUIP",new(49,57),40,Art.Gold,new(1100,56));
        LabelAt("Tria qui porta les regnes. Dona un estil propi al teu Nadal.",new(52,118),18,new("abc3d2"));
        for(int i=0;i<6;i++)
        {
            int row=i;float y=171+i*65;
            var panel=new Panel {Position=new(52,y),Size=new(424,57),MouseFilter=MouseFilterEnum.Ignore};
            _layout.AddChild(panel);_rows[i]=panel;
            LabelAt(_titles[i],new(112,y+4),11,new("a6bdce"),new(300,17));
            _values[i]=LabelAt("",new(112,y+22),21,Colors.White,new(300,30));
            ButtonAt("‹",new(62,y+8),new(39,41),()=>Change(row,-1));
            ButtonAt("›",new(427,y+8),new(39,41),()=>Change(row,1));
        }
        var viewportContainer=new SubViewportContainer {Position=new(506,171),Size=new(722,382),Stretch=true};
        _layout.AddChild(viewportContainer);
        var viewport=new SubViewport {Size=new(722,382),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};viewportContainer.AddChild(viewport);
        var world=new Node3D();viewport.AddChild(world);
        world.AddChild(new WorldEnvironment {Environment=new Godot.Environment {BackgroundMode=Godot.Environment.BGMode.Color,
            BackgroundColor=new("173447"),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("c7e5f7"),AmbientLightEnergy=.6f}});
        world.AddChild(new DirectionalLight3D {RotationDegrees=new(-35,-30,0),LightEnergy=1.1f,ShadowEnabled=true});
        Art.Mesh(world,new CylinderMesh {TopRadius=5,BottomRadius=5.1f,Height=.16f,RadialSegments=64},new(0,-.16f,-1.2f),new("bbdce7"));
        Preview=new Sleigh {IsPlayer=true};world.AddChild(Preview);
        var camera=new Camera3D {Position=new(6,4.5f,-7),Fov=43,Current=true};world.AddChild(camera);camera.LookAt(new(0,.95f,-1.35f));
        viewportContainer.GuiInput+=input=> {
            if(input is InputEventMouseMotion motion && (motion.ButtonMask&MouseButtonMask.Left)!=0)_rotation+=motion.Relative.X*.01f;
        };
        LabelAt("VISTA 3D · ARROSSEGA PER GIRAR",new(526,183),12,Art.Ice,new(660,25));
        _caption=LabelAt("",new(525,564),22,Art.Gold,new(710,35));
        LabelAt("Totes les combinacions tenen les mateixes prestacions.",new(526,600),14,new("abc3d2"),new(710,27));
        LabelAt("↑ ↓ opció · ← → canvia · Ratolí per escollir",new(52,580),14,new("abc3d2"));
        LabelAt("WASD condueix · ESPAI derrapa · E regal · F habilitat",new(52,627),14,Colors.White);
        LabelAt("3 voltes · Temps final = temps − regals entregats",new(52,653),14,Art.Ice);
        _start=ButtonAt("ENTER · A LA GRAELLA!",new(864,638),new(364,54),()=>Race.BeginConfiguredRace(),true);
        ButtonAt("Modes",new(1100,40),new(128,45),()=>{if(Race.Online.Active){Race.RoomOpen=true;Race.Online.UpdateLocalStyle();}else Race.ModeScreen=true;});
        Refresh();
    }
    public void Change(int row,int direction)
    {
        SelectedRow=row;Race.Appearance.Cycle(row,direction);Race.Appearance.Apply(Race.Player);
        Refresh();Race.Sound.Cue("pickup");
    }
    public void HandleKey(Key key)
    {
        if(key==Key.Escape){if(Race.Online.Active){Race.Online.UpdateLocalStyle();Race.RoomOpen=true;}else Race.ModeScreen=true;return;}
        if(key==Key.Up||key==Key.W)SelectedRow=Mathf.PosMod(SelectedRow-1,6);
        if(key==Key.Down||key==Key.S)SelectedRow=(SelectedRow+1)%6;
        if(key==Key.Left||key==Key.A)Change(SelectedRow,-1);
        if(key==Key.Right||key==Key.D)Change(SelectedRow,1);
        if(key==Key.Enter)Race.BeginConfiguredRace();
        Highlight();
    }
    private void Highlight()
    {
        for(int i=0;i<6;i++)_rows[i].AddThemeStyleboxOverride("panel",Box(i==SelectedRow?new("294758"):new("172f40"),i==SelectedRow?Art.Gold:new("355365")));
    }
    public void Refresh()
    {
        Race.Appearance.Apply(Preview);
        for(int i=0;i<6;i++)_values[i].Text=GarageConfig.Options[i][Race.Appearance.Values[i]];
        _caption.Text=$"{GarageConfig.Options[0][Race.Appearance.Values[0]]} · {GarageConfig.Options[2][Race.Appearance.Values[2]]}";
        Highlight();
    }
    public override void _Process(double delta)
    {
        Visible=Race.GarageOpen;
        if(!Visible)return;
        _start.Text=Race.Online.Active?"ENTER · TORNA A LA SALA":"ENTER · A LA GRAELLA!";
        var size=GetViewportRect().Size;float scale=Mathf.Min(size.X/1280,size.Y/720);
        _layout.Scale=Vector2.One*scale;_layout.Position=(size-new Vector2(1280,720)*scale)/2;
        Preview.Rotation=new(0,_rotation,0);Preview.Team.Animate((float)delta,0,false,false);
    }
}
