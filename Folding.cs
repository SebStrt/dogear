using System.Numerics;
using System.Windows.Interop;
using System.Windows.Media.Effects;
namespace Dogear;

/// <summary>Draws paper being folded into a plane or crumpled into a ball. Everything is flat drawing with a little 3D maths, so edges stay smooth.</summary>
static class Origami
{
    public static int Frames;       // for the self-test
    static readonly Vector3 Light = Vector3.Normalize(new(-.45f, -.7f, .62f));       // x right, y down, z towards you
    static readonly Color Rule = Color.FromRgb(74, 94, 128), RuleW = Color.FromRgb(140, 168, 208); static Brush Edge(Color tint, double a) => Ink.Light(tint) ? Ink.B(Color.FromRgb(0x50, 0x54, 0x60), a) : Ink.B(Ink.ChalkC, a);
    static double S(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    static Color Lit(Color c, double k) { if (Ink.Light(c)) k = .55 + .23 * k; return Shade(c, k); }      // white can only get darker
    static Color Shade(Color c, double k) => Color.FromRgb((byte)Math.Clamp(c.R * k, 0, 255), (byte)Math.Clamp(c.G * k, 0, 255), (byte)Math.Clamp(c.B * k, 0, 255));
    static Geometry Shape(IReadOnlyList<Point> p) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(p[0], true, true); c.PolyLineTo(p.Skip(1).ToList(), true, true); } g.Freeze(); return g; }
    static ImageBrush Skin(ImageSource skin, double w, double h, Matrix m) { var b = new ImageBrush(skin) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, w, h), Stretch = Stretch.Fill, Transform = new MatrixTransform(m) }; b.Freeze(); return b; }

    // ───── folding: the sheet is a pile of layers, and a fold turns over whatever lies beyond a crease ─────
    record Layer(List<Point> Poly, Matrix M, double Dark);
    static List<Layer> Fold(List<Layer> pile, Point a, System.Windows.Vector n, double angle)
    {
        if (angle <= 0) return pile; double k = Math.Cos(angle) - 1, at = n.X * a.X + n.Y * a.Y; var f = new Matrix(1 + k * n.X * n.X, k * n.X * n.Y, k * n.X * n.Y, 1 + k * n.Y * n.Y, -k * n.X * at, -k * n.Y * at);
        var stay = new List<Layer>(); var turn = new List<Layer>();
        foreach (var l in pile) { var s = Cut(l.Poly, a, n, -1); if (s.Count > 2) stay.Add(l with { Poly = s }); var t = Cut(l.Poly, a, n, 1); if (t.Count > 2) turn.Add(new(t.Select(f.Transform).ToList(), l.M * f, l.Dark + .45 * Math.Sin(angle))); }
        turn.Reverse(); stay.AddRange(turn); return stay;
    }
    static List<Point> Cut(List<Point> p, Point a, System.Windows.Vector n, int side)
    {
        var r = new List<Point>(); double D(Point q) => side * ((q.X - a.X) * n.X + (q.Y - a.Y) * n.Y);
        for (int i = 0; i < p.Count; i++) { var u = p[i]; var v = p[(i + 1) % p.Count]; double du = D(u), dv = D(v); if (du >= -1e-6) r.Add(u); if (du > 1e-6 && dv < -1e-6 || du < -1e-6 && dv > 1e-6) r.Add(u + (v - u) * (du / (du - dv))); }
        return r;
    }
    /// <summary>First the top corners go to the middle, then both slanted edges: the usual paper dart, nose up.</summary>
    public static void Dart(DrawingContext dc, ImageSource skin, double w, double h, Color tint, double p)
    {
        double one = Math.PI * S(p / .55), two = Math.PI * S((p - .45) / .55), c = Math.Cos(Math.PI / 8), s = Math.Sin(Math.PI / 8), q = Math.Sqrt(.5); var top = new Point(w / 2, 0);
        List<Layer> pile = [new([new(0, 0), new(w, 0), new(w, h), new(0, h)], Matrix.Identity, 0)];
        pile = Fold(pile, top, new(-q, -q), one); pile = Fold(pile, top, new(q, -q), one); pile = Fold(pile, top, new(-c, -s), two); pile = Fold(pile, top, new(c, -s), two);
        var edge = Ink.P(Edge(tint, .16 + .12 * p), 1);
        foreach (var l in pile)
        {
            var g = Shape(l.Poly); bool back = l.M.Determinant < 0; dc.DrawGeometry(back ? Ink.B(Lit(tint, 1.32)) : Skin(skin, w, h, l.M), edge, g);
            if (l.Dark > .01) dc.DrawGeometry(Ink.B(Colors.Black, Math.Min(.6, l.Dark)), null, g);
        }
    }

    /// <summary>The boat's first folds: the top half comes down, both corners go to the middle, and the lower edge turns up into a brim.</summary>
    public static void Hat(DrawingContext dc, ImageSource skin, double w, double h, Color tint, double p)
    {
        double one = Math.PI * S(p / .45), two = Math.PI * S((p - .38) / .37), three = Math.PI * S((p - .72) / .28), run = Math.Max(1, w / h), q = 1 / Math.Sqrt(1 + run * run), r = run * q; var top = new Point(w / 2, h / 2); List<Layer> pile = [new([new(0, 0), new(w, 0), new(w, h), new(0, h)], Matrix.Identity, 0)];
        pile = Fold(pile, top, new(0, -1), one); pile = Fold(pile, top, new(-q, -r), two); pile = Fold(pile, top, new(q, -r), two); pile = Fold(pile, new(0, h * .87), new(0, 1), three); var edge = Ink.P(Edge(tint, .16 + .12 * p), 1);
        foreach (var l in pile) { var g = Shape(l.Poly); bool back = l.M.Determinant < 0; dc.DrawGeometry(back ? Ink.B(Lit(tint, 1.32)) : Skin(skin, w, h, l.M), edge, g); if (l.Dark > .01) dc.DrawGeometry(Ink.B(Colors.Black, Math.Min(.6, l.Dark)), null, g); }
    }
    /// <summary>The finished boat, len wide, turned by deg. at is the middle of its waterline. wet draws a pencil wave in front, level below at: the top of the taskbar, which hides the rest.</summary>
    public static void Boat(DrawingContext dc, Point at, double len, double deg, double side, double time, double wet, Color tint, double level = 0)
    {
        dc.PushTransform(new TranslateTransform(at.X, at.Y)); dc.PushTransform(new RotateTransform(deg)); double k = len / 112, L = len; Point P(double x, double y) => new(x * L * side, y * L); var pen = Ink.P(Edge(tint, .62), 1.25 * Math.Clamp(k, .8, 1.6)); var rule = Ink.P(Ink.B(Ink.Light(tint) ? RuleW : Rule, .95), 1.1 * Math.Min(k, 1.5));
        void Face(double lum, params Point[] p) { var g = Shape(p); dc.DrawGeometry(Ink.B(Lit(tint, lum)), pen, g); }
        Face(.95, P(-.5, -.25), P(0, -.13), P(.5, -.25), P(.3, .06), P(-.3, .06)); Face(1.95, P(-.2, -.02), P(0, -.5), P(0, -.02)); Face(1.35, P(0, -.02), P(0, -.5), P(.2, -.02));
        foreach (var t in new[] { .4, .62, .84 }) { dc.DrawLine(rule, P(-.2 * t, -.5 + .48 * t), P(0, -.5 + .48 * t)); dc.DrawLine(rule, P(0, -.5 + .48 * t), P(.2 * t, -.5 + .48 * t)); }
        Face(2.05, P(-.5, -.25), P(0, -.08), P(0, .13), P(-.29, .13)); Face(1.6, P(0, -.08), P(.5, -.25), P(.29, .13), P(0, .13)); foreach (var t in new[] { .3, .62 }) { dc.DrawLine(rule, P(-.5 + .21 * t, -.25 + .38 * t), P(0, -.08 + .21 * t)); dc.DrawLine(rule, P(0, -.08 + .21 * t), P(.5 - .21 * t, -.25 + .38 * t)); } dc.Pop();
        if (wet > .01)
        {
            dc.PushOpacity(Math.Min(1, wet)); var blue = Ink.B(Color.FromRgb(0x7E, 0xA6, 0xD8), .85); for (int r = 0; r < 2; r++)
            {   // two lines that cross each other
                var g = new StreamGeometry(); using (var c = g.Open()) { double w = L * (r == 0 ? .5 : .33), y0 = level - (r == 0 ? 2.4 : 5.4) * k; bool first = true; for (double x = -w; x <= w; x += 3 * k) { double f = 1 - Math.Pow(x / w, 4), y = y0 + 2.3 * k * f * Math.Sin(x / (6.5 * k) + time * (r == 0 ? 3.1 : -2.4)); if (first) { c.BeginFigure(new(x, y), false, false); first = false; } else c.LineTo(new(x, y), true, true); } }
                dc.DrawGeometry(null, Ink.P(blue, 1.5 * Math.Min(k, 1.5)), g);
            } dc.Pop();
        } dc.Pop();
    }

    // ───── the finished plane ─────
    /// <summary>Points along (hx, hy). side 1 or -1 says which way is up for it, and flat 1 shows it from straight above.</summary>
    public static void Plane(DrawingContext dc, Point at, double len, double span, double hx, double hy, double side, double tilt, double flat, Color tint)
    {
        var f = new Vector3((float)hx, (float)hy, 0); double up = side * Math.Cos(tilt) * (1 - flat); var u = new Vector3((float)(hy * up), (float)(-hx * up), (float)Math.Sqrt(Math.Max(0, 1 - up * up))); var w = Vector3.Cross(f, u); float L = (float)len, o = (float)(1 - flat);
        Vector3 nose = f * .55f * L, tail = f * -.45f * L, lt = tail + w * (float)(span * len) + u * .08f * L * o, rt = tail - w * (float)(span * len) + u * .08f * L * o, li = tail + w * .04f * L * o, ri = tail - w * .04f * L * o, keel = tail + f * .07f * L - u * .25f * L * o;
        var faces = new List<(Vector3 a, Vector3 b, Vector3 c, bool wing)> { (nose, lt, li, true), (nose, ri, rt, true), (nose, li, keel, false), (nose, keel, ri, false) }; faces.Sort((x, y) => (x.a.Z + x.b.Z + x.c.Z).CompareTo(y.a.Z + y.b.Z + y.c.Z));
        Point P(Vector3 v) => new(at.X + v.X, at.Y + v.Y); double k = len / 118; var pen = Ink.P(Edge(tint, .62), 1.25 * Math.Min(1.4, Math.Max(k, .8))); var rule = Ink.P(Ink.B(Ink.Light(tint) ? RuleW : Rule, .95), 1.1 * Math.Min(k, 1.5));
        foreach (var (a, b, c, wing) in faces)
        {
            var n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < .01f) continue; n = Vector3.Normalize(n); if (n.Z < 0) n = -n; double lum = Math.Max(0, Vector3.Dot(n, Light));
            dc.DrawGeometry(Ink.B(Lit(tint, wing ? 1.05 + 1.0 * lum : .75 + .8 * lum)), null, Shape([P(a), P(b), P(c)]));
            if (wing) foreach (var t in new[] { .34f, .5f, .66f, .82f }) dc.DrawLine(rule, P(Vector3.Lerp(a, b, t)), P(Vector3.Lerp(a, c, t)));
            dc.DrawGeometry(null, pen, Shape([P(a), P(b), P(c)]));
        }
    }

    // ───── crumpling: the sheet wraps itself around a lumpy ball ─────
    const int G = 12;
    static readonly Vector3[] Lump = MakeLump(); static readonly (double u, double v)[] Knots = MakeKnots();
    /// <summary>Where the creases meet on the flat sheet; uneven, so it doesn't look like a chessboard.</summary>
    static (double, double)[] MakeKnots() { var r = new Random(9); return Enumerable.Range(0, (G + 1) * (G + 1)).Select(k => { int i = k % (G + 1), j = k / (G + 1); double J(int n) => n is 0 or G ? n : n + (r.NextDouble() - .5) * .78; return (J(i) / G, J(j) / G); }).ToArray(); }
    static Vector3[] MakeLump()
    {
        var r = new Random(5); var v = new Vector3[(G + 1) * (G + 1)];
        for (int j = 0; j <= G; j++) for (int i = 0; i <= G; i++)
            {
                double x = i * 2.0 / G - 1, y = j * 2.0 / G - 1, ring = Math.Max(Math.Abs(x), Math.Abs(y)), a = Math.Atan2(y, x) + (r.NextDouble() - .5) * .3 / Math.Max(ring, .3), pol = Math.PI * .95 * Math.Min(1, ring + (r.NextDouble() - .5) * .07), rad = .8 + .27 * r.NextDouble();
                v[j * (G + 1) + i] = new Vector3((float)(Math.Sin(pol) * Math.Cos(a)), (float)(Math.Sin(pol) * Math.Sin(a)), (float)Math.Cos(pol)) * (float)rad;
            }
        return v;
    }
    public static double BallSize(double w, double h) => Math.Clamp(Math.Sqrt(w * h) * .135, 30, 52);
    /// <summary>The ball on its own, turned by rot.</summary>
    public static void Ball(DrawingContext dc, ImageSource skin, double w, double h, Color tint, Point at, double r, Quaternion rot) => Mesh(dc, skin, w, h, tint, Lump.Select(v => Vector3.Transform(v, rot) * (float)r + new Vector3((float)at.X, (float)at.Y, 0)).ToArray(), 1);
    /// <summary>On the way there: what is close to the pulled corner goes first.</summary>
    public static void Crumple(DrawingContext dc, ImageSource skin, double w, double h, Color tint, Point hand, double p)
    {
        double e = S(p), R = Math.Min(w, h) * .42 * (1 - e) + BallSize(w, h) * e; var mid = new System.Windows.Vector(w / 2 + (hand.X - w / 2) * p * p, h / 2 + (hand.Y - h / 2) * p * p); var pts = new Vector3[Lump.Length];
        for (int j = 0; j <= G; j++) for (int i = 0; i <= G; i++)
            {
                var (u, v) = Knots[j * (G + 1) + i]; double far = Math.Sqrt(u * u + (1 - v) * (1 - v)) / 1.4143, q = S(p * 1.75 - .75 * far), tug = Math.Exp(-far * far * 14) * (1 - q); int at = j * (G + 1) + i; var L = Lump[at];
                double fx = u * w + (hand.X - 0) * tug, fy = v * h + (hand.Y - h) * tug, wave = Math.Sin(Math.PI * Math.Min(1, q + p * .25)); var n = L * (float)(26 * wave * (1 - q));      // creases before it curls up
                pts[at] = new Vector3((float)(fx + (mid.X + L.X * R - fx) * q), (float)(fy + (mid.Y + L.Y * R - fy) * q), (float)(L.Z * R * q)) + new Vector3(n.X, n.Y, (L.Length() - .93f) * 260 * (float)(wave * (1 - q)));
            }
        Mesh(dc, skin, w, h, tint, pts, S(p * 2.4));
    }
    static void Mesh(DrawingContext dc, ImageSource skin, double w, double h, Color tint, Vector3[] v, double shade)
    {
        var tris = new List<(float z, int a, int b, int c, float nz, double lum)>(G * G * 2);
        for (int j = 0; j < G; j++) for (int i = 0; i < G; i++)
            {
                int a = j * (G + 1) + i, b = a + 1, c = a + G + 1, d = c + 1; if ((i + j) % 2 == 0) { Add(a, b, d); Add(a, d, c); } else { Add(a, b, c); Add(b, d, c); }
            }
        void Add(int a, int b, int c) { var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]); float len = n.Length(); if (len < .05f) return; n /= len; tris.Add((v[a].Z + v[b].Z + v[c].Z, a, b, c, n.Z, Math.Max(0, Vector3.Dot(n.Z < 0 ? -n : n, Light)))); }
        tris.Sort((x, y) => x.z.CompareTo(y.z));
        foreach (var t in tris)
        {
            if (Math.Abs(t.nz) < .02f) continue; Point A = new(v[t.a].X, v[t.a].Y), B = new(v[t.b].X, v[t.b].Y), C = new(v[t.c].X, v[t.c].Y);
            Point T(int k) => new(Knots[k].u * w, Knots[k].v * h); var m = new Matrix(); { Point ta = T(t.a), tb = T(t.b), tc = T(t.c); var src = new Matrix(tb.X - ta.X, tb.Y - ta.Y, tc.X - ta.X, tc.Y - ta.Y, ta.X, ta.Y); src.Invert(); m = src * new Matrix(B.X - A.X, B.Y - A.Y, C.X - A.X, C.Y - A.Y, A.X, A.Y); }
            // A hair bigger than it is, so no gaps show between neighbours.
            var o = new Point((A.X + B.X + C.X) / 3, (A.Y + B.Y + C.Y) / 3); Point Grow(Point q) { var d = q - o; double l = d.Length; return l < .01 ? q : q + d * (.7 / l); } var g = Shape([Grow(A), Grow(B), Grow(C)]);
            dc.DrawGeometry(t.nz < 0 ? Ink.B(Lit(tint, 1.32)) : Skin(skin, w, h, m), null, g);
            double k = (t.lum - .5) * shade; dc.DrawGeometry(k < 0 ? Ink.B(Colors.Black, Math.Min(.7, -k * 1.15)) : Ink.B(Ink.ChalkC, Math.Min(.4, k * .55)), null, g);
        }
    }
}

