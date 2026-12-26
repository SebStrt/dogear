namespace Dogear;

/// <summary>Windows Core Audio: master and per-app volume, device switching, microphone, Bluetooth audio reconnect.</summary>
static class Audio
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class EnumeratorCls { }
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyCls { }
    [StructLayout(LayoutKind.Sequential)] public struct PKEY { public Guid g; public int id; public PKEY(string s, int i) { g = new(s); id = i; } }
    [StructLayout(LayoutKind.Explicit, Size = 24)] public struct PV { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public nint p; }
    [DllImport("ole32")] static extern int PropVariantClear(ref PV p);

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IEnum { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IColl c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDev d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDev d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IColl { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IDev d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDev { [PreserveSig] int Activate(in Guid iid, int ctx, nint p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int a, out IProps p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); [PreserveSig] int GetState(out int s); }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IProps { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out PKEY k); [PreserveSig] int GetValue(in PKEY k, out PV v); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMgr { [PreserveSig] int A(nint g, int f, out nint o); [PreserveSig] int B(nint g, int f, out nint o); [PreserveSig] int GetSessionEnumerator(out ISessEnum e); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISessEnum { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISess
    {
        [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName(out nint n); [PreserveSig] int SetDisplayName(nint n, nint g); [PreserveSig] int GetIconPath(out nint n); [PreserveSig] int SetIconPath(nint n, nint g);
        [PreserveSig] int GetGroupingParam(out Guid g); [PreserveSig] int SetGroupingParam(in Guid g, nint c); [PreserveSig] int Reg(nint p); [PreserveSig] int Unreg(nint p);
        [PreserveSig] int GetSessionIdentifier(out nint n); [PreserveSig] int GetSessionInstanceIdentifier(out nint n); [PreserveSig] int GetProcessId(out uint p); [PreserveSig] int IsSystemSoundsSession();
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISimple { [PreserveSig] int SetMasterVolume(float v, in Guid c); [PreserveSig] int GetMasterVolume(out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, in Guid c); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMeter { [PreserveSig] int GetPeakValue(out float p); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IVol
    {
        [PreserveSig] int Reg(nint p); [PreserveSig] int Unreg(nint p); [PreserveSig] int GetChannelCount(out int n); [PreserveSig] int SetDb(float v, in Guid c); [PreserveSig] int SetScalar(float v, in Guid c); [PreserveSig] int GetDb(out float v); [PreserveSig] int GetScalar(out float v);
        [PreserveSig] int SetChDb(int n, float v, in Guid c); [PreserveSig] int SetCh(int n, float v, in Guid c); [PreserveSig] int GetChDb(int n, out float v); [PreserveSig] int GetCh(int n, out float v);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, in Guid c); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPolicy { int a(); int b(); int c(); int d(); int e(); int f(); int g(); int h(); int i(); int j(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role); }
    [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ITopo { [PreserveSig] int GetConnectorCount(out int n); [PreserveSig] int GetConnector(int i, out IConn c); }
    [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IConn { [PreserveSig] int GetType_(out int t); [PreserveSig] int GetDataFlow(out int f); [PreserveSig] int ConnectTo(IConn c); [PreserveSig] int Disconnect(); [PreserveSig] int IsConnected(out int b); [PreserveSig] int GetConnectedTo(out IConn c); [PreserveSig] int GetConnectorIdConnectedTo(out nint s); [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [StructLayout(LayoutKind.Sequential)] public struct KSP { public Guid set; public int id, flags; }
    [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IKs { [PreserveSig] int KsProperty(in KSP p, int len, nint data, int dlen, out int ret); }

    static readonly PKEY Name = new("a45c254e-df1c-4efd-8020-67d146a850e0", 14), Container = new("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2);
    static Guid _g = Guid.Empty;
    static IEnum E() => (IEnum)new EnumeratorCls();
    static T Act<T>(IDev d) where T : class => d.Activate(typeof(T).GUID, 23, 0, out var o) == 0 ? (T)o : null;
    static object Prop(IDev d, PKEY k)
    {
        if (d.OpenPropertyStore(0, out var ps) != 0 || ps.GetValue(k, out var v) != 0) return null;
        try { return v.vt == 31 ? Marshal.PtrToStringUni(v.p) : v.vt == 72 ? Marshal.PtrToStructure<Guid>(v.p) : null; } finally { PropVariantClear(ref v); }
    }

    public sealed class Device { public string Id, Name; public bool Default; }
    public static List<Device> Outputs()
    {
        var l = new List<Device>(); var e = E(); string def = null; if (e.GetDefaultAudioEndpoint(0, 1, out var dd) == 0) dd.GetId(out def);
        if (e.EnumAudioEndpoints(0, 1, out var c) != 0) return l; c.GetCount(out int n);
        for (int i = 0; i < n; i++) if (c.Item(i, out var d) == 0) { d.GetId(out var id); l.Add(new Device { Id = id, Name = Prop(d, Name) as string ?? "Output", Default = id == def }); }
        return l;
    }
    public static bool SetOutput(string id) { try { var p = (IPolicy)new PolicyCls(); int hr = 0; for (int r = 0; r < 3; r++) hr |= p.SetDefaultEndpoint(id, r); return hr == 0; } catch (Exception e) { Log.Write("Switch output: " + e.Message); return false; } }

    public sealed class Channel
    {
        internal IVol V; internal List<ISimple> S = []; internal List<IMeter> M = []; public string Name, Exe; public uint Pid; public bool System;
        public double Volume { get { float v = 0; if (V != null) V.GetScalar(out v); else if (S.Count > 0) S[0].GetMasterVolume(out v); return v; } set { V?.SetScalar((float)value, _g); foreach (var s in S) s.SetMasterVolume((float)value, _g); } }
        public bool Muted { get { bool m = false; if (V != null) V.GetMute(out m); else if (S.Count > 0) S[0].GetMute(out m); return m; } set { V?.SetMute(value, _g); foreach (var s in S) s.SetMute(value, _g); } }
        public double Peak { get { float p = 0; foreach (var m in M) if (m.GetPeakValue(out var q) == 0) p = Math.Max(p, q); return p; } }
    }
    public static Channel Master(bool mic = false)
    {
        if (E().GetDefaultAudioEndpoint(mic ? 1 : 0, mic ? 2 : 1, out var d) != 0) return null; var v = Act<IVol>(d); if (v == null) return null;
        var c = new Channel { V = v, Name = Prop(d, Name) as string }; if (!mic && Act<IMeter>(d) is { } m) c.M.Add(m); return c;
    }
    /// <summary>Everything making sound on the current output, one entry per program.</summary>
    public static List<Channel> Apps()
    {
        var l = new List<Channel>(); if (E().GetDefaultAudioEndpoint(0, 1, out var d) != 0 || Act<IMgr>(d) is not { } mgr || mgr.GetSessionEnumerator(out var en) != 0) return l; en.GetCount(out int n);
        for (int i = 0; i < n; i++)
        {
            if (en.GetSession(i, out var o) != 0 || o is not ISess s) continue; s.GetState(out int st); if (st == 2) continue; s.GetProcessId(out uint pid); bool sys = s.IsSystemSoundsSession() == 0;
            var exe = sys ? null : N.ExePath(pid); if (!sys && exe == null) continue;
            var c = l.FirstOrDefault(x => sys ? x.System : x.Exe == exe); if (c == null) l.Add(c = new Channel { Pid = pid, Exe = exe, System = sys, Name = sys ? "System sounds" : Clips.AppName(exe) });
            if (o is ISimple v) c.S.Add(v); if (o is IMeter m) c.M.Add(m);
        }
        return [.. l.OrderBy(c => c.System).ThenBy(c => c.Name)];
    }

    /// <summary>Asks the Bluetooth audio driver to connect or let go of the headset with this container id.</summary>
    public static bool BluetoothAudio(Guid container, bool connect)
    {
        bool any = false; var e = E(); if (e.EnumAudioEndpoints(2, 0xF, out var c) != 0) return false; c.GetCount(out int n); var done = new HashSet<string>();
        for (int i = 0; i < n; i++)
        {
            if (c.Item(i, out var d) != 0 || Prop(d, Container) is not Guid g || g != container) continue;
            if (Act<ITopo>(d) is not { } t || t.GetConnector(0, out var cn) != 0 || cn.GetDeviceIdConnectedTo(out var id) != 0 || !done.Add(id) || e.GetDevice(id, out var kd) != 0 || Act<IKs>(kd) is not { } ks) continue;
            var p = new KSP { set = new("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"), id = connect ? 0 : 1, flags = 1 }; if (ks.KsProperty(p, Marshal.SizeOf<KSP>(), 0, 0, out _) >= 0) any = true;
        }
        return any;
    }
    public static HashSet<Guid> AudioContainers()
    {
        var r = new HashSet<Guid>(); if (E().EnumAudioEndpoints(2, 0xF, out var c) != 0) return r; c.GetCount(out int n);
        for (int i = 0; i < n; i++) if (c.Item(i, out var d) == 0 && Prop(d, Container) is Guid g) r.Add(g); return r;
    }
}
