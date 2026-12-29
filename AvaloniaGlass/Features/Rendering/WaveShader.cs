using SkiaSharp;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 화면 전환 물결 (SkSL). Distortion Waves (MIT, Jakub Antalik) 의 고리를 Skia 용으로 줄여 옮긴 것이다.
    /// 고리 밖은 이전 화면, 안은 새 화면이고 경계에서 둘 다 렌즈처럼 휘고 흐려진다.
    /// </summary>
    internal static class WaveShader
    {
        private const string Source = """
            uniform shader uOld;
            uniform shader uOldSoft;
            uniform shader uNew;
            uniform shader uNewSoft;
            uniform float2 uSize;
            uniform float2 uOrigin;
            uniform float uRadius;
            uniform float uTime;
            uniform float uEnergy;
            uniform float uSwell;
            uniform float uGravity;
            uniform float uGlow;
            uniform float uRim;
            uniform float uDark;
            uniform float3 uPalette[7];

            const float PI = 3.14159265;
            const float Cover = 14.0;

            float3 paletteAt(float u) {
                float x = fract(u) * 7.0;
                float3 color = float3(0.0);
                for (int i = 0; i < 7; i++) {
                    float away = abs(x - float(i));
                    away = min(away, 7.0 - away);
                    float weight = max(1.0 - away, 0.0);
                    color += uPalette[i] * (weight * weight * (3.0 - 2.0 * weight));
                }
                return color;
            }

            half4 main(float2 p) {
                float2 raw = p - uOrigin;
                float r = max(length(raw), 1.0);
                float2 n = raw / r;
                float turn = atan(raw.y, raw.x);
                float bend = 0.62 * sin(2.0 * turn + uTime * 1.1) + 0.38 * sin(3.0 * turn - uTime * 1.5 + 1.7);
                float d = r - uRadius + uSwell * bend;

                // 렌즈: 고리 위의 화면이 바깥으로 부풀고, 출발 전에는 원점으로 빨려 든다.
                float u = d / (90.0 * (d > 0.0 ? 0.85 : 1.5));
                // 원점에서는 당기는 힘을 0 으로 풀어 화면이 접히지 않게 한다.
                float pull = exp(-r / 420.0) * (1.0 - exp(-r / 70.0));
                float2 moved = n * uEnergy * 20.4 * exp(-u * u) - n * uGravity * pull;
                float2 at = clamp(p - moved, float2(0.5), uSize - 0.5);

                float blurAt = d / (d > 0.0 ? 54.0 : 144.0);
                float soft = clamp(uEnergy * exp(-blurAt * blurAt) * (uDark > 0.5 ? 1.0 : 0.75), 0.0, 1.0);

                float cover = smoothstep(-Cover, Cover, d);
                float3 color = float3(0.0);
                if (cover > 0.0) {
                    color += mix(float4(uOld.eval(at)), float4(uOldSoft.eval(at)), soft).rgb * cover;
                }
                if (cover < 1.0) {
                    color += mix(float4(uNew.eval(at)), float4(uNewSoft.eval(at)), soft).rgb * (1.0 - cover);
                }

                // 고리의 색: 앞은 짧고 뒤로 길게 끌린다.
                float lobes = 0.5 + 0.5 * sin(2.0 * turn + uTime * 1.4) * cos(turn - uTime * 0.7 + 1.2);
                float band = 0.0;
                if (d < 78.0) {
                    if (d >= 0.0) {
                        float k = 1.0 - d / 78.0;
                        band = k * k * k * (k * (k * 6.0 - 15.0) + 10.0);
                    } else {
                        band = pow(1.0 - clamp(-d / (180.0 * mix(0.6, 1.3, lobes)), 0.0, 1.0), 2.3);
                    }
                }
                band *= uGlow * (uDark > 0.5 ? 0.85 : 0.7);

                // 물결이 지나간 창 테두리에 남는 빛.
                float inset = min(min(p.x, p.y), min(uSize.x - p.x, uSize.y - p.y));
                float uneven = 0.55 + 0.45 * sin((p.x + p.y) * 0.011 + uTime * 1.7) * cos((p.x - p.y) * 0.007 - uTime);
                float hug = inset / (15.0 * (0.35 + uneven * 1.5));
                float reached = 1.0 - smoothstep(-54.0, 39.0, d);
                float rim = exp(-hug * hug) * reached * uRim * 0.8;

                float3 tint = paletteAt(0.62 + turn / (2.0 * PI) + uTime * 0.13 + d * 0.0015);
                float amount = 1.0 - (1.0 - band) * (1.0 - rim);
                color = mix(color, tint, amount);

                // 고리 바로 뒤의 밝은 심지.
                float core = exp(-pow(abs((d + 7.0) / 7.0), 2.0)) * uGlow;
                color = mix(color, float3(1.0), core * (uDark > 0.5 ? 0.5 : 0.65));

                return half4(half3(clamp(color, 0.0, 1.0)), 1.0);
            }
            """;

        private static readonly Lazy<SKRuntimeEffect> Compiled = new(Compile);

        public static SKRuntimeEffect Effect
        {
            get { return Compiled.Value; }
        }

        private static SKRuntimeEffect Compile()
        {
            SKRuntimeEffect? effect = SKRuntimeEffect.CreateShader(Source, out string errors);
            if (effect == null)
            {
                throw new InvalidOperationException("물결 셰이더를 컴파일하지 못했습니다: " + errors);
            }

            return effect;
        }
    }
}