/// <summary>How a paper plane or ball moves over all monitors, in screen pixels. No windows in here, so the self-test can play it through quickly.</summary>
sealed class Body
{
    // ───── window edges to land on; whoever moves the papers supplies them ─────
    public static Ledge[] Ledges = []; Ledge _seat; public bool Up => _seat.Id != 0; public nint Seat => _seat.Id; const double Grip = 14000, Weight = 6000, Slack = 320, Far = 400; double _rideX, _rideY;      // what lies there gains speed only so fast: more than Slack behind its window and it slips
    /// <summary>How far the middle lies above whatever it rests on, and how much space it needs above an edge. A boat also needs some length to sail.</summary>
    double Foot => Ball ? R : Boat ? R * Draft : R * .3; double Room => Ball ? R * 2 : Boat ? R * 1.3 : R * 1.2;
    bool Fits(in Ledge l, double x) => (!Boat || l.R - l.L >= R * 3) && x >= l.L - 2 && x < l.R + 2 && x >= _m.L && x < _m.R && l.Y - Room >= _w.T && l.Y < _w.B;
    /// <summary>The highest edge at x between two heights.</summary>
    bool Find(double x, double from, double to, out Ledge found) { found = default; foreach (var l in Ledges) if (l.Y >= from && l.Y <= to && (found.Id == 0 || l.Y < found.Y) && Fits(l, x)) found = l; return found.Id != 0; }
    void Land(in Ledge l)
    {
        if (Boat) { Floor = true; _seat = l; _rideX = l.VX; _rideY = l.VY; VX -= l.VX; VY -= l.VY; Splash = Math.Clamp(VY / (900 * K), .15, 1); VY = Math.Min(VY * .5, 330 * K); _sail = 0; return; }
        Y = l.Y - Foot; double v = VY - l.VY; if (Ball && v > 170 * K) { VY = Math.Min(0, l.VY - v * .5); return; } Floor = true; _seat = l; _rideX = l.VX; _rideY = l.VY; VX = VX * (Ball ? 1 : .8) - l.VX; VY = 0;      // from now on the speed is the one along the edge
    }
    /// <summary>Still on an edge at x? Two windows side by side at the same height count as one.</summary>
    bool Keeps(double x) { if (!Find(x, _seat.Y - 2, _seat.Y + 2, out var l)) return false; if (l.Id != _seat.Id) { VX += _seat.VX - l.VX; _rideX = l.VX; _rideY = l.VY; } _seat = l; if (!Boat) Y = l.Y - Foot; return true; }
    void Leave() { VX += _seat.VX; VY = Math.Clamp(_seat.VY, -2600 * K, 2600 * K); if (!Ball && Math.Abs(VX) > 40) Side = Math.Sign(VX); _seat = default; Still = Floor = false; _lost = _sleep = _path = _sail = 0; }
    void Loose() { if (Up) { Y = Math.Min(Y, _seat.Y - Foot); VX += _seat.VX; VY += _seat.VY; _seat = default; } Still = Floor = false; }

