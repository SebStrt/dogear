using System.Globalization;
using System.Text;
namespace Dogear;

/// <summary>A number that is exact to 28 digits while it can be, so 0.1 + 0.2 is 0.3, and goes on as an ordinary double when it gets too big or too small for that.</summary>
readonly struct Num
{
    readonly decimal _m; readonly double _f; readonly bool _big;
    public Num(decimal m) { _m = m; _f = (double)m; _big = false; }
    public Num(double f) { _f = f; _m = 0; _big = true; if (f == 0) _big = false; else if (Math.Abs(f) is < 7e27 and > 1e-12) try { _m = decimal.Parse(f.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture); _big = false; } catch (OverflowException) { } }      // a plain cast would only keep 15 digits
    public double F => _f; public bool Whole => _big ? Math.Floor(_f) == _f : decimal.Truncate(_m) == _m;
    static Num Op(Num a, Num b, Func<decimal, decimal, decimal> exact, Func<double, double, double> rough, bool canVanish = false)
    {
        if (!a._big && !b._big) try { var r = exact(a._m, b._m); if (!canVanish || Math.Abs(r) > 1e-14m || a._f == 0 || b._f == 0) return new(r); } catch (OverflowException) { } return new(Good(rough(a._f, b._f)));
    }
    static double Good(double f) => double.IsNaN(f) ? throw new CalcError("that isn't possible") : double.IsInfinity(f) ? throw new CalcError("too big for me") : f;
    public static Num operator +(Num a, Num b) => Op(a, b, (x, y) => x + y, (x, y) => x + y);
    public static Num operator -(Num a, Num b) => Op(a, b, (x, y) => x - y, (x, y) => x - y);
    public static Num operator *(Num a, Num b) => Op(a, b, (x, y) => x * y, (x, y) => x * y, true);
    public static Num operator /(Num a, Num b) => b._f == 0 ? throw new CalcError(a._f == 0 ? "that isn't possible" : "can't divide by zero") : Op(a, b, (x, y) => x / y, (x, y) => x / y, true);
    public static Num operator %(Num a, Num b) => b._f == 0 ? throw new CalcError("can't divide by zero") : Op(a, b, (x, y) => x - y * Math.Floor(x / y), (x, y) => x - y * Math.Floor(x / y));
    public static Num operator -(Num a) => a._big ? new(-a._f) : new(-a._m);
    public static Num Pow(Num a, Num b)
    {
        if (a._f == 0 && b._f < 0) throw new CalcError("can't divide by zero"); if (!a._big && b.Whole && Math.Abs(b._f) <= 400) try { decimal r = 1, x = a._m; for (int n = (int)Math.Abs(b._f); n > 0; n >>= 1) { if ((n & 1) == 1) r *= x; if (n > 1) x *= x; } if (r != 0 && (b._f >= 0 || Math.Abs(r) < 1e13m)) return new(b._f < 0 ? 1 / r : r); if (a._f == 0) return new(0m); } catch (OverflowException) { }
        return Clean(Math.Pow(a._f, b._f));
    }
    public static Num Clean(double f) { f = Good(f); var s = f.ToString("E13", CultureInfo.InvariantCulture); return s[..s.IndexOf('E')].TrimEnd('0').Length <= 11 ? new(double.Parse(s, CultureInfo.InvariantCulture)) : new(f); }      // sin 30° is 0.5, not 0.4999999999999999

    /// <summary>At most 16 digits, with the separators Windows is set to.</summary>
    public string Text(bool groups = true)
    {
        var c = CultureInfo.CurrentCulture; double a = Math.Abs(_f); if (a == 0) return "0"; if ((_big ? a >= 1e16 : Math.Abs(_m) >= 1e16m) || a < 1e-9) return _f.ToString("0.###########e+0", c);
        int whole = a >= 1 ? (int)Math.Floor(Math.Log10(a)) + 1 : 0; decimal m = Math.Round(_big ? (decimal)_f : _m, Math.Clamp(16 - whole, 0, 16)); return m.ToString(groups ? "#,##0.################" : "0.################", c);
    }
}
sealed class CalcError(string s) : Exception(s);

