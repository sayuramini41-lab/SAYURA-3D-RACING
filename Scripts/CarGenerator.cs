using Godot;
using System.Collections.Generic;

public partial class CarModel : Node3D
{
    public Node3D Body;
    public Node3D[] FrontPivots;
    public Node3D[] Spinners;
    public Node3D Flames;
}

// Fully procedural sports car (car faces -Z)
public static class CarGenerator
{
    static StandardMaterial3D Mat(Color c, float metal = 0.1f, float rough = 0.4f, float emit = 0f)
    {
        var m = new StandardMaterial3D { AlbedoColor = c, Metallic = metal, Roughness = rough };
        if (emit > 0f) { m.EmissionEnabled = true; m.Emission = c; m.EmissionEnergyMultiplier = emit; }
        return m;
    }

    static void Box(Node3D parent, Vector3 size, Vector3 pos, StandardMaterial3D mat)
        => parent.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = mat }, Position = pos });

    public static CarModel Create(Color bodyColor)
    {
        var model = new CarModel();
        var body = new Node3D(); model.AddChild(body); model.Body = body;

        var paint = Mat(bodyColor, 0.2f, 0.25f);
        var glass = Mat(new Color(0.05f, 0.08f, 0.12f), 0.2f, 0.1f);
        var dark = Mat(new Color(0.05f, 0.05f, 0.06f), 0f, 0.6f);
        var stripe = Mat(new Color(0.95f, 0.95f, 0.95f), 0f, 0.4f);

        Box(body, new Vector3(1.9f, 0.45f, 4.4f), new Vector3(0, 0.55f, 0), paint);
        Box(body, new Vector3(1.5f, 0.45f, 1.9f), new Vector3(0, 0.97f, 0.3f), glass);
        Box(body, new Vector3(1.95f, 0.08f, 0.4f), new Vector3(0, 0.36f, -2.2f), dark);
        Box(body, new Vector3(0.3f, 0.02f, 1.55f), new Vector3(0, 0.79f, -1.43f), stripe);
        Box(body, new Vector3(0.3f, 0.02f, 0.95f), new Vector3(0, 0.79f, 1.72f), stripe);
        // spoiler
        Box(body, new Vector3(1.9f, 0.07f, 0.5f), new Vector3(0, 1.15f, 2.0f), dark);
        Box(body, new Vector3(0.08f, 0.3f, 0.1f), new Vector3(-0.6f, 0.95f, 2.0f), dark);
        Box(body, new Vector3(0.08f, 0.3f, 0.1f), new Vector3(0.6f, 0.95f, 2.0f), dark);
        // lights
        var head = Mat(new Color(1f, 1f, 0.85f), 0f, 0.2f, 3f);
        var tail = Mat(new Color(1f, 0.05f, 0.05f), 0f, 0.2f, 2.5f);
        Box(body, new Vector3(0.4f, 0.12f, 0.05f), new Vector3(-0.6f, 0.62f, -2.21f), head);
        Box(body, new Vector3(0.4f, 0.12f, 0.05f), new Vector3(0.6f, 0.62f, -2.21f), head);
        Box(body, new Vector3(0.4f, 0.12f, 0.05f), new Vector3(-0.6f, 0.62f, 2.21f), tail);
        Box(body, new Vector3(0.4f, 0.12f, 0.05f), new Vector3(0.6f, 0.62f, 2.21f), tail);

        // nitro flames
        var flames = new Node3D { Visible = false, Position = new Vector3(0, 0.5f, 2.25f) };
        var fMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.5f, 0.1f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        foreach (float x in new[] { -0.5f, 0.5f })
            flames.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.14f, Height = 1.1f, RadialSegments = 8, Rings = 1, Material = fMat },
                Position = new Vector3(x, 0, 0.55f), RotationDegrees = new Vector3(90, 0, 0)
            });
        body.AddChild(flames); model.Flames = flames;

        // wheels
        var tire = Mat(new Color(0.04f, 0.04f, 0.04f), 0f, 0.9f);
        var rim = Mat(new Color(0.75f, 0.78f, 0.82f), 0.3f, 0.3f);
        var spinners = new List<Node3D>(); var fronts = new List<Node3D>();
        foreach (float z in new[] { -1.4f, 1.4f })
            foreach (float x in new[] { -0.98f, 0.98f })
            {
                var pivot = new Node3D { Position = new Vector3(x, 0.38f, z) };
                var spin = new Node3D();
                pivot.AddChild(spin);
                spin.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.38f, BottomRadius = 0.38f, Height = 0.28f, RadialSegments = 20, Rings = 1, Material = tire },
                    RotationDegrees = new Vector3(0, 0, 90)
                });
                Box(spin, new Vector3(0.3f, 0.5f, 0.06f), Vector3.Zero, rim);
                Box(spin, new Vector3(0.3f, 0.06f, 0.5f), Vector3.Zero, rim);
                model.AddChild(pivot);
                spinners.Add(spin);
                if (z < 0) fronts.Add(pivot);
            }
        model.Spinners = spinners.ToArray();
        model.FrontPivots = fronts.ToArray();
        return model;
    }
}