    /// <summary>How far a window moved. Pulling one side only makes it wider or narrower. False if it is suddenly somewhere else.</summary>
    static bool Way(in Ledge a, in Ledge b, out double dx, out double dy) { double l = b.WL - a.WL, r = b.WR - a.WR; dx = l * r <= 0 ? 0 : Math.Sign(l) * Math.Min(Math.Abs(l), Math.Abs(r)); dy = b.Y - a.Y; return Math.Abs(dx) <= Far && Math.Abs(dy) <= Far; }
    static Ledge Of(Ledge[] all, nint id) { foreach (var l in all) if (l.Id == id) return l; return default; }
    /// <summary>The windows were looked at again, dt seconds after the last time (0: too long ago to tell their speed). What lies on an edge rides along, slips or falls.</summary>
    public static void Shift(Ledge[] next, double dt, IReadOnlyList<Body> papers)
    {
        var was = Ledges; for (int i = 0; dt > 0 && i < next.Length; i++)
        {
            var o = Of(was, next[i].Id); if (o.Id == 0 || !Way(o, next[i], out var dx, out var dy)) continue; double q = 1 - Math.Exp(-dt / .08), vx = o.VX + (dx / dt - o.VX) * q, vy = o.VY + (dy / dt - o.VY) * q;      // evened out, because windows move in little jumps
            next[i] = next[i] with { VX = Math.Abs(vx) < 1 ? 0 : vx, VY = Math.Abs(vy) < 1 ? 0 : vy };
        }
        Ledges = next; bool stir = false; foreach (var b in papers) stir |= b.Ride(was, dt); if (stir) foreach (var b in papers) if (b.Ball && b.Still && !b.Floor) b.Still = false;      // it may have been lying on one that fell
    }
    bool Ride(Ledge[] was, double dt)
    {
        if (Gone) return false; double foot = Y + Foot;
        if (!Up)
        {   // a window pushed up under something that is falling catches it
            if (!Floor && !Still && dt > 0) foreach (var l in Ledges) { if (foot <= l.Y || VY < l.VY) continue; var a = Of(was, l.Id); if (a.Id != 0 && foot <= a.Y + .5 && Way(a, l, out _, out _) && Fits(l, X)) { Land(l); break; } } return false;
        }
        var o = _seat; var n = Of(Ledges, o.Id); if (n.Id == 0 || !Way(o, n, out var dx, out var dy)) { Leave(); return true; }
        double most = dt > 0 ? Grip * K * dt : 1e9; _rideX += Math.Clamp(n.VX - _rideX, -most, most); _rideY = Math.Min(n.VY, dt > 0 ? _rideY + Weight * K * dt : 1e9);
        if (n.VY - _rideY > Slack * K) { Y = Math.Min(Y + _rideY * dt, n.Y - Foot); _seat = n with { VY = _rideY }; Leave(); return true; }      // pulled away below it, or stopped dead on the way up
        double late = n.VX - _rideX, slip = Math.Abs(late) - Slack * K; if (slip > 0) { VX -= Math.Sign(late) * slip; _rideX += Math.Sign(late) * slip; Still = false; _sleep = _path = 0; }
        X += dx; _seat = n; Y = Boat ? Y + dy : n.Y - Foot; if (!In(_m, X, Y)) { Enter(); if (!In(_m, X, Y)) X = Math.Clamp(X, _m.L + R, _m.R - R); } if (!Keeps(X)) { Leave(); return true; } return dx != 0 || dy != 0;
    }