/// <summary>What the calculator knows, without any drawing. Times and divide go before plus and minus, and the whole sum stays readable above the result.</summary>
sealed class Calc
{
    sealed record Tok(string S, Num V, char Kind);            // Kind: n number, o operator, ( )
    readonly List<Tok> _t = []; string _entry; Num _val; string _label; bool _has, _done; string _op; Num _with; string _line = "";
    public string Error; public Num? Memory; public bool Degrees = true; public readonly List<(string line, Num v)> Past = [];
    static string Sep => CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator; static int Rank(string o) => o is "+" or "−" ? 1 : o is "×" or "÷" or "mod" ? 2 : 3;
    int Deep => _t.Count(t => t.Kind == '(') - _t.Count(t => t.Kind == ')'); bool AfterClose => _t.Count > 0 && _t[^1].Kind == ')';
    Num Cur => _entry != null ? Parse(_entry) : _val; bool Operand => _entry != null || _has;
    static Num Parse(string s) { int e = s.IndexOf('e'); s = s.TrimEnd('.', 'e', '+', '-'); if (s is "" or "-") return new(0m); return e < 0 && decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var m) ? new(m) : new(double.Parse(s, CultureInfo.InvariantCulture)); }

    public string Shown
    {
        get
        {
            if (Error != null) return Error; if (_entry == null) return _val.Text(); int e = _entry.IndexOf('e'); string n = e < 0 ? _entry : _entry[..e]; int d = n.IndexOf('.'); string w = d < 0 ? n : n[..d]; bool neg = w.StartsWith('-');
            return (neg ? "-" : "") + (decimal.TryParse(w.TrimStart('-'), out var m) ? m.ToString("#,##0", CultureInfo.CurrentCulture) : "0") + (d < 0 ? "" : Sep + n[(d + 1)..]) + (e < 0 ? "" : _entry[e..]);
        }
    }
    public Num Value => Error != null ? new(0m) : Cur;
    public string Line => _done || Error != null ? _line : Join() + (_label != null && _has && _entry == null ? (_t.Count > 0 ? " " : "") + _label : "");
    string Join() { var b = new StringBuilder(); foreach (var t in _t) { if (b.Length > 0 && b[^1] != '(' && t.Kind != ')') b.Append(' '); b.Append(t.S); } return b.ToString(); }

    void Fresh() { if (Error != null) Clear(); else if (_done) { _t.Clear(); _entry = null; _has = false; _label = null; _done = false; _val = new(0m); } }
    void Times() { if (AfterClose) _t.Add(new("×", default, 'o')); }
    public void Digit(char c) { Fresh(); Times(); if (_entry == null) { _entry = ""; _label = null; } if (_entry.Count(char.IsDigit) >= 16) return; if (_entry is "0" or "-0") _entry = _entry[..^1]; _entry += c; }
    public void Dot() { Fresh(); Times(); _entry ??= "0"; _label = null; if (!_entry.Contains('.') && !_entry.Contains('e')) _entry += "."; }
    public void Back() { if (Error != null || _done) { if (Error != null) Clear(); else _t.Clear(); return; } if (_entry == null) return; _entry = _entry[..^1]; if (_entry is "" or "-") _entry = "0"; }
    public void Clear() { _t.Clear(); _entry = null; _val = new(0m); _has = _done = false; _label = _op = null; Error = null; _line = ""; }
    public void ClearEntry() { if (Error != null || _done) Clear(); else { _entry = "0"; _label = null; } }
    /// <summary>Puts a finished number in, as if it had been worked out: from memory, the list or the clipboard.</summary>
    public void Put(Num v, string label = null) { Fresh(); Times(); _entry = null; _val = v; _has = true; _label = label; }
    void Push() { if (Operand) _t.Add(new(_label ?? Cur.Text(false), Cur, 'n')); _val = Cur; _entry = null; _has = false; _label = null; }

    public void Op(string o)
    {
        if (Error != null) return; if (_done) { var v = _val; Fresh(); Put(v); } Try(() =>
        {
            if (!Operand && _t.Count > 0 && _t[^1].Kind == 'o') _t.RemoveAt(_t.Count - 1); else if (!Operand && !AfterClose) Put(_val); Push();
            int from = _t.Count; int depth = 0; if (Rank(o) == 1) while (from > 0) { var k = _t[from - 1].Kind; if (k == ')') depth++; if (k == '(' && depth-- == 0) break; from--; } else from = _t.Count; if (from < _t.Count) _val = Work(_t.Skip(from).ToList());
            _t.Add(new(o, default, 'o'));
        });
    }
    public void Open() { Fresh(); if (Operand) { Push(); _t.Add(new("×", default, 'o')); } else Times(); _t.Add(new("(", default, '(')); }
    public void Close() { if (Error != null || _done || Deep <= 0) return; Try(() => { if (!Operand && !AfterClose) Put(_val); Push(); int from = _t.Count, depth = 0; while (from > 0) { var k = _t[from - 1].Kind; if (k == ')') depth++; if (k == '(' && depth-- == 0) break; from--; } _val = Work(_t.Skip(from).ToList()); _t.Add(new(")", default, ')')); }); }

    public void Equals_()
    {
        if (Error != null) { Clear(); return; } Try(() =>
        {
            if (_done) { if (_op == null) return; _t.Clear(); _t.Add(new(_val.Text(false), _val, 'n')); _t.Add(new(_op, default, 'o')); _t.Add(new(_with.Text(false), _with, 'n')); }      // once more, like 5 + 3 = = =
            else { if (!Operand && !AfterClose) Put(_val); Push(); while (Deep > 0) _t.Add(new(")", default, ')')); _op = _t.Count > 2 && _t[^1].Kind == 'n' && _t[^2].Kind == 'o' ? _t[^2].S : null; _with = _t[^1].V; }
            _line = Join() + " ="; _val = Work(_t); _done = true; _has = false; Past.Insert(0, (_line, _val)); if (Past.Count > 60) Past.RemoveAt(60);
        });
    }
    void Try(Action a) { string was = Join(); try { a(); } catch (CalcError e) { _line = Join() is { Length: > 0 } j ? j : was; Error = e.Message; } catch (Exception e) when (e is OverflowException or FormatException) { _line = was; Error = "too big for me"; } }

    static Num Work(List<Tok> t)
    {
        var n = new Stack<Num>(); var o = new Stack<string>(); void Do() { var op = o.Pop(); var b = n.Pop(); var a = n.Pop(); n.Push(op switch { "+" => a + b, "−" => a - b, "×" => a * b, "÷" => a / b, "mod" => a % b, "^" => Num.Pow(a, b), "yroot" => Root(a, b), _ => b }); }
        foreach (var x in t) if (x.Kind == 'n') n.Push(x.V); else if (x.Kind == '(') o.Push("("); else if (x.Kind == ')') { while (o.Peek() != "(") Do(); o.Pop(); } else { while (o.Count > 0 && o.Peek() != "(" && (Rank(o.Peek()) > Rank(x.S) || Rank(o.Peek()) == Rank(x.S) && x.S != "^")) Do(); o.Push(x.S); }
        while (o.Count > 0) Do(); return n.Pop();
    }
    static Num Root(Num a, Num b) { if (b.F == 0) throw new CalcError("that isn't possible"); if (a.F < 0 && b.Whole && Math.Abs(b.F) % 2 == 1) return -Num.Clean(Math.Pow(-a.F, 1 / b.F)); return Num.Clean(Math.Pow(a.F, 1 / b.F)); }

    public void Negate() { if (Error != null) return; if (_done) { var v = _val; Fresh(); Put(-v); return; } if (_entry != null) { _entry = _entry.StartsWith('-') ? _entry[1..] : "-" + _entry; return; } if (AfterClose) return; string l = _label; Put(-_val, l == null ? null : $"-({l})"); }
    /// <summary>200 + 10 % means ten percent of the 200; anywhere else it is a hundredth.</summary>
    public void Percent()
    {
        if (Error != null) return; if (_done) { var v = _val; Fresh(); Put(v); } if (AfterClose) return; var c = Cur; if (_t.Count > 1 && _t[^1].S is "+" or "−") { int from = _t.Count - 1, depth = 0; while (from > 0) { var k = _t[from - 1].Kind; if (k == ')') depth++; if (k == '(' && depth-- == 0) break; from--; } Try(() => { var r = Work(_t.Skip(from).Take(_t.Count - 1 - from).ToList()) * c / new Num(100m); _entry = null; Put(r); }); } else { _entry = null; Put(c / new Num(100m)); }
    }
    public void Fn(string f)
    {
        if (Error != null) return; if (_done) { var v = _val; string was = _line.TrimEnd('=', ' '); Fresh(); Put(v); } Num x; string l; int cut = -1;
        if (AfterClose && !Operand) { int i = _t.Count - 1, depth = 0; do { if (_t[i].Kind == ')') depth++; if (_t[i].Kind == '(') depth--; i--; } while (depth > 0); cut = i + 1; x = _val; var part = _t.Skip(cut).ToList(); var keep = _t.ToList(); _t.Clear(); _t.AddRange(part); l = Join(); _t.Clear(); _t.AddRange(keep); } else { x = Cur; l = "(" + (_label ?? x.Text(false)) + ")"; }
        Try(() =>
        {
            double a = x.F, r = Degrees ? a * Math.PI / 180 : a, back = Degrees ? 180 / Math.PI : 1; Num Trig(double v) => Num.Clean(Math.Abs(v) < 1e-15 ? 0 : v);
            Num y = f switch
            {
                "√" => a < 0 ? throw new CalcError("that isn't possible") : Num.Clean(Math.Sqrt(a)), "∛" => Num.Clean(Math.Cbrt(a)), "sqr" => x * x, "cube" => x * x * x, "1/" => new Num(1m) / x, "abs" => a < 0 ? -x : x,
                "sin" => Trig(Degrees && a % 180 == 0 ? 0 : Math.Sin(r)), "cos" => Trig(Degrees && Math.Abs(a % 180) == 90 ? 0 : Math.Cos(r)), "tan" => Degrees && Math.Abs(a % 180) == 90 ? throw new CalcError("that isn't possible") : Trig(Degrees && a % 180 == 0 ? 0 : Math.Tan(r)),
                "asin" => Num.Clean(Math.Asin(a) * back), "acos" => Num.Clean(Math.Acos(a) * back), "atan" => Num.Clean(Math.Atan(a) * back), "ln" => a <= 0 ? throw new CalcError("that isn't possible") : Num.Clean(Math.Log(a)), "log" => a <= 0 ? throw new CalcError("that isn't possible") : Num.Clean(Math.Log10(a)),
                "e^" => Num.Clean(Math.Exp(a)), "10^" => Num.Pow(new Num(10m), x), "fact" => Fact(x), _ => x
            };
            if (cut >= 0) _t.RemoveRange(cut, _t.Count - cut); _entry = null; Put(y, f == "fact" ? l + "!" : f + l);
        });
    }
    static Num Fact(Num x) { if (!x.Whole || x.F < 0) throw new CalcError("that isn't possible"); if (x.F > 170) throw new CalcError("too big for me"); var r = new Num(1m); for (int i = 2; i <= (int)x.F; i++) r *= new Num((decimal)i); return r; }
    public void Exp() { if (Error != null || _done || _entry == null || _entry.Contains('e')) return; _entry = _entry.TrimEnd('.') + "e+"; }

    /// <summary>One key press by name; the buttons, the keyboard and the self-test all come through here.</summary>
    public void Key(string k)
    {
        switch (k)
        {
            case { Length: 1 } when char.IsAsciiDigit(k[0]): if (_entry?.Contains('e') == true && !_done) { _entry += k; if (Math.Abs(double.Parse(_entry, CultureInfo.InvariantCulture)) > 1e300) _entry = _entry[..^1]; } else Digit(k[0]); break;
            case ".": Dot(); break; case "+" or "−" or "×" or "÷" or "mod" or "^" or "yroot": Op(k); break; case "=": Equals_(); break; case "(": Open(); break; case ")": Close(); break; case "%": Percent(); break; case "±": Negate(); break;
            case "⌫": Back(); break; case "C": Clear(); break; case "CE": ClearEntry(); break; case "exp": Exp(); break; case "π": Put(new Num(3.1415926535897932384626433833m), "π"); break; case "e": Put(new Num(2.7182818284590452353602874714m), "e"); break;
            case "MC": Memory = null; break; case "MR": if (Memory is { } r) Put(r); break; case "MS": if (Error == null) { Memory = Value; Settle(); } break; case "M+": if (Error == null) { Memory = (Memory ?? new Num(0m)) + Value; Settle(); } break; case "M−": if (Error == null) { Memory = (Memory ?? new Num(0m)) - Value; Settle(); } break;
            default: Fn(k); break;
        }
    }
    void Settle() { if (!_done && _entry != null) { var v = Cur; _entry = null; Put(v); } }
}

