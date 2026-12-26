using Windows.Media.Control;
using Windows.Storage.Streams;
namespace Dogear;

/// <summary>What is playing, from any app that tells Windows about it.</summary>
sealed class Media
{
    GlobalSystemMediaTransportControlsSessionManager _m; GlobalSystemMediaTransportControlsSession _s;
    public string Title, Artist; public BitmapSource Art; public bool Playing; public event Action Changed; string _announced; bool _first = true;
    public async void Start()
    {
        if (App.Demo) return;
        try { _m = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); _m.CurrentSessionChanged += (_, _) => App.Ui(Hook); Hook(); } catch (Exception e) { Log.Write($"Now playing: {e.GetType().Name} {e.HResult:x} {e.Message}"); }
    }
    public void Fake(string t, string a, BitmapSource art) { Title = t; Artist = a; Art = art; Playing = true; Changed?.Invoke(); }
    void Hook()
    {
        if (_s != null) { _s.MediaPropertiesChanged -= Props; _s.PlaybackInfoChanged -= Info; }
        _s = _m.GetCurrentSession(); if (_s != null) { _s.MediaPropertiesChanged += Props; _s.PlaybackInfoChanged += Info; }
        Read();
    }
    void Props(object s, object e) => App.Ui(Read); void Info(object s, object e) => App.Ui(Read);
    int _seq;
    async void Read()
    {
        int my = ++_seq; await Task.Delay(120); if (my != _seq) return; var s = _s;
        if (s == null) { Title = null; Changed?.Invoke(); return; }
        try
        {
            var p = await s.TryGetMediaPropertiesAsync(); if (my != _seq) return;
            Playing = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; Title = string.IsNullOrWhiteSpace(p.Title) ? null : p.Title; Artist = p.Artist;
            if (p.Thumbnail != null) try { using var st = await p.Thumbnail.OpenReadAsync(); var b = new byte[st.Size]; using var r = new DataReader(st); await r.LoadAsync((uint)st.Size); r.ReadBytes(b); Art = Clips.Decode(b, 200); } catch { Art = null; } else Art = null;
            if (my != _seq) return; Changed?.Invoke();
            var key = Title + "|" + Artist; if (Title != null && Playing && key != _announced) { _announced = key; if (!_first && App.Set.SongHints) App.Corner.Hint("song", string.IsNullOrEmpty(Artist) ? Title : $"{Title} – {Artist}"); }
            _first = false;
        }
        catch (Exception e) { Log.Write($"Now playing: {e.GetType().Name} {e.HResult:x} {e.Message}"); }
    }
    public async void Toggle() { try { if (_s != null) await _s.TryTogglePlayPauseAsync(); } catch { } }
    public async void Next() { try { if (_s != null) await _s.TrySkipNextAsync(); } catch { } }
    public async void Prev() { try { if (_s != null) await _s.TrySkipPreviousAsync(); } catch { } }
}