    public static List<(N.RECT M, N.RECT Work)> World = []; public static Func<List<(N.RECT M, N.RECT Work)>> Desks = N.Desks;
    public bool Ball, Boat, Still, Gone, Floor; double _sail; public double Splash; public const double Draft = .25; /* how much of R lies below the middle and above the water */ public N.RECT On => _m; public double Sea => Up ? _seat.Y : _w.B; public double X, Y, VX, VY, R = 40, K = 1, Turn; public int Side = 1; double _t, _lost, _sleep, _path; N.RECT _m, _w;
    /// <summary>Dogear's own corner: things roll back out of it, or the lifted corner would lie over them.</summary>
    public static Func<(int X, int Y, int Size)> Ramp = () => (0, 0, 0);
    double Push(double dt) { var (x, y, n) = Ramp(); return n > 0 && Math.Abs(_m.R - x) < 2 && Math.Abs(_m.B - y) < 2 && X + R > x - n && Y + Foot > y - n ? 520 * K * dt : 0; }
    public void Place(double x, double y) { X = x; Y = y; _seat = default; Enter(); }
    void Enter() { if (World.Count == 0) World = Desks(); var c = World.OrderBy(d => Math.Max(0, Math.Max(d.M.L - X, X - d.M.R)) + Math.Max(0, Math.Max(d.M.T - Y, Y - d.M.B))).First(); _m = c.M; _w = c.Work; }
    static bool In(N.RECT r, double x, double y) => x >= r.L && x < r.R && y >= r.T && y < r.B;

    public void Throw(double vx, double vy)
    {
        World = Desks(); Still = Floor = false; _seat = default; _lost = _sleep = _path = 0; double v = Math.Sqrt(vx * vx + vy * vy), max = 5200 * K; if (v > max) { vx *= max / v; vy *= max / v; v = max; } Enter(); if (v < 300 * K && Find(X, Y + Foot - R * .5, Y + Foot, out var l)) Y = l.Y - Foot;      // put down with most of it above an edge
        if (Boat) { _sail = 0; if (Math.Abs(vx) > 40) Side = Math.Sign(vx); } else if (!Ball) { if (Math.Abs(vx) > 40) Side = Math.Sign(vx); if (v < 260 * K) { vx = Side * 260 * K; vy = 40 * K; } } VX = vx; VY = vy;
    }
    public void Step(double dt) { if (Still || Gone) return; for (int i = 0; i < 4 && !Still && !Gone; i++) if (Boat) Sail(dt / 4); else if (Ball) Roll(dt / 4); else Glide(dt / 4); }

    void Glide(double dt)
    {
        _t += dt; double g = 520 * K, trim = 640 * K, v = Math.Max(70 * K, Math.Sqrt(VX * VX + VY * VY)), low = _w.B - R * .3, foot = Y + Foot;
        if (Floor && Up)
        {
            VX *= Math.Exp(-3.2 * dt); double up = Push(dt); VX -= up; if (Math.Abs(VX) < 90 * K && !World.Any(d => In(d.M, X + VX * dt, Y))) VX = 0; X += VX * dt; if (!In(_m, X, Y)) Enter(); if (!Keeps(X)) Leave(); else if (Math.Abs(VX) < 12 && up == 0) { VX = VY = 0; Still = true; } return;
        }
        if (Floor)      // it slides to a stop, but never half off the screen
        {
            VX *= Math.Exp(-3.2 * dt); double up = Push(dt); VX -= up; if ((X < _m.L || X > _m.R) && Math.Abs(VX) < 90 * K) VX = (X < _m.L ? -90 : 90) * K; X += VX * dt; Y = low; if (Math.Abs(VX) < 12 && up == 0) { VX = VY = 0; Still = true; } if (!In(_m, X, Y)) { var o = _m; Enter(); if (o.L == _m.L && o.T == _m.T) { if (X < o.L - R || X > o.R + R) Gone = true; } else Floor = false; } return;
        }
        // The classic paper plane equations: lift grows with speed, so it dips, picks up speed and rises again. Capped, or a hard throw would only loop.
        double a = Math.Atan2(-VY, VX * Side), lift = Math.Min(g * v * v / (trim * trim), 1.55 * g); a += Math.Clamp((lift - g * Math.Cos(a)) / v + .22 * Math.Sin(_t * 3.3), -5, 5) * dt; v += (-g * Math.Sin(a) - g * v * v / (trim * trim) / 9) * dt;
        VX = Side * v * Math.Cos(a); VY = -v * Math.Sin(a); X += VX * dt; Y += VY * dt;
        var at = World.FirstOrDefault(d => In(d.M, X, Y)); if (at.M.W > 0) { _m = at.M; _w = at.Work; _lost = 0; if (VY > 0 && Find(X, foot - .5, Y + Foot, out var edge)) Land(edge); else if (VY > 0 && Y >= _w.B - R * .3 && !World.Any(d => In(d.M, X, _m.B + 5))) { Floor = true; VX *= .8; VY = 0; Y = _w.B - R * .3; } return; }
        _lost += dt; double l = World.Min(d => d.M.L), r = World.Max(d => d.M.R), b = World.Max(d => d.M.B), top = World.Min(d => d.M.T); if (X < l - R * 2 || X > r + R * 2 || Y > b + R * 2 || _lost > (Y < top + 300 ? 6 : 1.2)) Gone = true;
    }
    /// <summary>Falls, splashes, then sails along the taskbar or the top edge of a window and turns round at the end, or goes down a waterfall to a lower monitor. After a while it drops anchor.</summary>
    void Sail(double dt)
    {
        const double under = Draft; double fl = Sea - R * under; _t += dt; Splash *= Math.Exp(-1.6 * dt); if (!Floor) { VY += 1700 * K * dt; VX *= Math.Exp(-.3 * dt); } else { double sea = fl + 2.2 * K * Math.Sin(_t * 1.9); VY += ((sea - Y) * 70 - VY * 3.4) * dt; VX += (Side * 42 * K - VX) * (1 - Math.Exp(-1.2 * dt)); _sail += dt; }
        double nx = X + VX * dt, ny = Y + VY * dt; var was = _m; double lvl = Math.Min(ny, fl); Walls(ref nx, lvl - R * (1 - under), dt); if (!Up && (was.L != _m.L || was.T != _m.T)) { fl = _w.B - R * under; if (ny < fl - 6 * K) Floor = false; }
        if (Up)
        {
            foreach (int s in new[] { -1, 1 }) { double end = s < 0 ? _seat.L : _seat.R; if (s * (nx + s * R - end) <= 0 || Find(end + s * 4, _seat.Y - 2, _seat.Y + 2, out _)) continue; if (s * VX > 0) VX = -VX * .62; nx = s > 0 ? Math.Max(end - R, nx - 700 * K * dt) : Math.Min(end + R, nx + 700 * K * dt); }
            if (!Keeps(nx)) { Leave(); X = nx; Y = ny; return; }
        }
        else if (!Floor && VY > 0 && Find(nx, Y + Foot - .5, ny + Foot, out var edge)) { Land(edge); X = nx; Y = ny; return; }
        var (cx, cy, n) = Ramp(); if (n > 0 && Math.Abs(_m.R - cx) < 2 && Math.Abs(_m.B - cy) < 2 && nx + R > cx - n && ny + Foot > cy - n) { Side = -1; VX -= 420 * K * dt; } else if (Math.Abs(VX) > 8 * K) Side = Math.Sign(VX);
        if (!Floor && ny >= fl) { Floor = true; Splash = Math.Clamp(VY / (900 * K), .15, 1); VY = Math.Min(VY * .5, 330 * K); } X = nx; Y = ny; if (_sail > 150) { VX = VY = 0; Y = fl; Still = true; }
    }
    /// <summary>Sideways: on to the next monitor if its floor isn't higher, otherwise bounce. True if it changed monitors.</summary>
    bool Walls(ref double nx, double ny, double dt)
    {
        bool moved = false;
        foreach (int s in new[] { -1, 1 })
        {
            double edge = s < 0 ? _m.L : _m.R; if (s * (nx + s * R - edge) <= 0) continue; double px = edge + s * 2; var next = World.FirstOrDefault(d => px >= d.M.L && px < d.M.R && ny + R <= d.Work.B + 2 && ny + R > d.M.T - 3000 && (ny >= d.M.T || ny < _m.T));
            if (next.M.W == 0) { if (s * VX > 0) VX = -VX * .62; nx = s > 0 ? Math.Max(edge - R, nx - 700 * K * dt) : Math.Min(edge + R, nx + 700 * K * dt); } else if (s * (nx - edge) > 0) { _m = next.M; _w = next.Work; moved = true; if (Ball && !Up && ny < _w.B - R - 1) Floor = false; }
        }
        return moved;
    }
    void Roll(double dt)
    {
        if (!Floor) VY += 2600 * K * dt; double nx = X + VX * dt, ny = Y + VY * dt, fl = _w.B - R, x0 = X, y0 = Y; if (Walls(ref nx, ny, dt)) fl = _w.B - R;
        if (Up) { if (Keeps(nx)) fl = ny = Y; else { Leave(); ny = Y; } } else if (VY > 0 && Find(nx, Y + R - .5, ny + R, out var l)) { Land(l); ny = Y; }
        else if (ny >= fl) { ny = fl; if (VY > 0) VY = VY > 170 * K ? -VY * .5 : 0; Floor = VY == 0; } else if (Floor && ny < fl - 1) Floor = false;
        if (Floor) { VX *= Math.Exp(-.85 * dt); double up = Push(dt); VX -= up; VX -= Math.Sign(VX) * Math.Min(Math.Abs(VX), 45 * K * dt); if (Math.Abs(VX) < 4 && up == 0) { VX = 0; Still = true; } }
        _path += Math.Abs(nx - x0) + Math.Abs(ny - y0); X = nx; Y = ny; _sleep += dt; if (_sleep > 1) { if (_path < 3) { VX = VY = 0; Still = true; } _sleep = _path = 0; }
    }
    /// <summary>Two balls bump into each other. A held one pushes and isn't pushed.</summary>
    public static bool Bump(Body a, Body b, bool aHeld, bool bHeld)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy), min = (a.R + b.R) * .94; if (d >= min || aHeld && bHeld) return false; if (d < .5) { dx = 1; dy = 0; d = 1; }
        dx /= d; dy /= d; double wa = aHeld ? 0 : bHeld ? 1 : .5, wb = 1 - wa, push = min - d, rel = (b.VX - a.VX) * dx + (b.VY - a.VY) * dy; a.X -= dx * push * wa; a.Y -= dy * push * wa; b.X += dx * push * wb; b.Y += dy * push * wb;
        if (rel < 0) { double j = -rel * 1.55; a.VX -= dx * j * wa; a.VY -= dy * j * wa; b.VX += dx * j * wb; b.VY += dy * j * wb; } if (push > .8 || rel < -20) { if (!aHeld) a.Loose(); if (!bHeld) b.Loose(); } return true;
    }
}

