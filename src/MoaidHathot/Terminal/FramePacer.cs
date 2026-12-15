namespace MoaidHathot.Terminal;

// Deadlines stay on an absolute time grid. Render time and input polling do not
// accumulate into the next frame, and late frames never trigger a catch-up burst.
internal sealed class FramePacer(int framesPerSecond)
{
    private readonly double interval = 1.0 / Math.Clamp(framesPerSecond, 1, 60);
    public double NextFrame { get; private set; }
    public bool IsDue(double now) => now >= NextFrame;

    public void Presented(double completedAt)
    {
        if (completedAt >= NextFrame)
            NextFrame += (Math.Floor((completedAt - NextFrame) / interval) + 1) * interval;
    }

    public int PollDelay(double now, bool animated) => animated
        ? Math.Clamp((int)Math.Ceiling((NextFrame - now) * 1000), 1, 8)
        : 24;
}
