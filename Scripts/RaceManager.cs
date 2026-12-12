using Godot;
using System.Collections.Generic;

// Countdown, lap/checkpoint progress, positions, finish, simple car-to-car collisions
public partial class RaceManager : Node
{
    public const int TotalLaps = 3;

    class Racer { public CarController Car; public string Name; public int Last; public float Progress; public bool Finished; public float FinishTime; public float Score; }

    readonly List<Racer> racers = new();
    RoadGenerator road;
    UIManager ui;
    Racer player;
    float countdown = 4f, raceTime;

    public void Setup(RoadGenerator r, UIManager u) { road = r; ui = u; }

    public void Add(CarController car, string name, bool isPlayer)
    {
        int idx = road.NearestIndex(car.GlobalPosition);
        var rc = new Racer { Car = car, Name = name, Last = idx, Progress = idx > RoadGenerator.Count / 2 ? idx - RoadGenerator.Count : idx };
        racers.Add(rc);
        if (isPlayer) player = rc;
    }

    static string Fmt(float t) => $"{(int)(t / 60):00}:{t % 60:00.00}";

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        int n = RoadGenerator.Count;

        if (countdown > -1.5f)
        {
            countdown -= dt;
            int num = (int)Mathf.Ceil(countdown - 1f);
            if (countdown > 1f) ui.SetBanner(num > 0 ? num.ToString() : "");
            else if (countdown > -1f) ui.SetBanner("GO!");
            else ui.SetBanner("");
        }
        bool go = countdown <= 1f;
        foreach (var r in racers) r.Car.CanDrive = go;
        if (go) raceTime += dt;

        foreach (var r in racers)
        {
            int idx = road.NearestIndex(r.Car.GlobalPosition, r.Last);
            int d = idx - r.Last;
            if (d < -n / 2) d += n; else if (d > n / 2) d -= n;
            r.Progress += d; r.Last = idx;
            if (!r.Finished && r.Progress >= TotalLaps * n) { r.Finished = true; r.FinishTime = raceTime; }
            r.Score = r.Finished ? 1e6f - r.FinishTime : r.Progress;
        }

        // collisions
        for (int i = 0; i < racers.Count; i++)
            for (int j = i + 1; j < racers.Count; j++)
            {
                var a = racers[i].Car; var b = racers[j].Car;
                Vector3 diff = a.GlobalPosition - b.GlobalPosition; diff.Y = 0;
                float dist = diff.Length();
                if (dist > 0.01f && dist < 2.4f)
                {
                    Vector3 nrm = diff / dist; float push = (2.4f - dist) * 0.5f;
                    a.GlobalPosition += nrm * push; b.GlobalPosition -= nrm * push;
                    float rel = (a.Velocity - b.Velocity).Dot(nrm);
                    if (rel < 0) { a.Velocity -= nrm * rel * 0.5f; b.Velocity += nrm * rel * 0.5f; }
                }
            }

        if (player == null) return;
        int rank = 1;
        foreach (var r in racers) if (r.Score > player.Score) rank++;
        int lap = Mathf.Clamp((int)Mathf.Floor(Mathf.Max(player.Progress, 0) / n) + 1, 1, TotalLaps);
        ui.SetLap($"LAP {lap}/{TotalLaps}");
        ui.SetPos($"POS {rank}/{racers.Count}");
        ui.SetTime(player.Finished ? Fmt(player.FinishTime) : Fmt(raceTime));
        if (player.Finished) ui.SetBanner($"FINISH!  P{rank}");
    }
}