/// <summary>A piece of a window's top edge that can be seen, in screen pixels. Id is the window, WL and WR its left and right side, VX and VY how fast it moves.</summary>
readonly record struct Ledge(nint Id, int L, int R, int Y, int WL, int WR, double VX = 0, double VY = 0);

/// <summary>A note that became a paper plane or a ball. The note already counts as thrown away; double-click unfolds it, right-click clears it away.</summary>
sealed class Toy : Window
{
    public static readonly List<Toy> All = []; static bool _running; static TimeSpan _last;
    public readonly NoteData D; public readonly Body B; readonly BitmapSource _skin; readonly Color _tint; readonly nint _h; readonly int _px; readonly Look _look; bool _leaving;
    double _wet; Func<(int, int)> _hand; bool _real; double _gx, _gy; readonly Queue<(double t, double x, double y)> _trail = new(); double _now; Quaternion _rot = Quaternion.Identity; Vector3 _spin; double _hx, _hy = -1, _side = 1; 
    public bool Held => _hand != null; public const double BoatLen = 112;

    /// <summary>On a window everything below the edge is cut off, shadow included, or it would catch clicks meant for the title bar. A boat then looks as if its hull were behind the window; planes and balls keep a few pixels.</summary>
    void Cut()
    {
        double at = B.Up ? Math.Max(0, B.Sea - Math.Round(B.Y - _px / 2.0) + (B.Boat ? 0 : 6 * B.K)) / VisualTreeHelper.GetDpi(this).DpiScaleX : 0; if (at == _cut) return; _cut = at; _frame.Clip = at == 0 ? null : new RectangleGeometry(new Rect(0, 0, 4000, at));
    }
    readonly Grid _frame; double _cut;

