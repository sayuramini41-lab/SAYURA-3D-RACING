using Godot;
using System.Collections.Generic;

// Ground (grass shader), pine trees, rocks, buildings, rugged mountains
public partial class WorldGenerator : Node3D
{
    const string Noise = @"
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
";

    const string GroundShader = @"
shader_type spatial;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
" + Noise + @"
void fragment() {
    float dist = length(wp - CAMERA_POSITION_WORLD);
    float fade = 1.0 - smoothstep(25.0, 220.0, dist);
    float big = sy_fbm(wp.xz * 0.012);
    float mid = sy_noise(wp.xz * 0.35);
    float fine = sy_noise(wp.xz * 3.0);
    vec3 dark = vec3(0.10, 0.30, 0.08);
    vec3 light = vec3(0.30, 0.52, 0.14);
    vec3 dry = vec3(0.50, 0.50, 0.20);
    vec3 col = mix(dark, light, big);
    col = mix(col, dry, smoothstep(0.62, 0.85, sy_fbm(wp.xz * 0.006 + 7.0)) * 0.55);
    col *= 1.0 + ((mid - 0.5) * 0.35 + (fine - 0.5) * 0.25) * fade;
    ALBEDO = col;
    ROUGHNESS = 1.0;
}";

    const string MountainShader = @"
shader_type spatial;
varying vec3 wp;
" + Noise + @"
void vertex() {
    float a = atan(VERTEX.z, VERTEX.x);
    float n = sy_noise(vec2(a * 3.0, VERTEX.y * 0.03));
    float k = 1.0 + (n - 0.5) * 0.55;
    VERTEX.x *= k;
    VERTEX.z *= k;
    wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    float n = sy_noise(wp.xz * 0.02 + wp.y * 0.05);
    float h = wp.y;
    vec3 rock = mix(vec3(0.32, 0.29, 0.27), vec3(0.50, 0.46, 0.42), n);
    float snow = smoothstep(120.0 + n * 50.0, 170.0 + n * 50.0, h);
    vec3 col = mix(rock, vec3(0.95, 0.97, 1.0), snow);
    float low = 1.0 - smoothstep(5.0, 50.0, h);
    col = mix(col, vec3(0.18, 0.36, 0.15), low * 0.8);
    ALBEDO = col;
    ROUGHNESS = 1.0;
}";

    const string BuildingShader = @"
shader_type spatial;
varying vec3 wpos;
void vertex() { wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec2 g = vec2(wpos.x + wpos.z, wpos.y) * vec2(0.25, 0.3);
    vec2 f = fract(g);
    float win = step(0.2, f.x) * step(f.x, 0.8) * step(0.25, f.y) * step(f.y, 0.75);
    float lit = step(0.6, fract(sin(floor(g.x) * 12.9898 + floor(g.y) * 78.233) * 43758.5453));
    ALBEDO = mix(vec3(0.38, 0.40, 0.45), vec3(0.08, 0.12, 0.2), win);
    EMISSION = win * lit * vec3(1.0, 0.85, 0.5) * 0.6;
    ROUGHNESS = 0.8;
}";

    static float MinDist(RoadGenerator r, Vector3 p)
    {
        float best = float.MaxValue;
        foreach (var q in r.Points) { float dx = q.X - p.X, dz = q.Z - p.Z; float d = dx * dx + dz * dz; if (d < best) best = d; }
        return Mathf.Sqrt(best);
    }

