using Godot;

public partial class UIManager : CanvasLayer
{
    const string LinesShader = @"
shader_type canvas_item;
uniform float intensity = 0.0;
float ln_hash(float x) { return fract(sin(x * 127.1) * 43758.5453); }
void fragment() {
    vec2 uv = UV - 0.5;
    float r = length(uv);
    float a = atan(uv.y, uv.x);
    float l = ln_hash(floor(a * 60.0) + floor(TIME * 20.0) * 7.0);
    float m = smoothstep(0.25, 0.75, r) * step(0.85, l) * intensity;
    COLOR = vec4(1.0, 1.0, 1.0, m * 0.35);
}";

    public CarController Player;
    Label speed, lap, pos, time, banner;
    ProgressBar nitro;
    ShaderMaterial lines;

    Label MakeLabel(int size, HorizontalAlignment align)
    {
        var l = new Label
        {
            HorizontalAlignment = align,
            LabelSettings = new LabelSettings { FontSize = size, FontColor = Colors.White, OutlineSize = 8, OutlineColor = Colors.Black }
        };
        AddChild(l);
        return l;
    }

    static void Place(Control c, float al, float ar, float at, float ab, float ol, float ot, float orr, float ob)
    {
        c.AnchorLeft = al; c.AnchorRight = ar; c.AnchorTop = at; c.AnchorBottom = ab;
        c.OffsetLeft = ol; c.OffsetTop = ot; c.OffsetRight = orr; c.OffsetBottom = ob;
    }

    public override void _Ready()
    {
        lines = new ShaderMaterial { Shader = new Shader { Code = LinesShader } };
        var rect = new ColorRect { Color = Colors.White, Material = lines, MouseFilter = Control.MouseFilterEnum.Ignore };
        Place(rect, 0, 1, 0, 1, 0, 0, 0, 0);
        AddChild(rect);

        speed = MakeLabel(48, HorizontalAlignment.Center);
        Place(speed, 0.3f, 0.7f, 1, 1, 0, -120, 0, -55);
        lap = MakeLabel(34, HorizontalAlignment.Left);
        Place(lap, 0, 0, 0, 0, 20, 12, 400, 60);
        pos = MakeLabel(34, HorizontalAlignment.Left);
        Place(pos, 0, 0, 0, 0, 20, 56, 400, 104);
        time = MakeLabel(28, HorizontalAlignment.Right);
        Place(time, 1, 1, 0, 0, -400, 12, -20, 60);
        banner = MakeLabel(96, HorizontalAlignment.Center);
        Place(banner, 0, 1, 0, 0, 0, 70, 0, 230);

        nitro = new ProgressBar { MinValue = 0, MaxValue = 100, ShowPercentage = false };
        nitro.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = new Color(0.1f, 0.75f, 1f) });
        nitro.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.5f) });
        Place(nitro, 0.33f, 0.67f, 1, 1, 0, -48, 0, -24);
        AddChild(nitro);

        AddChild(new MobileControls());
    }

    public void SetLap(string t) => lap.Text = t;
    public void SetPos(string t) => pos.Text = t;
    public void SetTime(string t) => time.Text = t;
    public void SetBanner(string t) => banner.Text = t;

    public override void _Process(double delta)
    {
        if (Player == null) return;
        speed.Text = $"{(int)Mathf.Abs(Player.ForwardSpeed * 3.6f)} km/h";
        nitro.Value = Player.Nitro;
        float f = Mathf.Clamp(Mathf.Abs(Player.ForwardSpeed) / Player.MaxSpeed, 0f, 1.4f);
        lines.SetShaderParameter("intensity", Player.Boosting ? 1f : Mathf.Max(0f, f - 0.7f) * 1.5f);
    }
}
