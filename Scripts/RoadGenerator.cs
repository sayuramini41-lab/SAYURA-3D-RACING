using Godot;
using System;

// Procedural closed race track: asphalt shader, curbs, barriers, gantry, billboards
public partial class RoadGenerator : Node3D
{
    public const int Count = 400;
    public float HalfWidth = 8f;
    public Vector3[] Points = new Vector3[Count];
    public Vector3[] Tangents = new Vector3[Count];

    const string RoadShader = @"
shader_type spatial;
render_mode cull_disabled;
varying vec3 wp;
float sy_hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float sy_noise(vec2 p) {
    vec2 i = floor(p); vec2 f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(sy_hash(i), sy_hash(i + vec2(1.0, 0.0)), f.x),
               mix(sy_hash(i + vec2(0.0, 1.0)), sy_hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    float dist = length(wp - CAMERA_POSITION_WORLD);
    float fade = 1.0 - smoothstep(20.0, 140.0, dist);
    float g = sy_noise(wp.xz * 2.5) * 0.55 + sy_noise(wp.xz * 11.0) * 0.45;
    float k = 1.0 + (g - 0.5) * 0.40 * fade;
    ALBEDO = COLOR.rgb * k;
    ROUGHNESS = 0.78;
    SPECULAR = 0.45;
}";

    ShaderMaterial roadMat;

    static Vector3 Curve(float t) => new Vector3(
        260f * Mathf.Cos(t) + 60f * Mathf.Cos(3f * t), 0f,
        170f * Mathf.Sin(t) + 40f * Mathf.Sin(2f * t));

    public Vector3 Right(int i) => Tangents[i].Cross(Vector3.Up);

    public void Build()
    {
        roadMat = new ShaderMaterial { Shader = new Shader { Code = RoadShader } };
        for (int i = 0; i < Count; i++) Points[i] = Curve(Mathf.Tau * i / Count);
        for (int i = 0; i < Count; i++)
            Tangents[i] = (Points[(i + 1) % Count] - Points[(i - 1 + Count) % Count]).Normalized();

        var asphalt = new Color(0.16f, 0.16f, 0.18f);
        var red = new Color(0.85f, 0.1f, 0.1f);
        var white = new Color(0.95f, 0.95f, 0.95f);
        var none = new Color(0, 0, 0, 0);

        AddChild(Strip(-HalfWidth, HalfWidth, 0.06f, i => asphalt));
        AddChild(Strip(-HalfWidth - 1.2f, -HalfWidth, 0.10f, i => (i / 3) % 2 == 0 ? red : white));
        AddChild(Strip(HalfWidth, HalfWidth + 1.2f, 0.10f, i => (i / 3) % 2 == 0 ? red : white));
        AddChild(Strip(-0.15f, 0.15f, 0.08f, i => (i % 8) < 4 ? white : none));
        AddChild(Strip(-HalfWidth + 0.3f, -HalfWidth + 0.5f, 0.08f, i => white));
        AddChild(Strip(HalfWidth - 0.5f, HalfWidth - 0.3f, 0.08f, i => white));
        AddChild(Strip(-HalfWidth, HalfWidth, 0.09f, i => i == 0 ? white : none));
        BuildBarriers();
        BuildGantry();
        BuildBoards();
    }

    MeshInstance3D Strip(float o0, float o1, float y, Func<int, Color> color)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var up = Vector3.Up * y;
        for (int i = 0; i < Count; i++)
        {
            int j = (i + 1) % Count;
            Color c = color(i);
            if (c.A < 0.01f) continue;
            Vector3 li = Points[i] + Right(i) * o0 + up, ri = Points[i] + Right(i) * o1 + up;
            Vector3 lj = Points[j] + Right(j) * o0 + up, rj = Points[j] + Right(j) * o1 + up;
            Vector3[] v = { li, lj, ri, ri, lj, rj };
            foreach (var p in v) { st.SetColor(c); st.SetNormal(Vector3.Up); st.AddVertex(p); }
        }
        return new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = roadMat };
    }

    // red/white concrete barriers on both sides (MultiMesh = 1 draw call)
    void BuildBarriers()
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new BoxMesh
            {
                Size = Vector3.One,
                Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.7f }
            },
            InstanceCount = Count * 2
        };
        float off = HalfWidth + 4.0f;
        int n = 0;
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < Count; i++)
            {
                int j = (i + 1) % Count;
                float len = (Points[j] - Points[i]).Length() * 1.04f;
                Vector3 t = Tangents[i], r = Right(i);
                var basis = new Basis(r * 0.35f, Vector3.Up * 0.9f, -t * len);
                Vector3 pos = Points[i] + r * side * off + Vector3.Up * 0.45f;
                mm.SetInstanceTransform(n, new Transform3D(basis, pos));
                mm.SetInstanceColor(n, (i / 4) % 2 == 0 ? new Color(0.85f, 0.1f, 0.1f) : new Color(0.93f, 0.93f, 0.93f));
                n++;
            }
        AddChild(new MultiMeshInstance3D { Multimesh = mm });
    }

    void BuildGantry()
    {
        var g = new Node3D { Position = Points[0], Rotation = new Vector3(0, Mathf.Atan2(-Tangents[0].X, -Tangents[0].Z), 0) };
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.2f, 0.25f), Roughness = 0.6f };
        float x = HalfWidth + 2f;
        foreach (float s in new[] { -x, x })
            g.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1, 7, 1), Material = mat }, Position = new Vector3(s, 3.5f, 0) });
        g.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(x * 2 + 1, 1.6f, 1), Material = mat }, Position = new Vector3(0, 7f, 0) });
        g.AddChild(new Label3D
        {
            Text = "SAYURA RACING", FontSize = 96, PixelSize = 0.012f, Modulate = new Color(1f, 0.85f, 0.1f),
            OutlineSize = 12, Position = new Vector3(0, 7f, 0.55f)
        });
        AddChild(g);
    }

    // roadside advertising boards
    void BuildBoards()
    {
        string[] texts = { "SAYURA", "NITRO", "DRIFT KING", "SPEED", "RACE LK", "TURBO" };
        Color[] cols = { new Color(0.1f, 0.2f, 0.6f), new Color(0.7f, 0.1f, 0.1f), new Color(0.1f, 0.45f, 0.2f), new Color(0.55f, 0.35f, 0.05f) };
        var postMat = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.25f, 0.28f) };
        for (int k = 0; k < 10; k++)
        {
            int idx = 20 + k * 40;
            float side = (k % 2 == 0) ? 1f : -1f;
            var board = new Node3D
            {
                Position = Points[idx] + Right(idx) * side * (HalfWidth + 11f),
                Rotation = new Vector3(0, Mathf.Atan2(-Tangents[idx].X, -Tangents[idx].Z), 0)
            };
            foreach (float px in new[] { -3f, 3f })
                board.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.3f, 4f, 0.3f), Material = postMat }, Position = new Vector3(px, 2f, 0) });
            board.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(8f, 3f, 0.2f), Material = new StandardMaterial3D { AlbedoColor = cols[k % cols.Length], Roughness = 0.6f } },
                Position = new Vector3(0, 4.5f, 0)
            });
            board.AddChild(new Label3D
            {
                Text = texts[k % texts.Length], FontSize = 64, PixelSize = 0.012f, OutlineSize = 8,
                Position = new Vector3(0, 4.5f, 0.15f)
            });
            AddChild(board);
        }
    }

    public int NearestIndex(Vector3 p, int hint = -1)
    {
        int best = 0; float bd = float.MaxValue;
        if (hint < 0)
        {
            for (int i = 0; i < Count; i++) { float d = D2(p, Points[i]); if (d < bd) { bd = d; best = i; } }
        }
        else
        {
            for (int k = -12; k <= 12; k++)
            {
                int i = (hint + k + Count) % Count;
                float d = D2(p, Points[i]); if (d < bd) { bd = d; best = i; }
            }
        }
        return best;
    }

    static float D2(Vector3 a, Vector3 b) { float dx = a.X - b.X, dz = a.Z - b.Z; return dx * dx + dz * dz; }

    public float LateralDistance(Vector3 p, int idx) => Mathf.Abs((p - Points[idx]).Dot(Right(idx)));
}
