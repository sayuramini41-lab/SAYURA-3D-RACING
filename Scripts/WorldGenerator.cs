using Godot;
using System.Collections.Generic;

// Ground, trees (MultiMesh), buildings (procedural window shader), mountains
public partial class WorldGenerator : Node3D
{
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

    void AddMulti(Mesh mesh, List<Transform3D> xs)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = xs.Count };
        for (int i = 0; i < xs.Count; i++) mm.SetInstanceTransform(i, xs[i]);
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
                Material = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.42f, 0.17f), Roughness = 1f }
            }
        });

        // trees
        var trunks = new List<Transform3D>(); var crowns = new List<Transform3D>();
        int tries = 0;
        while (trunks.Count < 260 && tries++ < 8000)
        {
            var p = new Vector3(rng.RandfRange(-800, 800), 0, rng.RandfRange(-600, 600));
            if (MinDist(road, p) < 22f) continue;
            float s = rng.RandfRange(0.8f, 1.6f);
            var b = Basis.Identity.Scaled(new Vector3(s, s, s));
            trunks.Add(new Transform3D(b, p + new Vector3(0, 1f * s, 0)));
            crowns.Add(new Transform3D(b, p + new Vector3(0, 5f * s, 0)));
        }
        AddMulti(new CylinderMesh { TopRadius = 0.35f, BottomRadius = 0.45f, Height = 2f, RadialSegments = 6, Rings = 1,
            Material = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.22f, 0.12f) } }, trunks);
        AddMulti(new CylinderMesh { TopRadius = 0f, BottomRadius = 2.2f, Height = 6f, RadialSegments = 7, Rings = 1,
            Material = new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.35f, 0.12f), Roughness = 1f } }, crowns);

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
        var mMat = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.5f, 0.58f), Roughness = 1f };
        for (int i = 0; i < 30; i++)
        {
            float a = Mathf.Tau * i / 30f + rng.RandfRange(-0.05f, 0.05f);
            float r = rng.RandfRange(1150f, 1300f), h = rng.RandfRange(150f, 320f);
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0, BottomRadius = rng.RandfRange(130f, 230f), Height = h, RadialSegments = 8, Rings = 1, Material = mMat },
                Position = new Vector3(Mathf.Cos(a) * r, h / 2f - 5f, Mathf.Sin(a) * r)
            });
        }
    }
}
