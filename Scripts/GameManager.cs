using Godot;

// Entry point: builds the whole game from code
public partial class GameManager : Node3D
{
    const string SkyShader = @"
shader_type sky;
void sky() {
    float h = clamp(EYEDIR.y, 0.0, 1.0);
    vec3 top = vec3(0.10, 0.32, 0.78);
    vec3 hor = vec3(0.78, 0.89, 1.0);
    COLOR = mix(hor, top, pow(h, 0.5));
}";

    public override void _Ready()
    {
        GetViewport().Msaa3D = Viewport.Msaa.Msaa2X;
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
        var sky = new Sky { SkyMaterial = new ShaderMaterial { Shader = new Shader { Code = SkyShader } } };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = sky,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.62f, 0.72f, 0.85f),
            AmbientLightEnergy = 0.7f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            FogEnabled = true,
            FogLightColor = new Color(0.78f, 0.89f, 1f),
            FogDensity = 0.0007f
        };
        AddChild(new WorldEnvironment { Environment = env });

        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-50, -30, 0),
            LightEnergy = 1.3f,
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 120f
        };
        AddChild(sun);
    }
}
