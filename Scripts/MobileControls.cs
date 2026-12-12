using Godot;
using System.Collections.Generic;

// Multi-touch on-screen controls drawn by code
public partial class MobileControls : Control
{
    readonly Dictionary<int, Vector2> touches = new();
    Rect2 left, right, gas, brake, nitro, drift;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = OS.HasFeature("mobile") || DisplayServer.IsTouchscreenAvailable();
    }

    void Layout()
    {
        Vector2 s = Size;
        float b = Mathf.Min(s.X, s.Y) * 0.2f, m = b * 0.2f;
        left = new Rect2(m, s.Y - b - m, b, b);
        right = new Rect2(m * 2f + b, s.Y - b - m, b, b);
        gas = new Rect2(s.X - b * 1.3f - m, s.Y - b * 1.3f - m, b * 1.3f, b * 1.3f);
        brake = new Rect2(gas.Position.X - b - m, s.Y - b - m, b, b);
        nitro = new Rect2(gas.Position.X + b * 0.3f, gas.Position.Y - b * 0.9f - m, b, b * 0.9f);
        drift = new Rect2(brake.Position.X, brake.Position.Y - b * 0.9f - m, b, b * 0.9f);
    }

    bool Hit(Rect2 r) { foreach (var p in touches.Values) if (r.HasPoint(p)) return true; return false; }

    void Refresh()
    {
        Layout();
        bool l = Hit(left), r = Hit(right);
        TouchInput.Steer = (r ? 1f : 0f) - (l ? 1f : 0f);
        TouchInput.Gas = Hit(gas);
        TouchInput.Brake = Hit(brake);
        TouchInput.Nitro = Hit(nitro);
        TouchInput.Drift = Hit(drift);
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventScreenTouch t)
        {
            if (t.Pressed) touches[t.Index] = t.Position; else touches.Remove(t.Index);
        }
        else if (e is InputEventScreenDrag d) touches[d.Index] = d.Position;
        else return;
        Refresh();
    }

    public override void _Process(double delta) { QueueRedraw(); }

    void Btn(Rect2 r, string text, Color c, bool down)
    {
        c.A = down ? 0.65f : 0.3f;
        DrawRect(r, c, true);
        DrawRect(r, new Color(1, 1, 1, 0.6f), false, 3f);
        var font = ThemeDB.FallbackFont;
        int fs = (int)(r.Size.Y * 0.28f);
        DrawString(font, new Vector2(r.Position.X, r.GetCenter().Y + fs * 0.35f), text, HorizontalAlignment.Center, r.Size.X, fs, Colors.White);
    }

    public override void _Draw()
    {
        Layout();
        Btn(left, "<", new Color(1, 1, 1), Hit(left));
        Btn(right, ">", new Color(1, 1, 1), Hit(right));
        Btn(gas, "GAS", new Color(0.1f, 0.9f, 0.2f), Hit(gas));
        Btn(brake, "BRAKE", new Color(0.95f, 0.15f, 0.15f), Hit(brake));
        Btn(nitro, "NITRO", new Color(0.1f, 0.7f, 1f), Hit(nitro));
        Btn(drift, "DRIFT", new Color(1f, 0.7f, 0.1f), Hit(drift));
    }
}