/// <summary>The Windows calculator, on lined paper.</summary>
sealed class CalculatorPage : Page
{
    public override string Heading => "Calculator"; public readonly Calc C = new(); bool _more, _second, _past, _vis; readonly Grid _keys = new(), _low = new(); readonly PaperScroll _list; readonly StackPanel _items = new(); readonly TextBlock _line = Ink.T("", 17, Ink.Dim), _big = Ink.T("0", 38); readonly IconBtn _hist; readonly RoughBox _sci; readonly TextBlock _mem = Ink.T("", 14, Ink.Dim); readonly Dictionary<string, RoughBox> _btn = [];
    sealed class Saved { public string Line { get; set; } public double V { get; set; } public string T { get; set; } }
    public CalculatorPage()
    {
        Focusable = true; FocusVisualStyle = null; Background = Ink.Clear; RowDefinitions.Add(new() { Height = new(26) }); RowDefinitions.Add(new() { Height = new(52) }); RowDefinitions.Add(new() { Height = new(33) }); RowDefinitions.Add(new());
        _line.HorizontalAlignment = HorizontalAlignment.Right; _line.TextTrimming = TextTrimming.None; var lb = new Grid { ClipToBounds = true, Margin = new(0, 0, 8, 0), Children = { _line } }; Children.Add(lb);
        _big.HorizontalAlignment = HorizontalAlignment.Right; _big.VerticalAlignment = VerticalAlignment.Bottom; _big.Margin = new(0, 0, 8, 2); var bb = new Grid { Background = Ink.Clear, Cursor = Cursors.Hand, ToolTip = "Click to copy", Children = { _big } }; SetRow(bb, 1); Children.Add(bb); bb.MouseLeftButtonUp += (_, _) => Copy();
        var bar = new Grid(); SetRow(bar, 2); Children.Add(bar); var mem = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var k in new[] { "MC", "MR", "M+", "M−", "MS" }) { var t = Small(k, () => Do(k), k switch { "MC" => "Forget the stored number", "MR" => "Bring the stored number back", "M+" => "Add this to the stored number", "M−" => "Take this off the stored number", _ => "Store this number" }); mem.Children.Add(t); } _mem.Margin = new(8, 0, 0, 0); mem.Children.Add(_mem); bar.Children.Add(mem);
        var side = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; _sci = Small("more keys", () => { _more = !_more; App.Set.MoreKeys = _more; App.Set.Save(); Keys(); }, "Roots, powers, sine and so on"); side.Children.Add(_sci); _hist = new IconBtn("history", 34, 21, "What you worked out before", () => { _past = !_past; Lay(); }); side.Children.Add(_hist); bar.Children.Add(side);
        _list = new PaperScroll { Content = _items }; SetRow(_low, 3); Children.Add(_low); _low.Children.Add(_keys); _low.Children.Add(_list); _more = App.Set?.MoreKeys ?? false;
        foreach (var p in Store.Load<List<Saved>>("sums")) C.Past.Add((p.Line, decimal.TryParse(p.T, NumberStyles.Float, CultureInfo.InvariantCulture, out var m) ? new Num(m) : new Num(p.V)));
        MouseLeftButtonDown += (_, _) => Focus(); PreviewTextInput += (_, e) => { foreach (var c in e.Text) if (Typed(c) is { } k) { Do(k); Blink(k); e.Handled = true; } };
        PreviewKeyDown += (_, e) =>
        {
            bool ctrl = Keyboard.Modifiers == ModifierKeys.Control; string k = e.Key switch { Key.Enter => "=", Key.Back => "⌫", Key.Delete => "CE", _ => null }; if (k != null) { Do(k); Blink(k); e.Handled = true; } else if (ctrl && e.Key == Key.C) { Copy(); e.Handled = true; } else if (ctrl && e.Key == Key.V) { Paste(); e.Handled = true; }
        }; Keys(); Lay();
    }
    static string Typed(char c) => c switch { >= '0' and <= '9' => c.ToString(), '.' or ',' => ".", '+' => "+", '-' => "−", '*' or 'x' => "×", '/' or ':' => "÷", '^' => "^", '%' => "%", '(' => "(", ')' => ")", '=' => "=", '!' => "fact", '@' => "√", 'c' => "C", 'p' => "π", _ => null };
    public override void Shown() { _vis = true; Say(); App.After(60, () => { if (_vis) Focus(); }); }
    public override void Hidden() { _vis = false; _past = false; Lay(); }
    static RoughBox Small(string s, Action a, string tip) { var b = RoughBox.Button(s, a, double.NaN, s.Length + s[0], Ink.Dim); b.Height = 29; b.Stroke = Ink.Clear; b.Margin = new(0, 2, 2, 2); b.ToolTip = tip; var t = (TextBlock)b.Child; t.FontSize = 15; t.Margin = new(7, 0, 7, 1); System.Windows.Automation.AutomationProperties.SetName(b, tip); return b; }
    void Lay() { _keys.Visibility = _past ? Visibility.Collapsed : Visibility.Visible; _list.Visibility = _past ? Visibility.Visible : Visibility.Collapsed; _hist.Active = _past; _sci.Visibility = _past ? Visibility.Hidden : Visibility.Visible; if (_past) Fill(); }

    void Keys()
    {
        string[][] few = [["%", "CE", "C", "⌫"], ["1/", "sqr", "√", "÷"], ["7", "8", "9", "×"], ["4", "5", "6", "−"], ["1", "2", "3", "+"], ["±", "0", ".", "="]];
        string[][] many = _second ? [["2nd", "deg", "π"], ["asin", "acos", "atan"], ["cube", "∛", "yroot"], ["e^", "e", "abs"], ["10^", "exp", "mod"], ["(", ")", "fact"]] : [["2nd", "deg", "π"], ["sin", "cos", "tan"], ["^", "ln", "log"], ["e^", "e", "abs"], ["10^", "exp", "mod"], ["(", ")", "fact"]];
        _keys.Children.Clear(); _keys.RowDefinitions.Clear(); _keys.ColumnDefinitions.Clear(); _btn.Clear(); int cols = _more ? 7 : 4; for (int i = 0; i < cols; i++) _keys.ColumnDefinitions.Add(new()); for (int j = 0; j < 6; j++) _keys.RowDefinitions.Add(new());
        for (int j = 0; j < 6; j++) { var row = _more ? [.. many[j], .. few[j]] : few[j]; for (int i = 0; i < cols; i++) Add(row[i], i, j); } ((TextBlock)_sci.Child).Text = _more ? "fewer keys" : "more keys";
    }
    void Add(string k, int i, int j)
    {
        bool num = k.Length == 1 && char.IsAsciiDigit(k[0]) || k is "." or "±"; string face = k switch { "1/" => "1/x", "sqr" => "x²", "√" => "√x", "cube" => "x³", "∛" => "∛x", "^" => "xʸ", "yroot" => "ʸ√x", "e^" => "eˣ", "10^" => "10ˣ", "abs" => "|x|", "fact" => "n!", "deg" => C.Degrees ? "deg" : "rad", "asin" => "sin⁻¹", "acos" => "cos⁻¹", "atan" => "tan⁻¹", "." => CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator, _ => k };
        string tip = k switch { "CE" => "Clear this number", "C" => "Clear everything", "⌫" => "Delete the last digit", "1/" => "One divided by it", "sqr" => "Squared", "√" => "Square root", "cube" => "Cubed", "∛" => "Cube root", "^" => "To the power of", "yroot" => "The y-th root", "abs" => "Without its sign", "fact" => "Factorial", "deg" => C.Degrees ? "Angles in degrees; click for radians" : "Angles in radians; click for degrees", "exp" => "Times ten to the power of", "mod" => "Remainder", "2nd" => "Other functions", "%" => "Percent", "±" => "Change the sign", _ => null };
        var b = RoughBox.Button(face, () => { if (k == "2nd") { _second = !_second; Keys(); } else if (k == "deg") { C.Degrees = !C.Degrees; Keys(); } else Do(k); Focus(); }, double.NaN, k[0] % 23 + k.Length, k == "=" ? Ink.Amber : null); b.Height = double.NaN; b.Margin = new(2.5, 2, 2.5, 2); b.Stroke = k == "=" ? Ink.Amber : num ? Ink.Dim : Ink.B(Ink.DimC, .5); b.ToolTip = tip; if (tip != null) ToolTipService.SetInitialShowDelay(b, 900); if (k == "2nd" && _second) b.Fill = Ink.B(Ink.AmberC, .18);
        var t = (TextBlock)b.Child; t.Margin = new(0, 0, 0, 2); t.FontSize = num ? 22 : "÷×−+=".Contains(k) ? 27 : face.Length > 4 ? 14 : _more && face.Length > 2 ? 16 : 19; if (!num && k != "=") t.Foreground = "÷×−+".Contains(k) ? Ink.Amber : Ink.B(Ink.ChalkC, .85); System.Windows.Automation.AutomationProperties.SetName(b, tip ?? k); if (k == "⌫") b.Child = new IconBtn("erase", 30, 23) { Color = Ink.B(Ink.ChalkC, .85) }; SetColumn(b, i); SetRow(b, j); _keys.Children.Add(b); _btn[k] = b;
    }
    void Blink(string k) { if (!_btn.TryGetValue(k, out var b)) return; b.Fill = Ink.B(Ink.AmberC, .22); b.InvalidateVisual(); App.After(110, () => { b.Fill = null; b.InvalidateVisual(); }); }
    public void Do(string k) { int n = C.Past.Count; var top = n > 0 ? C.Past[0] : default; C.Key(k); Say(); if (k == "=" && C.Past.Count > 0 && (C.Past.Count != n || C.Past[0].line != top.line)) Keep(); }
    void Keep() => Store.Save("sums", C.Past.Select(p => new Saved { Line = p.line, V = p.v.F, T = p.v.Text(false) is var t && decimal.TryParse(t, NumberStyles.Float, CultureInfo.CurrentCulture, out var m) ? m.ToString(CultureInfo.InvariantCulture) : null }).ToList());
    void Say()
    {
        _line.Text = C.Line; _big.Text = C.Shown; _big.Foreground = C.Error != null ? Ink.Red : Ink.Chalk; _big.FontSize = C.Error != null ? 25 : C.Shown.Length > 22 ? 25 : C.Shown.Length > 16 ? 30 : 38; _mem.Text = C.Memory is { } m ? "M " + (m.Text() is { Length: > 9 } l ? l[..8] + "…" : m.Text()) : "";
    }
    void Copy() { if (C.Error != null) return; if (App.Clips.Copy(new Clip { Kind = "text", Text = C.Value.Text(false) })) { _line.Text = "copied"; _line.Foreground = Ink.Amber; App.After(900, () => { _line.Foreground = Ink.Dim; Say(); }); } }
    void Paste() { try { if (Clipboard.ContainsText() && decimal.TryParse(Clipboard.GetText().Trim().Replace("\u00A0", "").Replace(" ", ""), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var m)) { C.Put(new Num(m)); Say(); } } catch (COMException) { } }
    void Fill()
    {
        _items.Children.Clear(); foreach (var (line, v) in C.Past) { var r = new Row(null, v.Text(), line, () => { C.Put(v); _past = false; Lay(); Say(); Focus(); }); r.ColumnDefinitions[0].Width = new(8); r.ToolTip = "Go on with this number"; _items.Children.Add(r); }
        if (C.Past.Count == 0) _items.Children.Add(Empty("history", "Your sums will be listed here.")); else { var b = Small("forget all", () => { C.Past.Clear(); Keep(); Fill(); }, "Empty this list"); b.HorizontalAlignment = HorizontalAlignment.Left; b.Height = 26; b.Margin = new(0); _items.Children.Add(b); }
    }
}