    double _tilt, _tiltV;
    public Toy(NoteData d, bool ball, BitmapSource skin, double k, double x, double y, double hx = 0, double hy = -1, double side = 1, bool boat = false)
    {
        D = d; _skin = skin; _tint = NoteWindow.Tints[d.Tint % NoteWindow.Tints.Length]; _hx = hx; _hy = hy; _side = side; B = new Body { Ball = ball, Boat = boat, K = k, R = (ball ? Origami.BallSize(d.W, d.H) : 46) * k, Side = side < 0 ? -1 : 1 }; B.Place(x, y); _px = (int)((ball ? B.R * 2.3 + 44 * k : 190 * k));
        Title = "Dogear paper"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = null; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = 0; Width = Height = 100; Cursor = Cursors.Hand; Focusable = false;
        _look = new Look(this) { Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 4, Opacity = .5, Direction = 270 } }; Content = _frame = new Grid { Children = { _look } }; ToolTip = ball ? "Throw it, or double-click to smooth it out" : "Throw it, or double-click to unfold it"; ToolTipService.SetInitialShowDelay(this, 900);
        _h = new WindowInteropHelper(this).EnsureHandle(); N.ExStyle(_h, 0x80, true); ApplyPrivacy();
        // Straight from Windows: WPF looks up what was clicked from an older position and misses anything that flies.
        HwndSource.FromHwnd(_h).AddHook((nint h, int msg, nint w, nint l, ref bool handled) => { if (msg is 0x201 or 0x203) { handled = true; Pressed(ClickAt(), N.ClickTime(), false); } else if (msg == 0x202) { handled = true; if (_real) LetGo(); } return 0; });
        MouseRightButtonUp += (_, _) => Vanish(); DpiChanged += (_, _) => Dispatcher.BeginInvoke(() => { if (!_leaving) { Move(); _look.InvalidateVisual(); } });
        All.Add(this); foreach (var old in All.Where(t => !t.Held && t != this && !t._leaving).Take(Math.Max(0, All.Count(t => !t._leaving) - 10)).ToList()) old.Vanish(); Closed += (_, _) => { All.Remove(this); if (!All.Any(t => t.B.Up)) Watch(false); };
        Move(); Show(); Move(); Wake();
    }
    // ───── catching in flight; Grab runs on the mouse hook's thread, so it only reads a finished list ─────
    static volatile (double X, double Y, double Reach, bool Again, int Since, Toy T)[] _flying = []; public static volatile bool HookHeld; bool _hooked;
    public static bool Grab(int x, int y, int time)
    {
        foreach (var f in _flying) if ((!f.Again || unchecked((uint)(time - f.Since)) < System.Windows.Forms.SystemInformation.DoubleClickTime) && (x - f.X) * (x - f.X) + (y - f.Y) * (y - f.Y) < f.Reach * f.Reach) { HookHeld = true; var t = f.T; t.Dispatcher.BeginInvoke(DispatcherPriority.Send, () => t.Pressed(new N.POINT { X = x, Y = y }, time, true)); return true; }
        return false;
    }
    /// <summary>What the hook may catch: whatever is in the air or rolls, and the spot of a first click, because the paper may be gone from there by the second.</summary>
    static void Catchable()
    {
        var live = All.Where(t => !t._leaving).ToList(); _flying = live.Where(t => t._once).Select(t => ((double)t._click.X, (double)t._click.Y, 10 * t.B.K, true, t._clicked, t)).Concat(live.Where(t => !t.Held && !t.B.Still && !t.B.Gone).Where(t => !(t.B.Boat && t.B.Floor)).Select(t => (t.B.X, t.B.Y, t.B.R * (t.B.Ball ? 1.35 : 1.9), false, 0, t))).ToArray();
    }
    public void ApplyPrivacy() => N.SetWindowDisplayAffinity(_h, App.Set.Private && !App.Demo ? 0x11u : 0u);
    void Move() => N.SetWindowPos(_h, 0, (int)Math.Round(B.X - _px / 2.0), (int)Math.Round(B.Y - _px / 2.0), _px, _px, 0x4 | 0x10);

    // ───── clicks: a press only becomes a drag once the pointer moves; until then the paper stays exactly where it is, or resting planes would take off at every click ─────
    public static Func<(int, int)> Pointer = () => { N.GetCursorPos(out var c); return (c.X, c.Y); }; public static Func<bool> Button = N.LeftDown; public static Func<N.POINT> ClickAt = N.ClickPos;      // the self-test plays its own mouse
    N.POINT _click; int _clicked; bool _once, _waits, _eases; double _grabbed;
    bool Again(int time) => _once && unchecked((uint)(time - _clicked)) < System.Windows.Forms.SystemInformation.DoubleClickTime;
    /// <summary>Two clicks soon after each other unfold it, even if it moved in between. If it was dragged after the first, that one doesn't count.</summary>
    void Pressed(N.POINT p, int time, bool hooked)
    {
        if (_leaving) return; if (Again(time)) { _once = false; Unfold(); return; } _click = p; _clicked = time; _once = true;
        Hold(Pointer, true, B.X - p.X, B.Y - p.Y, hooked, true); Catchable();
    }
    public void Hold(Func<(int, int)> hand, bool real, double gx = 0, double gy = 0, bool hooked = false, bool click = false) { if (_leaving) return; _hooked = hooked; _hand = hand; _real = real; _gx = gx; _gy = gy; _trail.Clear(); _waits = click; _eases = false; if (!click) Drag(); if (real && !hooked) N.SetCapture(_h); Wake(); }
    void Drag() { _eases = _waits && _hooked; _waits = _once = false; _grabbed = _now; B.Still = B.Floor = false; N.Topmost(_h); }
    // Windows sometimes drops the capture between two windows or monitors, so only the button itself decides when the hand lets go (see Go).
    /// <summary>Lets go with the speed of the last moments of the hand's movement.</summary>
    public void LetGo() { if (!Held) return; Follow(); if (_waits) { Rest(); return; } var (vx, vy) = Speed(); Fling(vx, vy); }
    /// <summary>It was only a click: what lies there stays, what rolls stops, a boat sails on, and what was caught in the air falls from there.</summary>
    void Rest() { _hand = null; _waits = false; if (_real) { _real = false; N.ReleaseCapture(); } if (!B.Floor && !B.Still) B.Throw(0, 0); else if (!B.Boat) B.VX = 0; Wake(); }
    /// <summary>Right behind the taskbar, so that hides the hull. When a fullscreen app covers the taskbar, it covers the boat too.</summary>
    void Under()
    {
        _checked = _now; var bar = N.Tray(B.On); if (bar == 0) return; bool top = N.IsTopmost(bar); if (top && !N.IsTopmost(_h)) N.Topmost(_h); else if (top == N.IsTopmost(_h) && N.Above(bar, _h)) return; N.SetWindowPos(_h, bar, 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
    }
    double _checked;
    public void Fling(double vx, double vy) { _hand = null; if (_real) { _real = false; N.ReleaseCapture(); } B.Throw(vx, vy); if (B.Boat) Under(); _spin.X = (float)(vy / B.R * .5); Wake(); }
    (double, double) Speed() { if (_trail.Count < 2) return (0, 0); var a = _trail.Peek(); var b = _trail.Last(); double t = Math.Max(.012, b.t - a.t); return ((b.x - a.x) / t, (b.y - a.y) / t); }
    void Follow()
    {
        var (x, y) = _hand(); _trail.Enqueue((_now, x, y)); while (_trail.Count > 2 && _now - _trail.Peek().t > .085) _trail.Dequeue(); if (_waits) { if (Math.Abs(x - _click.X) < 5 * B.K && Math.Abs(y - _click.Y) < 5 * B.K) return; Drag(); }
        double q = _eases ? .4 + .6 * Math.Exp(-6 * (_now - _grabbed)) : 1; B.Place(x + _gx * q, y + _gy * q);      // caught far from its middle, it slides closer to the hand little by little
    }

    public void Unfold()
    {
        if (_leaving) return; double s = N.ScaleAt((int)B.X, (int)B.Y); N.RECT w = Body.World.Select(d => d.Work).OrderBy(r => Math.Max(0, Math.Max(r.L - B.X, B.X - r.R)) + Math.Max(0, Math.Max(r.T - B.Y, B.Y - r.B))).First();
        D.X = (int)Math.Clamp(B.X - D.W * s / 2, w.L + 10, Math.Max(w.L + 10, w.R - D.W * s - 10)); D.Y = (int)Math.Clamp(B.Y - D.H * s / 2, w.T + 10, Math.Max(w.T + 10, w.B - D.H * s - 10)); App.Undo.Forget(D); App.Notes.Reopen(D);      // that also takes this away
    }
    public void Vanish()
    {
        if (_leaving) return; _leaving = true; _hand = null; Catchable(); Relieved(); IsHitTestVisible = false; if (_real) { _real = false; N.ReleaseCapture(); } var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(170)); f.Completed += (_, _) => Close(); _look.BeginAnimation(OpacityProperty, f);
    }
    /// <summary>The note opens again: its toy stops where it is, and goes once the note has been drawn.</summary>
    public static void Taken(NoteData n, Action open)
    {
        var mine = All.Where(t => t.D == n && !t._leaving).ToList(); foreach (var t in mine) { t._leaving = true; t._hand = null; t.Relieved(); t.IsHitTestVisible = false; if (t._real) { t._real = false; N.ReleaseCapture(); } }
        Catchable(); open(); foreach (var t in mine) App.Frames(3, t.Close);
    }
    /// <summary>Where the toy of a note is right now, or null.</summary>
    public static Point? At(NoteData n) => All.LastOrDefault(t => t.D == n) is { } t ? new Point(t.B.X, t.B.Y) : null;

    // ───── taking over from the note's window: that one stays underneath and moves along until this one has been drawn, so there are never two papers and never none ─────
    Window _was; nint _wasH; N.RECT _wasAt; double _bx, _by;
    public void Relieve(Window note, nint h) { _was = note; _wasH = h; _wasAt = N.Rect(h); (_bx, _by) = (B.X, B.Y); App.Frames(3, Relieved); }
    void Along() => N.SetWindowPos(_wasH, 0, _wasAt.L + (int)Math.Round(B.X - _bx), _wasAt.T + (int)Math.Round(B.Y - _by), 0, 0, 0x1 | 0x4 | 0x10);
    void Relieved() { if (_was is not { } w) return; _was = null; w.Hide(); Dispatcher.BeginInvoke(w.Close, DispatcherPriority.Send); }
    public static void Resettle() { Body.World = Body.Desks(); foreach (var t in All.Where(t => !t.Held)) { t.B.Place(t.B.X, t.B.Y); t.B.Throw(0, 0); } Wake(); }

    static DispatcherTimer _calm;
    static void Wake() { _calm?.Stop(); if (_running) return; _running = true; _last = default; CompositionTarget.Rendering += Tick; }
    static void Tick(object s, EventArgs e)
    {
        var rt = ((RenderingEventArgs)e).RenderingTime; if (rt == _last) return; double dt = _last == default ? .008 : Math.Min((rt - _last).TotalSeconds, .04); _last = rt; Turn(dt);
    }
    // ───── window edges: looked up every frame while one of them moves, ten times a second while paper moves, five times a second while it rests on one, otherwise not at all ─────
    public static Func<Ledge[]> Windows = () => App.Demo ? [] : N.Ledges(); static double _seen, _hot; static bool _drag; static nint _hook; static N.WinEventProc _event; static DispatcherTimer _peek;
    static double Clock => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;
    bool Falls => !B.Still && !B.Floor; bool Calm => B.Still || B.Boat && B.Floor && B.Splash < .06;
    static bool Same(IEnumerable<Ledge> a, IEnumerable<Ledge> b) => a.Select(l => l with { VX = 0, VY = 0 }).SequenceEqual(b);
    static void Survey(List<Toy> live)
    {
        double now = Clock, since = now - _seen; if (now > _hot && since < .095 || !live.Any(t => t.Held || t.Falls || t.B.Up)) return;
        var next = Windows(); _seen = now; var was = Body.Ledges; var loose = live.Where(t => !t.Held || t._waits).ToList();
        if (loose.Any(t => t.Falls) ? !Same(was, next) : loose.Where(t => t.B.Up).Select(t => t.B.Seat).Distinct().Any(id => !Same(was.Where(l => l.Id == id), next.Where(l => l.Id == id)))) _hot = now + (_drag ? 10 : .5);
        var at = loose.Select(t => (t.B.X, t.B.Y)).ToList(); Body.Shift(next, since > .5 ? 0 : since, loose.Select(t => t.B).ToList()); for (int i = 0; i < loose.Count; i++) if (at[i] != (loose[i].B.X, loose[i].B.Y)) loose[i].Move();
    }
    /// <summary>While something rests on a window: Windows tells when that window is about to be dragged, and a slow timer finds the rest.</summary>
    static void Watch(bool on)
    {
        if (on == (_hook != 0)) return; if (!on) { N.UnhookWinEvent(_hook); _hook = 0; _drag = false; _peek.Stop(); return; }
        _event ??= (_, ev, h, _, _, _, _) =>
        {
            if (ev == 0xA) { if (!All.Any(t => t.B.Seat == h)) return; _drag = true; } else if (ev == 0xB) { if (!_drag) return; _drag = false; } else { if (ev is 3 or 0x16 or 0x17) Peek(); return; }      // 3: another window in front, 0x16 and 0x17: minimised and back
            _hot = Clock + (_drag ? 10 : .5); Wake();
        };
        _hook = N.SetWinEventHook(3, 0x17, 0, _event, 0, 0, 0); _peek ??= new DispatcherTimer(TimeSpan.FromMilliseconds(200), DispatcherPriority.Render, (_, _) => Peek(), Application.Current.Dispatcher); _peek.Start();
    }
    static void Peek() { if (_running) return; var live = All.Where(t => !t._leaving).ToList(); Survey(live); if (Clock < _hot || live.Any(t => !t.Calm)) Wake(); }
    static void Turn(double dt)
    {
        var live = All.Where(t => !t._leaving).ToList(); Survey(live);
        foreach (var t in live) t.Go(dt);
        for (int i = 0; i < live.Count; i++) for (int j = i + 1; j < live.Count; j++) if (live[i].B.Ball && live[j].B.Ball && Body.Bump(live[i].B, live[j].B, live[i].Held, live[j].Held)) { live[i].Move(); live[j].Move(); }
        Catchable();
        bool up = live.Any(t => t.B.Up); Watch(up); if (!(up && Clock < _hot) && live.All(t => !t.Held && t._was == null && t.Calm))
        {   // boats that only bob along don't need every frame
            if (!up) Body.Ledges = []; if (_running) { _running = false; CompositionTarget.Rendering -= Tick; } if (live.All(t => t.B.Still)) _calm?.Stop(); else { _calm ??= new DispatcherTimer(TimeSpan.FromMilliseconds(33), DispatcherPriority.Render, (_, _) => Turn(.033), Application.Current.Dispatcher); _calm.Start(); }
        }
        else if (!_running) Wake();
    }
    void Go(double dt)
    {
        _now += dt; if (Held) { if (_real && !(_hooked ? HookHeld : Button())) { LetGo(); return; } Follow(); if (_waits) return; (B.VX, B.VY) = Speed(); } else if (B.Still) return; else B.Step(dt); if (B.Gone) { _leaving = true; Relieved(); Close(); return; } if (_was != null) { Move(); Along(); return; }
        double v = Math.Sqrt(B.VX * B.VX + B.VY * B.VY);
        if (B.Boat)
        {
            if (!Held && _now - _checked > .5) Under();
            double goal = B.Floor ? 3.4 * Math.Cos(_now * 1.9) + 11 * B.Splash * Math.Sin(_now * 7) : Math.Clamp((Held ? -.012 : .02) * B.VX / B.K, -24, 24); for (int i = 0; i < 4; i++) { _tiltV += ((goal - _tilt) * 60 - _tiltV * 7) * dt / 4; _tilt += _tiltV * dt / 4; } _side += (B.Side - _side) * Math.Min(1, dt * 5); _wet += ((B.Floor ? 1 : 0) - _wet) * Math.Min(1, dt * 9);
        }
        else if (B.Ball)
        {
            float roll = (float)(B.VX / B.R), k = (float)Math.Min(1, dt * (B.Floor ? 30 : Held ? 4 : .4)); _spin.Z += ((Held ? roll * .25f : roll) - _spin.Z) * k; if (B.Floor || Held) { _spin.X *= 1 - k * .3f; _spin.Y *= 1 - k * .3f; }
            float w = _spin.Length(); if (w > .01f) _rot = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(_spin / w, w * (float)dt) * _rot);
        }
        else
        {
            double tx = _hx, ty = _hy; if (B.Floor) { tx = B.Side; ty = 0; } else if (!Held || v > 160 * B.K) { tx = B.VX / Math.Max(v, 1); ty = B.VY / Math.Max(v, 1); if (Held && Math.Abs(tx) > .35) B.Side = Math.Sign(tx); }
            double q = Math.Min(1, dt * (Held ? 9 : 16)); if (tx * _hx + ty * _hy < -.95) { _hx += -ty * .1; _hy += tx * .1; } _hx += (tx - _hx) * q; _hy += (ty - _hy) * q; double l = Math.Sqrt(_hx * _hx + _hy * _hy); if (l > .001) { _hx /= l; _hy /= l; } _side += (B.Side - _side) * Math.Min(1, dt * 9);
        }
        Move(); Cut(); _look.InvalidateVisual();
    }

    sealed class Look(Toy t) : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            Origami.Frames++; double f = VisualTreeHelper.GetDpi(this).DpiScaleX, c = t._px / 2.0; dc.PushTransform(new ScaleTransform(1 / f, 1 / f)); dc.DrawEllipse(Ink.Clear, null, new Point(c, c), t.B.R * 1.15, t.B.R * 1.15); 
            if (t.B.Boat) Origami.Boat(dc, new(c, c + t.B.R * .2), BoatLen * t.B.K, t._tilt, Math.Abs(t._side) < .12 ? .12 : t._side, t._now, t._wet, t._tint, t.B.Sea - t.B.Y - t.B.R * .2); else if (t.B.Ball) Origami.Ball(dc, t._skin, t.D.W, t.D.H, t._tint, new(c, c), t.B.R, t._rot); else Origami.Plane(dc, new(c, c), 118 * t.B.K, .44, t._hx, t._hy, t._side, .88 + (t.B.Floor ? 0 : .16 * Math.Sin(t._now * 2.6)), 0, t._tint); dc.Pop();
        }
    }
}

