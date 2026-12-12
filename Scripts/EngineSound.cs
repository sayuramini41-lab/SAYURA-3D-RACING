using Godot;

// Procedural engine sound (no audio files)
public partial class EngineSound : AudioStreamPlayer
{
    public CarController Car;
    AudioStreamGeneratorPlayback pb;
    const float Rate = 22050f;
    float phase, freq = 40f;

    public override void _Ready()
    {
        Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = 0.1f };
        Play();
        pb = (AudioStreamGeneratorPlayback)GetStreamPlayback();
    }

    public override void _Process(double delta)
    {
        if (Car == null || pb == null) return;
        float target = 38f + Mathf.Abs(Car.ForwardSpeed) * 2.6f + (Car.Throttle > 0 ? 12f : 0f) + (Car.Boosting ? 25f : 0f);
        int frames = pb.GetFramesAvailable();
        for (int i = 0; i < frames; i++)
        {
            freq = Mathf.Lerp(freq, target, 0.0005f);
            phase += freq / Rate; if (phase > 1f) phase -= 1f;
            float saw = phase * 2f - 1f;
            float v = (saw * 0.6f + Mathf.Sin(phase * Mathf.Tau * 2f) * 0.4f) * 0.12f;
            pb.PushFrame(new Vector2(v, v));
        }
    }
}
