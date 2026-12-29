using SkiaSharp;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 유리 셰이더 (SkSL). liquid-glass (MIT, Bilal Abdullah Gürşen) 의 WebGL2 셰이더를 옮긴 것이다.
    /// 질감은 상수에서 나오므로 숫자를 함부로 정리하지 말 것.
    /// </summary>
    internal static class GlassShader
    {
        private const string Source = """
            uniform shader uBack;
            uniform shader uSoft;
            uniform float uUnit;
            uniform float uPixel;
            uniform float4 uBox;
            uniform float2 uCenter;
            uniform float2 uHalf;
            uniform float uRadius;
            uniform float uFieldRadius;
            uniform float uBodyX;
            uniform float3 uDrop;
            uniform float4 uSecond;
            uniform float2 uSecondShape;
            uniform float uBevel;
            uniform float uBand;
            uniform float3 uShadow;
            uniform float3 uSurface;
            uniform float3 uColor;
            uniform float4 uBorder;
            uniform float uBorderWidth;
            uniform float uEdgeClear;
            uniform float uClear;
            uniform float uRefract;
            uniform float uMagnify;
            uniform float uDispersion;
            uniform float2 uSoftMix;
            uniform float uFrost;
            uniform float uRadial;
            uniform float uSaturation;
            uniform float uBendCurve;
            uniform float uEdgeBand;
            uniform float uStrength;
            uniform float uMirror;
            uniform float2 uLightDir;
            uniform float uLightMix;
            uniform float4 uGlow;
            uniform float2 uLight;

            // 설계 단위 좌표의 배경색. soft 만큼 흐린 사본을 섞는다.
            float3 backdrop(float2 at, float soft) {
                float4 color = float4(uBack.eval(at * uUnit));
                if (soft > 0.001) {
                    color = mix(color, float4(uSoft.eval(at * uUnit)), clamp(soft, 0.0, 1.0));
                }
                return color.rgb + (1.0 - color.a) * uSurface;
            }

            // 배경을 bend 만큼 밀어 읽는다. 색마다 조금씩 다르게 휜다 (색수차).
            float3 bent(float2 at, float2 bend, float split, float soft) {
                float3 middle = backdrop(at + bend, soft);
                if (split * length(bend) < uPixel * 0.25) {
                    return middle;
                }
                return float3(
                    backdrop(at + bend * (1.0 + split), soft).r,
                    middle.g,
                    backdrop(at + bend * (1.0 - split), soft).b);
            }

            float roundRect(float2 p, float2 halfSize, float radius) {
                float2 q = abs(p) - halfSize + radius;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            // 유리의 모양: 몸통, 떨어져 나가는 물방울, 두 번째 몸통의 부드러운 합집합.
            float shapeAt(float2 p) {
                float body = roundRect(p - float2(uBodyX, 0.0), uHalf, uRadius);
                if (uDrop.y > 0.0) {
                    float drop = length(p - float2(uDrop.x, 0.0)) - uDrop.y;
                    float k = max(uDrop.z, 0.001);
                    float h = clamp(0.5 + 0.5 * (drop - body) / k, 0.0, 1.0);
                    body = mix(drop, body, h) - k * h * (1.0 - h);
                }
                if (uSecond.z > 0.0) {
                    float other = roundRect(p - uSecond.xy, uSecond.zw, uSecondShape.x);
                    float k = max(uSecondShape.y, 0.001);
                    float h = clamp(0.5 + 0.5 * (other - body) / k, 0.0, 1.0);
                    body = mix(other, body, h) - k * h * (1.0 - h);
                }
                return body;
            }

            // 굴절 방향을 정하는 모양. 모서리가 띠보다 각지면 대각선에서 방향이 꺾이므로 더 둥글게 잡는다.
            float fieldAt(float2 p) {
                return roundRect(p - float2(uBodyX, 0.0), uHalf, uFieldRadius);
            }

            float dim(float k) {
                return pow(clamp(k, 0.0, 1.0), 1.0 / 2.2);
            }

            float heightAt(float2 p) {
                float t = pow(clamp(-shapeAt(p) / uBevel, 0.0, 1.0), 1.0 / 1.4);
                return sqrt(max(1.0 - (1.0 - t) * (1.0 - t), 0.0));
            }

            half4 main(float2 p) {
                float2 local = p / uUnit - uCenter;
                float dist = shapeAt(local);
                float ny = local.y / uHalf.y;
                float nx = (local.x - uBodyX) / uHalf.x;

                // 그림자: 가까운 것과 넓은 것 두 겹. 칠하는 영역의 끝에 닿기 전에 사라진다.
                float edgeRoom = min(min(p.x - uBox.x, p.y - uBox.y), min(uBox.z - p.x, uBox.w - p.y));
                float shade = 0.0;
                if (uShadow.x > 0.0) {
                    float vertical = smoothstep(-0.1, 0.9, ny) * 0.92 + 0.08;
                    float outside = smoothstep(-4.0, 14.0, dist);
                    float near = 1.0 - smoothstep(-6.0, uShadow.y, shapeAt(local - float2(0.0, uShadow.z)));
                    float far = 1.0 - smoothstep(-10.0, uShadow.y * 1.5, shapeAt(local - float2(0.0, uShadow.z * 1.6)));
                    shade = clamp((near + far) * uShadow.x * vertical * outside, 0.0, 0.85) * smoothstep(0.0, 14.0, edgeRoom);
                }
                float4 outsideColor = float4(0.0, 0.0, 0.0, 1.0 - dim(1.0 - shade));

                float mask = 1.0 - smoothstep(-uPixel, uPixel, dist);
                if (mask <= 0.0) {
                    return half4(outsideColor);
                }

                // 경사면 높이에서 법선을 얻는다.
                float e = 1.25;
                float h = heightAt(local);
                float2 grad = float2(heightAt(local + float2(e, 0.0)) - h, heightAt(local + float2(0.0, e)) - h) / e;
                float3 normal = normalize(float3(-grad * 42.0, 1.0));
                float depth = clamp(1.0 - h, 0.0, 1.0);
                float edge = 1.0 - smoothstep(0.0, uBevel * uEdgeBand, -dist);
                float2 dir = normalize(float2(shapeAt(local + float2(e, 0.0)) - dist, shapeAt(local + float2(0.0, e)) - dist) + 0.000001);

                float3 glass;
                if (uClear > 0.5) {
                    if (uRadial > 0.0) {
                        // 카드: 테두리가 중심 쪽을 비추고, 안쪽으로 갈수록 빠르게 풀린다.
                        float2 toCenter = local - float2(uBodyX, 0.0);
                        float ratio = clamp(1.0 - abs(dist) / (min(uHalf.x, uHalf.y) * uEdgeBand / 0.35), 0.0, 1.0);
                        float2 bend = -toCenter / max(length(toCenter), 0.0001) * pow(ratio, uBendCurve) * uRadial;
                        glass = bent(uCenter + local, bend, uDispersion * 0.35, mix(uSoftMix.x, uSoftMix.y, ratio));
                    } else {
                        // 가운데는 확대하고 테두리는 안쪽으로 휜다.
                        float bendEdge = edge;
                        float2 bendDir = dir;
                        if (uBand > 0.0) {
                            float fd = fieldAt(local);
                            bendDir = normalize(float2(fieldAt(local + float2(e, 0.0)) - fd, fieldAt(local + float2(0.0, e)) - fd) + 0.000001);
                            bendEdge = 1.0 - smoothstep(0.0, uBand, -fd);
                        }
                        float2 magnified = local / (uMagnify * h + 1.0);
                        float2 bend = -bendDir * uRefract * pow(bendEdge, uBendCurve);
                        glass = bent(uCenter + magnified, bend, uDispersion * 0.35, mix(uSoftMix.x, uSoftMix.y, pow(bendEdge, 1.3)));
                    }
                    if (uSaturation != 1.0) {
                        glass = max(mix(float3(dot(glass, float3(0.2126, 0.7152, 0.0722))), glass, uSaturation), 0.0);
                    }
                } else {
                    glass = mix(uSurface, uColor, 1.0 - edge * uEdgeClear);
                }

                // 위쪽 반사.
                float top = (1.0 - smoothstep(-0.05, 0.75, ny)) * (1.0 - nx * 0.12) * 0.3 * uStrength * 0.6 + 0.02 * uStrength;
                glass *= float3(dim(1.0 - top), dim(1.0 - top), dim(1.0 - 0.72 * top));

                glass = mix(glass, uColor, uFrost * uClear);

                // 안쪽 음영: 테두리 바로 안, 왼쪽의 넓은 띠, 깊은 고리.
                float up = clamp(-dir.y, 0.0, 1.0);
                float right = clamp(dir.x, 0.0, 1.0);
                float left = clamp(-dir.x, 0.0, 1.0);
                float down = clamp(dir.y, 0.0, 1.0);
                float inner = 0.1 * uStrength;
                float innerBand = smoothstep(uBevel * -0.19, uBevel * -0.024, dist);
                glass *= dim(1.0 - innerBand * (up + left * 0.6 + right * 0.3 + down * 0.15) * inner * 2.2);
                float deepBand = smoothstep(uBevel * -0.73, uBevel * -0.13, dist);
                glass *= dim(1.0 - deepBand * left * inner * 2.0);
                float hx = (dist + uBevel * 0.45) / (uBevel * 0.26);
                glass *= dim(1.0 - exp(-hx * hx) * (right * 0.9 + up * 0.5 + left * 0.4 + down * 0.3) * inner * 1.5);

                // 테두리 빛. 커서가 올라오면 그쪽으로 조금 기운다.
                float rim = 0.55 * uStrength;
                float fresnel = pow(clamp(1.0 - normal.z, 0.0, 1.0), 6.0);
                float rimWidth = max(uPixel * 1.1, 1.0);
                float rimLine = 1.0 - smoothstep(0.0, rimWidth * 1.6, abs(dist + rimWidth * 1.8));
                float fall = exp(-(local.y / 30.0) * (local.y / 30.0));
                float studio = right * right * fall * 0.9 + down * down * 0.2 + left * left * 0.55;
                float lightCos = dot(dir, uLightDir);
                float facing = clamp(lightCos, 0.0, 1.0);
                float away = clamp(-lightCos, 0.0, 1.0);
                float lean = uLightMix * 0.4;
                float rimDir = mix(studio, facing * facing * 0.9 + away * away * 0.55, lean);
                float front = mix(right, facing, lean);
                glass += float3(rimLine * rimDir * rim + fresnel * front * 0.02 * step(0.001, rim));

                // 테두리는 휘어진 거울이다. 마주 보는 이웃의 색이 테두리에 비친다.
                if (uMirror > 0.0 && uClear > 0.5) {
                    float reach = clamp(uHalf.y * 1.1, 12.0, 90.0);
                    float mirrorDepth = min(uHalf.x, uHalf.y) * 0.58;
                    float into = clamp(-dist / mirrorDepth, 0.0, 1.0);
                    if (into < 1.0) {
                        float2 rimAt = uCenter + local - dir * dist;
                        float look = reach * (1.0 - into);
                        float3 seen = backdrop(rimAt + dir * (look * 0.4 + 3.0), 1.0) * 0.35
                            + backdrop(rimAt + dir * (look * 0.7 + 3.0), 1.0) * 0.35
                            + backdrop(rimAt + dir * (look + 3.0), 1.0) * 0.3;
                        float3 differs = (seen - uSurface) * 1.8;
                        float much = max(max(abs(differs.r), abs(differs.g)), abs(differs.b));
                        float3 hue = differs / max(much, 0.0001);
                        float band = (1.0 - into) * 0.7 * smoothstep(0.0, rimWidth * 1.8, -dist);
                        float mirror = min(max(rimLine, band), 1.0) * min(much, 1.0) * uMirror * (1.0 - uFrost) * uStrength;
                        glass *= 1.0 - max(-hue, 0.0) * mirror * 0.65;
                        glass += max(clamp(uSurface + hue, 0.0, 1.0) - glass, 0.0) * mirror;
                    }
                }

                // 누른 자리에서 번지는 빛. 칠하지 않고 원래 색을 밝힌다: 검정은 검정, 흰색은 흰색으로 남는다.
                if (uGlow.w > 0.0) {
                    float2 away2 = (local - uGlow.xy) / max(uGlow.z, 1.0);
                    float luminance = max(dot(glass, float3(0.2126, 0.7152, 0.0722)), 0.0001);
                    glass *= pow(luminance, 1.0 / (1.0 + uGlow.w * exp(-dot(away2, away2)))) / luminance;
                }
                if (uLight.y > 0.0) {
                    float white = uLight.y * max(1.0 - length(local - uGlow.xy) / max(uLight.x, 0.001), 0.0);
                    glass = mix(glass, float3(1.0), min(white, 1.0));
                }

                // 아래쪽 안에 모이는 따뜻한 빛.
                glass += float3(1.0, 0.92, 0.86) * smoothstep(0.72, 0.98, depth) * down * 0.08 * uStrength;

                if (uBorder.a > 0.0) {
                    glass = mix(glass, uBorder.rgb, smoothstep(-uBorderWidth - uPixel, -uBorderWidth + uPixel, dist) * uBorder.a);
                }

                return half4(mix(outsideColor, float4(clamp(glass, 0.0, 1.0), 1.0), mask));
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
                throw new InvalidOperationException("유리 셰이더를 컴파일하지 못했습니다: " + errors);
            }

            return effect;
        }
    }
}
