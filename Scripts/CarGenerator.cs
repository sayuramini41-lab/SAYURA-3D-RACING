using Godot;
using System.Collections.Generic;

public partial class CarModel : Node3D
{
    public Node3D Body;
    public Node3D[] FrontPivots;
    public Node3D[] Spinners;
    public Node3D Flames;
}

// Fully procedural sports car (lofted body shell, car faces -Z)
public static class CarGenerator
{
    public const float WheelRadius = 0.4f;

    static StandardMaterial3D Mat(Color c, float metal = 0.1f, float rough = 0.4f, float emit = 0f)
    {
        var m = new StandardMaterial3D { AlbedoColor = c, Metallic = metal, Roughness = rough };
        if (emit > 0f) { m.EmissionEnabled = true; m.Emission = c; m.EmissionEnergyMultiplier = emit; }
        return m;
    }

    static void Box(Node3D parent, Vector3 size, Vector3 pos, StandardMaterial3D mat)
        => parent.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = mat }, Position = pos });

    static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
    {
        Vector3 n = (b - a).Cross(c - a);
        if (n.LengthSquared() < 1e-9f) return;
        n = n.Normalized();
        if (n.Dot(outward) > 0f) { var t = b; b = c; c = t; n = -n; }
        Vector3 normal = -n;
        st.SetNormal(normal); st.AddVertex(a);
        st.SetNormal(normal); st.AddVertex(b);
        st.SetNormal(normal); st.AddVertex(c);
    }

    static Vector2[] Hex(float wb, float yb, float ww, float yw, float wt, float yt)
        => new[] { new Vector2(-wb, yb), new Vector2(wb, yb), new Vector2(ww, yw), new Vector2(wt, yt), new Vector2(-wt, yt), new Vector2(-ww, yw) };

    static Vector2[] Trap(float bw, float by, float tw, float ty)
        => new[] { new Vector2(-bw, by), new Vector2(bw, by), new Vector2(tw, ty), new Vector2(-tw, ty) };

    static MeshInstance3D Loft(List<(float z, Vector2[] ring)> sec, StandardMaterial3D mat)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int S = sec.Count, n = sec[0].ring.Length;
        Vector3 P(int k, int i) => new Vector3(sec[k].ring[i].X, sec[k].ring[i].Y, sec[k].z);
        float CY(int k) { float s = 0; foreach (var v in sec[k].ring) s += v.Y; return s / n; }

        for (int k = 0; k < S - 1; k++)
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 a = P(k, i), b = P(k, j), c = P(k + 1, j), d = P(k + 1, i);
                Vector3 ctr = (a + b + c + d) / 4f;
                Vector3 outv = ctr - new Vector3(0, (CY(k) + CY(k + 1)) * 0.5f, ctr.Z);
                Tri(st, a, b, c, outv);
                Tri(st, a, c, d, outv);
            }
        foreach (int k in new[] { 0, S - 1 })
        {
            Vector3 c0 = Vector3.Zero;
            for (int i = 0; i < n; i++) c0 += P(k, i);
            c0 /= n;
            Vector3 outward = new Vector3(0, 0, k == 0 ? -1f : 1f);
            for (int i = 0; i < n; i++) Tri(st, c0, P(k, i), P(k, (i + 1) % n), outward);
        }
        mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        return new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat };
    }

    public static CarModel Create(Color bodyColor)
    {
        var model = new CarModel();
        var body = new Node3D(); model.AddChild(body); model.Body = body;

        var paint = Mat(bodyColor, 0.15f, 0.28f);
        paint.RimEnabled = true; paint.Rim = 0.35f; paint.RimTint = 0.4f;
        var glass = Mat(new Color(0.04f, 0.07f, 0.10f), 0f, 0.08f);
        glass.EmissionEnabled = true; glass.Emission = new Color(0.03f, 0.06f, 0.10f);
        var dark = Mat(new Color(0.04f, 0.04f, 0.05f), 0f, 0.6f);
        var chrome = Mat(new Color(0.8f, 0.82f, 0.86f), 0.2f, 0.25f);
        var stripe = Mat(new Color(0.95f, 0.95f, 0.95f), 0f, 0.4f);

        // lower body shell
        var hull = new List<(float, Vector2[])>
        {
            (-2.25f, Hex(0.70f, 0.38f, 0.78f, 0.46f, 0.60f, 0.50f)),
            (-1.80f, Hex(0.88f, 0.33f, 0.95f, 0.52f, 0.75f, 0.62f)),
            (-1.00f, Hex(0.93f, 0.32f, 0.97f, 0.55f, 0.80f, 0.76f)),
            ( 0.00f, Hex(0.95f, 0.32f, 0.98f, 0.58f, 0.82f, 0.80f)),
            ( 1.20f, Hex(0.95f, 0.32f, 0.98f, 0.60f, 0.80f, 0.82f)),
            ( 1.90f, Hex(0.92f, 0.34f, 0.95f, 0.62f, 0.78f, 0.88f)),
            ( 2.25f, Hex(0.85f, 0.38f, 0.88f, 0.62f, 0.72f, 0.84f)),
        };
        body.AddChild(Loft(hull, paint));

        // cabin / windows
        var cabin = new List<(float, Vector2[])>
        {
            (-0.75f, Trap(0.82f, 0.78f, 0.70f, 0.80f)),
            ( 0.05f, Trap(0.84f, 0.78f, 0.60f, 1.20f)),
            ( 0.95f, Trap(0.84f, 0.78f, 0.58f, 1.20f)),
            ( 1.65f, Trap(0.82f, 0.78f, 0.66f, 0.90f)),
        };
        body.AddChild(Loft(cabin, glass));
        Box(body, new Vector3(1.12f, 0.03f, 0.92f), new Vector3(0, 1.21f, 0.5f), paint);   // roof

        // racing stripe
        Box(body, new Vector3(0.30f, 0.015f, 1.45f), new Vector3(0, 0.775f, -1.45f), stripe);
        Box(body, new Vector3(0.30f, 0.015f, 0.55f), new Vector3(0, 0.885f, 1.6f), stripe);

        // aero
        Box(body, new Vector3(1.75f, 0.05f, 0.5f), new Vector3(0, 0.33f, -2.1f), dark);
        Box(body, new Vector3(1.5f, 0.08f, 0.4f), new Vector3(0, 0.36f, 2.1f), dark);
        Box(body, new Vector3(1.8f, 0.06f, 0.45f), new Vector3(0, 1.10f, 2.0f), dark);
        Box(body, new Vector3(0.06f, 0.2f, 0.5f), new Vector3(-0.9f, 1.12f, 2.0f), dark);
        Box(body, new Vector3(0.06f, 0.2f, 0.5f), new Vector3(0.9f, 1.12f, 2.0f), dark);
        Box(body, new Vector3(0.08f, 0.22f, 0.1f), new Vector3(-0.5f, 0.98f, 2.0f), dark);
        Box(body, new Vector3(0.08f, 0.22f, 0.1f), new Vector3(0.5f, 0.98f, 2.0f), dark);
        // mirrors
        Box(body, new Vector3(0.18f, 0.1f, 0.12f), new Vector3(-1.0f, 0.92f, -0.55f), paint);
        Box(body, new Vector3(0.18f, 0.1f, 0.12f), new Vector3(1.0f, 0.92f, -0.55f), paint);
        // exhausts
        foreach (float x in new[] { -0.45f, 0.45f })
            body.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.07f, Height = 0.2f, RadialSegments = 10, Rings = 1, Material = chrome },
                Position = new Vector3(x, 0.4f, 2.28f), RotationDegrees = new Vector3(90, 0, 0)
            });

        // lights
        var head = Mat(new Color(1f, 1f, 0.85f), 0f, 0.2f, 3f);
        var tail = Mat(new Color(1f, 0.05f, 0.05f), 0f, 0.2f, 2.5f);
        Box(body, new Vector3(0.42f, 0.09f, 0.06f), new Vector3(-0.48f, 0.46f, -2.27f), head);
        Box(body, new Vector3(0.42f, 0.09f, 0.06f), new Vector3(0.48f, 0.46f, -2.27f), head);
        Box(body, new Vector3(1.4f, 0.07f, 0.05f), new Vector3(0, 0.67f, 2.27f), tail);

        // nitro flames
        var flames = new Node3D { Visible = false, Position = new Vector3(0, 0.4f, 2.3f) };
        var fMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.55f, 0.1f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var fMat2 = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.7f, 1f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        foreach (float x in new[] { -0.45f, 0.45f })
        {
            flames.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.15f, Height = 1.4f, RadialSegments = 8, Rings = 1, Material = fMat },
                Position = new Vector3(x, 0, 0.7f), RotationDegrees = new Vector3(90, 0, 0)
            });
            flames.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.08f, Height = 0.8f, RadialSegments = 8, Rings = 1, Material = fMat2 },
                Position = new Vector3(x, 0, 0.4f), RotationDegrees = new Vector3(90, 0, 0)
            });
        }
        body.AddChild(flames); model.Flames = flames;

        // wheels
        var tire = Mat(new Color(0.03f, 0.03f, 0.03f), 0f, 0.9f);
        var rim = Mat(new Color(0.8f, 0.82f, 0.86f), 0.2f, 0.3f);
        var spinners = new List<Node3D>(); var fronts = new List<Node3D>();
        foreach (float z in new[] { -1.4f, 1.4f })
            foreach (float x in new[] { -1.0f, 1.0f })
            {
                var pivot = new Node3D { Position = new Vector3(x, WheelRadius, z) };
                var spin = new Node3D();
                pivot.AddChild(spin);
                spin.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = WheelRadius, BottomRadius = WheelRadius, Height = 0.3f, RadialSegments = 24, Rings = 1, Material = tire },
                    RotationDegrees = new Vector3(0, 0, 90)
                });
                spin.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.27f, BottomRadius = 0.27f, Height = 0.32f, RadialSegments = 20, Rings = 1, Material = rim },
                    RotationDegrees = new Vector3(0, 0, 90)
                });
                Box(spin, new Vector3(0.33f, 0.5f, 0.05f), Vector3.Zero, dark);
                Box(spin, new Vector3(0.33f, 0.05f, 0.5f), Vector3.Zero, dark);
                model.AddChild(pivot);
                spinners.Add(spin);
                if (z < 0) fronts.Add(pivot);
            }
        model.Spinners = spinners.ToArray();
        model.FrontPivots = fronts.ToArray();
        return model;
    }
}
