namespace Dogear;

/// <summary>A timer you see out of the corner of your eye: the page curls further as time runs out.</summary>
sealed class Focus
{
    public TimeSpan Total = TimeSpan.FromMinutes(25), Left; public bool Running, Paused; public event Action Changed; DateTime _end; readonly DispatcherTimer _t;
    public Focus() { _t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; _t.Tick += (_, _) => Tick(); }
    public void Go(int minutes) { Total = Left = TimeSpan.FromMinutes(minutes); _end = DateTime.Now + Left; Running = true; Paused = false; _t.Start(); Tick(); }
    public void Pause() { if (!Running) return; if (Paused) { _end = DateTime.Now + Left; Paused = false; _t.Start(); } else { Left = _end - DateTime.Now; Paused = true; _t.Stop(); } Changed?.Invoke(); }
    public void More() { if (!Running) return; Total += TimeSpan.FromMinutes(5); if (Paused) Left += TimeSpan.FromMinutes(5); else _end += TimeSpan.FromMinutes(5); Tick(); }
    public void Stop() { Running = Paused = false; _t.Stop(); App.Corner.FocusCurl(0, null); Changed?.Invoke(); }
    void Tick()
    {
        if (!Paused) Left = _end - DateTime.Now;
        if (Left <= TimeSpan.Zero) { Stop(); App.Corner.Hint("bell", "Time's up. Stretch a bit."); System.Media.SystemSounds.Asterisk.Play(); return; }
        App.Corner.FocusCurl(Math.Clamp(1 - Left / Total, .001, 1), Left.TotalSeconds < 60 ? $"{(int)Left.TotalSeconds}s" : $"{(int)Math.Ceiling(Left.TotalMinutes)}"); Changed?.Invoke();
    }
}

static class Awake { public static bool On { get; private set; } public static void Set(bool on) { On = on; N.SetThreadExecutionState(on ? 0x80000003 : 0x80000000); } }
