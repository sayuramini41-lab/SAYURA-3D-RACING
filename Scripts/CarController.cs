using Godot;

// Arcade car physics: grip, drift, nitro, off-road slowdown, barrier collision, smoke
public partial class CarController : Node3D
{
    public CarModel Model;
    public RoadGenerator Road;
    public bool IsPlayer;
    public bool CanDrive;

    public float Throttle, Brake, Steer;
    public bool NitroOn, Drift;

    public float MaxSpeed = 55f, Accel = 30f, BrakeForce = 45f;
    public float Nitro = 100f;
    public float Yaw;
    public Vector3 Velocity;
    public float ForwardSpeed;
    public bool Boosting;

    float steerSmooth;
    int roadIdx;
    CpuParticles3D smokeL, smokeR;

    CpuParticles3D MakeSmoke(Vector3 pos)
    {
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            VertexColorUseAsAlbedo = true,
            AlbedoColor = Colors.White
        };
        var p = new CpuParticles3D
        {
            Emitting = false, Amount = 30, Lifetime = 0.9f,
            Direction = new Vector3(0, 1, 0), Spread = 35f,
            InitialVelocityMin = 0.5f, InitialVelocityMax = 2f,
            Gravity = new Vector3(0, 0.5f, 0),
            ScaleAmountMin = 0.9f, ScaleAmountMax = 1.8f,
            Position = pos, LocalCoords = false,
            Mesh = new QuadMesh { Size = new Vector2(1, 1), Material = mat },
            ColorRamp = new Gradient
            {
                Colors = new[] { new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0f) },
                Offsets = new[] { 0f, 1f }
            }
        };
        AddChild(p);
        return p;
    }

    public override void _Ready()
    {
        Rotation = new Vector3(0, Yaw, 0);
        if (Road != null) roadIdx = Road.NearestIndex(Position);
        smokeL = MakeSmoke(new Vector3(-0.95f, 0.25f, 1.4f));
        smokeR = MakeSmoke(new Vector3(0.95f, 0.25f, 1.4f));
    }

    void ReadPlayerInput()
    {
        bool left = Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left);
        bool right = Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right);
        float s = (right ? 1f : 0f) - (left ? 1f : 0f);
        if (TouchInput.Steer != 0f) s = TouchInput.Steer;
        Steer = s;
        Throttle = (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up) || TouchInput.Gas) ? 1f : 0f;
        Brake = (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down) || TouchInput.Brake) ? 1f : 0f;
        NitroOn = Input.IsKeyPressed(Key.Shift) || TouchInput.Nitro;
        Drift = Input.IsKeyPressed(Key.Space) || TouchInput.Drift;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (IsPlayer) ReadPlayerInput();

        float thr = CanDrive ? Throttle : 0f;
        float brk = CanDrive ? Brake : 0f;
        float st = CanDrive ? Steer : 0f;
        bool wantNitro = CanDrive && NitroOn;

        steerSmooth = Mathf.MoveToward(steerSmooth, st, (Mathf.IsZeroApprox(st) ? 7f : 4.5f) * dt);

        // ---- steering / yaw ----
        Vector3 fwd = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        float vf0 = Velocity.Dot(fwd);
        bool drifting = Drift && CanDrive && Mathf.Abs(vf0) > 12f;
        float dir = vf0 >= 0f ? 1f : -1f;
        float speedFactor = Mathf.Clamp(Mathf.Abs(vf0) / 8f, 0f, 1f);
        float highSpeed = 1f - 0.45f * Mathf.Clamp(Mathf.Abs(vf0) / MaxSpeed, 0f, 1f);
        Yaw += -steerSmooth * 1.9f * speedFactor * dir * highSpeed * (drifting ? 1.6f : 1f) * dt;
        Rotation = new Vector3(0, Yaw, 0);

        fwd = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        Vector3 right = new Vector3(Mathf.Cos(Yaw), 0, -Mathf.Sin(Yaw));
        float vf = Velocity.Dot(fwd);
        float vr = Velocity.Dot(right);

        // ---- engine / nitro ----
        Boosting = wantNitro && Nitro > 1f && thr > 0.1f;
        if (Boosting) Nitro = Mathf.Max(0f, Nitro - 28f * dt);
        else if (!wantNitro) Nitro = Mathf.Min(100f, Nitro + 7f * dt);
        float cap = Boosting ? MaxSpeed * 1.4f : MaxSpeed;
        if (thr > 0f)
            vf += Accel * (Boosting ? 2.2f : 1f) * thr * Mathf.Clamp(1f - vf / cap, 0f, 1f) * dt;
        if (vf > MaxSpeed && !Boosting) vf = Mathf.MoveToward(vf, MaxSpeed, 10f * dt);

        if (brk > 0f)
        {
            if (vf > 0.5f) vf = Mathf.Max(0f, vf - BrakeForce * brk * dt);
            else vf = Mathf.Max(-12f, vf - Accel * 0.6f * brk * dt);
        }
        if (thr <= 0f && brk <= 0f) vf = Mathf.MoveToward(vf, 0f, 5f * dt);

        // ---- off-road ----
        if (Road != null)
        {
            roadIdx = Road.NearestIndex(GlobalPosition, roadIdx);
            if (Road.LateralDistance(GlobalPosition, roadIdx) > Road.HalfWidth + 1.5f)
                vf *= Mathf.Exp(-0.8f * dt);
        }

        // ---- grip / drift ----
        vr *= Mathf.Exp(-(drifting ? 1.3f : 7f) * dt);
        if (drifting) vf *= Mathf.Exp(-0.12f * dt);

        Velocity = fwd * vf + right * vr;
        GlobalPosition += Velocity * dt;

        // ---- barrier collision ----
        if (Road != null)
        {
            Vector3 rt = Road.Right(roadIdx);
            float lat = (GlobalPosition - Road.Points[roadIdx]).Dot(rt);
            float lim = Road.HalfWidth + 2.8f;
            if (Mathf.Abs(lat) > lim)
            {
                float sgn = Mathf.Sign(lat);
                GlobalPosition -= rt * sgn * (Mathf.Abs(lat) - lim);
                float vn = Velocity.Dot(rt) * sgn;
                if (vn > 0f) Velocity -= rt * sgn * vn * 1.3f;
                Velocity *= 0.985f;
            }
        }
        ForwardSpeed = Velocity.Dot(fwd);

        // ---- visuals ----
        bool smoke = drifting || (Boosting && Mathf.Abs(ForwardSpeed) < 30f);
        smokeL.Emitting = smoke; smokeR.Emitting = smoke;
        if (Model != null)
        {
            foreach (var s in Model.Spinners) s.RotateX(-ForwardSpeed * dt / CarGenerator.WheelRadius);
            foreach (var p in Model.FrontPivots) p.Rotation = new Vector3(0, -steerSmooth * 0.5f, 0);
            Model.Body.Rotation = new Vector3(0, 0, steerSmooth * 0.05f * Mathf.Clamp(Mathf.Abs(ForwardSpeed) / MaxSpeed, 0f, 1f));
            Model.Flames.Visible = Boosting;
        }
    }
}