/// <summary>The pulling itself: the left edge folds the note into a plane, the bottom left corner crumples it. Let go early and it opens up again.</summary>
sealed partial class NoteWindow
{
    enum Bend { None, Plane, Ball, Boat }
    Bend _bend; double _p, _f; bool _heldBend, _done, _realPull; Func<(int, int)> _hand; Point _from, _at, _start; BitmapSource _skin; Sheet _sheet; readonly Queue<(double t, double x, double y)> _trail = new(); double _now, _vx2, _vy2;
    const double PlaneLen = 118;

    void Handles()
    {
        FrameworkElement Zone(Bend b, Cursor c, string tip) { var z = new Border { Background = Ink.Clear, Cursor = c, ToolTip = tip, HorizontalAlignment = HorizontalAlignment.Left }; ToolTipService.SetInitialShowDelay(z, 700); z.MouseLeftButtonDown += (_, e) => { e.Handled = true; var p = N.ClickPos(); z.CaptureMouse(); { _realPull = true; Pull(b, () => { N.GetCursorPos(out var q); return (q.X, q.Y); }, p.X, p.Y); } }; z.MouseLeftButtonUp += (_, _) => { z.ReleaseMouseCapture(); Release(); }; return z; }
        var edge = Zone(Bend.Plane, Cursors.SizeWE, "Pull inwards: paper plane"); edge.Width = 17; edge.Margin = new(0, 30, 0, 36); var corner = Zone(Bend.Ball, Cursors.SizeNESW, "Pull inwards: crumple it up"); corner.Width = corner.Height = 32; corner.VerticalAlignment = VerticalAlignment.Bottom;
        _top = Zone(Bend.Boat, Cursors.SizeNS, "Pull down: paper boat"); _top.HorizontalAlignment = HorizontalAlignment.Stretch; _top.VerticalAlignment = VerticalAlignment.Top; _top.Height = 7;
        _paper.Children.Add(edge); _paper.Children.Add(corner); _zones = [edge, corner, _top];
        IconBtn Mark(double turn, VerticalAlignment v, Thickness m) => new("down", 16, 12) { Color = Ink.Dim, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = v, Margin = m, RenderTransform = new RotateTransform(turn, 8, 8), Opacity = 0 };
        _marks = [Mark(-90, VerticalAlignment.Center, new(1, 0, 0, 0)), Mark(-135, VerticalAlignment.Bottom, new(4, 0, 0, 4)), Mark(0, VerticalAlignment.Top, new(44, 2, 0, 0))]; foreach (var k in _marks) _paper.Children.Add(k); Tricks();
    }
    IconBtn[] _marks = []; FrameworkElement[] _zones = []; FrameworkElement _top;

