using Godot;

public partial class CameraController : Camera3D
{
    public CarController Target;
    float yaw, dist = 7.5f;

    public override void _Ready() { Far = 3000f; Near = 0.2f; if (Target != null) yaw = Target.Yaw; }

    public override void _Process(double delta)
    {
        if (Target == null) return;
        float dt = (float)delta;
        float frac = Mathf.Clamp(Mathf.Abs(Target.ForwardSpeed) / Target.MaxSpeed, 0f, 1.4f);

        yaw = Mathf.LerpAngle(yaw, Target.Yaw, 1f - Mathf.Exp(-5f * dt));
        dist = Mathf.Lerp(dist, 7.5f + frac * 1.8f, 1f - Mathf.Exp(-3f * dt));

        Vector3 back = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        Vector3 tp = Target.GlobalPosition;
        GlobalPosition = tp + back * dist + Vector3.Up * 3.0f;
        LookAt(tp + Vector3.Up * 1.2f, Vector3.Up);
        Fov = Mathf.Lerp(Fov, 68f + frac * 18f + (Target.Boosting ? 8f : 0f), 1f - Mathf.Exp(-4f * dt));
    }
}
