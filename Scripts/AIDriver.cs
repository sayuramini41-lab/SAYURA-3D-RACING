using Godot;

// AI follows the track centerline, brakes before corners, uses nitro on straights
public partial class AIDriver : Node
{
    public CarController Car;
    public RoadGenerator Road;
    public float Skill = 0.9f;
    public float LaneOffset = 0f;
    int idx;

    public override void _Ready() { idx = Road.NearestIndex(Car.GlobalPosition); }

    public override void _PhysicsProcess(double delta)
    {
        int n = RoadGenerator.Count;
        idx = Road.NearestIndex(Car.GlobalPosition, idx);
        float speed = Car.ForwardSpeed;

        int look = 6 + (int)(Mathf.Max(speed, 0f) * 0.18f);
        int ti = (idx + look) % n;
        Vector3 target = Road.Points[ti] + Road.Right(ti) * LaneOffset;
        Vector3 local = Car.ToLocal(target);
        float ang = Mathf.Atan2(local.X, -local.Z);
        Car.Steer = Mathf.Clamp(ang * 2.2f, -1f, 1f);

        int ci = (idx + look * 3) % n;
        float curve = Mathf.Abs(Road.Tangents[idx].SignedAngleTo(Road.Tangents[ci], Vector3.Up));
        float targetSpeed = Mathf.Lerp(Car.MaxSpeed * Skill, 22f, Mathf.Clamp(curve, 0f, 1f));

        Car.Throttle = speed < targetSpeed ? 1f : 0f;
        Car.Brake = speed > targetSpeed + 4f ? 0.6f : 0f;
        Car.NitroOn = curve < 0.1f && Car.Nitro > 40f && speed > 20f;
    }
}
