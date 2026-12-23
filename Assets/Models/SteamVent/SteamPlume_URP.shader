Shader "EchoShade/SteamPlumeURP"
{
    Properties
    {
        _BaseColorLow ("Nozzle Hot Color", Color) = (1.0, 0.42, 0.16, 1.0)
        _BaseColorMid ("Mid Warm Color", Color) = (1.0, 0.78, 0.58, 1.0)
        _BaseColorTop ("Top Cool Color", Color) = (0.90, 0.94, 0.98, 1.0)
        _SteamDensity ("Steam Density", Range(0, 2)) = 1.0
        _SteamGlow ("Steam Glow", Range(0, 6)) = 1.8
        _SteamPhaseTime ("Steam Phase Time (LevelClock)", Float) = 0.0
        _NoiseScale ("Noise Scale", Vector) = (11.5, 5.0, 0, 0)
        _ScrollSpeed ("Scroll Speed", Float) = 2.6
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColorLow;
                half4 _BaseColorMid;
                half4 _BaseColorTop;
                float _SteamDensity;
                float _SteamGlow;
                float _SteamPhaseTime;
                float4 _NoiseScale;
                float _ScrollSpeed;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * vnoise(p);
                    p = p * 2.03 + float2(17.1, 31.7);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float u = IN.uv.x;
                float v = saturate(IN.uv.y);

                // 1. Horizontal edge softness + height-driven width taper (wide dense bottom -> wispy tail top)
                float edge = saturate((0.49 - abs(u - 0.5)) / (0.49 - 0.14));
                float taperExp = lerp(0.75, 3.20, v);
                float edgeMask = pow(max(edge, 1e-4), taperExp);

                // 2. Continuous height density falloff (matches Blender Fade_V curve)
                float vFade = smoothstep(0.0, 0.06, v) * pow(saturate(1.0 - v), 1.65);

                // 3. Vertically rushing turbulent fBm driven STRICTLY by LevelClock time (freezes when standing still!)
                float2 nuv = float2(u * _NoiseScale.x, v * _NoiseScale.y - _SteamPhaseTime * _ScrollSpeed);
                float warp = fbm(nuv * 0.65 + float2(3.7, -_SteamPhaseTime * _ScrollSpeed * 0.4));
                float n = fbm(nuv + float2(warp * 0.9, warp * 0.4));

                // Height thinning bias (+0.18 low -> -0.32 high)
                float bias = lerp(0.18, -0.32, v);
                float wispy = smoothstep(0.24, 0.76, saturate(n + bias));

                float alpha = saturate(edgeMask * vFade * wispy * _SteamDensity);

                // 4. Vertical color gradient (hot amber-orange -> warm white -> cool top vapor)
                half3 colLow = _BaseColorLow.rgb;
                half3 colMid = _BaseColorMid.rgb;
                half3 colTop = _BaseColorTop.rgb;
                half3 col = v < 0.28
                    ? lerp(colLow, colMid, v / 0.28)
                    : lerp(colMid, colTop, saturate((v - 0.28) / 0.55));

                half3 finalCol = col * (0.45 + 0.55 * _SteamGlow * (1.0 - 0.55 * v));
                return half4(finalCol, alpha * 0.72);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
