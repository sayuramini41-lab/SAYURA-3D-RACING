using Godot;

// Entry point: builds the whole game from code
public partial class GameManager : Node3D
{
    const string SkyShader = @"
shader_type sky;
uniform vec3 sun_dir = vec3(0.4, 0.6, 0.5);
float sy_hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float sy_noise(vec2 p) {
    vec2 i = floor(p); vec2 f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(sy_hash(i), sy_hash(i + vec2(1.0, 0.0)), f.x),
               mix(sy_hash(i + vec2(0.0, 1.0)), sy_hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float sy_fbm(vec2 p) {
    float v = 0.0; float a = 0.5;
    for (int i = 0; i < 4; i++) { v += a * sy_noise(p); p *= 2.0; a *= 0.5; }
    return v;
}
void sky() {
    vec3 d = normalize(EYEDIR);
    float h = clamp(d.y, 0.0, 1.0);
    vec3 zenith = vec3(0.10, 0.28, 0.68);
    vec3 horizon = vec3(0.72, 0.84, 0.96);
    vec3 col = mix(horizon, zenith, pow(h, 0.45));
    float sd = max(dot(d, normalize(sun_dir)), 0.0);
    col += vec3(1.0, 0.85, 0.55) * pow(sd, 6.0) * 0.30;
    col += vec3(1.0, 0.95, 0.8) * smoothstep(0.9992, 0.9997, sd) * 4.0;
    if (d.y > 0.02) {
        vec2 uv = d.xz / (d.y + 0.2) * 1.6;
        float c = smoothstep(0.50, 0.80, sy_fbm(uv * 1.1));
        float shade = mix(0.78, 1.0, sy_noise(uv * 3.0));
        col = mix(col, vec3(1.0) * shade, c * 0.9 * smoothstep(0.02, 0.22, d.y));
    }
    if (d.y < 0.0) col = horizon * 0.92;
    COLOR = col;
}";

    public override void _Ready()
    {
        GetViewport().Msaa3D = Viewport.Msaa.Msaa4X;
        BuildEnvironment();

        var road = new RoadGenerator { Name = "Road" };
        AddChild(road); road.Build();

        var world = new WorldGenerator { Name = "World" };
        AddChild(world); world.Build(road);

        var ui = new UIManager { Name = "UI" };
        AddChild(ui);
        var race = new RaceManager { Name = "Race" };
        AddChild(race); race.Setup(road, ui);

        var player = SpawnCar(road, 0, -3.5f, new Color(0.9f, 0.05f, 0.1f), true);
        race.Add(player, "YOU", true);
        ui.Player = player;

        Color[] cols = { new Color(0.1f, 0.3f, 0.95f), new Color(1f, 0.75f, 0.05f), new Color(0.1f, 0.8f, 0.3f) };
        for (int i = 0; i < 3; i++)
        {
            int idx = RoadGenerator.Count - 8 * (i + 1);
            float lane = (i % 2 == 0) ? 3.5f : -3.5f;
            var ai = SpawnCar(road, idx, lane, cols[i], false);
            AddChild(new AIDriver { Car = ai, Road = road, Skill = 0.84f + 0.04f * i, LaneOffset = lane * 0.6f });
            race.Add(ai, "AI " + (i + 1), false);
        }

        AddChild(new CameraController { Target = player, Current = true });
        AddChild(new EngineSound { Car = player });
    }

    CarController SpawnCar(RoadGenerator road, int idx, float lateral, Color color, bool isPlayer)
    {
        idx = ((idx % RoadGenerator.Count) + RoadGenerator.Count) % RoadGenerator.Count;
        Vector3 t = road.Tangents[idx];
        var car = new CarController
        {
            Road = road, IsPlayer = isPlayer,
            Position = road.Points[idx] + road.Right(idx) * lateral,
            Yaw = Mathf.Atan2(-t.X, -t.Z),
            Model = CarGenerator.Create(color)
        };
        car.AddChild(car.Model);
        AddChild(car);
        return car;
    }

    void BuildEnvironment()
    {
        var sunRot = new Vector3(Mathf.DegToRad(-50f), Mathf.DegToRad(-30f), 0f);
        Vector3 sunDir = Basis.FromEuler(sunRot).Z;

        var skyMat = new ShaderMaterial { Shader = new Shader { Code = SkyShader } };
        skyMat.SetShaderParameter("sun_dir", sunDir);

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = skyMat },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.60f, 0.70f, 0.85f),
            AmbientLightEnergy = 0.55f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            AdjustmentEnabled = true,
            AdjustmentContrast = 1.10f,
            AdjustmentSaturation = 1.18f,
            FogEnabled = true,
            FogLightColor = new Color(0.72f, 0.84f, 0.96f),
            FogDensity = 0.00025f
        };
        AddChild(new WorldEnvironment { Environment = env });

        AddChild(new DirectionalLight3D
        {
            Rotation = sunRot,
            LightColor = new Color(1f, 0.95f, 0.85f),
            LightEnergy = 1.45f,
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 130f
        });
    }
}
