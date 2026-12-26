using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
namespace Dogear;

sealed class CurlEffect : ShaderEffect
{
    static readonly PixelShader Shader = Make();
    static PixelShader Make()
    {
        using var r = new StreamReader(typeof(CurlEffect).Assembly.GetManifestResourceStream("curl.hlsl"));
        var ps = new PixelShader(); ps.SetStreamSource(new MemoryStream(N.CompileShader(r.ReadToEnd(), "ps_3_0"))); ps.Freeze(); return ps;
    }
    public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty("Input", typeof(CurlEffect), 0);
    public static readonly DependencyProperty PaperProperty = RegisterPixelShaderSamplerProperty("Paper", typeof(CurlEffect), 1);
    public static readonly DependencyProperty AProperty = Reg("A", 0), BProperty = Reg("B", 1), EProperty = Reg("E", 2);
    static DependencyProperty Reg(string n, int i) => DependencyProperty.Register(n, typeof(Point4D), typeof(CurlEffect), new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(i)));
    public Brush Paper { set => SetValue(PaperProperty, value); }
    public Point4D A { set => SetValue(AProperty, value); }
    public Point4D B { set => SetValue(BProperty, value); }
    public Point4D E { set => SetValue(EProperty, value); }
    public CurlEffect() { PixelShader = Shader; UpdateShaderValue(InputProperty); UpdateShaderValue(PaperProperty); UpdateShaderValue(AProperty); UpdateShaderValue(BProperty); UpdateShaderValue(EProperty); }
}
