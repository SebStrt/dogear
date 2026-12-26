// A page corner wrapped around a cylinder. p = distance from the screen's right and bottom edges.
sampler2D Snap  : register(s0);   // picture of the screen
sampler2D Paper : register(s1);   // back of the page
float4 A : register(c0);          // fold direction xy, pull length, radius
float4 B : register(c1);          // crease position, crease softness, canvas size, mode
float4 E : register(c2);          // shadow, veil, time, ripple
static const float PI = 3.14159265;

float inside(float2 q) { float2 s = saturate(q + 0.5); return s.x * s.y; }
float4 over(float4 a, float4 b) { return a + b * (1 - a.a); }

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float C = B.z;
    float2 p = (1 - uv) * C;
    float2 n = A.xy;
    float t = dot(p, n);
    float w = dot(p, float2(-n.y, n.x));
    float4 col;

    if (B.w > 0.5)
    {
        // Healing: the page flows back over the hole with a rippling lip.
        float e = A.z + E.w * (0.6 * sin(w * 0.018 + E.z * 9) + 0.4 * sin(w * 0.041 - E.z * 13));
        float d = t - e;
        float pad = E.w * 2 + 34;
        float on = saturate(d + 0.5) * saturate((pad - d) / 10);
        float3 c = tex2D(Snap, uv).rgb;
        c = c * (1 - 0.35 * exp(-d * d / 120)) + 0.20 * exp(-(d - 9) * (d - 9) / 26);
        float hole = d < 0 ? 0.6 * exp(d / 12) : 0;
        col = over(float4(c * on, on), float4(0, 0, 0, hole));
    }
    else
    {
        float k = smoothstep(B.x - B.y, B.x + B.y, w);     // 0 where the crease is already pressed flat
        float r = max(A.w * k, 0.6);
        float D = (A.z + PI * r) * 0.5;
        float q = saturate((D - t) / r);
        float th = asin(q);
        float edge = saturate(t - (D - r) + 0.5);
        float flat_ = step(D, t);

        float s = lerp(r * (PI - th), t - D + PI * r, flat_);
        float2 pb = p + n * (D - s - t);
        float ab = inside(pb) * edge;
        float3 cb = tex2D(Paper, saturate(1 - pb / C)).rgb;
        float x = t - D;
        float shade = 0.42 + 0.58 * cos(th * 0.98);
        shade += 0.30 * k * exp(-pow((x - r * 0.15) / (r * 0.75 + 1), 2));
        shade += (1 - k) * (0.55 * exp(-(x - 1.6) * (x - 1.6) / 1.2) - 0.16 * exp(-x / 26) * flat_);
        cb *= shade;

        float2 pf = p + n * (D - r * th - t);
        float af = inside(pf) * edge * (1 - flat_);
        float3 cf = tex2D(Snap, saturate(1 - pf / C)).rgb * (1 - 0.6 * q * q) + 0.07 * sin(q * PI);

        float reach = 7 + 20 * k * saturate(A.w / 30);
        float outd = max(-pb.x, -pb.y);
        float shOut = 0.5 * E.x * pow(saturate(1 - outd / reach), 2);
        float shIn = 0.62 * exp(-max(D - r - t, 0) / (7 + r * 0.7));
        float sh = lerp(shIn, shOut, flat_);

        col = over(float4(cb * ab, ab), float4(cf * af, af));
        col = over(col, float4(0, 0, 0, sh));
    }
    col.a = max(col.a, E.y);
    return col;
}