    /// <summary>Starts folding. The hand is a function, so the self-test can play one.</summary>
    public void Pull(bool ball, Func<(int, int)> hand, int x, int y) => Pull(ball ? Bend.Ball : Bend.Plane, hand, x, y);
    public void Boat(Func<(int, int)> hand, int x, int y) => Pull(Bend.Boat, hand, x, y);
    void Pull(Bend how, Func<(int, int)> hand, int x, int y)
    {
        if (_draw.On || _to != null || _leaving || _bend != Bend.None || _unfold < 1 || _mouse != null) return;
        _ang = _angV = _sV = 0; _s = 1; Transform(); _bend = how; _hand = hand; _heldBend = true; _done = false; _p = _f = 0; _start = new(x, y); _from = Local(x, y); _at = _from; _trail.Clear();
        foreach (var u in _marks.Append<UIElement>(_tools).Append(_grip)) { u.BeginAnimation(OpacityProperty, null); u.Opacity = 0; } _paper.UpdateLayout(); 
        var shot = new RenderTargetBitmap((int)Math.Ceiling((D.W + M) * _scale), (int)Math.Ceiling((D.H + M) * _scale), 96 * _scale, 96 * _scale, PixelFormats.Pbgra32); shot.Render(_paper); int m = (int)Math.Round(M * _scale); _skin = new CroppedBitmap(shot, new Int32Rect(m, m, Math.Min(shot.PixelWidth - m, (int)(D.W * _scale)), Math.Min(shot.PixelHeight - m, (int)(D.H * _scale)))); _skin.Freeze();
        if (_sheet == null) _outer.Children.Add(_sheet = new Sheet(this)); _sheet.Visibility = Visibility.Visible; _paper.Opacity = 0; _clip.Opacity = 0; Height = M * 2 + Math.Max(D.H, Math.Sqrt(D.W * D.W / 4 + D.H * D.H)); if (D.OnTop) N.Topmost(_h); Track();
    }
    Point Local(double x, double y) => new((x - D.X) / _scale, (y - D.Y) / _scale);
    public void Release() { if (!_heldBend) return; _heldBend = false; if (_done) Speed(); }
    void Speed() { if (_trail.Count > 1) { var a = _trail.Peek(); var b = _trail.Last(); double t = Math.Max(.012, b.t - a.t); _vx2 = (b.x - a.x) / t; _vy2 = (b.y - a.y) / t; } else _vx2 = _vy2 = 0; }
    /// <summary>One frame of folding. False once the note is flat again.</summary>
    bool Folding(double dt)
    {
        _now += dt; if (_heldBend && _realPull && !N.LeftDown()) Release(); if (_heldBend || _done && _trail.Count == 0) { var (x, y) = _hand(); if (!_done) _at = Local(x, y); _trail.Enqueue((_now, x, y)); while (_trail.Count > 2 && _now - _trail.Peek().t > .085) _trail.Dequeue(); }
        if (!_done)
        {
            double goal = 0; if (_heldBend) { var d = _at - _from; var way = _bend == Bend.Boat ? new System.Windows.Vector(0, Math.Min(D.H * .55, 190)) : _bend == Bend.Plane ? new System.Windows.Vector(D.W * .46, 0) : new System.Windows.Vector(D.W * .45, -D.H * .45); goal = Math.Clamp((d.X * way.X + d.Y * way.Y) / way.LengthSquared, 0, 1); }
            _p += (goal - _p) * Math.Min(1, dt * (_heldBend ? 20 : 11)); if (_heldBend && _p > .985) { _p = 1; _done = true; var (x, y) = _hand(); _start = new(x, y); _pile.Visibility = Visibility.Collapsed; App.Notes.Folded(D); }
            else if (!_heldBend && _p < .006) { _bend = Bend.None; _sheet.Visibility = Visibility.Collapsed; _paper.Opacity = _clip.Opacity = 1; _skin = null; Fit(); return false; }
        }
        else
        {
            _f = Math.Min(1, _f + dt / (_bend == Bend.Ball ? .03 : .26)); var l = _trail.Last(); N.SetWindowPos(_h, 0, (int)Math.Round(D.X - M * _scale + l.x - _start.X), (int)Math.Round(D.Y - M * _scale + l.y - _start.Y), 0, 0, 0x1 | 0x4 | 0x10);
            if (_f >= 1)
            {
                _leaving = true; Dispatcher.BeginInvoke(() =>            // not while drawing: making a window draws a frame of its own
                {
                    var toy = new Toy(D, _bend == Bend.Ball, _skin, _scale, l.x, l.y, boat: _bend == Bend.Boat); bool held = _heldBend; _heldBend = false; if (held) toy.Hold(_hand, _realPull); else toy.Fling(_vx2, _vy2);
                    IsHitTestVisible = false; toy.Relieve(this, _h);
                }, DispatcherPriority.Send); return true;
            }
        }
        _sheet.InvalidateVisual(); return true;
    }

    sealed class Sheet : FrameworkElement
    {
        readonly NoteWindow n; public Sheet(NoteWindow w) { n = w; IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext dc)
        {
            if (n._skin == null) return; Origami.Frames++; double w = n.D.W, h = n.D.H; var tint = Tints[n.D.Tint % Tints.Length]; dc.PushTransform(new TranslateTransform(M, M));
            if (n._bend == Bend.Ball) Origami.Crumple(dc, n._skin, w, h, tint, n._at, n._p);
            else if (n._bend == Bend.Boat)
            {
                if (!n._done) Origami.Hat(dc, n._skin, w, h, tint, n._p); else { double f = n._f * n._f * (3 - 2 * n._f), len = w * .75 + (Toy.BoatLen - w * .75) * f; Origami.Boat(dc, new(w / 2 + (n._at.X - w / 2) * f, h * .78 + (n._at.Y + 9 - h * .78) * f), len, 0, 1, 0, 0, tint); if (n._f < .4) { dc.PushOpacity(1 - n._f / .4); Origami.Hat(dc, n._skin, w, h, tint, 1); dc.Pop(); } }
            }
            else if (!n._done) Origami.Dart(dc, n._skin, w, h, tint, n._p);
            else
            {
                double f = n._f * n._f * (3 - 2 * n._f), len = h + (PlaneLen - h) * f, span = Math.Min(Math.Tan(Math.PI / 8), w / 2 / h); span += (.44 - span) * f; var c = new Point(w / 2 + (n._at.X - w / 2) * f, h * .55 + (n._at.Y - h * .55) * f);
                Origami.Plane(dc, c, len, span, 0, -1, 1, .88, 1 - f, tint); if (n._f < .35) { dc.PushOpacity(1 - n._f / .35); Origami.Dart(dc, n._skin, w, h, tint, 1); dc.Pop(); }
            }
            dc.Pop();
        }
    }
}
