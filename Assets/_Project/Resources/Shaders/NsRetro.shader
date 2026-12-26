Shader "Hidden/Nachtschicht/Retro"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "Retro"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _NsAmount;  // Stärke 0..1 (am PC sitzend schwächer, damit man lesen kann)
            float _NsLines;   // Bildzeilen im Pixel-Modus, 0 = aus
            float _NsLevels;  // Farbstufen je Kanal
            float _NsBleed;   // Band-Effekt: verlaufende Farben, zitternde Zeilen
            float _NsWhite;   // Helligkeit von Weiß (1 ohne HDR, sonst in Nits)

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            float Bayer(uint2 p)
            {
                const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                return (m[(p.x % 4) + (p.y % 4) * 4] + 0.5) / 16.0 - 0.5;
            }

            float3 Read(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }

            float Luma(float3 c)
            {
                return dot(c, float3(0.299, 0.587, 0.114));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 size = 1.0 / max(abs(fwidth(uv)), 1e-6);
                float3 original = Read(uv);

                float2 at = uv;
                if (_NsLines > 0)
                {
                    float2 grid = float2(_NsLines * size.x / size.y, _NsLines);
                    at = (floor(at * grid) + 0.5) / grid;
                }

                // Zeilenzittern und ab und zu eine Bandstörung, die durchs Bild läuft.
                float bleed = _NsBleed * _NsAmount;
                float tick = floor(_Time.y * 24.0);
                float row = floor(at.y * 270.0);
                at.x += (Hash(float2(row, tick)) - 0.5) * 0.0004 * bleed;
                float band = saturate(1.0 - abs(at.y - (frac(_Time.y * 0.037) * 2.2 - 0.6)) / 0.018);
                at.x += band * (Hash(float2(row, tick + 7.0)) - 0.5) * 0.008 * bleed;

                float3 color = Read(at);

                // Die Farbe läuft nach rechts aus, die Helligkeit bleibt scharf.
                if (bleed > 0)
                {
                    float2 step = float2(max(1.0, size.y / 540.0) * 0.9 / size.x, 0);
                    float3 smeared = 0;
                    for (int i = 0; i < 5; i++) smeared += Read(at - step * i);
                    smeared /= 5.0;
                    float3 tape = Luma(color) + (smeared - Luma(smeared));
                    color = lerp(color, max(tape, 0), saturate(bleed) * 0.7);
                }

                // Weniger Farbstufen mit festem Punktraster.
                float cell = _NsLines > 0 ? size.y / _NsLines : max(1.0, floor(size.y / 540.0));
                float dither = Bayer(uint2(input.positionCS.xy / cell));
                float white = max(_NsWhite, 0.001);
                float3 stepped = sqrt(max(color, 0) / white);
                stepped = max(floor(stepped * _NsLevels + 0.5 + dither), 0) / _NsLevels;
                color = stepped * stepped * white;

                return half4(lerp(original, color, _NsLines > 0 ? 1.0 : saturate(_NsAmount)), 1);
            }
            ENDHLSL
        }
    }
}
