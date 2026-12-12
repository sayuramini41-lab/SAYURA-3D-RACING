using Godot;
using System;

// Procedural closed race track (mesh + centerline data)
public partial class RoadGenerator : Node3D
{
    public const int Count = 400;
    public float HalfWidth = 8f;
    public Vector3[] Points = new Vector3[Count];
    public Vector3[] Tangents = new Vector3[Count];

    static Vector3 Curve(float t) => new Vector3(
        260f * Mathf.Cos(t) + 60f * Mathf.Cos(3f * t), 0f,
        170f * Mathf.Sin(t) + 40f * Mathf.Sin(2f * t));

    public Vector3 Right(int i) => Tangents[i].Cross(Vector3.Up);

    public void Build()
    {
        for (int i = 0; i < Count; i++) Points[i] = Curve(Mathf.Tau * i / Count);
        for (int i = 0; i < Count; i++)
            Tangents[i] = (Points[(i + 1) % Count] - Points[(i - 1 + Count) % Count]).Normalized();

        var asphalt = new Color(0.13f, 0.13f, 0.15f);
        var red = new Color(0.85f, 0.1f, 0.1f);
        var white = new Color(0.95f, 0.95f, 0.95f);
        var none = new Color(0, 0, 0, 0);

        AddChild(Strip(-HalfWidth, HalfWidth, 0.05f, i => asphalt));
        AddChild(Strip(-HalfWidth - 1.2f, -HalfWidth, 0.08f, i => (i / 3) % 2 == 0 ? red : white));
        AddChild(Strip(HalfWidth, HalfWidth + 1.2f, 0.08f, i => (i / 3) % 2 == 0 ? red : white));
        AddChild(Strip(-0.15f, 0.15f, 0.07f, i => (i % 8) < 4 ? white : none));
        AddChild(Strip(-HalfWidth, HalfWidth, 0.09f, i => i == 0 ? white : none));
        BuildGantry();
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
        var mat = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            Roughness = 0.95f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        return new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat };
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
