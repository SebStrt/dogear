using Windows.Devices.Enumeration;
using Windows.Devices.Radios;
namespace Dogear;

sealed class BtDevice { public string Id, Name, Icon = "bluetooth"; public Guid Container; public bool Connected, Audio, Paired = true; public int Battery = -1; public DeviceInformation Info; }

/// <summary>Paired devices, battery levels, the radio switch, and pairing.</summary>
sealed class Blue
{
    const string Classic = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}", Le = "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}", Bat = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    static readonly string[] Props = ["System.Devices.Aep.ContainerId", "System.Devices.Aep.IsConnected", "System.Devices.Aep.Category", "System.Devices.Aep.IsPaired"];
    public List<BtDevice> Devices = []; public bool? On; public event Action Changed; readonly HashSet<Guid> _warned = []; DispatcherTimer _t; bool _busy, _first = true; Radio _radio;
    public void Start() { if (App.Demo) return; _t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(90) }; _t.Tick += (_, _) => Refresh(); _t.Start(); Refresh(); }
    public void Seed(params BtDevice[] d) { Devices = [.. d]; On = true; Changed?.Invoke(); }

    public static async Task<string> TestBattery() { var l = await DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"BTH\"", [Bat, "System.Devices.ContainerId"], DeviceInformationKind.Device); return $"{l.Count} nodes, {l.Count(n => n.Properties.TryGetValue(Bat, out var b) && b != null)} report a level: " + string.Join(", ", l.Where(n => n.Properties.TryGetValue(Bat, out var b) && b != null).Select(n => n.Properties[Bat].GetType().Name + " " + n.Properties[Bat] + " container " + (n.Properties.TryGetValue("System.Devices.ContainerId", out var c) ? c?.GetType().Name + (PairedList().Result.Any(p => p.Properties["System.Devices.Aep.ContainerId"] is Guid g && c is Guid h && g == h) ? " matches a paired device, connected: " + PairedList().Result.Any(p => p.Properties["System.Devices.Aep.ContainerId"] is Guid g && c is Guid h && g == h && p.Properties["System.Devices.Aep.IsConnected"] is true) : " no match") : "none"))); }
    public static async Task<string> TestPaired() => (await PairedList()).Count.ToString();
    // Windows' own selectors: they list what is paired without scanning the room first, which would take half a minute.
    static async Task<List<DeviceInformation>> PairedList()
    {
        var a = DeviceInformation.FindAllAsync(Windows.Devices.Bluetooth.BluetoothDevice.GetDeviceSelectorFromPairingState(true), Props, DeviceInformationKind.AssociationEndpoint).AsTask(); var b = DeviceInformation.FindAllAsync(Windows.Devices.Bluetooth.BluetoothLEDevice.GetDeviceSelectorFromPairingState(true), Props, DeviceInformationKind.AssociationEndpoint).AsTask();
        return [.. await a, .. await b];
    }

    public async void Refresh()
    {
        if (_busy || App.Demo) return; _busy = true;
        try
        {
            var r = await Task.Run(async () =>
            {
                _radio ??= (await Radio.GetRadiosAsync()).FirstOrDefault(x => x.Kind == RadioKind.Bluetooth); bool? on = _radio == null ? null : _radio.State == RadioState.On;
                var found = await PairedList();
                var audio = Audio.AudioContainers(); var bat = new Dictionary<Guid, int>();
                foreach (var n in await DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"BTH\"", [Bat, "System.Devices.ContainerId"], DeviceInformationKind.Device))
                    if (n.Properties.TryGetValue(Bat, out var b) && b is byte lvl && n.Properties.TryGetValue("System.Devices.ContainerId", out var ci) && ci is Guid cg) bat[cg] = lvl;
                var l = new List<BtDevice>();
                foreach (var d in found)
                {
                    var c = d.Properties.TryGetValue("System.Devices.Aep.ContainerId", out var o) && o is Guid g ? g : Guid.Empty; bool con = d.Properties.TryGetValue("System.Devices.Aep.IsConnected", out var i) && i is true;
                    var cat = d.Properties.TryGetValue("System.Devices.Aep.Category", out var ca) && ca is string[] a ? string.Join(" ", a) : ""; var same = l.FirstOrDefault(x => c != Guid.Empty && x.Container == c);
                    if (same != null) { same.Connected |= con; if (same.Icon == "bluetooth") same.Icon = IconFor(cat, d.Name, same.Audio); continue; }
                    if (string.IsNullOrWhiteSpace(d.Name)) continue; bool au = audio.Contains(c);
                    l.Add(new BtDevice { Id = d.Id, Name = d.Name, Container = c, Connected = con, Audio = au, Battery = con && bat.TryGetValue(c, out int bl) ? bl : -1, Icon = IconFor(cat, d.Name, au), Info = d });
                }
                return (on, l.OrderByDescending(d => d.Connected).ThenBy(d => d.Name).ToList());
            });
            (On, Devices) = r; if (_first) { _first = false; Log.Write($"Bluetooth on: {On}, devices: {Devices.Count}, connected: {Devices.Count(d => d.Connected)}, with battery level: {Devices.Count(d => d.Battery >= 0)}, audio: {Devices.Count(d => d.Audio)}"); } Changed?.Invoke();
            foreach (var d in Devices) { if (d.Battery is >= 0 and <= 15 && _warned.Add(d.Container)) { if (App.Set.BatteryHints) App.Corner.Hint("battery", $"{d.Name}: {d.Battery}% left"); } else if (d.Battery > 30) _warned.Remove(d.Container); }
        }
        catch (Exception e) { Log.Write("Bluetooth: " + e.Message); }
        finally { _busy = false; }
    }
    static string IconFor(string cat, string name, bool audio)
    {
        var s = (cat + " " + name).ToLowerInvariant(); bool H(params string[] w) => w.Any(s.Contains);
        return H("gam", "controller", "xbox", "dualsense") ? "gamepad" : H("mouse") ? "mouse" : H("keyboard") ? "keyboard" : H("speaker", "soundbar") ? "speaker" : H("head", "earbud", "airpod", "buds") ? "headphones" : H("phone") ? "phone" : audio ? "headphones" : "bluetooth";
    }
    public async Task<bool> SetRadio(bool on)
    {
        try { if (_radio == null || await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed) return false; bool ok = await _radio.SetStateAsync(on ? RadioState.On : RadioState.Off) == RadioAccessStatus.Allowed; await Task.Delay(900); Refresh(); return ok; } catch (Exception e) { Log.Write("Radio: " + e.Message); return false; }
    }
    public async Task<bool> Connect(BtDevice d, bool on)
    {
        try { bool ok = await Task.Run(() => Audio.BluetoothAudio(d.Container, on)); for (int i = 0; ok && i < 8; i++) { await Task.Delay(900); Refresh(); await Task.Delay(500); if (Devices.FirstOrDefault(x => x.Container == d.Container)?.Connected == on) return true; } return false; } catch (Exception e) { Log.Write("Connect: " + e.Message); return false; }
    }

    // pairing
    DeviceWatcher _w; public readonly List<BtDevice> Nearby = []; public event Action NearbyChanged; public bool Searching => _w != null;
    public void Search(bool on)
    {
        if (!on) { try { _w?.Stop(); } catch { } _w = null; Nearby.Clear(); NearbyChanged?.Invoke(); return; }
        if (_w != null || App.Demo) return; Nearby.Clear();
        _w = DeviceInformation.CreateWatcher($"(System.Devices.Aep.ProtocolId:=\"{Classic}\" OR System.Devices.Aep.ProtocolId:=\"{Le}\") AND System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#False", Props, DeviceInformationKind.AssociationEndpoint);
        _w.Added += (_, d) => App.Ui(() => { if (d.Name.Length > 0 && Nearby.All(x => x.Name != d.Name)) { Nearby.Add(new BtDevice { Id = d.Id, Name = d.Name, Paired = false, Info = d, Icon = IconFor("", d.Name, false) }); NearbyChanged?.Invoke(); } });
        _w.Updated += (_, _) => { }; _w.Removed += (_, u) => App.Ui(() => { if (Nearby.RemoveAll(x => x.Id == u.Id) > 0) NearbyChanged?.Invoke(); }); _w.Start();
    }
    public async Task<string> Pair(BtDevice d, Func<string, Task<bool>> askPin)
    {
        try
        {
            var p = d.Info.Pairing.Custom;
            async void On(DeviceInformationCustomPairing s, DevicePairingRequestedEventArgs e)
            {
                var def = e.GetDeferral();
                try { if (e.PairingKind == DevicePairingKinds.ConfirmOnly) e.Accept(); else { var pin = e.Pin; var show = e.PairingKind == DevicePairingKinds.DisplayPin; if (show) { e.Accept(); _ = App.Current.Dispatcher.InvokeAsync(() => askPin("type " + pin + " on it")); } else if (await App.Current.Dispatcher.InvokeAsync(() => askPin("same code? " + pin)).Task.Unwrap()) e.Accept(); } } finally { def.Complete(); }
            }
            p.PairingRequested += On; var r = await p.PairAsync(DevicePairingKinds.ConfirmOnly | DevicePairingKinds.DisplayPin | DevicePairingKinds.ConfirmPinMatch); p.PairingRequested -= On; Refresh();
            return r.Status is DevicePairingResultStatus.Paired or DevicePairingResultStatus.AlreadyPaired ? null : "didn't work: " + System.Text.RegularExpressions.Regex.Replace(r.Status.ToString(), "(?<=[a-z])([A-Z])", " $1").ToLowerInvariant();
        }
        catch (Exception e) { return e.Message; }
    }
}