    void AddMulti(Mesh mesh, List<Transform3D> xs, List<Color> cs = null)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh };
        if (cs != null) mm.UseColors = true;
        mm.InstanceCount = xs.Count;
        for (int i = 0; i < xs.Count; i++)
        {
            mm.SetInstanceTransform(i, xs[i]);
            if (cs != null) mm.SetInstanceColor(i, cs[i]);
        }
        AddChild(new MultiMeshInstance3D { Multimesh = mm });
    }

    public void Build(RoadGenerator road)
    {
        var rng = new RandomNumberGenerator { Seed = 1234 };

        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh
            {
                Size = new Vector2(3000, 3000),
                Material = new ShaderMaterial { Shader = new Shader { Code = GroundShader } }
            }
        });

        // pine trees: trunk + 3 stacked cones, per-tree colour
        var trunks = new List<Transform3D>();
        var cones = new List<Transform3D>(); var coneCols = new List<Color>();
        int tries = 0, trees = 0;
        while (trees < 280 && tries++ < 8000)
        {
            var p = new Vector3(rng.RandfRange(-800, 800), 0, rng.RandfRange(-600, 600));
            if (MinDist(road, p) < 24f) continue;
            float s = rng.RandfRange(0.8f, 1.7f);
            trunks.Add(new Transform3D(Basis.FromScale(new Vector3(0.9f * s, 2.2f * s, 0.9f * s)), p + new Vector3(0, 1.1f * s, 0)));
            var baseCol = new Color(rng.RandfRange(0.05f, 0.14f), rng.RandfRange(0.26f, 0.42f), rng.RandfRange(0.07f, 0.16f));
            float[] r = { 2.7f, 2.1f, 1.5f }, h = { 3.4f, 3.0f, 2.6f }, y0 = { 1.8f, 3.8f, 5.6f };
            for (int k = 0; k < 3; k++)
            {
                cones.Add(new Transform3D(Basis.FromScale(new Vector3(r[k] * s, h[k] * s, r[k] * s)), p + new Vector3(0, (y0[k] + h[k] / 2f) * s, 0)));
                coneCols.Add(baseCol.Lightened(0.08f * k));
            }
            trees++;
        }
        AddMulti(new CylinderMesh { TopRadius = 0.35f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 6, Rings = 1,
            Material = new StandardMaterial3D { AlbedoColor = new Color(0.33f, 0.2f, 0.1f), Roughness = 1f } }, trunks);
        AddMulti(new CylinderMesh { TopRadius = 0f, BottomRadius = 1f, Height = 1f, RadialSegments = 8, Rings = 1,
            Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f } }, cones, coneCols);

        // rocks along the track
        var rocks = new List<Transform3D>(); var rockCols = new List<Color>();
        for (int i = 0; i < 90; i++)
        {
            int idx = rng.RandiRange(0, RoadGenerator.Count - 1);
            float side = rng.Randf() < 0.5f ? -1f : 1f;
            Vector3 p = road.Points[idx] + road.Right(idx) * side * (road.HalfWidth + rng.RandfRange(9f, 28f));
            var sc = new Vector3(rng.RandfRange(0.8f, 2.4f), rng.RandfRange(0.6f, 1.5f), rng.RandfRange(0.8f, 2.2f));
            var b = new Basis(Vector3.Up, rng.RandfRange(0, Mathf.Tau)) * Basis.FromScale(sc);
            rocks.Add(new Transform3D(b, p + new Vector3(0, sc.Y * 0.25f, 0)));
            float g = rng.RandfRange(0.35f, 0.55f);
            rockCols.Add(new Color(g, g * 0.97f, g * 0.92f));
        }
        AddMulti(new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 7, Rings = 4,
            Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f } }, rocks, rockCols);

        // buildings
        var bMat = new ShaderMaterial { Shader = new Shader { Code = BuildingShader } };
        int placed = 0; tries = 0;
        while (placed < 28 && tries++ < 4000)
        {
            var p = new Vector3(rng.RandfRange(-900, 900), 0, rng.RandfRange(-650, 650));
            if (MinDist(road, p) < 70f) continue;
            float h = rng.RandfRange(18f, 70f), w = rng.RandfRange(14f, 26f), d = rng.RandfRange(14f, 26f);
            AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = Vector3.One, Material = bMat },
                Scale = new Vector3(w, h, d),
                Position = new Vector3(p.X, h / 2f, p.Z),
                Rotation = new Vector3(0, rng.RandfRange(0, Mathf.Tau), 0)
            });
            placed++;
        }

        // mountains
        var mMat = new ShaderMaterial { Shader = new Shader { Code = MountainShader } };
        for (int i = 0; i < 30; i++)
        {
            float a = Mathf.Tau * i / 30f + rng.RandfRange(-0.05f, 0.05f);
            float r = rng.RandfRange(1150f, 1300f), h = rng.RandfRange(150f, 320f);
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0, BottomRadius = rng.RandfRange(130f, 230f), Height = h, RadialSegments = 14, Rings = 8, Material = mMat },
                Position = new Vector3(Mathf.Cos(a) * r, h / 2f - 5f, Mathf.Sin(a) * r)
            });
        }
    }
}
